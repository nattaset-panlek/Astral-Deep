namespace AstralDeep.UI
{
    /// <summary>A window that is opened with data of one type.</summary>
    public abstract class WindowUI<TData> : WindowUI
    {
        protected sealed override void OnOpen(object data) => OnOpen((TData)data);

        protected abstract void OnOpen(TData data);
    }
}
