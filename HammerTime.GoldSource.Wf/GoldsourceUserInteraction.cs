using System.ComponentModel.Composition;
using System.Threading.Tasks;
using Sledge.BspEditor.Environment.Goldsource;

namespace HammerTime.GoldSource.Wf;

[Export(typeof(IGoldsourceUserInteraction))]
public sealed class GoldsourceUserInteraction : IGoldsourceUserInteraction
{
    public Task<bool> ConfirmRunGame(string message) => Task.FromResult(
        MessageBox.Show(message, "Compile Successful!", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes);

    public Task ShowLaunchError(string message)
    {
        MessageBox.Show(message, "Failed to launch!", MessageBoxButtons.OK, MessageBoxIcon.Error);
        return Task.CompletedTask;
    }
}
