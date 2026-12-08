using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEditor.Rendering;

namespace AstralDeep.Tests
{
    public sealed class ShipSurfaceShaderTests
    {
        [TestCase("AstralDeep/ShipSurface")]
        [TestCase("AstralDeep/JumpRift")]
        public void Shader_CompilesWithoutErrors(string name)
        {
            Shader shader = Shader.Find(name);
            Assert.IsNotNull(shader, $"Shader {name} not found.");

            // Variants compile on first draw, so draw something with it.
            var material = new Material(shader);
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.GetComponent<MeshRenderer>().sharedMaterial = material;
            var cameraObject = new GameObject("ShaderTestCamera");
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.transform.position = new Vector3(0f, 0f, -3f);
            var target = RenderTexture.GetTemporary(64, 64, 16);
            try
            {
                camera.targetTexture = target;
                camera.Render();
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(cube);
                Object.DestroyImmediate(material);
            }

            var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity == ShaderCompilerMessageSeverity.Error).ToArray();
            Assert.IsEmpty(errors, string.Join("\n", errors.Select(m => $"{m.file}({m.line}): {m.message}")));
            Assert.IsTrue(shader.isSupported);
        }
    }
}
