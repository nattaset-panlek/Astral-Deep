namespace AstralDeep.UI
{
    /// <summary>A scene object that needs [UI], which lives in another scene.</summary>
    public interface IUIConsumer
    {
        /// <summary>Called when the object's scene has loaded.</summary>
        void Bind(UIRoot ui);
    }
}
