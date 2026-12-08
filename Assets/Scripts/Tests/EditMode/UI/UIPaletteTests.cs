using AstralDeep.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.Tests
{
    public sealed class UIPaletteTests
    {
        private UIPalette _palette;

        [SetUp]
        public void SetUp() => _palette = ScriptableObject.CreateInstance<UIPalette>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_palette);

        [Test]
        public void Tokens_default_to_the_design_colours()
        {
            Assert.AreEqual((Color)new Color32(0x14, 0x14, 0x17, 0xFF), _palette.Resolve(UIColorToken.Win));
            Assert.AreEqual((Color)new Color32(0x8B, 0x6C, 0xFF, 0xFF), _palette.Resolve(UIColorToken.Accent));
        }

        [Test]
        public void Selection_is_the_accent_at_22_percent()
        {
            Color accent = _palette.Resolve(UIColorToken.Accent);
            Color selection = _palette.Resolve(UIColorToken.Selection);

            Assert.AreEqual(new Color(accent.r, accent.g, accent.b, 0.22f), selection);
        }

        [Test]
        public void Selection_follows_the_accent()
        {
            var serialized = new SerializedObject(_palette);
            serialized.FindProperty("_accent").colorValue = Color.green;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual(new Color(0f, 1f, 0f, 0.22f), _palette.Resolve(UIColorToken.Selection));
        }

        [Test]
        public void Applying_the_same_colour_again_does_not_touch_the_graphic()
        {
            var go = new GameObject("tinted", typeof(Image), typeof(PaletteTint));
            try
            {
                var tint = go.GetComponent<PaletteTint>();
                tint.Apply(_palette);
                int writes = 0;
                go.GetComponent<Image>().RegisterDirtyVerticesCallback(() => writes++);

                tint.Apply(_palette);

                Assert.AreEqual(0, writes);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void A_tint_shows_the_default_palette_without_play()
        {
            var go = new GameObject("tinted", typeof(Image));
            try
            {
                go.AddComponent<PaletteTint>();

                var preview = AssetDatabase.LoadAssetAtPath<UIPalette>("Assets/AstralDeep/UI/Settings/UIPalette_Default.asset");
                Assert.AreEqual(preview.Resolve(UIColorToken.Win), go.GetComponent<Image>().color);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void A_tint_writes_the_token_colour_to_its_graphic()
        {
            var go = new GameObject("tinted", typeof(Image), typeof(PaletteTint));
            try
            {
                var tint = go.GetComponent<PaletteTint>();
                tint.Token = UIColorToken.Accent;

                tint.Apply(_palette);

                Assert.AreEqual(_palette.Resolve(UIColorToken.Accent), go.GetComponent<Image>().color);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
