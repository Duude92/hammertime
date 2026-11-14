using System;

namespace Sledge.BspEditor.Tools.Draggable
{
    public enum ResizeHandle
    {
        TopLeft, Top, TopRight,
        Left, Center, Right,
        BottomLeft, Bottom, BottomRight
    }

    public static class ResizeHandleExtensions
    {
        public static Sledge.Common.EditorCursor GetCursorType(this ResizeHandle handle)
        {
            switch (handle)
            {
                case ResizeHandle.TopLeft:
                    return Sledge.Common.EditorCursor.ResizeNorthWestSouthEast;
                case ResizeHandle.Top:
                    return Sledge.Common.EditorCursor.ResizeNorthSouth;
                case ResizeHandle.TopRight:
                    return Sledge.Common.EditorCursor.ResizeNorthEastSouthWest;
                case ResizeHandle.Left:
                    return Sledge.Common.EditorCursor.ResizeWestEast;
                case ResizeHandle.Center:
                    return Sledge.Common.EditorCursor.Move;
                case ResizeHandle.Right:
                    return Sledge.Common.EditorCursor.ResizeWestEast;
                case ResizeHandle.BottomLeft:
                    return Sledge.Common.EditorCursor.ResizeNorthEastSouthWest;
                case ResizeHandle.Bottom:
                    return Sledge.Common.EditorCursor.ResizeNorthSouth;
                case ResizeHandle.BottomRight:
                    return Sledge.Common.EditorCursor.ResizeNorthWestSouthEast;
                default:
                    throw new ArgumentOutOfRangeException("handle");
            }
        }
    }
}
