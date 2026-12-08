using System;
using System.Collections.Generic;
using AstralDeep.Core;
using AstralDeep.UI;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;
using static AstralDeep.UI.FlightHudStyle;

namespace AstralDeep.SystemView
{
    /// <summary>Shows tracked, selected and in-range flight HUD states from the current view.</summary>
    [DisallowMultipleComponent]
    public sealed class FlightContextHud : MonoBehaviour
    {
        #region Inspector

        [SerializeField] private Camera _camera;
        [SerializeField] private Sprite _starSymbol;
        [SerializeField] private Sprite _planetSymbol;
        [SerializeField] private Sprite _moonSymbol;
        [SerializeField] private Sprite _miningSymbol;
        [SerializeField] private Sprite _nebulaSymbol;
        [SerializeField] private Sprite _jumpSymbol;
        [SerializeField] private RectTransform _celestialMarkers;
        [SerializeField] private Image _celestialMarkerPrefab;

        [SerializeField] private RectTransform _canvas;
        [SerializeField] private Vector2 _markerOffset = new Vector2(-8, 8);
        [SerializeField, Min(0f), Tooltip("How far from a marker's centre a click still picks it.")]
        private float _pickRadius = 24f;
        [SerializeField, Min(0f), Tooltip("The same for a star, planet or moon drawn larger than that; more would leave no empty space to click near it.")]
        private float _maxBodyPickRadius = 60f;
        [SerializeField] private Vector2 _bracketOffset = new Vector2(-20, 20);
        [SerializeField] private Vector2 _signalPanelOffset = new Vector2(30, 20);
        [SerializeField] private Vector2 _wreckPanelOffset = new Vector2(30, 40);
        [SerializeField] private Vector2 _promptOffset = new Vector2(30, 14);
        [SerializeField] private Color _trackedColor = Accent;
        [SerializeField] private Color _restingColor = Mute;
        [SerializeField] private Color _selectedColor = Ink;
        [SerializeField] private RectTransform _tracked;
        [SerializeField] private TextMeshProUGUI _trackedLabel;
        [SerializeField] private Image _trackedIcon;
        [SerializeField] private RectTransform _signal;
        [SerializeField] private RectTransform _wreck;
        [SerializeField] private RectTransform _dock;
        [SerializeField] private RectTransform _otherDock;
        [SerializeField] private Image _brackets;
        [SerializeField] private RectTransform _signalPanel;
        [SerializeField] private RectTransform _wreckPanel;
        [SerializeField] private KeyHint _prompt;
        [SerializeField] private TextMeshProUGUI _signalDistance;
        [SerializeField] private TextMeshProUGUI _scrapItem;
        [SerializeField] private TextMeshProUGUI _coreItem;
        [SerializeField] private Button _takeAll;
        [SerializeField] private Button _approach;
        [SerializeField] private Button _cancel;

        #endregion

        #region State

        private readonly List<Image> _systemIcons = new List<Image>();
        private readonly List<Vector2?> _markerPoints = new List<Vector2?>();
        /// <summary>Drawn radius of each target, in canvas units.</summary>
        private readonly List<float> _bodySizes = new List<float>();
        private MarkerStacks _markers;
        private float _trackedLabelX;
        private Vector3 _signalPoint;
        private Vector3 _wreckPoint;
        private Vector3 _dockPoint;
        private Vector3 _otherDockPoint;
        private Vector3 _selectedPoint;
        private Vector3 _shipPoint;
        private RectTransform _selected;
        private bool _preview;
        private bool _openWreck;
        private bool _salvaged;
        private bool _dockPromptDismissed;

        #endregion

        #region Properties

        /// <summary>Whether the optional HUD preview targets are present.</summary>
        public bool IsPreviewActive => _preview;

        #endregion

        #region Events

        /// <summary>Raised when the player requests an approach from the context panel.</summary>
        public event Action<Vector3> ApproachRequested;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _approach.onClick.AddListener(() => ApproachRequested?.Invoke(_selectedPoint));
            _cancel.onClick.AddListener(() => Cancel());
            _takeAll.onClick.AddListener(() => _salvaged = true);
            _trackedLabelX = _trackedLabel.rectTransform.anchoredPosition.x;
            ClearPreview();
        }

        #endregion

        #region Public API
        /// <summary>The key named in the interact prompt.</summary>
        public string InteractKey { get; set; } = "F";


        /// <summary>
        /// Shows a marker for each target in view through the scaled-space camera; the tracked one (-1 for none) also gets its name,
        /// and the distance when there is one.
        /// </summary>
        public void ShowSystemTargets(Camera camera, IReadOnlyList<SpaceObject> targets, double3 cameraPosition, int trackedIndex, string trackedDistance)
        {
            while (_systemIcons.Count < targets.Count)
                _systemIcons.Add(Instantiate(_celestialMarkerPrefab, _celestialMarkers));

            _markers ??= new MarkerStacks(_celestialMarkerPrefab.rectTransform.rect.width + 2f);
            _markerPoints.Clear();
            _bodySizes.Clear();
            double focal = _canvas.rect.height * 0.5d / math.tan(math.radians(camera.fieldOfView * 0.5d));
            for (int i = 0; i < targets.Count; i++)
            {
                double3 relative = targets[i].Position - cameraPosition;
                RectTransform icon = _systemIcons[i].rectTransform;
                _markerPoints.Add(TryPlace(icon, _canvas, camera, ToScaled(relative), _markerOffset) ? icon.anchoredPosition : (Vector2?)null);
                _bodySizes.Add((float)(targets[i].Radius / math.max(1d, math.length(relative)) * focal));
            }
            _markers.Arrange(_markerPoints, new Rect(0f, -_canvas.rect.height, _canvas.rect.width, _canvas.rect.height), Time.unscaledDeltaTime);

            for (int i = 0; i < _systemIcons.Count; i++)
            {
                Image icon = _systemIcons[i];
                bool show = i < targets.Count && i != trackedIndex && _markers.IsShown(i);
                icon.gameObject.SetActive(show);
                if (!show)
                    continue;
                icon.sprite = SymbolFor(targets[i].Kind);
                // The jump point is where the player is headed, so it keeps the accent even when not tracked.
                icon.color = targets[i].Kind == CelestialKind.JumpPoint ? _trackedColor : _celestialMarkerPrefab.color;
                icon.rectTransform.anchoredPosition = _markers.Position(i);
            }

            bool isTracked = _markers.IsShown(trackedIndex);
            _tracked.gameObject.SetActive(isTracked);
            if (!isTracked)
                return;
            _trackedIcon.sprite = SymbolFor(targets[trackedIndex].Kind);
            SetTrackedLabel(targets[trackedIndex].Name, trackedDistance, _markers.LabelShift(trackedIndex));
            _tracked.anchoredPosition = _markers.Position(trackedIndex);
        }

        /// <summary>Call when the targets are those of another system.</summary>
        public void ResetSystemTargets() => _markers?.Reset();

        /// <summary>Returns the marker nearest to the pointer, or -1 when none is in reach. A body drawn larger than its marker has a larger reach.</summary>
        public int PickSystemTarget(Vector2 point, int trackedIndex)
        {
            if (_markers == null)
                return -1;
            if (_tracked.gameObject.activeInHierarchy && _markers.IsShown(trackedIndex) &&
                RectTransformUtility.RectangleContainsScreenPoint(_trackedLabel.rectTransform, point))
                return trackedIndex;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, point, null, out Vector2 local);
            // The pointer as a marker corner, like the positions.
            local += _markerOffset - new Vector2(_canvas.rect.xMin, _canvas.rect.yMax);
            int picked = -1;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < _markerPoints.Count; i++)
            {
                if (!_markers.IsShown(i))
                    continue;
                float distance = Vector2.Distance(_markers.Position(i), local);
                if (distance < nearest && distance <= Mathf.Max(_pickRadius, Mathf.Min(_bodySizes[i], _maxBodyPickRadius)))
                {
                    picked = i;
                    nearest = distance;
                }
            }
            return picked;
        }

        /// <summary>Hides the current tracked label.</summary>
        public void HideTracked() => _tracked.gameObject.SetActive(false);

        /// <summary>Enables the example targets for validating the FigCraft HUD states.</summary>
        public void BeginPreview(Vector3 signal, Vector3 wreck, Vector3 dock, Vector3 otherDock)
        {
            _preview = true;
            _celestialMarkers.gameObject.SetActive(false);
            _signalPoint = signal;
            _wreckPoint = wreck;
            _dockPoint = dock;
            _otherDockPoint = otherDock;
        }

        /// <summary>Hides the example targets and clears their local presentation state.</summary>
        public void ClearPreview()
        {
            _preview = false;
            _celestialMarkers.gameObject.SetActive(true);
            _selected = null;
            _openWreck = false;
            _salvaged = false;
            _dockPromptDismissed = false;
            foreach (RectTransform view in new[] { _otherDock, _dock, _wreck, _signal, _brackets.rectTransform, _signalPanel, _wreckPanel, (RectTransform)_prompt.transform, _tracked })
                view.gameObject.SetActive(false);
        }

        /// <summary>Applies current local positions, including any floating-origin shift.</summary>
        public void UpdatePreview(Vector3 ship, Vector3 signal, Vector3 wreck, Vector3 dock, Vector3 otherDock)
        {
            _shipPoint = ship;
            _signalPoint = signal;
            _wreckPoint = wreck;
            _dockPoint = dock;
            _otherDockPoint = otherDock;
            SetMarker(_otherDock, otherDock, _restingColor);
            SetMarker(_dock, dock, _trackedColor);
            SetMarker(_wreck, wreck, _restingColor);
            SetMarker(_signal, signal, _selected == _signal ? _selectedColor : _restingColor);

            bool nearWreck = Vector3.Distance(ship, wreck) <= 25;
            bool nearDock = Vector3.Distance(ship, dock) <= 35 && !_dockPromptDismissed;
            bool showWreck = _openWreck && nearWreck;
            bool showPrompt = _selected != _signal && !showWreck && (nearWreck && !_salvaged || nearDock);
            Vector3 promptTarget = nearWreck && !_salvaged ? wreck : dock;
            _selectedPoint = _selected == _signal ? signal : showWreck ? wreck : showPrompt ? promptTarget :
                _selected == _wreck ? wreck : dock;

            if (_selected != _signal && (nearWreck || showWreck))
                SetMarker(_wreck, wreck, _trackedColor);

            Image dockIcon = _dock.GetComponent<Image>();
            _trackedIcon.sprite = dockIcon.sprite;
            if (showPrompt && promptTarget == dock || _selected == _dock)
                HideTracked();
            else
                ShowTrackedAt(_camera, dock, "Rimside Dock", DistanceUnits.Format(Vector3.Distance(ship, dock)));
            dockIcon.enabled = !_tracked.gameObject.activeSelf;
            bool brackets = _selected != null || showWreck || showPrompt;
            _brackets.color = _selected == _signal ? _selectedColor : _trackedColor;
            SetVisible(_brackets.rectTransform, brackets, _selectedPoint, _bracketOffset);

            _signalDistance.text = DistanceUnits.Format(Vector3.Distance(ship, signal));
            SetVisible(_signalPanel, _selected == _signal, signal, _signalPanelOffset, true);
            SetVisible(_wreckPanel, showWreck, wreck, _wreckPanelOffset, true);
            _scrapItem.text = _salvaged ? "" : "Scrap metal                                  ×2";
            _coreItem.text = _salvaged ? "" : "Sensor core                                  ×1";
            _takeAll.interactable = !_salvaged;
            _prompt.Show(InteractKey, promptTarget == wreck ? "Salvage" : "Dock");
            SetVisible((RectTransform)_prompt.transform, showPrompt, promptTarget, _promptOffset, true);
        }

        /// <summary>Selects a visible preview marker under the pointer.</summary>
        public bool TrySelect(Vector2 screenPoint)
        {
            if (!_preview)
                return false;
            foreach (RectTransform target in new[] { _signal, _wreck, _dock })
            {
                if (target.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(target, screenPoint))
                {
                    _selected = target;
                    _openWreck = false;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Triggers the current example prompt without issuing a gameplay command.</summary>
        public void Interact()
        {
            if (!_preview || _selected == _signal)
                return;
            if (!_salvaged && Vector3.Distance(_shipPoint, _wreckPoint) <= 25)
                _openWreck = !_openWreck;
            else if (Vector3.Distance(_shipPoint, _dockPoint) <= 35)
                _dockPromptDismissed = true;
        }

        /// <summary>Closes the selected context, if any.</summary>
        public bool Cancel()
        {
            bool didClose = _selected != null || _openWreck;
            _selected = null;
            _openWreck = false;
            return didClose;
        }

        #endregion

        #region Private Methods

        private static Vector3 ToScaled(double3 relative)
        {
            double3 point = relative * SolarSystemBuilder.Scale;
            return new Vector3((float)point.x, (float)point.y, (float)point.z);
        }

        private Sprite SymbolFor(CelestialKind kind) => kind switch
        {
            CelestialKind.Star => _starSymbol,
            CelestialKind.Moon => _moonSymbol,
            CelestialKind.Station => _dock.GetComponent<Image>().sprite,
            CelestialKind.MiningSite => _miningSymbol,
            CelestialKind.Nebula => _nebulaSymbol,
            CelestialKind.JumpPoint => _jumpSymbol,
            _ => _planetSymbol,
        };

        private void ShowTrackedAt(Camera camera, Vector3 point, string name, string distance)
        {
            SetTrackedLabel(name, distance, 0f);
            _tracked.gameObject.SetActive(TryPlace(_tracked, _canvas, camera, point, _markerOffset));
        }

        private void SetTrackedLabel(string name, string distance, float shift)
        {
            _trackedLabel.text = name + "  <color=#9A9AA4>" + distance + "</color>";
            RectTransform label = _trackedLabel.rectTransform;
            label.anchoredPosition = new Vector2(_trackedLabelX + shift, label.anchoredPosition.y);
        }

        private void SetMarker(RectTransform rect, Vector3 point, Color color)
        {
            rect.GetComponent<Image>().color = color;
            SetVisible(rect, true, point, _markerOffset);
        }

        private void SetVisible(RectTransform rect, bool shown, Vector3 point, Vector2 offset, bool clamp = false)
        {
            rect.gameObject.SetActive(shown && TryPlace(rect, _canvas, _camera, point, offset));
            if (!clamp || !rect.gameObject.activeSelf)
                return;

            KeepInside(rect, _canvas);
            Vector2 shipPixel = _camera.WorldToScreenPoint(_shipPoint);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, shipPixel, null, out Vector2 ship);
            ship -= new Vector2(_canvas.rect.xMin, _canvas.rect.yMax);

            var shipHud = new Rect(ship.x - 18, ship.y - 73, 180, 92);
            Vector2 pos = rect.anchoredPosition;
            var panel = new Rect(pos.x, pos.y - rect.rect.height, rect.rect.width, rect.rect.height);
            if (panel.Overlaps(shipHud))
            {
                float leftOfMarker = pos.x - offset.x - 30 - rect.rect.width;
                rect.anchoredPosition = leftOfMarker >= 0
                    ? new Vector2(leftOfMarker, pos.y)
                    : new Vector2(pos.x, shipHud.yMax + rect.rect.height + 5);
                KeepInside(rect, _canvas);
            }
        }

        #endregion
    }
}

