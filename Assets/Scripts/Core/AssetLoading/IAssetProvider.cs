using System;
using System.Threading.Tasks;

namespace AstralDeep.Core
{
    /// <summary>Loads one asset and hands back how to give it up. Tests replace the Addressables one.</summary>
    public interface IAssetProvider
    {
        /// <summary>Throws when the asset cannot be loaded; nothing is held then.</summary>
        Task<(T Asset, Action Release)> LoadAsync<T>(object key) where T : UnityEngine.Object;
    }
}
