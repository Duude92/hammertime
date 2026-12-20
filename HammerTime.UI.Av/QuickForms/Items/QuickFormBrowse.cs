using System;
using UI.QuickForms.Items;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace UI.QuickForms.Items
{
    /// <summary>
    /// A control that shows a text box and a browse button for file selection.
    /// </summary>
    public class QuickFormBrowse : QuickFormItem
    {
	    public override object Value => _textBox.Text;

        private readonly Label _label;
        private readonly TextBox _textBox;
        private readonly string _filter;
        private readonly Button _button;

        public QuickFormBrowse(string text, string browseText, string fileFilter)
        {
            _filter = fileFilter;
            _label = new Label
            {
                Content = text,
                //AutoSize = true,
                //MinimumSize = new Size(LabelWidth, 0),
                //MaximumSize = new Size(LabelWidth, 1000),
                //TextAlign = ContentAlignment.MiddleRight,
                //Anchor = AnchorStyles.Top | AnchorStyles.Bottom
                HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
			};
            _textBox = new TextBox
            {
                Text = ""
            };
            _button = new Button
            {
                Content = browseText,
                //AutoSize = true,
                //MinimumSize = new Size(60, 0),
                //MaximumSize = new Size(1000, _textBox.Height),
                //Anchor = AnchorStyles.Top | AnchorStyles.Bottom
            };

            _button.Click += (s,e) => ShowBrowseDialog();
            
            Controls.Add(_label);
            Controls.Add(_textBox);
            Controls.Add(_button);
        }

        //protected override void OnResize(EventArgs eventargs)
        //{
        //    _textBox.Width = Width - _label.Width - _label.Margin.Horizontal - _textBox.Margin.Horizontal - _button.Width - _button.Margin.Horizontal;
        //    base.OnResize(eventargs);
        //}

        private async void ShowBrowseDialog()
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel?.StorageProvider == null) return;

            var options = new FilePickerOpenOptions
            {
                AllowMultiple = false,
                SuggestedFileName = _textBox.Text,
                FileTypeFilter = ParseFileFilter(_filter),
            };

            var files = await topLevel.StorageProvider.OpenFilePickerAsync(options);
            if (files != null && files.Count > 0)
            {
                _textBox.Text = files[0].Path.LocalPath;
            }
        }

        private static IReadOnlyList<FilePickerFileType> ParseFileFilter(string filter)
        {
            if (string.IsNullOrWhiteSpace(filter)) return null;

            var parts = filter.Split('|');
            var result = new List<FilePickerFileType>();
            for (var i = 0; i + 1 < parts.Length; i += 2)
            {
                var name = parts[i].Trim();
                var patterns = parts[i + 1]
                    .Split(';', StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => p.Trim())
                    .Where(p => !string.IsNullOrEmpty(p))
                    .ToList();
                if (patterns.Count > 0)
                {
                    result.Add(new FilePickerFileType(name) { Patterns = patterns });
                }
            }

            return result.Count > 0 ? result : null;
        }
    }
}
