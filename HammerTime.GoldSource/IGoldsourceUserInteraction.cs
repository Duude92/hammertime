using System.Threading.Tasks;

namespace Sledge.BspEditor.Environment.Goldsource;

/// <summary>UI prompts required by the GoldSource compile/run workflow.</summary>
public interface IGoldsourceUserInteraction
{
    Task<bool> ConfirmRunGame(string message);
    Task ShowLaunchError(string message);
}
