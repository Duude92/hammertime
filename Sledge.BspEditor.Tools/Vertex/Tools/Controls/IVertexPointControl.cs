using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Tools.Vertex.Tools
{
    public interface IVertexPointControl
    {
        public bool AutomaticallyMerge { get; set; }
        public bool SplitEnabled { get; set; }

        public void SetVisiblePoints(VertexPointTool.VisiblePoints visiblePoints);
        public void ShowMergeResult(int mergedVertices, int removedFaces);
        public void InvokeLater(Action action);
    }
}
