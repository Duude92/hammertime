using Avalonia.Controls;
using UI.Shell;
using UI.BspEditor.Controls;
using Sledge.BspEditor.Controls;
using Sledge.Rendering.Engine;
using Avalonia.Interactivity;
using System;
using System.Collections.Generic;
using System.Linq;
using Sledge.Shell;
using Avalonia.Input;
using Avalonia;
using Avalonia.Media;

namespace UI.BspEditor.Controls
{
    public sealed class TableSplitControl : Avalonia.Controls.Grid
    {
        private int _inH;
        private int _inV;

        private bool _resizing;

        public int MinimumViewSize { get; set; }
        private int MaximumViewSize => 100 - MinimumViewSize;

        private TableSplitConfiguration _configuration;

        public TableSplitConfiguration Configuration
        {
            get => _configuration;
            set
            {
                if (!value.IsValid()) return;
                _configuration = value;
                ResetLayout();
            }
        }

        public IEnumerable<float> RowSizes
        {
            get => RowDefinitions.OfType<RowDefinition>().Select(x => (float)x.Height.Value);
            set
            {
                //while (vals.Count < RowDefinitions.Count) vals.Add((float)RowDefinitions[vals.Count].Height.Value);
                //var total = vals.Aggregate(0f, (a, b) => a + b);
                var vals = value.ToList();
                var total = vals.Sum();
                if (total <= 0) return;
                for (var i = 0; i < vals.Count; i++)
                {
                    if (i < RowDefinitions.Count)
                    {
                        // Convert percentage to proportional star
                        var proportion = vals[i] / total;
                        RowDefinitions[i].Height = new GridLength(proportion, GridUnitType.Star);
                    }
                }
                //var width = double.IsNaN(Width) ? 0 : (float)Width;
                //vals = vals.Select(x => x / total * (float)width).ToList();
                //for (var i = 0; i < vals.Count; i++)
                //{
                //	if (i < RowDefinitions.Count) RowDefinitions[i].Height = new GridLength(vals[i], GridUnitType.Pixel);
            }
        }

        public IEnumerable<float> ColumnSizes
        {
            get => ColumnDefinitions.OfType<ColumnDefinition>().Select(x => (float)x.Width.Value);
            set
            {
                //var vals = value.ToList();
                //while (vals.Count < ColumnDefinitions.Count) vals.Add((float)ColumnDefinitions[vals.Count].Width.Value);
                //var total = vals.Aggregate(0f, (a, b) => a + b);
                //var height = double.IsNaN(Height) ? 0 : (float)Height;
                //vals = vals.Select(x => x / total * (float)height).ToList();
                //for (var i = 0; i < vals.Count; i++)
                //{
                //	if (i < ColumnDefinitions.Count) ColumnDefinitions[i].Width = new GridLength(vals[i], GridUnitType.Pixel);
                //}
                var vals = value.ToList();
                var total = vals.Sum();
                if (total <= 0) return;
                for (var i = 0; i < vals.Count; i++)
                {
                    if (i < ColumnDefinitions.Count)
                    {
                        // Convert percentage to proportional star
                        var proportion = vals[i] / total;
                        ColumnDefinitions[i].Width = new GridLength(proportion, GridUnitType.Star);
                    }
                }

            }
        }

        public int RowCount { get; private set; }
        public int ColumnCount { get; private set; }

        public struct GridPosition
        {
            public int Row;
            public int Column;
        }
        public GridPosition GetPositionFromControl(Control cc) => new GridPosition
        {
            Row = GetRow(cc),
            Column = GetColumn(cc)
        };

        private void ResetLayout()
        {
            //SuspendLayout();

            // Remove any controls that aren't in the layout anymore
            var recs = _configuration.Rectangles.ToList();
            foreach (var cc in Children.OfType<Control>().ToList())
            {
                var pos = GetPositionFromControl(cc);
                if (recs.Any(x => x.Y == pos.Row && x.X == pos.Column)) continue;

                Children.Remove(cc);
                //cc.Dispose();
            }

            // Set the new layout
            RowCount = _configuration.Rows;
            ColumnCount = _configuration.Columns;
            //ColumnDefinitions.Clear();
            //RowDefinitions.Clear();
            //for (var i = 0; i < ColumnCount; i++) ColumnDefinitions.Add(new ColumnDefinition((int)(100m / ColumnCount) * this.Width, GridUnitType.Pixel)); //FIXME: percent
            //for (var i = 0; i < RowCount; i++) RowDefinitions.Add(new RowDefinition((int)(100m / RowCount) * this.Height, GridUnitType.Pixel));

            // Make sure there's at least an empty control in every cell
            foreach (var rec in recs)
            {
                var i = rec.X;
                var j = rec.Y;
                var c = GetControlFromPosition(i, j);
                if (c == null) Children.Add(c = new Panel { MinHeight = 200, MinWidth = 200 /*BackColor = SystemColors.ControlDark, Dock = DockStyle.Fill */});
                SetRow(c, rec.Y);
                SetColumn(c, rec.X);
                SetRowSpan(c, rec.Height);
                SetColumnSpan(c, rec.Width);
            }

            //ResumeLayout();
            ResetViews();
        }
        public Control GetControlFromPosition(int x, int y)
        {
            foreach (var control in Children)
            {
                var row = GetRow(control);
                var col = GetColumn(control);
                if (x == col && y == row) return control;
            }
            return null;
        }

        public TableSplitControl()
        {
            ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            RowDefinitions.Add(new RowDefinition(1, GridUnitType.Star));
            RowDefinitions.Add(new RowDefinition(1, GridUnitType.Star));
            Background = Brushes.Transparent;
            ColumnSpacing = 10;
            RowSpacing = 10;
            Margin = new Thickness(4);
            MinimumViewSize = 2;
            _resizing = false;
            _inH = _inV = -1;
            _configuration = TableSplitConfiguration.Default();
            ResetLayout();
            SizeChanged += (_, e) => Engine.Interface.Resize(Math.Max(1, (int)e.NewSize.Width), Math.Max(1, (int)e.NewSize.Height));
        }
        protected override void OnLoaded(RoutedEventArgs e)
        {
            var r = GetPositionFromControl((Control)e.Source);
            var parentSize = ((Control)Parent).Bounds;
            //Width = parentSize.Width;
            //Height = parentSize.Height;
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch;
            var rec = _configuration.Rectangles.FirstOrDefault(t => t.X <= r.Column && t.X + t.Width > r.Column && t.Y <= r.Row && t.Y + t.Height > r.Row);
            if (!rec.IsEmpty)
            {
                SetRow((Control)e.Source, rec.Y);
                SetColumn((Control)e.Source, rec.X);
                SetRowSpan((Control)e.Source, rec.Height);
                SetColumnSpan((Control)e.Source, rec.Width);
            }
            base.OnLoaded(e);
        }

        public void ReplaceControl(Control oldControl, Control newControl)
        {
            int col = GetColumn(oldControl),
                row = GetRow(oldControl),
                csp = GetColumnSpan(oldControl),
                rsp = GetRowSpan(oldControl);

            Children.Remove(oldControl);
            SetColumn(newControl, col);
            SetRow(newControl, row);
            SetColumnSpan(newControl, csp);
            SetRowSpan(newControl, rsp);
            Children.Add(newControl);
        }

        public void ResetViews()
        {
            ColumnDefinitions.Clear();
            RowDefinitions.Clear();
            var c = (int)Math.Floor(100m / _configuration.Columns);
            var r = (int)Math.Floor(100m / _configuration.Rows);
            for (var i = 0; i < ColumnCount; i++)
                ColumnDefinitions.Add(new ColumnDefinition(i == 0 ? 100 - (c * (ColumnCount - 1)) : c, GridUnitType.Star));
            for (var i = 0; i < RowCount; i++)
                RowDefinitions.Add(new RowDefinition(i == 0 ? 100 - (r * (RowCount - 1)) : r, GridUnitType.Star));
        }

        public void FocusOn(Control ctrl)
        {
            if (ctrl == null || !Children.Contains(ctrl)) return;
            var row = GetRow(ctrl);
            var col = GetColumn(ctrl);
            FocusOn(row, col);
        }

        public void FocusOn(int rowIndex, int columnIndex)
        {
            if (rowIndex < 0 || rowIndex > 1 || columnIndex < 0 || columnIndex > 1) return;
            RememberFocus();
            ColumnDefinitions[columnIndex].Width = new GridLength(MaximumViewSize, GridUnitType.Star);
            ColumnDefinitions[(columnIndex + 1) % 2].Width = new GridLength(MinimumViewSize, GridUnitType.Star);
            RowDefinitions[rowIndex].Height = new GridLength(MaximumViewSize, GridUnitType.Star);
            RowDefinitions[(rowIndex + 1) % 2].Height = new GridLength(MinimumViewSize, GridUnitType.Star);
        }

        private void RememberFocus()
        {
            _memoryWidth = new float[ColumnDefinitions.Count];
            _memoryHeight = new float[RowDefinitions.Count];
            for (var i = 0; i < ColumnDefinitions.Count; i++)
            {
                _memoryWidth[i] = (float)ColumnDefinitions[i].Width.Value;
            }
            for (var i = 0; i < RowDefinitions.Count; i++)
            {
                _memoryHeight[i] = (float)RowDefinitions[i].Height.Value;
            }
        }

        private void ForgetFocus()
        {
            _memoryWidth = _memoryHeight = null;
        }

        public void Unfocus()
        {
            for (var i = 0; i < ColumnDefinitions.Count; i++)
            {
                ColumnDefinitions[i].Width = new GridLength(_memoryWidth[i], GridUnitType.Star);
            }
            for (var i = 0; i < RowDefinitions.Count; i++)
            {
                RowDefinitions[i].Height = new GridLength(_memoryHeight[i], GridUnitType.Star);
            }
            ForgetFocus();
        }

        public bool IsFocusing()
        {
            return _memoryWidth != null;
        }

        private float[] _memoryWidth;
        private float[] _memoryHeight;
        private double[] GetColumnWidths() => ColumnDefinitions.Select(x => x.ActualWidth).ToArray();
        private double[] GetRowHeights() => RowDefinitions.Select(x => x.ActualHeight).ToArray();
        protected override void OnPointerMoved(PointerEventArgs ev)
        {
            var e = ev.GetCurrentPoint(this).Position;
            if (_resizing)
            {
                if (_inH >= 0)
                {
                    var availHeight = Bounds.Height - RowSpacing * (RowCount - 1);
                    if (availHeight > 0)
                    {
                        ForgetFocus();
                        var mp = (e.Y - RowSpacing * (_inH + 0.5)) / availHeight * 100;
                        SetHorizontalSplitPosition(_inH, (float)mp);
                    }
                }
                if (_inV >= 0)
                {
                    var availWidth = Bounds.Width - ColumnSpacing * (ColumnCount - 1);
                    if (availWidth > 0)
                    {
                        ForgetFocus();
                        var mp = (e.X - ColumnSpacing * (_inV + 0.5)) / availWidth * 100;
                        SetVerticalSplitPosition(_inV, (float)mp);
                    }
                }
            }
            else
            {
                var cw = GetColumnWidths();
                var rh = GetRowHeights();
                _inH = _inV = -1;
                double hval = 0, vval = 0;

                //todo: rowspan checks

                for (var i = 0; i < rh.Length - 1; i++)
                {
                    hval += rh[i];
                    var top = hval - RowSpacing;
                    var bottom = hval;
                    if (e.X < 0 || e.X > Bounds.Width || e.Y < top || e.Y > bottom) continue;
                    _inH = i;
                    break;
                }

                for (var i = 0; i < cw.Length - 1; i++)
                {
                    vval += cw[i];
                    var left = vval - ColumnSpacing;
                    var right = vval;
                    if (e.Y < 0 || e.Y > Bounds.Height || e.X < left || e.X > right) continue;
                    _inV = i;
                    break;
                }

                if (_inH >= 0 && _inV >= 0) Cursor = new Cursor(StandardCursorType.SizeAll);
                else if (_inV >= 0) Cursor = new Cursor(StandardCursorType.SizeWestEast);
                else if (_inH >= 0) Cursor = new Cursor(StandardCursorType.SizeNorthSouth);
                else Cursor = Cursor.Default;
            }

            base.OnPointerMoved(ev);
        }

        protected override void OnPointerExited(PointerEventArgs e)
        {
            if (!_resizing) Cursor = Cursor.Default;
            base.OnPointerExited(e);
        }
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && (_inV >= 0 || _inH >= 0))
            {
                if (e.ClickCount == 2)
                {
                    ResetSplitterAtCursor();
                    e.Handled = true;
                    return;
                }
                _resizing = true;
                e.Pointer.Capture(this);
                e.Handled = true;
            }
            base.OnPointerPressed(e);
        }
        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            if (_resizing)
            {
                _resizing = false;
                e.Pointer.Capture(null);
                e.Handled = true;
            }
            base.OnPointerReleased(e);
        }
        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            _resizing = false;
            base.OnPointerCaptureLost(e);
        }
        private void ResetSplitterAtCursor()
        {
            if (_inH >= 0 && _inH < RowCount - 1)
            {
                ForgetFocus();
                SetHorizontalSplitPosition(_inH, (_inH + 1f) / RowCount * 100);
            }
            if (_inV >= 0 && _inV < ColumnCount - 1)
            {
                ForgetFocus();
                SetVerticalSplitPosition(_inV, (_inV + 1f) / ColumnCount * 100);
            }
        }

        private void SetVerticalSplitPosition(int index, float percentage)
        {
            percentage = Math.Min(100, Math.Max(0, percentage));
            if (ColumnCount == 0 || index < 0 || index >= ColumnCount - 1 || Bounds.Width <= 0) return;

            var widths = ColumnDefinitions.Select(x => x.Width.Value).ToList();
            var total = widths.Sum();
            if (total <= 0) return;
            for (var i = 0; i < widths.Count; i++) widths[i] = widths[i] / total * 100.0;

            var currentPercent = widths.GetRange(0, index + 1).Sum();
            if (percentage < currentPercent)
            {
                // <--
                var diff = currentPercent - percentage;
                for (var i = index; i >= 0 && diff > 0; i--)
                {
                    var w = widths[i];
                    var nw = Math.Max(MinimumViewSize, w - diff);
                    widths[i] = nw;
                    widths[index + 1] += (w - nw);
                    diff -= (w - nw);
                }
            }
            else if (percentage > currentPercent)
            {
                // -->
                var diff = percentage - currentPercent;
                for (var i = index + 1; i < widths.Count && diff > 0; i++)
                {
                    var w = widths[i];
                    var nw = Math.Max(MinimumViewSize, w - diff);
                    widths[i] = nw;
                    widths[index] += (w - nw);
                    diff -= (w - nw);
                }
            }
            for (var i = 0; i < ColumnCount; i++)
            {
                ColumnDefinitions[i].Width = new GridLength(Math.Round(widths[i] * 10) / 10, GridUnitType.Star);
            }
        }

        private void SetHorizontalSplitPosition(int index, float percentage)
        {
            percentage = Math.Min(100, Math.Max(0, percentage));
            if (RowCount == 0 || index < 0 || index >= RowCount - 1 || Bounds.Height <= 0) return;

            var heights = RowDefinitions.Select(x => x.Height.Value).ToList();
            var total = heights.Sum();
            if (total <= 0) return;
            for (var i = 0; i < heights.Count; i++) heights[i] = heights[i] / total * 100.0;

            var currentPercent = heights.GetRange(0, index + 1).Sum();
            if (percentage < currentPercent)
            {
                // <--
                var diff = currentPercent - percentage;
                for (var i = index; i >= 0 && diff > 0; i--)
                {
                    var h = heights[i];
                    var nh = Math.Max(MinimumViewSize, h - diff);
                    heights[i] = nh;
                    heights[index + 1] += (h - nh);
                    diff -= (h - nh);
                }
            }
            else if (percentage > currentPercent)
            {
                // -->
                var diff = percentage - currentPercent;
                for (var i = index + 1; i < heights.Count && diff > 0; i++)
                {
                    var h = heights[i];
                    var nh = Math.Max(MinimumViewSize, h - diff);
                    heights[i] = nh;
                    heights[index] += (h - nh);
                    diff -= (h - nh);
                }
            }
            for (var i = 0; i < RowCount; i++)
            {
                RowDefinitions[i].Height = new GridLength(Math.Round(heights[i] * 10) / 10, GridUnitType.Star);
            }
        }
    }
}
