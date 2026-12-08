using System;

namespace AstralDeep.UI
{
    /// <summary>Removes one overlay; disposing again does nothing.</summary>
    internal sealed class OverlayHandle : IDisposable
    {
        private Action _remove;

        public OverlayHandle(Action remove) => _remove = remove;

        public void Dispose()
        {
            _remove?.Invoke();
            _remove = null;
        }
    }
}
