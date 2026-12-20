using Avalonia.Controls;
using UI.Common;
using Avalonia.Threading;
using Sledge.Common;
using System;
using System.Threading.Tasks;

namespace UI.Common
{
	/// <summary>
	/// Avalonia UserControl adapter for the platform-neutral IControl interface.
	/// </summary>
	public class AvaloniaControl : UserControl, IControl
	{
		bool IControl.InvokeRequired => !Dispatcher.UIThread.CheckAccess();

		bool IControl.IsHandleCreated => IsLoaded;

		object IControl.Invoke(Delegate method)
		{
			return ((IControl)this).InvokeRequired
				? InvokeOnUiThread(method).GetAwaiter().GetResult()
				: method.DynamicInvoke();
		}

		object IControl.EndInvoke(IAsyncResult result)
		{
			if (result is not Task<object> task)
			{
				throw new ArgumentException("The async result was not created by this control.", nameof(result));
			}

			return task.GetAwaiter().GetResult();
		}

		IAsyncResult IControl.BeginInvoke(Delegate method)
		{
			return InvokeOnUiThread(method);
		}

		private static async Task<object> InvokeOnUiThread(Delegate method)
		{
			return await Dispatcher.UIThread.InvokeAsync(() => method.DynamicInvoke());
		}
	}

	/// <summary>
	/// An Avalonia UserControl with strongly typed content.
	/// </summary>
	/// <typeparam name="TControl">The Avalonia control hosted as this control's content.</typeparam>
	public class AvaloniaControl<TControl> : AvaloniaControl where TControl : Control
	{
		public new TControl Content
		{
			get => (TControl)base.Content;
			set => base.Content = value;
		}
	}
}
