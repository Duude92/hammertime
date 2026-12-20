using System;
using Sledge.BspEditor.Controls;
using UI.Shell;
using UI.BspEditor.Controls.Layout;
using Sledge.BspEditor.Controls.Layout;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Sledge.Common.Translations;
using Sledge.Shell;
using DrawingPoint = System.Drawing.Point;
using DrawingRectangle = System.Drawing.Rectangle;
using ShapeRectangle = Avalonia.Controls.Shapes.Rectangle;
using AvGrid = Avalonia.Controls.Grid;

namespace UI.BspEditor.Controls.Layout
{
    public partial class LayoutSettings : Window, IManualTranslate
    {
        private static readonly TableSplitConfiguration[] Presets;

        #region Presets

        static LayoutSettings()
        {
            Presets = new[]
            {
                // Default
                new TableSplitConfiguration
                {
                    Columns = 2,
                    Rows = 2,
                    Rectangles = new List<DrawingRectangle>
                    {
                        new DrawingRectangle(0, 0, 1, 1),
                        new DrawingRectangle(0, 1, 1, 1),
                        new DrawingRectangle(1, 0, 1, 1),
                        new DrawingRectangle(1, 1, 1, 1),
                    }
                },
                // Twins
                new TableSplitConfiguration
                {
                    Columns = 2,
                    Rows = 1,
                    Rectangles = new List<DrawingRectangle>
                    {
                        new DrawingRectangle(0, 0, 1, 1),
                        new DrawingRectangle(1, 0, 1, 1),
                    }
                },
                // Long left viewport
                new TableSplitConfiguration
                {
                    Columns = 2,
                    Rows = 2,
                    Rectangles = new List<DrawingRectangle>
                    {
                        new DrawingRectangle(0, 0, 1, 2),
                        new DrawingRectangle(1, 0, 1, 1),
                        new DrawingRectangle(1, 1, 1, 1),
                    }
                },
                // 9-grid
                new TableSplitConfiguration
                {
                    Columns = 3,
                    Rows = 3,
                    Rectangles = new List<DrawingRectangle>
                    {
                        new DrawingRectangle(0, 0, 1, 1),
                        new DrawingRectangle(0, 1, 1, 1),
                        new DrawingRectangle(0, 2, 1, 1),
                        new DrawingRectangle(1, 0, 1, 1),
                        new DrawingRectangle(1, 1, 1, 1),
                        new DrawingRectangle(1, 2, 1, 1),
                        new DrawingRectangle(2, 0, 1, 1),
                        new DrawingRectangle(2, 1, 1, 1),
                        new DrawingRectangle(2, 2, 1, 1),
                    }
                },
                // Triplets, vertical
                new TableSplitConfiguration
                {
                    Columns = 1,
                    Rows = 3,
                    Rectangles = new List<DrawingRectangle>
                    {
                        new DrawingRectangle(0, 0, 1, 1),
                        new DrawingRectangle(0, 1, 1, 1),
                        new DrawingRectangle(0, 2, 1, 1),
                    }
                },
                // Triplets, horizontal
                new TableSplitConfiguration
                {
                    Columns = 3,
                    Rows = 1,
                    Rectangles = new List<DrawingRectangle>
                    {
                        new DrawingRectangle(0, 0, 1, 1),
                        new DrawingRectangle(1, 0, 1, 1),
                        new DrawingRectangle(2, 0, 1, 1),
                    }
                },
                // Insanity
                new TableSplitConfiguration
                {
                    Columns = 4,
                    Rows = 4,
                    Rectangles = new List<DrawingRectangle>
                    {
                        new DrawingRectangle(0, 0, 1, 1),
                        new DrawingRectangle(0, 1, 1, 1),
                        new DrawingRectangle(0, 2, 1, 1),
                        new DrawingRectangle(0, 3, 1, 1),

                        new DrawingRectangle(1, 0, 1, 1),
                        new DrawingRectangle(2, 0, 1, 1),

                        new DrawingRectangle(1, 1, 2, 2),

                        new DrawingRectangle(1, 3, 1, 1),
                        new DrawingRectangle(2, 3, 1, 1),

                        new DrawingRectangle(3, 0, 1, 1),
                        new DrawingRectangle(3, 1, 1, 1),
                        new DrawingRectangle(3, 2, 1, 1),
                        new DrawingRectangle(3, 3, 1, 1),
                    }
                }
            };
        }

        private void LoadPreviews()
        {
            var sides = new[] { 2, 2, 0, 0 };
            var blocks = new[] { 12, 5, 4, 3 };
            var gaps = new[] { 0, 2, 2, 1 };
            var fill = this.FindResource("ThemeForegroundBrush") as IBrush ?? Brushes.Black;

            for (var i = 0; i < Presets.Length; i++)
            {
                var preset = Presets[i];
                var canvas = new Canvas { Width = 16, Height = 16 };
                var xi = preset.Columns - 1;
                var yi = preset.Rows - 1;
                foreach (var rec in preset.Rectangles)
                {
                    var x = sides[xi] + blocks[xi] * rec.X + gaps[xi] * rec.X;
                    var y = sides[yi] + blocks[yi] * rec.Y + gaps[yi] * rec.Y;
                    var w = blocks[xi] * rec.Width + gaps[xi] * (rec.Width - 1);
                    var h = blocks[yi] * rec.Height + gaps[yi] * (rec.Height - 1);
                    var shape = new ShapeRectangle { Width = w, Height = h, Fill = fill };
                    Canvas.SetLeft(shape, x);
                    Canvas.SetTop(shape, y);
                    canvas.Children.Add(shape);
                }

                var button = new Button
                {
                    Width = 26,
                    Height = 26,
                    Padding = new Thickness(0),
                    Content = canvas,
                    HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                    VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center
                };
                button.Click += (s, e) =>
                {
                    if (SelectedConfiguration == null) return;
                    _suppressEvents = true;
                    Rows.Value = preset.Rows;
                    Columns.Value = preset.Columns;
                    SelectedConfiguration.Configuration = new TableSplitConfiguration
                    {
                        Columns = preset.Columns,
                        Rows = preset.Rows,
                        Rectangles = new List<DrawingRectangle>(preset.Rectangles)
                    };
                    _suppressEvents = false;
                    UpdateTableLayout();
                };
                PresetButtonPanel.Children.Add(button);
            }
        }

        #endregion

        public List<MapDocumentControlWindowConfiguration> Configurations { get; }

        private bool _suppressEvents;
        private bool _isDragging;
        private DrawingPoint _dragStart;

        public LayoutSettings(IEnumerable<IMapDocumentControlWindowConfiguration> configs)
        {
            InitializeComponent();
            LoadPreviews();

            Configurations = configs.Select(x => new MapDocumentControlWindowConfiguration
            {
                Maximised = x.Maximised,
                Size = x.Size,
                WindowID = x.WindowID,
                Configuration = new TableSplitConfiguration
                {
                    Columns = x.Configuration.Columns,
                    Rows = x.Configuration.Rows,
                    Rectangles = new List<DrawingRectangle>(x.Configuration.Rectangles)
                }
            }).ToList();

            WindowDropDown.ItemsSource = Configurations.Select(x => $"Window {x.WindowID}").ToList();
            if (Configurations.Count > 0)
            {
                WindowDropDown.SelectedIndex = 0;
            }
        }

        public Task<Sledge.Common.DialogResult> ShowDialogAsync()
        {
            var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
            if (owner == null) throw new InvalidOperationException("The Avalonia application has no main window to own the layout settings dialog.");
            return ShowDialog<Sledge.Common.DialogResult>(owner);
        }

        public void Translate(ITranslationStringProvider strings)
        {
            var prefix = GetType().FullName;
            this.InvokeLater(() =>
            {
                var title = strings.GetString(prefix, "Title");
                if (!string.IsNullOrEmpty(title)) Title = title;
                var win = strings.GetString(prefix, "Window");
                if (!string.IsNullOrEmpty(win)) lblWindow.Text = win;
                var rows = strings.GetString(prefix, "Rows");
                if (!string.IsNullOrEmpty(rows)) lblRows.Text = rows;
                var cols = strings.GetString(prefix, "Columns");
                if (!string.IsNullOrEmpty(cols)) lblColumns.Text = cols;
                var apply = strings.GetString(prefix, "Apply");
                if (!string.IsNullOrEmpty(apply)) btnApply.Content = apply;
                var cancel = strings.GetString(prefix, "Cancel");
                if (!string.IsNullOrEmpty(cancel)) btnCancel.Content = cancel;
                var instr = strings.GetString(prefix, "Instructions");
                if (!string.IsNullOrEmpty(instr)) lblInstructions.Text = instr;
                var preset = strings.GetString(prefix, "ClickAPreset");
                if (!string.IsNullOrEmpty(preset)) lblPreset.Text = preset;
            });
        }

        private MapDocumentControlWindowConfiguration SelectedConfiguration =>
            WindowDropDown.SelectedIndex >= 0 && WindowDropDown.SelectedIndex < Configurations.Count
                ? Configurations[WindowDropDown.SelectedIndex]
                : null;

        private void WindowDropDownSelectedIndexChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SelectedConfiguration == null) return;
            _suppressEvents = true;
            Rows.Value = SelectedConfiguration.Configuration.Rows;
            Columns.Value = SelectedConfiguration.Configuration.Columns;
            _suppressEvents = false;
            UpdateTableLayout();
        }

        private void RegisterPanel(Border panel)
        {
            panel.PointerPressed += PanelPointerPressed;
            panel.PointerMoved += PanelPointerMoved;
            panel.PointerReleased += PanelPointerReleased;
        }

        private void UnregisterPanel(Border panel)
        {
            panel.PointerPressed -= PanelPointerPressed;
            panel.PointerMoved -= PanelPointerMoved;
            panel.PointerReleased -= PanelPointerReleased;
        }

        private Border FindCellAt(Point tablePoint)
        {
            foreach (var child in TableLayout.Children.OfType<Border>())
            {
                if (child.Bounds.Contains(tablePoint)) return child;
            }
            return null;
        }

        private void PanelPointerPressed(object sender, PointerPressedEventArgs e)
        {
            if (!(sender is Border cell)) return;
            _dragStart = new DrawingPoint(AvGrid.GetColumn(cell), AvGrid.GetRow(cell));
            _isDragging = true;
            e.Pointer.Capture(cell);
            ColourPanels(_dragStart);
            e.Handled = true;
        }

        private void PanelPointerMoved(object sender, PointerEventArgs e)
        {
            if (!_isDragging) return;
            var hit = FindCellAt(e.GetPosition(TableLayout));
            if (hit != null)
            {
                ColourPanels(new DrawingPoint(AvGrid.GetColumn(hit), AvGrid.GetRow(hit)));
            }
            else
            {
                ColourPanels(_dragStart);
            }
        }

        private void PanelPointerReleased(object sender, PointerReleasedEventArgs e)
        {
            if (!_isDragging || SelectedConfiguration == null) return;
            _isDragging = false;
            e.Pointer.Capture(null);

            var hit = FindCellAt(e.GetPosition(TableLayout));
            var endPoint = hit != null
                ? new DrawingPoint(AvGrid.GetColumn(hit), AvGrid.GetRow(hit))
                : _dragStart;

            var minx = Math.Min(_dragStart.X, endPoint.X);
            var maxx = Math.Max(_dragStart.X, endPoint.X);
            var miny = Math.Min(_dragStart.Y, endPoint.Y);
            var maxy = Math.Max(_dragStart.Y, endPoint.Y);

            var rectangle = new DrawingRectangle(minx, miny, maxx - minx + 1, maxy - miny + 1);
            SelectedConfiguration.Configuration.Rectangles.RemoveAll(x => x.IntersectsWith(rectangle));
            SelectedConfiguration.Configuration.Rectangles.Add(rectangle);
            UpdateTableLayout();

            _dragStart = DrawingPoint.Empty;
            e.Handled = true;
        }

        private void ColourPanels(DrawingPoint point)
        {
            foreach (var control in TableLayout.Children.OfType<Border>())
            {
                control.Background = Brushes.Black;
            }

            if (point.X == _dragStart.X && point.Y == _dragStart.Y)
            {
                var ctrl = GetCellAt(point.X, point.Y);
                if (ctrl != null) ctrl.Background = Brushes.Green;
            }
            else
            {
                for (var i = Math.Min(point.X, _dragStart.X); i <= Math.Max(point.X, _dragStart.X); i++)
                {
                    for (var j = Math.Min(point.Y, _dragStart.Y); j <= Math.Max(point.Y, _dragStart.Y); j++)
                    {
                        var ctrl = GetCellAt(i, j);
                        if (ctrl != null) ctrl.Background = Brushes.Blue;
                    }
                }
            }
        }

        private Border GetCellAt(int col, int row)
        {
            return TableLayout.Children.OfType<Border>()
                .FirstOrDefault(c => AvGrid.GetColumn(c) == col && AvGrid.GetRow(c) == row);
        }

        private void UpdateTableLayout()
        {
            if (SelectedConfiguration == null) return;
            FixRectangles(SelectedConfiguration.Configuration);

            foreach (var panel in TableLayout.Children.OfType<Border>().ToList())
            {
                UnregisterPanel(panel);
            }
            TableLayout.Children.Clear();
            TableLayout.ColumnDefinitions.Clear();
            TableLayout.RowDefinitions.Clear();

            var cols = (int)(Columns.Value ?? 2);
            var rows = (int)(Rows.Value ?? 2);

            for (var i = 0; i < cols; i++) TableLayout.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            for (var i = 0; i < rows; i++) TableLayout.RowDefinitions.Add(new RowDefinition(1, GridUnitType.Star));

            foreach (var rec in SelectedConfiguration.Configuration.Rectangles)
            {
                var panel = new Border { Background = Brushes.Black };
                AvGrid.SetColumn(panel, rec.X);
                AvGrid.SetRow(panel, rec.Y);
                AvGrid.SetColumnSpan(panel, rec.Width);
                AvGrid.SetRowSpan(panel, rec.Height);
                TableLayout.Children.Add(panel);
                RegisterPanel(panel);
            }
        }

        private void FixRectangles(TableSplitConfiguration configuration)
        {
            var cells = new bool[configuration.Rows, configuration.Columns];
            var list = new List<DrawingRectangle>(configuration.Rectangles);
            configuration.Rectangles.RemoveAll(x => list.Where(y => y != x).Any(y => y.IntersectsWith(x)));
            foreach (var r in configuration.Rectangles.ToList())
            {
                if (r.X < 0 || r.X + r.Width > configuration.Columns || r.Y < 0 || r.Y + r.Height > configuration.Rows)
                {
                    configuration.Rectangles.Remove(r);
                    continue;
                }
                for (var i = r.X; i < r.X + r.Width; i++)
                {
                    for (var j = r.Y; j < r.Y + r.Height; j++)
                    {
                        cells[j, i] = true;
                    }
                }
            }
            for (var i = 0; i < cells.GetLength(0); i++)
            {
                for (var j = 0; j < cells.GetLength(1); j++)
                {
                    if (!cells[i, j]) configuration.Rectangles.Add(new DrawingRectangle(j, i, 1, 1));
                }
            }
        }

        private void ApplyButtonClick(object sender, RoutedEventArgs e)
        {
            Close(Sledge.Common.DialogResult.OK);
        }

        private void CancelButtonClick(object sender, RoutedEventArgs e)
        {
            Close(Sledge.Common.DialogResult.Cancel);
        }

        private void RowsValueChanged(object sender, NumericUpDownValueChangedEventArgs e)
        {
            if (_suppressEvents || SelectedConfiguration == null || !Rows.Value.HasValue) return;
            SelectedConfiguration.Configuration.Rows = (int)Rows.Value.Value;
            UpdateTableLayout();
        }

        private void ColumnsValueChanged(object sender, NumericUpDownValueChangedEventArgs e)
        {
            if (_suppressEvents || SelectedConfiguration == null || !Columns.Value.HasValue) return;
            SelectedConfiguration.Configuration.Columns = (int)Columns.Value.Value;
            UpdateTableLayout();
        }
    }
}
