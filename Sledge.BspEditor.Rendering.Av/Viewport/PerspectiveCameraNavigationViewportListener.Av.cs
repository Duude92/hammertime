using Avalonia;
using Avalonia.Input;
using LogicAndTrick.Oy;
using Sledge.Common;
using Sledge.Common.Easings;
using Sledge.Common.Shell.Components;
using Sledge.Common.Shell.Context;
using Sledge.Rendering;
using Sledge.Rendering.Cameras;
using Sledge.Rendering.Overlay;
using Sledge.Rendering.Viewports;
using Sledge.Shell;
using Sledge.Shell.Input;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Point = Avalonia.Point;
using Sledge.Avalonia.Rendering;
using Avalonia.Controls;

namespace Sledge.BspEditor.Rendering.Viewport
{
    public class PerspectiveCameraNavigationViewportListener : IViewportEventListener, IOverlayRenderable
    {
        public string OrderHint => FreeLook ? "A" : "W";
        public MapViewport viewport => Viewport as MapViewport;
        public IMapViewport Viewport { get; set; }

        private int LastKnownX { get; set; }
        private int LastKnownY { get; set; }
        private bool PositionKnown { get; set; }
        private bool FreeLook { get; set; }
        private bool FreeLookToggle { get; set; }
        private bool CursorVisible { get; set; }
        private Rectangle CursorClip { get; set; }
        private bool Focus { get; set; }
        private PerspectiveCamera Camera => viewport.Viewport.Camera as PerspectiveCamera;
        private long _downMillis;
        private long _lastMillis;
        private readonly Easing _easing;
        private readonly List<EditorKeys> _downKey;
        private readonly IContext _context;

        public PerspectiveCameraNavigationViewportListener(IMapViewport vp)
        {
            LastKnownX = 0;
            LastKnownY = 0;
            PositionKnown = false;
            FreeLook = false;
            FreeLookToggle = false;
            CursorVisible = true;
            Focus = false;
            Viewport = vp;
            _downKey = new List<EditorKeys>();
            _downMillis = _lastMillis = 0;
            _easing = Easing.FromType(EasingType.Sinusoidal, EasingDirection.Out);

            _context = Container.Get<IContext>();
            Oy.Subscribe<ITool>("Tool:Activated", ToolSelected);
        }

        private Task ToolSelected(ITool tool)
        {
            if (FreeLook || FreeLookToggle)
            {
                FreeLook = FreeLookToggle = false;
                SetFreeLook();
            }
            return Task.CompletedTask;
        }

        public void UpdateFrame(long frame)
        {
            var currMillis = _lastMillis;
            _lastMillis = frame;

            if (currMillis == 0) return;
            //FIXME: Check whther the viewport is focused or not, if not, we should not move the camera.
            if (!Focus ||
                !viewport.IsUnlocked(this) || 
                false)
                //!viewport.Viewport.IsFocused)
            {
                if (FreeLook || FreeLookToggle)
                {
                    FreeLook = FreeLookToggle = false;
                    SetFreeLook();
                }
                return;
            }

            var seconds = (frame - currMillis) / 1000f;
            var units = CameraNavigationViewportSettings.ForwardSpeed * seconds;

            var down = KeyboardState.IsAnyKeyDown(EditorKeys.W, EditorKeys.A, EditorKeys.S, EditorKeys.D);
            if (!down) _downMillis = 0;
            else if (_downMillis == 0) _downMillis = currMillis;

            if (CameraNavigationViewportSettings.TimeToTopSpeed > 0)
            {
                var downFor = (frame - _downMillis) / (CameraNavigationViewportSettings.TimeToTopSpeed * 1000);
                if (downFor >= 0 && downFor < 1) units *= (float)_easing.Evaluate((double)downFor);
            }

            if (FreeLook)
            {
                if (KeyboardState.Shift) units *= 2;
                if (KeyboardState.Ctrl) units /= 2;
            }

            if (float.IsNaN(units) || float.IsInfinity(units) || units < 0.001f) units = 0;

            var move = units;
            var tilt = 2f;

            // These Key are used for hotKey, don't want the 3D view to move about when trying to use hotKey.
            var ignore = !FreeLook && (KeyboardState.Shift || KeyboardState.Ctrl || KeyboardState.Alt);
            IfKey(EditorKeys.W, () => Camera.Advance(move), ignore);
            IfKey(EditorKeys.S, () => Camera.Advance(-move), ignore);
            IfKey(EditorKeys.A, () => Camera.Strafe(-move), ignore);
            IfKey(EditorKeys.D, () => Camera.Strafe(move), ignore);
            IfKey(EditorKeys.Q, () => Camera.AscendAbsolute(move), ignore);
            IfKey(EditorKeys.E, () => Camera.AscendAbsolute(-move), ignore);

            // Arrow Key are not really used for hotKey all that much, so we allow shift+arrows to match Hammer's Key
            var shiftDown = KeyboardState.Shift;
            var otherDown = KeyboardState.Ctrl || KeyboardState.Alt;

            IfKey(EditorKeys.Right, () => { if (shiftDown) Camera.Strafe(move); else Camera.Pan(-tilt); }, otherDown);
            IfKey(EditorKeys.Left, () => { if (shiftDown) Camera.Strafe(-move); else Camera.Pan(tilt); }, otherDown);
            IfKey(EditorKeys.Up, () => { if (shiftDown) Camera.Ascend(move); else Camera.Tilt(-tilt); }, otherDown);
            IfKey(EditorKeys.Down, () => { if (shiftDown) Camera.Ascend(-move); else Camera.Tilt(tilt); }, otherDown);
        }

        private void IfKey(EditorKeys key, Action action, bool ignoreKeyboard)
        {
            if (!KeyboardState.IsKeyDown(key))
            {
                _downKey.Remove(key);
            }
            else if (ignoreKeyboard)
            {
                if (_downKey.Contains(key)) action();
            }
            else
            {
                if (!_downKey.Contains(key)) _downKey.Add(key);
                action();
            }
        }

        public bool IsActive()
        {
            return viewport != null && Camera != null;
        }

        public void KeyUp(ViewportEvent e)
        {
            SetFreeLook();
        }

        public void KeyDown(ViewportEvent e)
        {
            if (!Focus || !viewport.IsUnlocked(this)) return;
            if (e.KeyCode == EditorKeys.Z && !e.Alt && !e.Control && !e.Shift)
            {
                FreeLookToggle = !FreeLookToggle;
                SetFreeLook();
                PositionKnown = false;
            }
            else
            {
                SetFreeLook();
            }
            if (FreeLook)
            {
                e.Handled = true;
            }
        }

        private void SetFreeLook()
        {
            if (!viewport.IsUnlocked(this)) return;
            FreeLook = false;

            if (FreeLookToggle)
            {
                FreeLook = true;
            }
            else
            {
                var left = false;
                var right = false;
                var mid = false;
                //FIXME
                //var left = Control.MouseButton.HasFlag(MouseButton.Left);
                //var right = Control.MouseButton.HasFlag(MouseButton.Right);
                //var mid = Control.MouseButton.HasFlag(MouseButton.Middle);

                var activeTool = _context.Get<ITool>("ActiveTool");
                if (activeTool != null && activeTool.GetType().Name == "CameraTool")
                {
                    FreeLook = left || right;
                }
                else
                {
                    var space = KeyboardState.IsKeyDown(EditorKeys.Space);
                    var req = CameraNavigationViewportSettings.Camera3DPanRequiresMouseClick;
                    FreeLook = (space && (!req || left || right)) || (mid);
                }
            }

            if (FreeLook && CursorVisible)
            {
                //FIXME
                //CursorClip = Cursor.Clip;
                //Cursor.Clip = Viewport.Control.RectangleToScreen(new Rectangle(0, 0, Viewport.Width, Viewport.Height));

                var point = System.Drawing.Point.Empty;
                var hwnd = ((Viewport.Viewport as ViewportAv).Content as ViewportAvHost).Hwnd;
                ClientToScreen(hwnd, ref point);
                GetClientRect(hwnd, out var rect);
                rect = MoveAndExpandRect(point, rect);
                ClipCursor(ref rect);
                SetCapture(true);
                viewport.AquireInputLock(this);
            }
            else if (!FreeLook && !CursorVisible)
            {
                //FIXME
                //Cursor.Clip = CursorClip;
                CursorClip = Rectangle.Empty;
                ClipCursor(IntPtr.Zero);
                SetCapture(false);
                viewport.ReleaseInputLock(this);
            }
        }

        private static Rect MoveAndExpandRect(System.Drawing.Point point, Rect rect)
        {
            return new Rect(
                            rect.X + point.X + 2,
                            rect.Y + point.Y + 2,
                            rect.Width + point.X - 2,
                            rect.Height + point.Y - 2);
        }

        private void SetCapture(bool capture)
        {
            viewport.Control.InvokeSync(() =>
            {
                //FIXME
                //Viewport.Control.Capture = capture;
                if (capture && CursorVisible)
                {
                    CursorVisible = false;
                    //Cursor.Hide();
                }
                else if (!capture && !CursorVisible)
                {
                    CursorVisible = true;
                    //Cursor.Show();
                }
            });
        }

        public void KeyPress(ViewportEvent e)
        {
            if (FreeLook)
            {
                e.Handled = true;
            }
        }

        public void MouseMove(ViewportEvent e)
        {
            if (!Focus) return;
            if (PositionKnown && FreeLook)
            {
                var dx = LastKnownX - e.X;
                var dy = e.Y - LastKnownY;
                if (dx != 0 || dy != 0)
                {
                    MouseMoved(e, dx, dy);
                    return;
                }
            }
            LastKnownX = e.X;
            LastKnownY = e.Y;
            PositionKnown = true;
        }

        private void MouseMoved(ViewportEvent e, int dx, int dy)
        {
            if (!FreeLook) return;
            var left = false;
            var right = false;

            //var left = Control.MouseButton.HasFlag(MouseButton.Left);
            //         var right = Control.MouseButton.HasFlag(MouseButton.Right);
            var updown = !left && right;
            var forwardback = left && right;

            if (CameraNavigationViewportSettings.InvertX) dx = -dx;
            if (CameraNavigationViewportSettings.InvertY) dy = -dy;

            if (updown)
            {
                Camera.Strafe(-dx);
                Camera.Ascend(-dy);
            }
            else if (forwardback)
            {
                Camera.Strafe(-dx);
                Camera.Advance(-dy);
            }
            else // left mouse or z-toggle
            {
                // adjust is an arbitrary and tunable parameter to get setting
                // values that are sensible and not too high or too low.
                const float adjust = 100.0f;

                // Scale with FOV for consistency
                float fovscale = CameraNavigationViewportSettings.FOV / 60f;
                float scale = fovscale * ((float)CameraNavigationViewportSettings.Sensitivity / adjust);
                Camera.Pan(dx * scale);
                Camera.Tilt(dy * scale);
            }

            LastKnownX = (int)viewport.Control.Bounds.Width / 2;
            LastKnownY = (int)viewport.Control.Bounds.Height / 2;
            var point = System.Drawing.Point.Empty;
            var pt = viewport.Control.PointToScreen(new Point(LastKnownX, LastKnownY));
            SetCursorPos(pt.X, pt.Y);
        }

        public void MouseWheel(ViewportEvent e)
        {
            if (!viewport.IsUnlocked(this) || e.Delta == 0) return;
            Camera.Advance((e.Delta / (float)Math.Abs(e.Delta)) * (float)CameraNavigationViewportSettings.MouseWheelMoveDistance);
        }

        public void MouseUp(ViewportEvent e)
        {
            SetFreeLook();
        }

        public void MouseDown(ViewportEvent e)
        {
            if (e.Button == EditorMouseButtons.Middle)
            {
                FreeLook = true;
                PositionKnown = false;
            }

            if (FreeLook && KeyboardState.IsKeyDown(EditorKeys.Space)) e.Handled = true;
            SetFreeLook();
        }

        public void MouseClick(ViewportEvent e)
        {
            if (FreeLook) e.Handled = true;
        }

        public void MouseDoubleClick(ViewportEvent e)
        {
            if (FreeLook) e.Handled = true;
        }

        public void DragStart(ViewportEvent e)
        {

        }

        public void DragMove(ViewportEvent e)
        {

        }

        public void DragEnd(ViewportEvent e)
        {

        }

        public void MouseEnter(ViewportEvent e)
        {
            Focus = true;
        }

        public void MouseLeave(ViewportEvent e)
        {
            if (FreeLook)
            {
                LastKnownX = (int)viewport.Control.Bounds.Width / 2;
                LastKnownY = (int)viewport.Control.Bounds.Height / 2;

                var point = System.Drawing.Point.Empty;
                var pt = viewport.Control.PointToScreen(new Point(LastKnownX, LastKnownY));
                SetCursorPos(pt.X, pt.Y);
            }
            else
            {
                if (!CursorVisible)
                {
                    //FIXME
                    //Cursor.Clip = CursorClip;

                    CursorClip = Rectangle.Empty;
                    e.Sender.GetControl<Control>().Cursor = new Cursor(StandardCursorType.None);
                    SetCapture(false);
                    viewport.ReleaseInputLock(this);
                }
                PositionKnown = false;
                Focus = false;
            }
        }

        public bool Filter(string hotkey, int key)
        {
            // If we're freelooking, consume any hotKey using WASD/QE and ctrl or shift
            if (FreeLook)
            {
                var k = (Key)key;
                if (
                    k.HasFlag(Key.W) || k.HasFlag(Key.A) ||
                    k.HasFlag(Key.S) || k.HasFlag(Key.D) ||
                    k.HasFlag(Key.Q) || k.HasFlag(Key.E)
                )
                {
                    return !k.HasFlag(KeyModifiers.Alt);
                }
            }
            return false;
        }

        public void Dispose()
        {
            // 
        }

        public void Render(IViewport viewport, OrthographicCamera camera, Vector3 worldMin, Vector3 worldMax, I2DRenderer im)
        {
            // 
        }

        public void Render(IViewport viewport, PerspectiveCamera camera, I2DRenderer im)
        {
            if (CursorVisible) return;
            if (this.viewport.Viewport != viewport) return;

            var x = viewport.Width / 2;
            var y = viewport.Height / 2;
            const int size = 3;

            im.AddRectFilled(new Vector2((int)x - 1, (int)y - size - 1), new Vector2((int)x + 2, (int)y + size + 2), Color.Black);
            im.AddRectFilled(new Vector2((int)x - size - 1, (int)y - 1), new Vector2((int)x + size + 2, (int)y + 2), Color.Black);

            im.AddLine(new Vector2((int)x, (int)y - size), new Vector2((int)x, (int)y + size + 1), Color.White, 1, false);
            im.AddLine(new Vector2((int)x - size, (int)y), new Vector2((int)x + size + 1, (int)y), Color.White, 1, false);
        }
        [DllImport("user32.dll")]
        static extern void ClipCursor(ref Rect rect);

        [DllImport("user32.dll")]
        static extern void ClipCursor(IntPtr rect); // Pass IntPtr.Zero to release

        [DllImport("user32.dll")]
        static extern bool GetClientRect(IntPtr hWnd, out Rect rect);

        [DllImport("user32.dll")]
        static extern bool ClientToScreen(IntPtr hWnd, ref System.Drawing.Point lpPoint);
        [DllImport("user32.dll")]
        static extern bool SetCursorPos(int X, int Y);
    }
}
