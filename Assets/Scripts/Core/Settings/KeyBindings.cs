using System.Collections.Generic;
using System.Linq;
using UnityEngine.InputSystem;

namespace AstralDeep.Core
{
    /// <summary>
    /// The keys that can be changed, with the player's choices (id to control path) on top. The list lives here so
    /// Settings can show it from the main menu, where no flight input exists.
    /// </summary>
    public static class KeyBindings
    {
        #region Properties
        public static IReadOnlyList<KeyBinding> All { get; } = new[]
        {
            new KeyBinding("ThrottleUp", "Throttle up", "<Keyboard>/w"),
            new KeyBinding("ThrottleDown", "Throttle down", "<Keyboard>/s"),
            new KeyBinding("OrderMove", "Move order", "<Keyboard>/a"),
            new KeyBinding("ToggleArrival", "Arrival mode", "<Keyboard>/tab"),
            new KeyBinding("Cruise", "Cruise", "<Keyboard>/c"),
            new KeyBinding("Warp", "Warp", "<Keyboard>/g"),
            new KeyBinding("Jump", "Jump", "<Keyboard>/j"),
            new KeyBinding("Orbit", "Orbit", "<Keyboard>/o"),
            new KeyBinding("Interact", "Interact", "<Keyboard>/f"),
            new KeyBinding("Inventory", "Inventory", "<Keyboard>/i"),
            new KeyBinding("PreviousTarget", "Previous target", "<Keyboard>/leftBracket"),
            new KeyBinding("NextTarget", "Next target", "<Keyboard>/rightBracket"),
            new KeyBinding("Landing1", "Landing distance 1", "<Keyboard>/1"),
            new KeyBinding("Landing2", "Landing distance 2", "<Keyboard>/2"),
            new KeyBinding("Landing3", "Landing distance 3", "<Keyboard>/3"),
            new KeyBinding("Landing4", "Landing distance 4", "<Keyboard>/4"),
            new KeyBinding("FollowShip", "Back to ship", "<Keyboard>/x"),
            new KeyBinding("OpenMap", "Map", "<Keyboard>/m"),
            new KeyBinding("Navigator", "Navigator (map)", "<Keyboard>/n"),
        };
        #endregion

        #region Public API
        /// <summary>The control path in use for a binding.</summary>
        public static string PathOf(IDictionary<string, string> overrides, string id) =>
            overrides.TryGetValue(id, out string path) && !string.IsNullOrEmpty(path) ? path : All.First(key => key.Id == id).DefaultPath;

        /// <summary>The short name drawn on a key.</summary>
        public static string NameOf(string path)
        {
            string control = path.Substring(path.LastIndexOf('/') + 1);
            if (control.Length == 1)
                return control.ToUpperInvariant();
            return control == "leftBracket" ? "["
                : control == "rightBracket" ? "]"
                : InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        /// <summary>The short name of the key a binding is on.</summary>
        public static string KeyName(IDictionary<string, string> overrides, string id) => NameOf(PathOf(overrides, id));

        /// <summary>The other binding already on this key, or null.</summary>
        public static KeyBinding UsedBy(IDictionary<string, string> overrides, string path, string exceptId) =>
            All.FirstOrDefault(key => key.Id != exceptId && PathOf(overrides, key.Id) == path);

        /// <summary>Puts the key on the binding; a binding that had it takes the old one.</summary>
        public static void Set(IDictionary<string, string> overrides, string id, string path)
        {
            string old = PathOf(overrides, id);
            KeyBinding other = UsedBy(overrides, path, id);
            Store(overrides, id, path);
            if (other != null)
                Store(overrides, other.Id, old);
        }
        #endregion

        #region Private Methods
        private static void Store(IDictionary<string, string> overrides, string id, string path)
        {
            if (All.First(key => key.Id == id).DefaultPath == path)
                overrides.Remove(id);
            else
                overrides[id] = path;
        }
        #endregion
    }
}
