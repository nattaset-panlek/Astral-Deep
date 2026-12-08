using System;
using System.IO;
using AstralDeep.Sandbox;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AstralDeep.Editor
{
    /// <summary>
    /// Builds Scenes/_NotInBuild/Sandbox.unity: a grey checker floor under an ordinary daytime sky, with a ship and
    /// a row of material balls. Drop anything else in by hand; rebuilding overwrites the scene.
    /// </summary>
    internal static class SandboxSceneBuilder
    {
        #region Constants
        private const string Root = "Assets/AstralDeep";
        private const string ScenePath = Root + "/Scenes/_NotInBuild/Sandbox.unity";
        private const string CheckerPath = Root + "/Sandbox/Textures/SandboxChecker.png";
        private const string FloorMaterialPath = Root + "/Sandbox/Materials/SandboxFloor.mat";
        private const string SkyMaterialPath = Root + "/Sandbox/Materials/SandboxSky.mat";
        private const string ShipModelPath = "Assets/Addressable/Models/SHIP_S01_Lantern.fbx";
        private const string ShipMaterialPath = Root + "/Model/Ship/Materials/S01_Lantern.mat";
        private const float FloorSize = 400f;
        private const float CheckSize = 1f;
        #endregion

        [MenuItem("Astral Deep/Build Sandbox Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Material floor = CreateFloorMaterial();
            Material sky = CreateSkyMaterial();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;

            var lightGo = new GameObject("Directional Light");
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            RenderSettings.sun = light;

            GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "Floor";
            plane.transform.localScale = Vector3.one * (FloorSize / 10f); // a Plane is 10 m across at scale 1
            plane.GetComponent<Renderer>().sharedMaterial = floor;

            var camGo = new GameObject("SandboxCamera") { tag = "MainCamera" };
            var camera = camGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.farClipPlane = 2000f;
            camGo.AddComponent<AudioListener>();
            var orbit = camGo.AddComponent<AstralDeep.Core.OrbitCamera>();
            Set(orbit, "_distance", 25f);
            Set(orbit, "_minDistance", 1f);
            Set(orbit, "_maxDistance", 300f);
            Set(orbit, "_startPitch", 25f);
            Set(orbit, "_pitchMin", -10f);
            Set(orbit, "_pivotBounds", new Vector3(FloorSize / 2f, 100f, FloorSize / 2f));
            Set(orbit, "_panSpeed", 15f);
            Set(orbit, "_elevateSpeed", 8f);

            var mode = new GameObject("[Sandbox]").AddComponent<SandboxMode>();
            Set(mode, "_camera", orbit);

            var ship = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ShipModelPath));
            ship.transform.position = new Vector3(0f, 3f, 0f);
            var paint = AssetDatabase.LoadAssetAtPath<Material>(ShipMaterialPath);
            foreach (Renderer renderer in ship.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = paint;
            CreateMaterialBalls();
            CreatePlanetBench(orbit);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"Built {ScenePath}.");
        }

        #region Assets
        /// <summary>Row of procedural planets and a row of nebulae with a swingable star, see PlanetSandboxBench.</summary>
        private static void CreatePlanetBench(AstralDeep.Core.OrbitCamera orbit)
        {
            var bench = new GameObject("[PlanetBench]").AddComponent<PlanetSandboxBench>();
            Set(bench, "_rockyMaterial", PlanetMaterials.Get("PlanetRocky"));
            Set(bench, "_gasMaterial", PlanetMaterials.Get("PlanetGas"));
            Set(bench, "_ringMaterial", PlanetMaterials.Get("PlanetRing"));
            Set(bench, "_atmosphereMaterial", PlanetMaterials.Get("PlanetAtmosphere"));
            Set(bench, "_starMaterial", PlanetMaterials.Get("StarSurface"));
            Set(bench, "_coronaMaterial", PlanetMaterials.Get("StarCorona"));
            Set(bench, "_nebulaPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/SystemView/Prefabs/NebulaCloud.prefab").GetComponent<MeshRenderer>());
            Set(bench, "_nebulaMaterials", Array.ConvertAll(new[] { "NebulaBlue", "NebulaMauve", "NebulaCold", "NebulaDense" },
                name => (Object)AssetDatabase.LoadAssetAtPath<Material>($"{Root}/SystemView/Materials/Nebula/{name}.mat")));
            Set(bench, "_camera", orbit);
        }

        private static void CreateMaterialBalls()
        {
            var parent = new GameObject("MaterialBalls").transform;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ball.name = $"Ball_M{t:0.00}";
                ball.transform.SetParent(parent, false);
                ball.transform.position = new Vector3(-8f + i * 4f, 1f, 8f);
                var material = new Material(lit) { color = new Color(0.8f, 0.8f, 0.85f) };
                material.SetFloat("_Metallic", t);
                material.SetFloat("_Smoothness", 1f - t * 0.5f);
                ball.GetComponent<Renderer>().sharedMaterial = material; // scene-local: tweak freely, rebuild resets
            }
        }

        /// <summary>64 px texture, 2x2 checks of light/dark grey, so one tiling repeat is two checks.</summary>
        private static Material CreateFloorMaterial()
        {
            EnsureFolder(Root + "/Sandbox/Textures");
            EnsureFolder(Root + "/Sandbox/Materials");
            var tex = new Texture2D(64, 64, TextureFormat.RGB24, false);
            Color light = new Color(0.62f, 0.62f, 0.62f), dark = new Color(0.28f, 0.28f, 0.28f);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    tex.SetPixel(x, y, ((x / 32) + (y / 32)) % 2 == 0 ? light : dark);
            File.WriteAllBytes(CheckerPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(CheckerPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(CheckerPath);
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 8;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();

            Material material = LoadOrCreate(FloorMaterialPath, "Universal Render Pipeline/Lit");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(CheckerPath);
            float repeats = FloorSize / (CheckSize * 2f);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", new Vector2(repeats, repeats));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.15f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CreateSkyMaterial()
        {
            Material material = LoadOrCreate(SkyMaterialPath, "Skybox/Procedural");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LoadOrCreate(string path, string shaderName)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;
            var material = new Material(Shader.Find(shaderName) ?? throw new InvalidOperationException($"Missing shader {shaderName}."));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field) ?? throw new InvalidOperationException($"No field '{field}'.");
            switch (value)
            {
                case float f: p.floatValue = f; break;
                case Vector3 v: p.vector3Value = v; break;
                case Object o: p.objectReferenceValue = o; break;
                case Object[] list:
                    p.arraySize = list.Length;
                    for (int i = 0; i < list.Length; i++)
                        p.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
                    break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        #endregion
    }
}
