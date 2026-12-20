using System;
using System.Threading.Tasks;

namespace Sledge.Common
{
    public static class IControlExtension
    {
        /// <summary>
        /// Invoke a delegate synchronously on the UI thread.
        /// Blocks the UI until complete. Use with caution.
        /// </summary>
        /// <param name="control">The control to invoke upon</param>
        /// <param name="action">The delegate to run</param>
        public static void InvokeSync(this IControl control, Action action)
        {
            if (control.InvokeRequired) control.Invoke(action);
            else action();
        }

        /// <summary>
        /// Invoke a delegate asynchronously on the UI thread and return an awaitable task.
        /// Awaiting the task will block the UI until complete. Use with caution.
        /// </summary>
        /// <param name="control">The control to invoke upon</param>
        /// <param name="action">The delegate to run</param>
        /// <returns>The task that will resolve once the delegate is complete</returns>
        public static async Task InvokeAsync(this IControl control, Action action)
        {
            var asr = control.BeginInvoke(action);
            await Task.Factory.FromAsync(asr, control.EndInvoke);
        }

        /// <summary>
        /// Invoke a delegate asynchronously on the UI thread and return immediately.
        /// The delegate will run at some unknown time. Use carefully.
        /// </summary>
        /// <param name="control">The control to invoke upon</param>
        /// <param name="action">The delegate to run</param>
        public static void InvokeLater(this IControl control, Action action)
        {
            if (!control.IsHandleCreated) return;
            control.BeginInvoke(action);
        }
        public static async Task<DialogResult> ShowDialogAsync(this IForm form)
        {
            await Task.Yield();
            return form.ShowDialog();
        }

    }
}
