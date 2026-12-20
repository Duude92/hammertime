using System;
using UI.Shell.Controls;
using Sledge.Shell.Controls;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Input;

namespace UI.Shell.Controls
{
	public class SidebarPanel : StackPanel
	{
		private bool _hidden;

		public bool Hidden
		{
			get { return _hidden; }
			set
			{
				_hidden = value;
				if (_header != null) _header.Expanded = !_hidden;
				if (_hidden)
				{
					Children.Remove(_panel);
				}
				else
				{
					if (Children.Contains(_panel)) return;
					Children.Add(_panel);
				}
			}
		}

		public string Text
		{
			get { return (string)_header.Content; }
			set { _header.Content = value; }
		}

		public bool ShowSeparator
		{
			get { return _separator.IsVisible; }
			set { _separator.IsVisible = value; }
		}

		private readonly Separator _separator;
		private readonly SidebarHeader _header;
		private readonly Panel _panel;

		public SidebarPanel()
		{
			//AutoSize = true;
			//AutoSizeMode = AutoSizeMode.GrowAndShrink;

			_hidden = false;
			_separator = new Separator
			{
				IsVisible = false
			};
			_separator.Classes.Add("sidebar-separator");

			_header = new SidebarHeader { Content = "This is a test", Expanded = !_hidden };//, Dock = DockStyle.Top};
																							//_header.Click += HeaderClicked;
			_header.PointerPressed += HeaderClicked;

			_panel = new Panel();
			Children.Add(_separator);
			Children.Add(_header);
			Children.Add(_panel);

			//CreateHandle();
		}


		public void AddControl(Control c)
		{
			//c.Dock = DockStyle.Top;
			_panel.Children.Add(c);
		}

		private void HeaderClicked(object sender, EventArgs e)
		{
			Hidden = !Hidden;
			_header.Expanded = !Hidden;
		}

		private class SidebarHeader : Label
		{
			private bool _expanded;

			public bool Expanded
			{
				get { return _expanded; }
				set
				{
					_expanded = value;
					InvalidateVisual();
				}
			}

			public SidebarHeader()
			{
				_expanded = false;
				Height = 24;
				HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
				Padding = new Thickness(16, 4, 3, 1);
				Cursor = new Cursor(StandardCursorType.Hand);
			}
			public override void Render(DrawingContext context)
			{
				var w = Bounds.Width;
				var h = Bounds.Height;
				context.DrawLine(new Pen(Brushes.DarkGray), new Point(0, 0), new Point(w, 0));
				context.DrawLine(new Pen(Brushes.LightGray), new Point(0, 1), new Point(w, 1));
				if (_mouseIn)
				{
					context.FillRectangle(Brushes.DimGray, new Rect(0, 2, w, Math.Max(0, h - 2)));
				}
				else
				{
					context.FillRectangle(Brushes.DimGray, new Rect(0, Math.Max(0, h - 1), w, 1));
				}

				var triangle = new PolylineGeometry(GetTrianglePoints(), true);
				context.DrawGeometry(Foreground ?? Brushes.Gray, null, triangle);
				base.Render(context);
			}

			private bool _mouseIn;


			protected override void OnPointerEntered(PointerEventArgs e)
			{
				_mouseIn = true;
				InvalidateVisual();
				base.OnPointerEntered(e);
			}

			protected override void OnPointerExited(PointerEventArgs e)
			{
				_mouseIn = false;
				InvalidateVisual();
				base.OnPointerExited(e);
			}

			private Point[] GetTrianglePoints()
			{
				if (_expanded)
				{
					var left = 4;
					var top = 5 + Padding.Top;
					return new[]
					{
						new Point(left, top),
						new Point(left + 8, top),
						new Point(left + 4, top + 4),
						new Point(left + 3, top + 4)
					};
				}
				else
				{
					var left = 6;
					var top = 2 + Padding.Top;
					return new[]
					{
						new Point(left, top),
						new Point(left + 4, top + 4),
						new Point(left + 4, top + 5),
						new Point(left, top + 9)
					};
				}
			}
		}
	}
}
