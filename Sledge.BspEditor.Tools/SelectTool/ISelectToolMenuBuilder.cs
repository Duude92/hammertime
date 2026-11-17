using Sledge.BspEditor.Rendering.Viewport;
using Sledge.Rendering.Cameras;

namespace Sledge.BspEditor.Tools.Selection
{
    public interface ISelectToolMenuBuilder
    {
        void Build(IMenuBuilder b, ICamera camera);
    }
}
