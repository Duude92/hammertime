using System;
using Sledge.BspEditor.Rendering;
using UI.Shell.Registers;
using UI.Shell.Input;
using UI.Rendering.Viewports;
using UI.Common;
using UI.BspEditor.Rendering.Viewport;
using Sledge.BspEditor.Rendering.Viewport;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using LogicAndTrick.Oy;
using UI.BspEditor.Rendering.Input;
using Sledge.Common;
using Sledge.Rendering.Cameras;
using Sledge.Rendering.Viewports;
using Sledge.Shell.Input;
using Sledge.Shell.Registers;

namespace UI.BspEditor.Rendering.Viewport
{
    public class MapViewport : IMapViewport
    {
        public List<IViewportEventListener> Listeners { get; private set; }
        public IViewport Viewport { get; private set; }

        public Control Control => Viewport.GetControl<Control>();
        private TopLevel _topLevel;
        private static readonly Lazy<Cursor> RotateCursor = new(LoadRotateCursor);
        private EditorCursor _cursor;
        public EditorCursor Cursor
        {
            get => _cursor;
            set
            {
                _cursor = value;
                Control.Cursor = value == EditorCursor.Rotate
                    ? RotateCursor.Value
                    : new Cursor(value switch
                    {
                        EditorCursor.Cross => StandardCursorType.Cross,
                        EditorCursor.Move => StandardCursorType.SizeAll,
                        EditorCursor.ResizeNorthSouth => StandardCursorType.SizeNorthSouth,
                        EditorCursor.ResizeWestEast => StandardCursorType.SizeWestEast,
                        EditorCursor.ResizeNorthWestSouthEast => StandardCursorType.TopLeftCorner,
                        EditorCursor.ResizeNorthEastSouthWest => StandardCursorType.TopRightCorner,
                        EditorCursor.ResizeTopLeftCorner => StandardCursorType.TopLeftCorner,
                        EditorCursor.ResizeTopRightCorner => StandardCursorType.TopRightCorner,
                        EditorCursor.ResizeBottomLeftCorner => StandardCursorType.BottomLeftCorner,
                        EditorCursor.ResizeBottomRightCorner => StandardCursorType.BottomRightCorner,
                        EditorCursor.Empty => StandardCursorType.None,
                        _ => StandardCursorType.Arrow
                    });
            }
        }

        private static Cursor LoadRotateCursor()
        {
            try
            {
                var uri = new Uri("avares://HammerTime.UI.Av/Resources/Cursor_Rotate.cur");
                using var stream = AssetLoader.Open(uri);
                using var ms = new MemoryStream();
                stream.CopyTo(ms);
                var data = ms.ToArray();

                // .cur header: reserved (2), type=2 (2), count (2), then 16-byte directory entry
                if (data.Length < 22 || BitConverter.ToUInt16(data, 2) != 2 || BitConverter.ToUInt16(data, 4) < 1)
                {
                    return new Cursor(StandardCursorType.Hand);
                }

                var hotX = BitConverter.ToUInt16(data, 10);
                var hotY = BitConverter.ToUInt16(data, 12);
                var imgOffset = (int)BitConverter.ToUInt32(data, 18);
                if (imgOffset + 40 > data.Length) return new Cursor(StandardCursorType.Hand);

                var headerSize = (int)BitConverter.ToUInt32(data, imgOffset);
                var width = BitConverter.ToInt32(data, imgOffset + 4);
                var height = BitConverter.ToInt32(data, imgOffset + 8) / 2;
                var bpp = BitConverter.ToUInt16(data, imgOffset + 14);
                var compression = BitConverter.ToUInt32(data, imgOffset + 16);
                var clrUsed = (int)BitConverter.ToUInt32(data, imgOffset + 32);

                if (bpp != 4 || compression != 0 || width <= 0 || height <= 0)
                {
                    return new Cursor(StandardCursorType.Hand);
                }

                var paletteCount = clrUsed > 0 ? clrUsed : 16;
                var paletteOffset = imgOffset + headerSize;
                var xorOffset = paletteOffset + paletteCount * 4;
                var xorStride = ((width * 4 + 31) / 32) * 4;
                var andOffset = xorOffset + xorStride * height;
                var andStride = ((width + 31) / 32) * 4;
                if (andOffset + andStride * height > data.Length)
                {
                    return new Cursor(StandardCursorType.Hand);
                }

                var bgra = new byte[width * height * 4];
                for (var y = 0; y < height; y++)
                {
                    var srcRow = height - 1 - y; // DIB rows are bottom-up
                    var xorRow = xorOffset + srcRow * xorStride;
                    var andRow = andOffset + srcRow * andStride;

                    for (var x = 0; x < width; x++)
                    {
                        var xorByte = data[xorRow + (x >> 1)];
                        var paletteIndex = (x & 1) == 0 ? (xorByte >> 4) & 0xF : xorByte & 0xF;
                        var andByte = data[andRow + (x >> 3)];
                        var transparent = ((andByte >> (7 - (x & 7))) & 1) == 1;

                        var dst = (y * width + x) * 4;
                        if (transparent)
                        {
                            continue;
                        }

                        var pal = paletteOffset + paletteIndex * 4;
                        bgra[dst] = data[pal];         // B
                        bgra[dst + 1] = data[pal + 1]; // G
                        bgra[dst + 2] = data[pal + 2]; // R
                        bgra[dst + 3] = 255;           // A
                    }
                }

                var bitmap = new WriteableBitmap(
                    new PixelSize(width, height),
                    new Vector(96, 96),
                    PixelFormat.Bgra8888,
                    AlphaFormat.Unpremul);
                using (var fb = bitmap.Lock())
                {
                    Marshal.Copy(bgra, 0, fb.Address, bgra.Length);
                }

                return new Cursor(bitmap, new PixelPoint(hotX, hotY));
            }
            catch
            {
                return new Cursor(StandardCursorType.Hand);
            }
        }
        public int Height => (int)Control.Bounds.Height;
        public int Width => (int)Control.Bounds.Width;

        public bool Is2D => Viewport.Camera.Type == CameraType.Orthographic;
        public bool Is3D => Viewport.Camera.Type == CameraType.Perspective;
        public T GetControl<T>() where T : class => Viewport.GetControl<T>();

        #region Input Locking

        private object _inputLock;

        public bool IsUnlocked(object context)
        {
            return _inputLock == null || _inputLock == context;
        }

        public bool AquireInputLock(object context)
        {
            if (_inputLock == null) _inputLock = context;
            return _inputLock == context;
        }

        public bool ReleaseInputLock(object context)
        {
            if (_inputLock == context) _inputLock = null;
            return _inputLock == null;
        }

        #endregion

        public MapViewport(IViewport viewport)
        {
            Viewport = viewport;
            Listeners = new List<IViewportEventListener>();

            var control = viewport.GetControl<Control>();

            control.PointerWheelChanged += OnMouseWheel;
            control.PointerEntered += OnMouseEnter;
            control.PointerExited += OnMouseLeave;
            control.AttachedToLogicalTree += ControlAttachedToLogicalTree;
            control.DetachedFromLogicalTree += ControlDetachedFromLogicalTree;
            AttachToTopLevel(TopLevel.GetTopLevel(control));

            //viewport.Control.PointerMoved += OnMouseMove;
            //viewport.Control.MouseUp += OnMouseUp;
            //viewport.Control.MouseDown += OnMouseDown;
            //viewport.Control.MouseDoubleClick += OnMouseDoubleClick;
            //viewport.Control.KeyDown += OnKeyDown;
            //viewport.Control.KeyDown += (s, e) => { }
            //viewport.Control.KeyUp += OnKeyUp;
            viewport.OnUpdate += OnUpdate;
            Oy.Subscribe("BspEditor:Viewport:Paste", async () =>
            {

                if (viewport.IsFocused) await Oy.Publish<string>("BspEditor:Edit:PasteFromView", (Viewport.Camera is OrthographicCamera camera) ?
                    camera.ViewType == OrthographicCamera.OrthographicType.Top ? "Z" :
                    camera.ViewType == OrthographicCamera.OrthographicType.Front ? "X" : "Y" : "3D");
            });
        }

        private void ControlAttachedToLogicalTree(object sender, LogicalTreeAttachmentEventArgs e)
        {
            AttachToTopLevel(e.Root as TopLevel);
        }

        private void ControlDetachedFromLogicalTree(object sender, LogicalTreeAttachmentEventArgs e)
        {
            DetachFromTopLevel();
        }

        private void AttachToTopLevel(TopLevel topLevel)
        {
            if (ReferenceEquals(_topLevel, topLevel)) return;
            DetachFromTopLevel();
            if (topLevel == null) return;

            _topLevel = topLevel;
            _topLevel.PointerMoved += OnTopLevelPointerMoved;
            _topLevel.PointerPressed += OnTopLevelPointerPressed;
            _topLevel.PointerReleased += OnTopLevelPointerReleased;
            _topLevel.KeyDown += OnKeyDown;
            _topLevel.KeyUp += OnKeyUp;
        }

        private void DetachFromTopLevel()
        {
            if (_topLevel == null) return;

            _topLevel.PointerMoved -= OnTopLevelPointerMoved;
            _topLevel.PointerPressed -= OnTopLevelPointerPressed;
            _topLevel.PointerReleased -= OnTopLevelPointerReleased;
            _topLevel.KeyDown -= OnKeyDown;
            _topLevel.KeyUp -= OnKeyUp;
            _topLevel = null;
        }

        private bool IsPointerWithinViewport(PointerEventArgs e)
        {
            var position = e.GetPosition(Control);
            return position.X >= 0 && position.Y >= 0
                && position.X < Control.Bounds.Width && position.Y < Control.Bounds.Height;
        }

        private void OnTopLevelPointerMoved(object sender, PointerEventArgs e)
        {
            if (_dragging || IsPointerWithinViewport(e)) OnMouseMove(Control, e);
        }

        private void OnTopLevelPointerPressed(object sender, PointerPressedEventArgs e)
        {
            if (IsPointerWithinViewport(e)) OnMouseDown(Control, e);
        }

        private void OnTopLevelPointerReleased(object sender, PointerReleasedEventArgs e)
        {
            if (_dragging || IsPointerWithinViewport(e)) OnMouseUp(Control, e);
        }

        #region Listeners

        public delegate void ListenerExceptionEventHandler(object sender, Exception exception);
        public event ListenerExceptionEventHandler ListenerException;

        private void OnListenerException(Exception ex)
        {
            if (ListenerException != null)
            {
                var st = new StackTrace();
                var frames = st.GetFrames() ?? new StackFrame[0];
                var msg = "Listener exception: " + ex.Message;
                foreach (var frame in frames)
                {
                    var method = frame.GetMethod();
                    msg += "\r\n    " + method.ReflectedType.FullName + "." + method.Name;
                }
                ListenerException(this, new Exception(msg, ex));
            }
        }

        private void ListenerDo(Action<IViewportEventListener> action)
        {
            foreach (var listener in Listeners.Where(x => x.IsActive()).OrderBy(x => x.OrderHint))
            {
                try
                {
                    action(listener);
                }
                catch (Exception ex)
                {
                    OnListenerException(ex);
                }
            }
        }

        private void ListenerDoEvent(ViewportEvent e, Action<IViewportEventListener, ViewportEvent> action)
        {
            foreach (var listener in Listeners.Where(x => x.IsActive()).OrderBy(x => x.OrderHint))
            {
                try
                {
                    action(listener, e);
                }
                catch (Exception ex)
                {
                    OnListenerException(ex);
                }
                if (e.Handled)
                {
                    break;
                }
            }
        }


        private void OnMouseWheel(object sender, PointerWheelEventArgs e)
        {
            ListenerDoEvent(new ViewportEvent(this, new AvaloniaMouseEvent(this, e)), (l, v) => l.MouseWheel(v));
        }

        private void OnMouseEnter(object sender, EventArgs e)
        {
            if (!DialogRegister.IsAnyDialogFocused())
            {
                var ctl = Viewport.GetControl<Control>();
                ctl.Focus();
            }

            ListenerDoEvent(new ViewportEvent(this, e), (l, v) => l.MouseEnter(v));
        }

        private void OnMouseLeave(object sender, EventArgs e)
        {
            ListenerDoEvent(new ViewportEvent(this, e), (l, v) => l.MouseLeave(v));
            _lastMouseLocationKnown = false;
            _lastMouseLocation = new Point(-1, -1);
        }

        private bool _dragging = false;
        private EditorMouseButtons _dragButton;
        private bool _lastMouseLocationKnown = false;
        private Point _lastMouseLocation = new Point(-1, -1);
        private Point _mouseDownLocation = new Point(-1, -1);

        private static void UpdateMouseButtons(PointerEventArgs ev)
        {
            if (KeyboardState.Provider is AvaloniaKeyboardState av)
            {
                av.UpdateModifiers(ev.KeyModifiers);
                var buttons = EditorMouseButtons.None;
                if (ev.Properties.IsLeftButtonPressed) buttons |= EditorMouseButtons.Left;
                if (ev.Properties.IsRightButtonPressed) buttons |= EditorMouseButtons.Right;
                if (ev.Properties.IsMiddleButtonPressed) buttons |= EditorMouseButtons.Middle;
                av.MouseButtons = buttons;
            }
        }

        private void OnMouseMove(object sender, PointerEventArgs ev)
        {
            UpdateMouseButtons(ev);
            var e = ev.GetPosition(sender as Control);
            if (!_lastMouseLocationKnown)
            {
                _lastMouseLocation = new Point(e.X, e.Y);
            }
            var ve = new ViewportEvent(this, new AvaloniaMouseEvent(this, ev))
            {
                Dragging = _dragging,
                StartX = (int)_mouseDownLocation.X,
                StartY = (int)_mouseDownLocation.Y,
                LastX = (int)_lastMouseLocation.X,
                LastY = (int)_lastMouseLocation.Y,
            };
            if (!_dragging
                && (Math.Abs(_mouseDownLocation.X - e.X) > 1
                    || Math.Abs(_mouseDownLocation.Y - e.Y) > 1)
                && _mouseDownLocation.X >= 0 && _mouseDownLocation.Y >= 0)
            {
                _dragging = ve.Dragging = true;
                ve.Button = _dragButton;
                ListenerDoEvent(ve, (l, v) => l.DragStart(v));
            }
            ListenerDoEvent(ve, (l, v) => l.MouseMove(v));
            if (_dragging)
            {
                ve.Button = _dragButton;
                ListenerDoEvent(ve, (l, v) => l.DragMove(v));
            }
            _lastMouseLocationKnown = true;
            _lastMouseLocation = new Point(e.X, e.Y);
        }

        private void OnMouseUp(object sender, PointerReleasedEventArgs ev)
        {
            UpdateMouseButtons(ev);
            var e = ev.GetPosition(sender as Control);
            if (!_lastMouseLocationKnown)
            {
                _lastMouseLocation = new Point(e.X, e.Y);
            }
            var ve = new ViewportEvent(this, new AvaloniaMouseEvent(this, ev))
            {
                Dragging = _dragging,
                StartX = (int)_mouseDownLocation.X,
                StartY = (int)_mouseDownLocation.Y,
                LastX = (int)_lastMouseLocation.X,
                LastY = (int)_lastMouseLocation.Y,
            };
            if (_dragging && ve.Button == _dragButton)
            {
                ListenerDoEvent(ve, (l, v) => l.DragEnd(v));
            }
            ListenerDoEvent(ve, (l, v) => l.MouseUp(v));
            if (!_dragging
                && Math.Abs(_mouseDownLocation.X - e.X) <= 1
                && Math.Abs(_mouseDownLocation.Y - e.Y) <= 1)
            {
                // Mouse hasn't moved very much, trigger the click event
                ListenerDoEvent(ve, (l, v) => l.MouseClick(v));
            }
            if (_dragging && ve.Button == _dragButton)
            {
                _dragging = false;
            }
            if (!_dragging)
            {
                _mouseDownLocation = new Point(-1, -1);
            }
            _lastMouseLocationKnown = true;
            _lastMouseLocation = new Point(e.X, e.Y);
        }

        private void OnMouseDown(object sender, PointerPressedEventArgs ev)
        {
            UpdateMouseButtons(ev);
            var e = ev.GetPosition(sender as Control);
            Viewport.GetControl<Control>().Focus();

            if (!_lastMouseLocationKnown)
            {
                _lastMouseLocation = new Point(e.X, e.Y);
            }
            if (!_dragging)
            {
                _mouseDownLocation = new Point(e.X, e.Y);
                _dragging = false;
                _dragButton = ev.Properties.IsLeftButtonPressed ? EditorMouseButtons.Left : ev.Properties.IsRightButtonPressed ? EditorMouseButtons.Right : ev.Properties.IsMiddleButtonPressed ? EditorMouseButtons.Middle : EditorMouseButtons.None;
            }
            var ve = new ViewportEvent(this, new AvaloniaMouseEvent(this, ev));
            ListenerDoEvent(ve, (l, v) => l.MouseDown(v));
            if (ev.ClickCount == 2)
            {
                ListenerDoEvent(new ViewportEvent(this, new AvaloniaMouseEvent(this, ev)), (l, v) => l.MouseDoubleClick(v));
            }
            _lastMouseLocationKnown = true;
            _lastMouseLocation = new Point(e.X, e.Y);
        }

        //private void OnMouseDoubleClick(object sender, EventArgs e)
        //{
        //	ListenerDoEvent(new ViewportEvent(this, e), (l, v) => l.MouseDoubleClick(v));
        //}

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (!Viewport.IsFocused) return;
            ListenerDoEvent(new ViewportEvent(this, new AvaloniaKeyboardEvent(e)), (l, v) => l.KeyDown(v));
        }

        private void OnKeyUp(object sender, KeyEventArgs e)
        {
            if (!Viewport.IsFocused) return;
            ListenerDoEvent(new ViewportEvent(this, new AvaloniaKeyboardEvent(e)), (l, v) => l.KeyUp(v));
            e.Handled = false;
        }

        private void OnUpdate(object sender, long frame)
        {
            ListenerDo(x => x.UpdateFrame(frame));
        }

        #endregion
    }
}
