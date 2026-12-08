using System;
using System.Linq;
using AstralDeep.Data;
using AstralDeep.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.GalaxyMap
{
    /// <summary>What the selected system holds, beside its star.</summary>
    [DisallowMultipleComponent]
    public sealed class GalaxySystemPanel : MonoBehaviour
    {
        #region Inspector
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _star;
        [SerializeField, Tooltip("Text of its row; a row without anything to count is hidden.")]
        private TMP_Text _planets;
        [SerializeField] private TMP_Text _stations;
        [SerializeField] private TMP_Text _miningSites;
        [SerializeField] private TMP_Text _nebulae;
        [SerializeField] private KeyHint _view;
        [SerializeField] private Button _mark;
        [SerializeField] private TMP_Text _markLabel;
        #endregion

        #region Public API
        /// <summary>Call once.</summary>
        public void Bind(Action toggleMark) => _mark.onClick.AddListener(() => toggleMark());

        public void Show(GalaxyData system, bool isMarked, string viewKey)
        {
            _name.text = system.Name;
            _star.text = $"{system.Star?.Class} star";
            Count(_planets, system.Star?.Planets.Count ?? 0, "planet");
            Count(_stations, StationsIn(system), "station");
            Count(_miningSites, system.Star?.MiningSites.Count ?? 0, "mining site");
            Count(_nebulae, system.Star?.Nebulae.Count ?? 0, "nebula");
            _view.Show(viewKey, "View system");
            _markLabel.text = isMarked ? "Unmark" : "Mark";
        }

        /// <summary>Stations around every planet of the system.</summary>
        public static int StationsIn(GalaxyData system) => system.Star?.Planets.Sum(planet => planet.Stations.Count) ?? 0;

        /// <summary>"1 jump", "7 jumps".</summary>
        public static string Amount(int count, string noun) => $"{count} {noun}{(count == 1 ? string.Empty : "s")}";
        #endregion

        #region Private Methods
        private static void Count(TMP_Text label, int count, string noun)
        {
            label.transform.parent.gameObject.SetActive(count > 0);
            label.text = Amount(count, noun);
        }
        #endregion
    }
}
