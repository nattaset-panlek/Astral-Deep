namespace AstralDeep.UI
{
    /// <summary>What <see cref="FlightStatusView"/> shows: "Warp  Planet X    3.0 AU/s", a bar, then key hints.</summary>
    public struct FlightStatus
    {
        public FlightStatus(string title)
        {
            this = default;
            Title = title;
            Progress = -1f;
            Landing = -1;
        }

        /// <summary>Muted action before the title, or null.</summary>
        public string Verb { get; set; }
        public string Title { get; set; }

        /// <summary>Right-aligned speed or distance, or null.</summary>
        public string Value { get; set; }

        /// <summary>The title is the reason an action was refused.</summary>
        public bool IsRefused { get; set; }

        /// <summary>0 to 1 fills the bar; negative hides it.</summary>
        public float Progress { get; set; }

        /// <summary>Index of the chosen landing distance; negative hides the choices.</summary>
        public int Landing { get; set; }

        /// <summary>Key hints; an empty key is not shown.</summary>
        public (string Key, string Verb) Primary { get; set; }
        public (string Key, string Verb) Secondary { get; set; }
    }
}
