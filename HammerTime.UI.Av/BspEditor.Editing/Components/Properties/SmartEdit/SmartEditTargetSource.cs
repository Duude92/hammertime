using System.ComponentModel.Composition;
using Sledge.BspEditor.Editing.Components.Properties;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components.Properties.SmartEdit;
using System.Drawing;
using Avalonia.Controls;
using Sledge.BspEditor.Documents;
using Sledge.DataStructures.GameData;

namespace UI.BspEditor.Editing.Components.Properties.SmartEdit
{
    [Export(typeof(IObjectPropertyEditor))]
    public class SmartEditTargetSource : SmartEditControl
    {
        private readonly TextBox _textBox;
        private readonly Label _validationLabel;

        public SmartEditTargetSource()
        {
            _textBox = new TextBox { Width = 250 };
            _textBox.TextChanged += (sender, e) => OnValueChanged();
            Children.Add(_textBox);

            _validationLabel = new Label
                                   {
                                       Content = "",
                                       //AutoSize = false,
                                       Height = 18,
                                       Width = 250,
                                       //TextAlign = ContentAlignment.BottomLeft,
                                       Foreground = Avalonia.Media.Brushes.Red
                                       
                                   };
            Children.Add(_validationLabel);
        }

        public override string PriorityHint => "H";

        public override bool SupportsType(VariableType type)
        {
            return type == VariableType.TargetSource;
        }

        protected override void OnValueChanged()
        {
            DoValidation();
            base.OnValueChanged();
        }

        protected override string GetName()
        {
            return OriginalName;
        }

        protected override string GetValue()
        {
            return _textBox.Text;
        }

        protected override void OnSetProperty(MapDocument document)
        {
            _textBox.Text = PropertyValue;
            DoValidation();
        }

        private void DoValidation()
        {
            // todo BETA: smartedit controls need to know more about what they're editing
            // _validationLabel.Text = "";
            // if (EditingEntityData.Count > 1)
            // {
            //     _validationLabel.Text = "Multiple selected, creating duplicates";
            // }
            // else
            // {
            //     var duplicate = document.Map.Root
            //         .Find(x => x.Data.GetOne<EntityData>() != null
            //                    && !EditingEntityData.Contains(x.Data.GetOne<EntityData>())
            //                    && x.Data.GetOne<EntityData>().Get<string>("targetname") == _textBox.Text)
            //         .Any();
            //     if (duplicate)
            //     {
            //         _validationLabel.Text = "Another target with this name already exists.";
            //     }
            // }
        }
    }
}
