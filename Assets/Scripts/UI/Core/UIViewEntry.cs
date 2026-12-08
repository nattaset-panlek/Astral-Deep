using System;
using UnityEngine;

namespace AstralDeep.UI
{
    /// <summary>How <see cref="UIRoot"/> creates one kind of view.</summary>
    [Serializable]
    public sealed class UIViewEntry
    {
        [SerializeField] private UIView _prefab;
        [SerializeField] private bool _allowMultiple;
        [SerializeField] private bool _destroyOnClose;

        /// <summary>The view to instantiate.</summary>
        public UIView Prefab => _prefab;

        /// <summary>Whether every open call may make another copy.</summary>
        public bool AllowMultiple => _allowMultiple;

        /// <summary>Whether closing destroys the instance instead of hiding it.</summary>
        public bool DestroyOnClose => _destroyOnClose;
    }
}
