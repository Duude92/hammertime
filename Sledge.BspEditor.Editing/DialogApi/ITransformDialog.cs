using Sledge.DataStructures.Geometric;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Sledge.BspEditor.Editing.DialogApi
{
    public interface ITransformDialog
    {
        public enum TransformType
        {
            Rotate,
            Translate,
            Scale
        }
        public class CannotScaleByZeroException : Exception { }

        public DialogResult ShowDialog();
        public Matrix4x4 GetTransformation(Box selectionBox);
        public TransformType Type { get; set; }


    }
}
