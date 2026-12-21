using System.IO;
using UI.BspEditor.Tools;
using Sledge.BspEditor.Tools;
using Sledge.BspEditor.Tools.Properties;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia;

namespace UI.BspEditor.Tools
{
	public static class ToolCursors
	{
		public static Cursor RotateCursor { get; }

		static ToolCursors()
		{
			RotateCursor = new Cursor(new Bitmap(new MemoryStream(Resources.Cursor_Rotate)), PixelPoint.Origin);
		}
	}
}
