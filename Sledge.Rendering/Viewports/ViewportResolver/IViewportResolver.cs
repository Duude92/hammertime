using Veldrid;

namespace Sledge.Rendering.Viewports.ViewportResolver
{
	public interface IViewportResolver
	{
		void ResolveTexture(CommandList commandList, Texture src, Texture dst);
	}
}
