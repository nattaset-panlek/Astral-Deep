using System;
using System.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace AstralDeep.Core
{
    /// <summary>The only code that calls Addressables.</summary>
    public sealed class AddressablesProvider : IAssetProvider
    {
        #region Properties
        /// <summary>Loads not yet released; back to zero once every scope is closed.</summary>
        public int Held { get; private set; }
        #endregion

        #region Public API
        /// <summary>Loads through Addressables; a failed handle is released before throwing.</summary>
        public async Task<(T Asset, Action Release)> LoadAsync<T>(object key) where T : UnityEngine.Object
        {
            AsyncOperationHandle<T> handle = Addressables.LoadAssetAsync<T>(key);
            await handle.Task;
            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                Exception cause = handle.OperationException;
                Addressables.Release(handle);
                throw new InvalidOperationException($"Could not load '{key}'.", cause);
            }

            Held++;
            return (handle.Result, () =>
            {
                Held--;
                Addressables.Release(handle);
            });
        }
        #endregion
    }
}
