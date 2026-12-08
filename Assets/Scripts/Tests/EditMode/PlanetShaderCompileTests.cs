using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;

namespace AstralDeep.Tests
{
    public sealed class PlanetShaderCompileTests
    {
        [TestCase("PlanetRocky")]
        [TestCase("PlanetGas")]
        [TestCase("PlanetRing")]
        [TestCase("PlanetAtmosphere")]
        [TestCase("PlanetCloud")]
        [TestCase("StarSurface")]
        [TestCase("StarCorona")]
        [TestCase("NebulaVolume")]
        public void Shader_CompilesWithoutErrors(string name)
        {
            Shader shader = Shader.Find("AstralDeep/" + name);
            Assert.IsNotNull(shader);
            var material = new Material(shader);
            try
            {
                for (int pass = 0; pass < material.passCount; pass++)
                    ShaderUtil.CompilePass(material, pass, true);
                var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity == ShaderCompilerMessageSeverity.Error).ToArray();
                Assert.IsEmpty(errors, string.Join("\n", errors.Select(m => $"{m.file}({m.line}): {m.message}")));
                Assert.IsTrue(shader.isSupported);
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }
    }
}
