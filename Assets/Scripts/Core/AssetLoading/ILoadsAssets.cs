using System.Threading.Tasks;

namespace AstralDeep.Core
{
    /// <summary>A mode that needs assets before it can be entered.</summary>
    public interface ILoadsAssets
    {
        /// <summary>Called behind the loading screen, after Initialize; the scope closes with the content scene.</summary>
        Task LoadAsync(AssetScope scope);
    }
}
