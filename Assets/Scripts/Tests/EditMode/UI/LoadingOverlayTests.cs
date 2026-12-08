using System.Threading.Tasks;
using AstralDeep.Core;
using AstralDeep.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AstralDeep.Tests
{
    /// <summary>The ping loop, and what the loading screen prefab shows at each stage.</summary>
    public sealed class LoadingOverlayTests
    {
        [TestCase(0f, 0.3f, 1f)]
        [TestCase(1.2f, 2f, 0f)]
        [TestCase(1.5f, 2f, 0f)]
        [TestCase(1.6f, 0.3f, 1f)]
        public void Pulse_follows_the_design_loop(float seconds, float expectedScale, float expectedAlpha)
        {
            LoadingPulse.Sample(seconds, out float scale, out float alpha);

            Assert.AreEqual(expectedScale, scale, 0.001f);
            Assert.AreEqual(expectedAlpha, alpha, 0.001f);
        }

        [Test]
        public void Pulse_eases_out_while_fading_evenly()
        {
            LoadingPulse.Sample(0.6f, out float scale, out float alpha);

            Assert.Greater(scale, 1.15f);
            Assert.AreEqual(0.5f, alpha, 0.001f);
        }

        [Test]
        public void Screen_covers_at_once_and_lets_clicks_through_when_idle()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/Core/LoadingOverlay.prefab");
            GameObject instance = Object.Instantiate(prefab);
            try
            {
                var overlay = instance.GetComponent<LoadingOverlay>();
                var group = instance.GetComponent<CanvasGroup>();
                // See-through in Edit mode, covering from Awake on.
                Assert.AreEqual(0f, group.alpha);
                overlay.CoverNow();
                Assert.AreEqual(1f, group.alpha);
                Assert.IsTrue(group.blocksRaycasts);
                Assert.IsTrue(instance.transform.Find("Background").gameObject.activeSelf);

                var service = new LoadingService(() => Task.CompletedTask, () => 1f);
                var step = LoadStep.Do("check", 1f, () =>
                {
                    overlay.Show(service);
                    Assert.IsTrue(instance.transform.Find("Travel").gameObject.activeSelf);
                    Assert.IsFalse(instance.transform.Find("Boot").gameObject.activeSelf);
                    Assert.IsTrue(group.blocksRaycasts);
                });
                var load = service.RunAsync(new LoadRequest(LoadScreenKind.Progress, "Rimside Dock", "GBZB-575", step));
                overlay.Show(service);

                Assert.IsTrue(load.Result);
                Assert.AreEqual(0f, group.alpha);
                Assert.IsFalse(group.blocksRaycasts);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
