using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AstralDeep.Core
{
    /// <summary>
    /// Owns what it loads. Disposing it releases everything, children included, so no caller has to release
    /// assets one by one. Destroy the objects made from them first.
    /// </summary>
    public sealed class AssetScope : IDisposable
    {
        #region State
        private readonly IAssetProvider _provider;
        private readonly List<Action> _releases = new List<Action>();
        private readonly List<AssetScope> _children = new List<AssetScope>();
        private AssetScope _parent;
        private bool _isDisposed;
        #endregion

        #region Properties
        /// <summary>Assets still held here and in the children.</summary>
        public int Count => _releases.Count + _children.Sum(child => child.Count);
        #endregion

        #region Construction
        public AssetScope(IAssetProvider provider) => _provider = provider;
        #endregion

        #region Public API
        /// <summary>Loads by address or <c>AssetReference.RuntimeKey</c>. Cancelled if the scope closes meanwhile.</summary>
        public async Task<T> LoadAsync<T>(object key) where T : UnityEngine.Object
        {
            ThrowIfDisposed();
            (T asset, Action release) = await _provider.LoadAsync<T>(key);
            if (_isDisposed)
            {
                release();
                throw new OperationCanceledException($"The scope closed while '{key}' was loading.");
            }

            _releases.Add(release);
            return asset;
        }

        /// <summary>A shorter-lived scope, for example one station; it closes with this one at the latest.</summary>
        public AssetScope CreateChild()
        {
            ThrowIfDisposed();
            var child = new AssetScope(_provider) { _parent = this };
            _children.Add(child);
            return child;
        }

        /// <summary>Releases everything. Safe to call twice.</summary>
        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            foreach (AssetScope child in _children.ToArray())
                child.Dispose();

            foreach (Action release in _releases)
                release();

            _releases.Clear();
            _parent?._children.Remove(this);
        }
        #endregion

        #region Private Methods
        private void ThrowIfDisposed()
        {
            if (_isDisposed)
                throw new ObjectDisposedException(nameof(AssetScope));
        }
        #endregion
    }
}
