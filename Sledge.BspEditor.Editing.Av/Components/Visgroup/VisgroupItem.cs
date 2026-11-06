using System.Drawing;

namespace Sledge.BspEditor.Editing.Components.Visgroup
{
    public class VisgroupItem
    {
        public VisgroupItem Parent { get; set; }
        public string Text { get; set; }
        public ECheckState CheckState { get; set; }
        public Color Colour { get; set; }
        public object Tag { get; set; }
        public bool Disabled { get; set; }

        public VisgroupItem(string text)
        {
            Text = text;
            CheckState = ECheckState.Checked;
            Colour = Color.Transparent;
        }
        public enum ECheckState
        {
            Unchecked,
            Checked,
            Indeterminate
        }
    }
}