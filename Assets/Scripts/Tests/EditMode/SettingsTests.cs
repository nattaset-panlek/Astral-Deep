using System;
using System.Collections.Generic;
using System.IO;
using AstralDeep.Core;
using AstralDeep.MainMenu;
using AstralDeep.SystemView;
using NUnit.Framework;

namespace AstralDeep.Tests
{
    public sealed class SettingsTests
    {
        private string _path;

        [SetUp]
        public void SetUp() => _path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");

        [TearDown]
        public void TearDown() => File.Delete(_path);

        [Test]
        public void Choices_survive_a_write_and_a_read()
        {
            var store = new SettingsStore(_path);
            store.Value.UiScale = 125;
            store.Value.Keys["Warp"] = "<Keyboard>/j";
            store.Commit();
            store.Commit();

            var again = new SettingsStore(_path);

            Assert.AreEqual(125, again.Value.UiScale);
            Assert.AreEqual("J", KeyBindings.KeyName(again.Value.Keys, "Warp"));
        }

        [Test]
        public void A_broken_file_gives_the_defaults()
        {
            File.WriteAllText(_path, "{ not json");

            Assert.AreEqual(100, new SettingsStore(_path).Value.UiScale);
        }

        [Test]
        public void Taking_a_used_key_swaps_the_two_and_defaults_are_not_stored()
        {
            var keys = new Dictionary<string, string>();
            Assert.AreEqual("Cruise", KeyBindings.UsedBy(keys, "<Keyboard>/c", "Warp").Id);

            KeyBindings.Set(keys, "Warp", "<Keyboard>/c");
            Assert.AreEqual("C", KeyBindings.KeyName(keys, "Warp"));
            Assert.AreEqual("G", KeyBindings.KeyName(keys, "Cruise"));

            KeyBindings.Set(keys, "Warp", "<Keyboard>/g");
            Assert.AreEqual(0, keys.Count);
        }

        [Test]
        public void Overrides_reach_a_newly_built_flight_map()
        {
            var keys = new Dictionary<string, string> { ["Warp"] = "<Keyboard>/j", ["ThrottleDown"] = "<Keyboard>/z" };
            using var input = new SystemViewInput();

            input.ApplyKeys(keys);

            Assert.AreEqual("<Keyboard>/j", input.Warp.bindings[0].effectivePath);
            Assert.AreEqual("<Keyboard>/z", input.Throttle.bindings[2].effectivePath);
            Assert.AreEqual("<Keyboard>/w", input.Throttle.bindings[1].effectivePath);
        }

        [Test]
        public void Play_time_and_save_date_read_like_the_design()
        {
            Assert.AreEqual("4 min", LoadGameWindow.FormatPlayed(250));
            Assert.AreEqual("1 h 12 min", LoadGameWindow.FormatPlayed(4320));

            var saved = new DateTime(2026, 12, 5, 21, 8, 0, DateTimeKind.Local);
            string iso = saved.ToUniversalTime().ToString("o");
            Assert.AreEqual("Today 21:08", LoadGameWindow.FormatSaved(iso, saved));
            Assert.AreEqual("5 Dec 21:08", LoadGameWindow.FormatSaved(iso, saved.AddDays(2)));
            Assert.AreEqual(string.Empty, LoadGameWindow.FormatSaved(null, saved));
        }
    }
}
