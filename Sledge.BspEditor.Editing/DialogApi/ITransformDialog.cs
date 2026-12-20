using Sledge.DataStructures.Geometric;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Sledge.Common;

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

        Task<DialogResult> ShowDialogAsync();
        Task ShowCannotScaleByZeroAsync(string message, string title);
        public Matrix4x4 GetTransformation(Box selectionBox);
        public TransformType Type { get; set; }


    }
}
