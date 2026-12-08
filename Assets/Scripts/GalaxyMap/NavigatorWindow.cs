using System;
using System.Collections.Generic;
using System.Globalization;
using AstralDeep.Core;
using AstralDeep.Data;
using AstralDeep.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstralDeep.GalaxyMap
{
    /// <summary>The way to a system, the marked systems and the visited ones; typing in the search lists systems by name.</summary>
    public sealed class NavigatorWindow : WindowUI
    {
        #region Constants
        private const int RouteTab = 0;
        private const int MarkedTab = 1;
        private const int MaxFound = 30;
        #endregion

        #region Inspector
        [SerializeField, Tooltip("Hides the body, so only the title bar is left.")]
        private Button _minimize;
        [SerializeField] private GameObject _body;
        [SerializeField, Tooltip("Route, Marked, Visited.")]
        private ChoiceRow _tabs;
        [SerializeField] private TMP_InputField _search;

        [Header("Route")]
        [SerializeField, Tooltip("Shown while no system is picked and no route is set.")]
        private GameObject _noRoute;
        [SerializeField] private KeyHint _pickHint;
        [SerializeField] private GameObject _heading;
        [SerializeField] private TMP_Text _destination;
        [SerializeField] private TMP_Text _jumps;
        [SerializeField, Tooltip("Its anchorMax.x follows the jumps made, 0 to 1; its parent is the bar.")]
        private RectTransform _progress;
        [SerializeField, Tooltip("In the order of RoutePreference.")]
        private ChoiceRow _prefer;
        [SerializeField] private GameObject _footer;
        [SerializeField] private Button _setDestination;
        [SerializeField] private Button _clearRoute;

        [Header("List")]
        [SerializeField, Tooltip("System, Security, Stations.")]
        private GameObject _routeHeader;
        [SerializeField, Tooltip("System, Security, Jumps: marked systems and search results.")]
        private GameObject _placeHeader;
        [SerializeField, Tooltip("System, Jumps, Last visit.")]
        private GameObject _visitHeader;
        [SerializeField] private ScrollRect _list;
        [SerializeField] private NavigatorRow _rowPrefab;
        [SerializeField] private TMP_Text _nothing;
        #endregion

        #region State
        private readonly List<NavigatorRow> _rows = new List<NavigatorRow>();
        private NavCommands _navigation;
        private GalaxyDatabase _database;
        private IReadOnlyList<int> _path = Array.Empty<int>();
        private bool _isPreview;
        private int[] _jumpsFromHere;
        private int _tab;
        private int _shown;
        #endregion

        #region Properties
        /// <summary>Whether the search takes the keyboard.</summary>
        public bool IsTyping => _search.isFocused;
        #endregion

        #region Events
        /// <summary>A system was chosen from a list: show the way to it.</summary>
        public event Action<int> Picked;

        /// <summary>A stop of the shown route was clicked: look at it.</summary>
        public event Action<int> FocusRequested;

        /// <summary>A row was right-clicked at this screen point.</summary>
        public event Action<int, Vector2> MenuRequested;
        #endregion

        #region Public API
        /// <summary>Call once, before the first Open.</summary>
        public void Bind(NavCommands navigation, GalaxyDatabase database)
        {
            _navigation = navigation;
            _database = database;
        }

        /// <summary>The path to list: a preview of a picked system, or the set route with the jumps already made.</summary>
        public void ShowPath(IReadOnlyList<int> path, bool isPreview)
        {
            _path = path;
            _isPreview = isPreview;
            _jumpsFromHere = null;
            if (IsOpen)
                Render();
        }

        /// <summary>Back to the Route tab, with an empty search.</summary>
        public void ShowRouteTab() => ShowTab(RouteTab);

        /// <summary>"0.4" or "−1.0".</summary>
        public static string FormatSecurity(float level) => level.ToString("0.0;−0.0;0.0", CultureInfo.InvariantCulture);

        /// <summary>"14:32" today, else "6 Dec", in the player's time zone; empty when unknown.</summary>
        public static string FormatVisit(string utcIso, DateTime now)
        {
            if (!DateTime.TryParse(utcIso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime utc))
                return string.Empty;

            DateTime visit = utc.ToLocalTime();
            return visit.ToString(visit.Date == now.Date ? "HH:mm" : "d MMM", CultureInfo.InvariantCulture);
        }
        #endregion

        #region Private Methods
        protected override void OnInitialize()
        {
            _minimize.onClick.AddListener(() => _body.SetActive(!_body.activeSelf));
            _tabs.Bind(ShowTab);
            _search.onValueChanged.AddListener(_ =>
            {
                ScrollToTop();
                Render();
            });
            _prefer.Bind(choice => _navigation.Prefer((RoutePreference)choice));
            _setDestination.onClick.AddListener(() => _navigation.SetDestination(_path[_path.Count - 1]));
            _clearRoute.onClick.AddListener(() => _navigation.ClearRoute());
            _pickHint.Show(KeyHint.LeftMouse, "Pick a system");
        }

        protected override void OnOpen(object data) => Render();

        private void ShowTab(int tab)
        {
            _tab = tab;
            _search.SetTextWithoutNotify(string.Empty);
            ScrollToTop();
            if (IsOpen)
                Render();
        }

        private void ScrollToTop() => _list.content.anchoredPosition = Vector2.zero;

        private void Render()
        {
            string query = _search.text.Trim();
            bool isSearching = query.Length > 0;
            bool isRoute = !isSearching && _tab == RouteTab;
            bool hasPath = _path.Count > 1;
            _tabs.Show(isSearching ? -1 : _tab);

            _noRoute.SetActive(isRoute && !hasPath);
            _heading.SetActive(isRoute && hasPath);
            _prefer.gameObject.SetActive(isRoute && hasPath);
            _footer.SetActive(isRoute && hasPath);
            _routeHeader.SetActive(isRoute && hasPath);

            _shown = 0;
            if (isSearching)
                ListFound(query);
            else if (_tab == MarkedTab)
                ListMarked();
            else if (_tab != RouteTab)
                ListVisited();
            else if (hasPath)
                ListRoute();

            _placeHeader.SetActive(!isRoute && _shown > 0 && (isSearching || _tab == MarkedTab));
            _visitHeader.SetActive(!isRoute && _shown > 0 && !isSearching && _tab != MarkedTab);
            _list.gameObject.SetActive(_shown > 0);
            _nothing.gameObject.SetActive(!isRoute && _shown == 0);
            _nothing.text = isSearching ? "No system with that name" : _tab == MarkedTab ? "No marked systems" : "No visited systems";
            for (int i = _shown; i < _rows.Count; i++)
                _rows[i].gameObject.SetActive(false);
        }

        private void ListRoute()
        {
            int last = _path.Count - 1;
            int done = _isPreview ? 0 : _navigation.JumpsDone;
            _destination.text = _database.Get(_path[last]).Name;
            _jumps.text = done > 0 ? $"{last - done} of {GalaxySystemPanel.Amount(last, "jump")} left" : GalaxySystemPanel.Amount(last, "jump");
            _progress.parent.gameObject.SetActive(done > 0);
            _progress.anchorMax = new Vector2((float)done / last, _progress.anchorMax.y);
            _prefer.Show((int)_navigation.Preference);
            _setDestination.gameObject.SetActive(_isPreview);
            _clearRoute.gameObject.SetActive(!_isPreview);

            for (int i = 0; i <= last; i++)
            {
                int system = _path[i];
                GalaxyData data = _database.Get(system);
                NavigatorRow.Symbol symbol = i == done ? NavigatorRow.Symbol.Here
                    : i == last ? NavigatorRow.Symbol.Destination
                    : NavigatorRow.Symbol.None;
                Add(system, symbol, symbol == NavigatorRow.Symbol.None ? i.ToString() : string.Empty,
                    FormatSecurity(data.SecurityLevel), GalaxySystemPanel.StationsIn(data).ToString(), i < done, FocusRequested);
            }
        }

        private void ListMarked()
        {
            foreach (int system in _navigation.Marked)
                AddPlace(system, NavigatorRow.Symbol.Marked);
        }

        private void ListVisited()
        {
            foreach (SystemVisit visit in _navigation.Visited)
            {
                bool isHere = visit.System == _navigation.Here;
                Add(visit.System, isHere ? NavigatorRow.Symbol.Here : NavigatorRow.Symbol.None, string.Empty,
                    Jumps(visit.System), FormatVisit(visit.LastUtcIso, DateTime.Now), false, Picked);
            }
        }

        private void ListFound(string query)
        {
            for (int i = 0; i < _database.Count && _shown < MaxFound; i++)
            {
                if (_database.Get(i).Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    AddPlace(i, _navigation.IsMarked(i) ? NavigatorRow.Symbol.Marked : NavigatorRow.Symbol.None);
            }
        }

        private void AddPlace(int system, NavigatorRow.Symbol symbol) => Add(system, symbol, string.Empty,
            FormatSecurity(_database.Get(system).SecurityLevel), Jumps(system), false, Picked);

        private void Add(int system, NavigatorRow.Symbol symbol, string step, string first, string second, bool isPast, Action<int> click)
        {
            if (_shown == _rows.Count)
                _rows.Add(Instantiate(_rowPrefab, _list.content));
            _rows[_shown++].Show(symbol, step, _database.Get(system).Name, first, second, isPast,
                () => click?.Invoke(system), point => MenuRequested?.Invoke(system, point));
        }

        private string Jumps(int system)
        {
            _jumpsFromHere ??= _navigation.JumpsFromHere();
            int jumps = _jumpsFromHere[system];
            return jumps == 0 ? "Here" : jumps == int.MaxValue ? string.Empty : jumps.ToString();
        }
        #endregion
    }
}
