using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AstralDeep.Editor
{
    /// <summary>Renders a ship model to transparent PNGs for UI mockups (Design/UI/Renders).</summary>
    public static class ShipMockRenderer
    {
        #region Constants
        private const string ModelPath = "Assets/AstralDeep/Ships/Models/FrigateMock.fbx";
        private const int Width = 3840;
        private const int Height = 2160;
        private const float FrameFill = 1f;
        private static readonly Color HullColor = new Color(0.58f, 0.58f, 0.6f);

        // shortcut: fixed camera directions picked for the docking mockup, add more when other shots are needed
        private static readonly (string Name, Vector3 Direction)[] Shots =
        {
            ("ThreeQuarter", new Vector3(-1f, 0.55f, -1f)),
            ("ThreeQuarterRear", new Vector3(1f, 0.55f, 1f)),
            ("Side", new Vector3(-1f, 0.2f, 0f)),
            ("Top", new Vector3(-0.3f, 1f, -0.3f)),
        };
        #endregion

        #region Public API
        /// <summary>Menu entry: render every shot of the mock frigate.</summary>
        [MenuItem("Astral Deep/Render Ship Mock")]
        public static void Render()
        {
            string outputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Design", "UI", "Renders"));
            Directory.CreateDirectory(outputDir);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null)
            {
                Debug.LogError($"ShipMockRenderer: model not found at {ModelPath}");
                return;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.18f, 0.22f);

            var ship = Object.Instantiate(model);
            ApplyNeutralMaterial(ship);
            Bounds bounds = GetBounds(ship);
            AddLight("Key", new Vector3(40f, -30f, 0f), new Color(1f, 0.97f, 0.92f), 1.4f);
            AddLight("Rim", new Vector3(20f, 150f, 0f), new Color(0.85f, 0.88f, 1f), 0.6f);

            var camera = new GameObject("RenderCamera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            camera.fieldOfView = 30f;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = bounds.size.magnitude * 20f;

            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            camera.targetTexture = target;
            // shortcut: frames the bounding sphere, so the hull is small in a 4K frame; crop by alpha afterwards (Design/UI/build/crop_renders.py)
            float distance = FrameFill * bounds.extents.magnitude / Mathf.Sin(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);

            foreach (var (name, direction) in Shots)
            {
                camera.transform.position = bounds.center + direction.normalized * distance;
                camera.transform.LookAt(bounds.center);
                camera.Render();
                SavePng(target, Path.Combine(outputDir, $"FrigateMock_{name}.png"));
            }

            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Debug.Log($"ShipMockRenderer: wrote {Shots.Length} renders to {outputDir}");
        }

        /// <summary>Batch-mode entry: -executeMethod AstralDeep.Editor.ShipMockRenderer.RenderFromCommandLine.</summary>
        public static void RenderFromCommandLine()
        {
            Render();
        }
        #endregion

        #region Private Methods
        private static Bounds GetBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return new Bounds(root.transform.position, Vector3.one);
            }

            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }

        private static void ApplyNeutralMaterial(GameObject root)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                return;
            }

            var material = new Material(shader);
            material.SetColor("_BaseColor", HullColor);
            material.SetFloat("_Smoothness", 0.35f);
            material.SetFloat("_Metallic", 0.4f);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                System.Array.Fill(materials, material);
                renderer.sharedMaterials = materials;
            }
        }

        private static void AddLight(string name, Vector3 euler, Color color, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(euler);
            light.color = color;
            light.intensity = intensity;
        }

        private static void SavePng(RenderTexture source, string path)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = source;
            var texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }
        #endregion
    }
}
