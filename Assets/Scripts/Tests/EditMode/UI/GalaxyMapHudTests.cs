using System;
using System.Linq;
using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.GalaxyMap;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace AstralDeep.Tests
{
    /// <summary>The map's prefabs are wired, and the Navigator lists what it is given.</summary>
    public sealed class GalaxyMapHudTests
    {
        private const string Systems = "[{\"X\":0,\"Y\":0,\"Name\":\"AAA-1\",\"SecurityLevel\":0.4},{\"X\":1,\"Y\":0,\"Name\":\"BBB-2\",\"SecurityLevel\":-1},{\"X\":2,\"Y\":0,\"Name\":\"CCC-3\"}]";
        private const string Lanes = "{\"systems\":3,\"lanes\":[[0,1],[1,2]]}";

        [TestCase("Hud/GalaxyMapHud")]
        [TestCase("Hud/GalaxySystemPanel")]
        [TestCase("Windows/NavigatorWindow")]
        [TestCase("Items/NavigatorRow")]
        [TestCase("Hud/GalaxyNameMark Here")]
        [TestCase("Hud/GalaxyNameMark Destination")]
        [TestCase("Hud/GalaxyNameMark Marked")]
        public void Every_reference_is_set(string path)
        {
            foreach (MonoBehaviour part in Resources.Load<GameObject>("UI/" + path).GetComponentsInChildren<MonoBehaviour>(true))
            {
                Assert.IsNotNull(part, "missing script");
                if (part.GetType().Namespace != "AstralDeep.GalaxyMap")
                    continue;

                SerializedProperty field = new SerializedObject(part).GetIterator();
                for (bool enter = true; field.NextVisible(enter); enter = false)
                {
                    if (field.propertyType == SerializedPropertyType.ObjectReference)
                        Assert.IsNotNull(field.objectReferenceValue, $"{part.name}: {field.name}");
                }
            }
        }

        [Test]
        public void The_navigator_lists_the_way_then_the_marks_and_the_search()
        {
            GalaxyDatabase database = GalaxyDatabase.FromJson(Systems);
            var navigation = new NavCommands(new NavRouteState(), database, GalaxyLanes.FromJson(Lanes, 3));
            NavigatorWindow window = UnityEngine.Object.Instantiate(Resources.Load<NavigatorWindow>("UI/Windows/NavigatorWindow"));
            try
            {
                window.Bind(navigation, database);
                window.Open();
                StringAssert.Contains("No destination", Texts(window));

                window.ShowPath(navigation.PathTo(2), true);
                StringAssert.Contains("2 jumps", Texts(window));
                StringAssert.Contains("AAA-1|0.4|0|1|BBB-2|−1.0", Texts(window).Replace("||", "|"));
                StringAssert.Contains("Set destination", Texts(window));

                navigation.SetDestination(2);
                navigation.Arrive(1);
                window.ShowPath(navigation.Route, false);
                StringAssert.Contains("1 of 2 jumps left", Texts(window));
                StringAssert.Contains("Clear route", Texts(window));

                window.GetComponentInChildren<TMP_InputField>().text = "ccc";
                Assert.AreEqual(1, window.GetComponentsInChildren<NavigatorRow>().Length);
                StringAssert.Contains("CCC-3", Texts(window));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(window.gameObject);
            }
        }

        [Test]
        public void A_visit_shows_its_time_today_and_its_day_later()
        {
            var visit = new DateTime(2026, 12, 6, 14, 32, 0, DateTimeKind.Local);
            string saved = visit.ToUniversalTime().ToString("o");
            Assert.AreEqual("14:32", NavigatorWindow.FormatVisit(saved, visit.AddHours(1)));
            Assert.AreEqual("6 Dec", NavigatorWindow.FormatVisit(saved, visit.AddDays(1)));
            Assert.AreEqual(string.Empty, NavigatorWindow.FormatVisit(null, visit));
        }

        private static string Texts(Component root) => string.Join("|", root.GetComponentsInChildren<TMP_Text>().Select(text => text.text));
    }
}
