using Avalonia;
using UI.Common.Controls;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using System;

namespace UI.Common.Controls
{
    public class SmartCompleteBox : AutoCompleteBox
    {
        protected override Type StyleKeyOverride => typeof(AutoCompleteBox);

        private readonly Button _dropDownButton;

        public SmartCompleteBox()
        {
            _dropDownButton = new Button
            {
                Content = "▿",
                Margin = new Thickness(0),
                Padding = new Thickness(0),
                BorderThickness = new Thickness(0),
                Focusable = false,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
                HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
                MinWidth = 0,
                MinHeight = 0,
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Arrow)
            };
            _dropDownButton.SizeChanged += (_, e) =>
            {
                var size = e.NewSize.Height;
                if (size > 0 && Math.Abs(_dropDownButton.Bounds.Width - size) > 0.5)
                {
                    _dropDownButton.Width = size;
                }
            };
            this.InnerRightContent = _dropDownButton;
            _dropDownButton.Click += (sender, e) =>
            {
                this.ItemFilter = (search, item) => true;
                this.IsDropDownOpen = !this.IsDropDownOpen;
                this.Focus();
            };
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            UpdateButtonMargin();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == PaddingProperty)
            {
                UpdateButtonMargin();
            }
        }

        private void UpdateButtonMargin()
        {
            if (_dropDownButton == null) return;
            var p = Padding;
            _dropDownButton.Margin = new Thickness(0, -p.Top, -p.Right, -p.Bottom);
        }
    }
}
