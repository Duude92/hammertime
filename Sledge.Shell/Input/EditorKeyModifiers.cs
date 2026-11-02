using System;

namespace Sledge.Shell.Input
{
    [Flags]
    public enum EditorKeyModifiers
    {
        None = 0,
        Shift = 1,
        Control = 2,
        Alt = 4
    }
}
