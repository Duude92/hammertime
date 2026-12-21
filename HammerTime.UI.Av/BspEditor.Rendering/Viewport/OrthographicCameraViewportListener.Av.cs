using System;
using Sledge.BspEditor.Rendering;
using UI.Shell.Input;
using UI.Shell;
using UI.BspEditor.Rendering.Viewport;
using Sledge.BspEditor.Rendering.Viewport;
using System.Linq;
using System.Numerics;
using Avalonia.Controls;
using Avalonia.Input;
using LogicAndTrick.Oy;
using Sledge.Rendering.Cameras;
using Sledge.Shell;
using Sledge.Shell.Input;

namespace UI.BspEditor.Rendering.Viewport
{
	public class OrthographicCameraViewportListener : IViewportEventListener
	{
		public string OrderHint => (_panning || KeyboardState.IsKeyDown(EditorKeys.Space) || KeyboardState.MouseButtons.HasFlag(EditorMouseButtons.Middle)) ? "A" : "W";
		public IMapViewport Viewport { get; set; }
		private MapViewport viewport => Viewport as MapViewport;

		private OrthographicCamera Camera => Viewport.Viewport.Camera as OrthographicCamera;

		public OrthographicCameraViewportListener(IMapViewport viewport)
		{
			Viewport = viewport;
		}

		private const float ScrollStart = 1;
		private const float ScrollIncrement = 0.025f;
		private const int ScrollMaximum = 200;
		private const int ScrollPadding = 40;

		public void UpdateFrame(long frame)
		{
			Viewport.GetControl<Control>().InvokeLater(() =>
			{
				if (Viewport.Viewport.IsFocused && _mouseDown != null && KeyboardState.MouseButtons.HasFlag(EditorMouseButtons.Left) && !KeyboardState.IsKeyDown(EditorKeys.Space))
				{
					var pt = _mousePosition;// Viewport.Control.PointToClient(Control.MousePosition);
					var pos = Camera.Position;
					if (pt.X < ScrollPadding)
					{
						var mx = ScrollStart + ScrollIncrement * Math.Min(ScrollMaximum, ScrollPadding - pt.X);
						mx = mx * mx + ScrollStart;
						pos.X -= mx / Camera.Zoom;
					}
					else if (pt.X > Viewport.GetControl<Control>().Bounds.Width - ScrollPadding)
					{
						var mx = ScrollStart + ScrollIncrement * Math.Min(ScrollMaximum, pt.X - (Viewport.GetControl<Control>().Bounds.Width - ScrollPadding));
						mx = mx * mx + ScrollStart;
						pos.X += (float)mx / Camera.Zoom;
					}
					if (pt.Y < ScrollPadding)
					{
						var my = ScrollStart + ScrollIncrement * Math.Min(ScrollMaximum, ScrollPadding - pt.Y);
						my = my * my + ScrollStart;
						pos.Y += my / Camera.Zoom;
					}
					else if (pt.Y > Viewport.GetControl<Control>().Bounds.Height - ScrollPadding)
					{
						var my = ScrollStart + ScrollIncrement * Math.Min(ScrollMaximum, pt.Y - (Viewport.GetControl<Control>().Bounds.Height - ScrollPadding));
						my = my * my + ScrollStart;
						pos.Y -= (float)my / Camera.Zoom;
					}
					Camera.Position = pos;
				}
			});
		}

		public bool IsActive()
		{
			return Viewport != null && Camera != null;
		}

		public void KeyUp(ViewportEvent e)
		{
			if (e.KeyCode == EditorKeys.Space)
			{
				_mouseDown = null;
				viewport.Control.Cursor = Avalonia.Input.Cursor.Default;
				e.Handled = true;
			}
		}

		public void KeyDown(ViewportEvent e)
		{
			if (e.KeyCode == EditorKeys.Space)
			{
				viewport.Control.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.SizeAll);
				if (!CameraNavigationViewportSettings.Camera2DPanRequiresMouseClick && _mouseDown == null)
				{
					_mouseDown = new Vector3(_mousePosition.X, viewport.Height - _mousePosition.Y, 0);
				}
				e.Handled = true;
			}

			if (KeyboardState.Shift)
			{
				var shift = new Vector3(0, 0, 0);

				switch (e.KeyCode)
				{
					case EditorKeys.Left:
						shift.X = -viewport.Width / Camera.Zoom / 4;
						break;
					case EditorKeys.Right:
						shift.X = viewport.Width / Camera.Zoom / 4;
						break;
					case EditorKeys.Up:
						shift.Y = viewport.Height / Camera.Zoom / 4;
						break;
					case EditorKeys.Down:
						shift.Y = -viewport.Height / Camera.Zoom / 4;
						break;
				}

				Camera.Position += shift;
			}

			var str = e.KeyCode.ToString();
			if (str.StartsWith("NumPad") || str.StartsWith("D"))
			{
				var last = str.Last();
				if (Char.IsDigit(last))
				{
					var press = (int)Char.GetNumericValue(last);
					if (press >= 0 && press <= 9)
					{
						if (press == 0) press = 10;
						var num = Math.Max(press - 6, 6 - press);
						var pow = (float)Math.Pow(2, num);
						var zoom = press < 6 ? 1 / pow : pow;
						Camera.Zoom = zoom;
						Oy.Publish("MapDocument:ViewportZoomStatus:UpdateValue", Camera.Zoom);
					}
				}
			}
		}

		public void MouseMove(ViewportEvent e)
		{
			_mousePosition = new Vector2(e.X, e.Y);
			var lmouse = KeyboardState.MouseButtons.HasFlag(EditorMouseButtons.Left);
			var mmouse = KeyboardState.MouseButtons.HasFlag(EditorMouseButtons.Middle);
			var space = KeyboardState.IsKeyDown(EditorKeys.Space);
			if (space || mmouse)
			{
				viewport.Control.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.SizeAll);
				if (lmouse || mmouse || !CameraNavigationViewportSettings.Camera2DPanRequiresMouseClick)
				{
					var point = new Vector3(e.X, viewport.Height - e.Y, 0);
					if (_mouseDown != null)
					{
						var difference = _mouseDown.Value - point;
						Camera.Position += (difference / Camera.Zoom);
					}
					_mouseDown = point;
					e.Handled = true;
				}
			}

			Oy.Publish<Vector3?>("MapDocument:ViewportMouseLocationStatus:UpdateValue", Camera.ScreenToWorld(e.X, e.Y));
		}

		public void MouseWheel(ViewportEvent e)
		{
			var before = Camera.Flatten(Camera.ScreenToWorld(new Vector3(e.X, e.Y, 0)));
			Camera.Zoom *= (float)Math.Pow((double)CameraNavigationViewportSettings.MouseWheelZoomMultiplier, (e.Delta < 0 ? -1 : 1));
			var after = Camera.Flatten(Camera.ScreenToWorld(new Vector3(e.X, e.Y, 0)));
			Camera.Position -= (after - before);

			Oy.Publish("MapDocument:ViewportZoomStatus:UpdateValue", Camera.Zoom);
			if (KeyboardState.Ctrl)
			{
				Oy.Publish("MapDocument:Viewport:SetZoom", Camera.Zoom);
			}
		}

		public void MouseUp(ViewportEvent e)
		{
			var space = KeyboardState.IsKeyDown(EditorKeys.Space);
			var req = CameraNavigationViewportSettings.Camera2DPanRequiresMouseClick;
			if (_panning && (e.Button == EditorMouseButtons.Left || e.Button == EditorMouseButtons.Middle))
			{
				_panning = false;
				_mouseDown = null;
				e.Handled = true;
				if (!space)
				{
					viewport.Control.Cursor = Avalonia.Input.Cursor.Default;
				}
			}
			else if (space && (!req || e.Button == EditorMouseButtons.Left))
			{
				_mouseDown = null;
				e.Handled = true;
			}
			else if (e.Button == EditorMouseButtons.Middle)
			{
				_mouseDown = null;
				e.Handled = true;
				viewport.Control.Cursor = Avalonia.Input.Cursor.Default;
			}
		}

		private bool _panning;
		private Vector3? _mouseDown;
		private Vector2 _mousePosition;

		public void MouseDown(ViewportEvent e)
		{
			var space = KeyboardState.IsKeyDown(EditorKeys.Space);
			var req = CameraNavigationViewportSettings.Camera2DPanRequiresMouseClick;
			if (space && (!req || e.Button == EditorMouseButtons.Left))
			{
				_panning = true;
				e.Handled = true;
			}
			else if (e.Button == EditorMouseButtons.Middle)
			{
				_panning = true;
				e.Handled = true;
				viewport.Control.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.SizeAll);
			}
			_mouseDown = new Vector3(e.X, viewport.Height - e.Y, 0);
		}

		public void MouseClick(ViewportEvent e)
		{
			if (_panning || KeyboardState.IsKeyDown(EditorKeys.Space) || e.Button == EditorMouseButtons.Middle)
			{
				e.Handled = true;
			}
		}

		public void MouseDoubleClick(ViewportEvent e)
		{

		}

		public void DragStart(ViewportEvent e)
		{
			if (_panning || KeyboardState.IsKeyDown(EditorKeys.Space) || e.Button == EditorMouseButtons.Middle)
			{
				e.Handled = true;
			}
		}

		public void DragMove(ViewportEvent e)
		{
			if (_panning || KeyboardState.IsKeyDown(EditorKeys.Space) || e.Button == EditorMouseButtons.Middle)
			{
				e.Handled = true;
			}
		}

		public void DragEnd(ViewportEvent e)
		{
			if (_panning || KeyboardState.IsKeyDown(EditorKeys.Space) || e.Button == EditorMouseButtons.Middle)
			{
				e.Handled = true;
			}
		}

		public void MouseEnter(ViewportEvent e)
		{
			if (KeyboardState.IsKeyDown(EditorKeys.Space))
			{
				viewport.Control.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.SizeAll);
			}

			Oy.Publish("MapDocument:ViewportZoomStatus:UpdateValue", Camera.Zoom);
		}

		public void MouseLeave(ViewportEvent e)
		{
			viewport.Control.Cursor = Avalonia.Input.Cursor.Default;

			Oy.Publish("MapDocument:ViewportZoomStatus:UpdateValue", 0f);
			Oy.Publish<Vector3?>("MapDocument:ViewportMouseLocationStatus:UpdateValue", null);
		}

		public bool Filter(string hotkey, int keys)
		{
			return false;
		}

		public void Dispose()
		{
			// 
		}
	}
}
