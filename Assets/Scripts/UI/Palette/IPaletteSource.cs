namespace AstralDeep.UI
{
    /// <summary>Gives the <see cref="PaletteTint"/>s below it their palette.</summary>
    public interface IPaletteSource
    {
        /// <summary>The palette in use.</summary>
        UIPalette Palette { get; }
    }
}
