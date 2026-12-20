using System;

namespace Sledge.Common
{
    public enum DialogResult
    {
        None,
        OK,
        Cancel,
        Abort,
        Retry,
        Ignore,
        Yes,
        No,
        TryAgain = 10,
        Continue = 11
    }
    public interface IControl
    {
        public bool InvokeRequired { get; }
        public bool IsHandleCreated { get; }

        public object EndInvoke(IAsyncResult result);
        public object Invoke(Delegate method);
        public IAsyncResult BeginInvoke(Delegate method);
    }
}
