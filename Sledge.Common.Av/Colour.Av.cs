using System;
using System.Drawing;

namespace Sledge.Common
{
    /// <summary>
    /// Common extension methods for colours
    /// </summary>
    public static class Colour
    {
		public static  Avalonia.Media.Color ToAvaloniaColor(this System.Drawing.Color color)
		{
			return new Avalonia.Media.Color(color.A, color.R, color.G, color.B);
		}
		public static Avalonia.Media.SolidColorBrush ToBrush(this System.Drawing.Color color)
		{
			return new Avalonia.Media.SolidColorBrush(ToAvaloniaColor(color));
		}
    }
}
