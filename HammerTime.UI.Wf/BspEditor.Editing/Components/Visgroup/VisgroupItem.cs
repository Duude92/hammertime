using System.Drawing;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components.Visgroup;
using Sledge.BspEditor.Editing.Components.Visgroup;
using System.Windows.Forms;

namespace UI.BspEditor.Editing.Components.Visgroup
{
    public class VisgroupItem
    {
        public VisgroupItem Parent { get; set; }
        public string Text { get; set; }
        public CheckState CheckState { get; set; }
        public Color Colour { get; set; }
        public object Tag { get; set; }
        public bool Disabled { get; set; }

        public VisgroupItem(string text)
        {
            Text = text;
            CheckState = CheckState.Checked;
            Colour = Color.Transparent;
        }
    }
}
