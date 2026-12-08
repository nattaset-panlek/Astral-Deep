using System;
using AstralDeep.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AstralDeep.Tests
{
    /// <summary>Guards the wiring of the two menu prefabs.</summary>
    public sealed class GameMenuWindowTests
    {
        private GameObject _instance;

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_instance);

        [Test]
        public void Menu_entries_do_what_the_opener_passed()
        {
            var menu = Create<GameMenuWindow>("GameMenuWindow");
            int settings = 0;
            int mainMenu = 0;
            int quit = 0;
            int saved = 0;
            menu.Open((new Action(() => settings++), new Action(() => mainMenu++), new Action(() => quit++), new Func<bool>(() => ++saved > 0)));

            Click("Settings");
            Click("Main menu");
            Click("Quit");
            Click("Save game");
            Click("Resume");

            Assert.AreEqual(1, settings);
            Assert.AreEqual(1, mainMenu);
            Assert.AreEqual(1, quit);
            Assert.IsFalse(menu.IsOpen);
            Assert.AreEqual(1, saved);
            Assert.IsTrue(Find("Main menu").interactable);
        }

        [Test]
        public void Ship_readout_choice_is_stored()
        {
            var settings = Create<SettingsWindow>("SettingsWindow");
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            var store = new AstralDeep.Core.SettingsStore(path);
            settings.Open(new SettingsContext { Store = store });
            settings.ShowPage("Interface");

            Press("Always");
            Assert.IsTrue(store.Value.ShipReadoutPinned);

            Press("On input");
            Assert.IsFalse(store.Value.ShipReadoutPinned);
            System.IO.File.Delete(path);

            void Press(string name) =>
                Array.Find(_instance.GetComponentsInChildren<Button>(true), button => button.name == name).onClick.Invoke();
        }

        [Test]
        public void Title_bar_drags_the_window_and_stays_on_the_layer()
        {
            var layer = new GameObject("Layer", typeof(RectTransform));
            ((RectTransform)layer.transform).sizeDelta = new Vector2(1920f, 1080f);
            Create<GameMenuWindow>("GameMenuWindow");
            _instance.transform.SetParent(layer.transform, false);
            var area = _instance.GetComponentInChildren<WindowDragArea>();
            var pointer = new PointerEventData(null) { position = new Vector2(0f, 125f) };
            area.OnBeginDrag(pointer);

            Assert.AreEqual(new Vector2(100f, 90f), DragTo(new Vector2(100f, 75f)));
            Assert.AreEqual(new Vector2(800f, 540f), DragTo(new Vector2(5000f, 5000f)));
            Assert.AreEqual(new Vector2(-800f, -510f), DragTo(new Vector2(-5000f, -5000f)));

            _instance.transform.SetParent(null, false);
            Object.DestroyImmediate(layer);

            Vector2 DragTo(Vector2 point)
            {
                pointer.position = point;
                area.OnDrag(pointer);
                return _instance.transform.localPosition;
            }
        }

        private T Create<T>(string name) where T : UIView
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources/UI/Windows/{name}.prefab");
            _instance = Object.Instantiate(prefab);
            return _instance.GetComponent<T>();
        }

        private Button Find(string name) => _instance.transform.Find(name).GetComponent<Button>();

        private void Click(string name) => Find(name).onClick.Invoke();
    }
}
