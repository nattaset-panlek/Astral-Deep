using System;
using System.Collections.Generic;
using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.MainMenu;
using AstralDeep.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AstralDeep.Tests
{
    /// <summary>Guards the wiring of the windows whose content lives in prefabs.</summary>
    public sealed class AuthoredWindowTests
    {
        private GameObject _instance;

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_instance);

        [Test]
        public void Confirm_runs_the_action_and_cancel_does_not()
        {
            var modal = Create<ConfirmModal>("Modals/ConfirmModal");
            int confirmed = 0;
            var question = new ConfirmData { Title = "T", Message = "M", Cancel = "Keep", Confirm = "Delete", OnConfirm = () => confirmed++ };

            modal.Open(question);
            Press("Cancel");
            Assert.AreEqual(0, confirmed);

            modal.Open(question);
            Press("Confirm");
            Assert.AreEqual(1, confirmed);
            Assert.IsFalse(modal.IsOpen);
        }

        [Test]
        public void Load_game_makes_one_row_per_save_and_loads_the_chosen_one()
        {
            var window = Create<LoadGameWindow>("Windows/LoadGameWindow");
            var saves = new List<PlayerSaveState> { new PlayerSaveState(), new PlayerSaveState() };
            PlayerSaveState loaded = null;
            var data = ((IReadOnlyList<PlayerSaveState>)saves, new Action<PlayerSaveState>(s => loaded = s),
                new Action<PlayerSaveState>(_ => { }));

            window.Open(data);
            window.Open(data);
            Assert.AreEqual(2, _instance.GetComponentsInChildren<SaveRowView>(true).Length);

            Press("Row 1");
            Press("Load");
            Assert.AreSame(saves[1], loaded);
        }

        [Test]
        public void New_game_makes_one_card_per_ship_and_starts_with_the_chosen_one()
        {
            var window = Create<NewGameWindow>("Windows/NewGameWindow");
            var ships = new List<(ShipItem, ShipDefinition)>
            {
                (new ShipItem { Id = "a", Name = "A-1" }, new ShipDefinition()),
                (new ShipItem { Id = "b", Name = "B-1" }, new ShipDefinition()),
            };
            string started = null;
            window.Open(((IReadOnlyList<(ShipItem, ShipDefinition)>)ships, new Action<string, string>((_, id) => started = id)));
            Assert.AreEqual(2, _instance.GetComponentsInChildren<ShipCardView>(true).Length);

            _instance.GetComponentInChildren<TMPro.TMP_InputField>(true).text = "Pilot";
            Press("b");
            Press("Start");
            Assert.AreEqual("b", started);
        }

        [Test]
        public void Settings_builds_a_row_per_key_and_applies_choices()
        {
            var window = Create<SettingsWindow>("Windows/SettingsWindow");
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            var store = new SettingsStore(path);
            window.Open(new SettingsContext { Store = store });

            Assert.AreEqual(KeyBindings.All.Count, _instance.GetComponentsInChildren<KeyBindingRow>(true).Length);
            Press("High");
            Assert.AreEqual("High", store.Value.Quality);
            Press("125%");
            Assert.AreEqual(125, store.Value.UiScale);
            System.IO.File.Delete(path);
        }

        private T Create<T>(string path) where T : UIView
        {
            _instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources/UI/{path}.prefab"));
            return _instance.GetComponentInChildren<T>(true);
        }

        private void Press(string name) =>
            Array.Find(_instance.GetComponentsInChildren<Button>(true), button => button.name == name).onClick.Invoke();
    }
}
