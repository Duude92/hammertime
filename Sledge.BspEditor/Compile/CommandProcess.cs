using Sledge.BspEditor.Documents;
using Sledge.Common.Platform;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Compile
{
	public class CommandProcess : BatchProcess
	{
		public CommandProcess(BatchStepType stepType, string process)
			: this(stepType, PlatformServices.Shell.BuildShellCommand(process))
		{
		}

		private CommandProcess(BatchStepType stepType, (string FileName, string Arguments) shellCommand)
			: base(stepType, shellCommand.FileName, shellCommand.Arguments)
		{
		}

		public override async Task Run(Batch batch, MapDocument document)
		{
			await RunInternal(batch, document);
		}

	}
}
