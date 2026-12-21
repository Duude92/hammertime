using LogicAndTrick.Oy;
using Sledge.Common.Shell.Commands;
using Sledge.Common.Shell.Context;
using Sledge.Shell.Commands;

namespace Sledge.Shell.Tests;

public class CommandActivatorTests
{
    [CommandID("Test:SampleCommand")]
    private sealed class SampleCommand : ICommand
    {
        public string Name => "Sample Command";
        public string Details => "Runs a sample command";
        public bool IsInContext(IContext context) => true;
        public Task Invoke(IContext context, CommandParameters parameters) => Task.CompletedTask;
    }

    [Fact]
    public async Task Activate_ExposesMetadataAndPublishesCommandRun()
    {
        var cmd = new SampleCommand();
        var activator = new CommandActivator(cmd);

        Assert.Equal("Commands", activator.Group);
        Assert.Equal("Sample Command", activator.Name);
        Assert.Equal("Runs a sample command", activator.Description);

        CommandMessage? received = null;
        var sub = Oy.Subscribe<CommandMessage>("Command:Run", msg =>
        {
            received = msg;
            return Task.CompletedTask;
        });

        try
        {
            await activator.Activate();
            Assert.NotNull(received);
            Assert.Equal("Test:SampleCommand", received!.CommandID);
        }
        finally
        {
            Oy.Unsubscribe(sub);
        }
    }
}
