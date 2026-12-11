using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using AstralDeep.Core;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace AstralDeep.Showcase
{
    /// <summary>
    /// Records footage by playing the game with a virtual mouse and keyboard. It draws nothing and changes no game code.
    /// One game frame is one step: the Recorder fixes the frame rate, so frames are time. The shots are in ShowcaseShots.cs.
    /// Run from the menu (every shot) or from code: ShowcaseDirector.Run("D1,E2").
    /// </summary>
    public static partial class ShowcaseDirector
    {
        #region Constants
        private const int Fps = 60;
        private const int ShotLimit = 400 * Fps; // the planet tour flies to several systems
        // The only save file a session may write (the game saves on quit); removed when Play stops.
        private const string ScratchSaveId = "5ca1ab1e000000000000000000000862";
        private const string RunKey = "AstralDeep.Showcase.Run";
        private const string CleanKey = "AstralDeep.Showcase.Clean";
        private const float DegreesPerPixel = 0.5f; // OrbitCamera look scale 0.1 x sensitivity 5
        private const float FlightZoomStep = 0.48f; // SystemViewMode.ZoomStep
        #endregion

        #region State
        private static readonly List<string> Events = new List<string>();
        private static readonly List<InputDevice> Muted = new List<InputDevice>();
        private static readonly Stack<IEnumerator> Script = new Stack<IEnumerator>();
        private static Queue<string> _shots;
        private static string _shot;
        private static Mouse _mouse;
        private static Keyboard _keyboard;
        private static RecorderController _recorder;
        private static InputSettings.BackgroundBehavior _background;
        private static InputSettings.EditorInputBehaviorInPlayMode _editorInput;
        private static Vector2 _cursor = new Vector2(960f, 540f);
        private static bool _isRunning;
        private static int _frame;
        private static int _shotStart;
        private static int _clipStart;
        private static int _lastGameFrame;
        #endregion

        #region Properties
        private static string Folder => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Recordings");
        #endregion

        #region Public API
        [MenuItem("Astral Deep/Showcase/Record All Shots")]
        public static void RecordAll() => Run(string.Join(",", ShotNames));

        /// <summary>Enters Play mode and records the comma-separated shots, in order.</summary>
        public static void Run(string shots)
        {
            SessionState.SetString(RunKey, shots);
            EditorApplication.EnterPlaymode();
        }
        #endregion

        #region Private Methods
        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            string requested = SessionState.GetString(RunKey, string.Empty);
            if (change == PlayModeStateChange.EnteredPlayMode && requested.Length > 0)
            {
                SessionState.EraseString(RunKey);
                SessionState.SetBool(CleanKey, true);
                Begin(requested.Split(','));
            }
            else if (change == PlayModeStateChange.ExitingPlayMode)
                End();
            else if (change == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(CleanKey, false))
            {
                SessionState.SetBool(CleanKey, false);
                new SavePersistenceService(Path.Combine(Application.persistentDataPath, "Saves")).Delete(ScratchSaveId);
            }
        }

        private static void Begin(IEnumerable<string> shots)
        {
            _background = InputSystem.settings.backgroundBehavior;
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            // The real mouse and keyboard would fight the script.
            foreach (InputDevice device in InputSystem.devices.Where(d => (d is Mouse || d is Keyboard) && d.enabled).ToList())
            {
                InputSystem.DisableDevice(device);
                Muted.Add(device);
            }
            _mouse = InputSystem.AddDevice<Mouse>("ShowcaseMouse");
            _keyboard = InputSystem.AddDevice<Keyboard>("ShowcaseKeyboard");
            _frame = 0;
            _shotStart = 0;
            _cursor = new Vector2(960f, 540f);
            _shots = new Queue<string>(shots.Select(s => s.Trim()));
            _shot = "boot";
            Script.Clear();
            Script.Push(Boot());
            _isRunning = true;
            InputSystem.onBeforeUpdate += Step;
        }

        private static void End()
        {
            if (!_isRunning)
                return;

            _isRunning = false;
            InputSystem.onBeforeUpdate -= Step;
            Script.Clear();
            StopClip();
            InputSystem.RemoveDevice(_mouse);
            InputSystem.RemoveDevice(_keyboard);
            foreach (InputDevice device in Muted)
                InputSystem.EnableDevice(device);
            Muted.Clear();
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
        }

        private static void Step()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic || Time.frameCount == _lastGameFrame)
                return;

            _lastGameFrame = Time.frameCount;
            _frame++;
            try
            {
                if (_frame - _shotStart > ShotLimit)
                    throw new TimeoutException("Took too long.");
                while (Script.Count > 0)
                {
                    IEnumerator top = Script.Peek();
                    if (!top.MoveNext())
                        Script.Pop();
                    else if (top.Current is IEnumerator inner)
                        Script.Push(inner);
                    else
                        return;
                }
            }
            catch (Exception error)
            {
                Debug.LogError($"Showcase {_shot} failed: {error}");
                if (_shot == "boot")
                    _shots.Clear();
                Script.Clear();
                StopClip();
            }
            NextShot();
        }

        // One broken shot does not stop the others.
        private static void NextShot()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            Send();
            while (_shots.Count > 0)
            {
                _shot = _shots.Dequeue();
                _shotStart = _frame;
                if (ShotNames.Contains(_shot) || StillNames.Contains(_shot))
                {
                    Debug.Log($"Showcase {_shot} begins");
                    Script.Push(Deferred(_shot));
                    return;
                }
                Debug.LogError($"Showcase: no shot called {_shot}");
            }
            InputSystem.onBeforeUpdate -= Step;
            EditorApplication.ExitPlaymode();
        }

        // Builds the shot inside Step's try, so a bad lookup fails that shot only.
        private static IEnumerator Deferred(string name)
        {
            yield return Shot(name);
        }

        private static void StartClip(string name)
        {
            int take = 1;
            while (File.Exists(Path.Combine(Folder, $"{name}_take{take:00}.mp4")))
                take++;
            name = $"{name}_take{take:00}";

            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.Enabled = true;
            movie.CaptureAudio = false;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
            };
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
            movie.OutputFile = Path.Combine(Folder, name);
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRate = Fps;
            Directory.CreateDirectory(Folder);
            _recorder = new RecorderController(settings);
            _recorder.PrepareRecording();
            if (!_recorder.StartRecording())
                throw new InvalidOperationException($"The Recorder did not start for {name}.");

            _clipStart = _frame;
            Events.Clear();
            Events.Add(name);
        }

        private static void StopClip()
        {
            if (_recorder == null)
                return;

            Note("end");
            _recorder.StopRecording();
            _recorder = null;
            File.WriteAllLines(Path.Combine(Folder, Events[0] + ".events.txt"), Events);
        }

        // Times and cursor (top-left origin, 1920x1080) for the video editor to add highlights later.
        private static void Note(string what)
        {
            if (_recorder != null)
                Events.Add(string.Format(CultureInfo.InvariantCulture, "{0:F2}s {1} x={2:F0} y={3:F0}",
                    (_frame - _clipStart) / (float)Fps, what, _cursor.x, 1080f - _cursor.y));
        }

        private static void Send(Vector2 delta = default, float scroll = 0f, bool left = false, bool right = false)
        {
            MouseState state = new MouseState { position = _cursor, delta = delta, scroll = new Vector2(0f, scroll) }
                .WithButton(MouseButton.Left, left)
                .WithButton(MouseButton.Right, right);
            InputSystem.QueueStateEvent(_mouse, state);
        }

        private static IEnumerator Wait(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * Fps); i++)
            {
                Send();
                yield return null;
            }
        }

        // Ease in and out: yields the share of the whole move that belongs to each frame.
        private static IEnumerable<float> Eased(float seconds)
        {
            int frames = Mathf.RoundToInt(seconds * Fps);
            float done = 0f;
            for (int i = 1; i <= frames; i++)
            {
                float next = Mathf.SmoothStep(0f, 1f, i / (float)frames);
                yield return next - done;
                done = next;
            }
        }

        /// <summary>Right-drag by (yaw, pitch up) degrees and turn the wheel by notches (positive zooms in), both at once.</summary>
        private static IEnumerator Move(Vector2 degrees, float notches, float seconds)
        {
            Note(string.Format(CultureInfo.InvariantCulture, "camera yaw={0:F0} pitchUp={1:F0} wheel={2:F1} seconds={3:F1}",
                degrees.x, degrees.y, notches, seconds));
            bool turns = degrees != Vector2.zero;
            Vector2 start = _cursor;
            if (turns)
            {
                Send(right: true);
                yield return null;
            }
            foreach (float share in Eased(seconds))
            {
                Vector2 delta = degrees / DegreesPerPixel * share;
                _cursor += delta;
                Send(delta, notches * share, right: turns);
                yield return null;
            }
            Send();
            yield return null;
            _cursor = start;
            Send();
            yield return null;
        }

        private static IEnumerator MoveCursor(Vector2 target, float seconds)
        {
            Note("cursor-from");
            Vector2 from = _cursor;
            float done = 0f;
            foreach (float share in Eased(seconds))
            {
                done += share;
                Vector2 next = Vector2.Lerp(from, target, done);
                Vector2 delta = next - _cursor;
                _cursor = next;
                Send(delta);
                yield return null;
            }
            Note("cursor-at");
        }

        private static IEnumerator Click(bool right = false)
        {
            Note(right ? "right-click" : "click");
            for (int i = 0; i < 6; i++)
            {
                Send(left: !right, right: right);
                yield return null;
            }
            Send();
            yield return null;
        }

        private static IEnumerator Press(Key key)
        {
            Note($"key {key}");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        // Read-only peeks into the game, and off-camera setup. Nothing in the game code changes.
        private static FieldInfo FieldOf(object owner, string name)
        {
            for (Type type = owner.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (field != null)
                    return field;
            }
            throw new MissingFieldException(owner.GetType().Name, name);
        }

        private static T Get<T>(object owner, string name) => (T)FieldOf(owner, name).GetValue(owner);

        private static void Call(object owner, string name, params object[] args) =>
            owner.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(owner, args);

        private static MonoBehaviour Find(string typeName) =>
            Object.FindObjectsByType<MonoBehaviour>().FirstOrDefault(b => b.GetType().Name == typeName && b.isActiveAndEnabled)
            ?? throw new InvalidOperationException($"No active {typeName}.");

        private static OrbitCamera ActiveCamera() =>
            Object.FindObjectsByType<OrbitCamera>().First(c => c.isActiveAndEnabled);

        private static Vector2 ScreenOf(Component view)
        {
            var rect = (RectTransform)view.transform;
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        private static IEnumerator ClickOn(Component view, float travel = 0.9f)
        {
            yield return MoveCursor(ScreenOf(view), travel);
            yield return Wait(0.35f);
            yield return Click();
        }
        #endregion
    }
}
