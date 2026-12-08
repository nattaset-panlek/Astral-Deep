using System.Collections.Generic;

namespace AstralDeep.Core
{
    /// <summary>What to show and what to do during one load.</summary>
    public sealed class LoadRequest
    {
        /// <summary>Title and subtitle are the names the loading screen shows.</summary>
        public LoadRequest(LoadScreenKind kind, string title, string subtitle, params LoadStep[] steps)
        {
            Kind = kind;
            Title = title;
            Subtitle = subtitle;
            Steps = steps;
        }

        /// <summary>Which loading screen to show.</summary>
        public LoadScreenKind Kind { get; }

        /// <summary>Main line of the loading screen.</summary>
        public string Title { get; }

        /// <summary>Second line of the loading screen.</summary>
        public string Subtitle { get; }

        /// <summary>Run in this order.</summary>
        public IReadOnlyList<LoadStep> Steps { get; }

        /// <summary>For loads with nothing to go back to: a failed step leaves the screen up.</summary>
        public bool KeepsCoverOnFailure { get; set; }
    }
}
