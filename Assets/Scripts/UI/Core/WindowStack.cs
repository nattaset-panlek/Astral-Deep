using System;
using System.Collections.Generic;

namespace AstralDeep.UI
{
    /// <summary>Which views are open, from bottom to top. Plain C#, so the rules can be tested without canvases.</summary>
    public sealed class WindowStack
    {
        #region State
        private readonly List<UIView> _views = new List<UIView>();
        #endregion

        #region Properties
        /// <summary>The view on top, or null.</summary>
        public UIView Top => _views.Count > 0 ? _views[_views.Count - 1] : null;

        /// <summary>The topmost modal, or null.</summary>
        public ModalUI TopModal => _views.FindLast(view => view is ModalUI) as ModalUI;
        #endregion

        #region Public API
        /// <summary>Puts an open view on top. A page closes the page that was open before it.</summary>
        public void Focus(UIView view)
        {
            _views.Remove(view);
            if (view is PageUI)
                CloseWhere(other => other is PageUI);
            _views.Add(view);
        }

        /// <summary>Forgets a view that has closed.</summary>
        public void Remove(UIView view) => _views.Remove(view);

        /// <summary>Closes every view opened by this owner.</summary>
        public void CloseOwnedBy(object owner) => CloseWhere(view => ReferenceEquals(view.Owner, owner));

        /// <summary>Esc. True when a modal used it; windows are left to the mode.</summary>
        public bool TryConsumeBack()
        {
            ModalUI modal = TopModal;
            if (modal == null)
                return false;

            // A modal that cannot be dismissed still keeps Esc away from what is behind it.
            if (modal.ClosesOnBack)
            {
                _views.Remove(modal);
                modal.Close();
            }

            return true;
        }
        #endregion

        #region Private Methods
        private void CloseWhere(Predicate<UIView> match)
        {
            foreach (UIView view in _views.FindAll(match))
            {
                _views.Remove(view);
                view.Close();
            }
        }
        #endregion
    }
}
