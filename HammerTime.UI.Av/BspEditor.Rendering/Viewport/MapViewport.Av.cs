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
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.LogicalTree;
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
        private EditorCursor _cursor;
        public EditorCursor Cursor
        {
            get => _cursor;
            set
            {
                _cursor = value;
                Control.Cursor = new Cursor(value switch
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
                    EditorCursor.Rotate => StandardCursorType.Hand,
                    EditorCursor.Empty => StandardCursorType.None,
                    _ => StandardCursorType.Arrow
                });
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
