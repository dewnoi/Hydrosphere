namespace Hydrosphere.UI
{
    //  Window which is filled with data before showing.
    public abstract class WindowUI<TData> : WindowUI
    {
        protected TData Data { get; private set; }

        // Fill your labels/images from data here
        protected abstract void OnDataSet(TData data);

        public void Show(TData data)
        {
            Data = data;
            if (Root != null) OnDataSet(data);
            Open();
        }
    }
}