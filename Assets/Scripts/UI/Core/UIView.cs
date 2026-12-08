using System;
using UnityEngine;

namespace AstralDeep.UI
{
    /// <summary>Base of every screen that can be opened and closed.</summary>
    public abstract class UIView : MonoBehaviour
    {
        #region State
        private bool _isInitialized;
        #endregion

        #region Properties
        /// <summary>Whether the view is shown.</summary>
        public bool IsOpen => gameObject.activeSelf;

        /// <summary>Who opened it, so it can be closed with them; null for shared views.</summary>
        public object Owner { get; internal set; }
        #endregion

        #region Events
        /// <summary>Raised after the view is shown.</summary>
        public event Action<UIView> Opened;

        /// <summary>Raised after the view is hidden.</summary>
        public event Action<UIView> Closed;
        #endregion

        #region Public API
        /// <summary>Shows the view with the given data.</summary>
        public void Open(object data = null)
        {
            if (!_isInitialized)
            {
                _isInitialized = true;
                OnInitialize();
            }

            gameObject.SetActive(true);
            OnOpen(data);
            Opened?.Invoke(this);
        }

        /// <summary>Sends new data to an open view.</summary>
        public void Refresh(object data)
        {
            if (IsOpen)
                OnRefresh(data);
        }

        /// <summary>Hides the view.</summary>
        public void Close()
        {
            if (!IsOpen)
                return;

            OnClose();
            gameObject.SetActive(false);
            Closed?.Invoke(this);
        }
        #endregion

        #region Private Methods
        protected virtual void OnInitialize() { }
        protected virtual void OnOpen(object data) { }
        protected virtual void OnRefresh(object data) => OnOpen(data);
        protected virtual void OnClose() { }
        #endregion
    }
}
