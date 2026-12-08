using AstralDeep.UI;

namespace AstralDeep.Tests
{
    // Nested so Unity does not bind any of them to this file, which it would refuse to add as an editor script.
    internal static class TestViews
    {
        internal sealed class Page : PageUI { }

        internal sealed class Modal : ModalUI { }

        internal sealed class Window : WindowUI<int>
        {
            public int Data { get; private set; }
            public int Initialized { get; private set; }

            protected override void OnInitialize() => Initialized++;

            protected override void OnOpen(int data) => Data = data;
        }
    }
}
