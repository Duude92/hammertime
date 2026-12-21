using Avalonia;
using Sledge.BspEditor.Editing;
using UI.Common;
using UI.BspEditor.Editing.Controls;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Sledge.Common;
using System;
using System.Linq;
using Bitmap = System.Drawing.Bitmap;

namespace UI.BspEditor.Editing.Controls
{
    /// <summary>
    /// An AngleControl is used as a convenient way for a user
    /// to set an angle of between 0 and 360 degrees, using a
    /// mouse drag-and-drop approach.
    /// </summary>
    public partial class AngleControl : UserControl
    {
        public event EventHandler AngleChangedEvent;

        private int _angle;
        private bool _draggedinside;

        public int Angle
        {
            get => _angle;
            set
            {
                while (value < 0) value += 360;
                value = value % 360;

                _angle = value;

                UpdateAngle();
            }
        }

        public bool Up
        {
            get => _angle == -1;
            set
            {
                _angle = -1;
                UpdateAngle();
            }
        }

        public bool Down
        {
            get => _angle == -2;
            set
            {
                _angle = -2;
                UpdateAngle();
            }
        }

        public string Text
        {
            get
            {
                if (_angle == -1) return @"Up";
                else if (_angle == -2) return @"Down";
                return _angle.ToString();
            }
        }

        public string AnglePropertyString
        {
            get
            {
                if (_angle == -1) return "-90 0 0";
                if (_angle == -2) return "90 0 0";
                return "0 " + _angle + " 0";
            }
            set
            {
                var split = value.Split(' ');

                if (split.Length != 3) return;
                if (!int.TryParse(split[0], out var a1)) return;
                if (!int.TryParse(split[1], out var a2)) return;
                if (!int.TryParse(split[2], out var a3)) return;

                if (a1 == 0 && a3 == 0) Angle = a2;
                else if (a1 == 90 && a2 == 0 && a3 == 0) Down = true;
                else if (a1 == -90 && a2 == 0 && a3 == 0) Up = true;
                else cmbAngles.Text = "";
            }
        }

        public string LabelText
        {
            get => lblAngles.Content?.ToString();
            set => lblAngles.Content = value;
        }

        private bool _showTextBox;
        public bool ShowTextBox
        {
            get => _showTextBox;
            set
            {
                _showTextBox = value;
                lblAngles.IsVisible = value;
                cmbAngles.IsVisible = value;
            }
        }

        public bool ShowLabel
        {
            get => lblAngle.IsVisible;
            set => lblAngle.IsVisible = value;
        }

        //public string LabelText
        //{
        //    get => lblAngles.Content as string;
        //    set => lblAngles.Content = value;
        //}

        public AngleControl()
        {
            InitializeComponent();
            _angle = 0;
            _draggedinside = false;
            _showTextBox = true;
        }

        private void FireAngleChangedEvent()
        {
            AngleChangedEvent?.Invoke(this, EventArgs.Empty);
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);

            var fill = IsEnabled ? Brushes.Black : Brushes.LightGray;
            var topPen = new Pen(new SolidColorBrush(Color.FromRgb(167, 166, 170)), 4);
            var bottomPen = new Pen(Brushes.White, 4);

            double x = Bounds.Width - 38;
            var rect = new Rect(x, 2, 36, 36);

            DrawArc(context, bottomPen, rect, 315, 180);
            DrawArc(context, topPen, rect, 135, 180);

            context.DrawEllipse(fill, null, rect.Center, rect.Width / 2, rect.Height / 2);

            UpdateAngle(context);

            static void DrawArc(DrawingContext context, IPen pen, Rect rect, double startAngle, double sweepAngle)
            {
                var geometry = new StreamGeometry();
                using (var ctx = geometry.Open())
                {
                    double startRad = startAngle * Math.PI / 180.0;
                    double endRad = (startAngle + sweepAngle) * Math.PI / 180.0;

                    double rx = rect.Width / 2.0;
                    double ry = rect.Height / 2.0;
                    var center = rect.Center;

                    var startPoint = new Point(
                        center.X + rx * Math.Cos(startRad),
                        center.Y + ry * Math.Sin(startRad));

                    var endPoint = new Point(
                        center.X + rx * Math.Cos(endRad),
                        center.Y + ry * Math.Sin(endRad));

                    ctx.BeginFigure(startPoint, isFilled: false);
                    ctx.ArcTo(
                        endPoint,
                        new Size(rx, ry),
                        rotationAngle: 0,
                        isLargeArc: Math.Abs(sweepAngle) > 180,
                        sweepDirection: sweepAngle > 0 ? SweepDirection.Clockwise : SweepDirection.CounterClockwise);
                    ctx.EndFigure(isClosed: false);
                }

                context.DrawGeometry(null, pen, geometry);
            }
        }

        private void UpdateAngle()
        {
            lblAngle.Content = Text;
            cmbAngles.Text = Text;
            //Refresh();
        }
        private static readonly IPen WhitePen = new Pen(Brushes.White, 1);
        private static readonly IPen LightGrayPen = new Pen(Brushes.LightGray, 1);

        /// <summary>
        /// Updates the line indicating the angle.
        /// </summary>
        private void UpdateAngle(DrawingContext context)
        {
            double x = Bounds.Width - 40;
            var fill = IsEnabled ? Brushes.Black : Brushes.LightGray;
            var line = IsEnabled ? WhitePen : LightGrayPen;

            using (context.PushRenderOptions(new RenderOptions { EdgeMode = EdgeMode.Aliased }))
            {
                var innerRect = new Rect(x + 4, 4, 32, 32);
                context.DrawEllipse(fill, null, innerRect.Center, innerRect.Width / 2, innerRect.Height / 2);
            }

            double centerX = x + 20;
            double centerY = 20;

            if (_angle < 0)
            {
                using (context.PushRenderOptions(new RenderOptions { EdgeMode = EdgeMode.Aliased }))
                {
                    context.FillRectangle(Brushes.White, new Rect(centerX, centerY, 1, 1));
                }
            }
            else
            {
                double rad = _angle * Math.PI / 180.0;
                double xcoord = centerX + Math.Round(Math.Cos(rad) * 15, 0);
                double ycoord = centerY - Math.Round(Math.Sin(rad) * 15, 0);

                context.DrawLine(line, new Point(centerX, centerY), new Point(xcoord, ycoord));
            }
        }

        private void AngleControlMouseMove(object? sender, PointerEventArgs e)
        {
            if (!_draggedinside) return;
            var x = DesiredSize.Width - 40;
            var xcoord = (e.GetPosition(this).X - 20) - x;
            var ycoord = -(e.GetPosition(this).Y - 20);
            var ang = Math.Atan2(ycoord, xcoord);
            while (ang < 0) ang += 2 * Math.PI;
            Angle = (int)MathHelper.RadiansToDegrees(ang);
        }

        private void AngleControlMouseDown(object? sender, PointerPressedEventArgs e)
        {
            if (!e.Properties.IsLeftButtonPressed) return;
            var x = DesiredSize.Width - 40;
            var xcoord = (e.GetPosition(this).X - 20) - x;
            var ycoord = -(e.GetPosition(this).Y - 20);
            var dist = (float)Math.Sqrt(Math.Pow(xcoord, 2) + Math.Pow(ycoord, 2));
            if (dist >= 20) return;
            _draggedinside = true;
            AngleControlMouseMove(sender, e);
        }

        void AngleControlMouseUp(object? sender, PointerReleasedEventArgs e)
        {
            if (e.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonReleased) return;
            _draggedinside = false;

            FireAngleChangedEvent();
        }

        void CmbAnglesSelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbAngles.SelectedItem == cmbAngles.ItemsSource.Cast<object>().FirstOrDefault()) Up = true;
            else Down = true;

            FireAngleChangedEvent();
        }

        void CmbAnglesKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || !int.TryParse(cmbAngles.Text, out var i) || i < 0 || i > 359) return;

            Angle = i;
            FireAngleChangedEvent();
        }

    }
}
