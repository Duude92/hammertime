using System.ComponentModel.Composition;
using Sledge.BspEditor.Environment;
using Sledge.BspEditor.Environment.Goldsource;

namespace HammerTime.GoldSource.Wf;

[Export(typeof(IEnvironmentEditorFactory))]
public sealed class GoldsourceEnvironmentEditorFactory : IEnvironmentEditorFactory
{
    public string TypeName => "GoldsourceEnvironment";
    public IEnvironmentEditor CreateEditor() => new GoldsourceEnvironmentEditor();
}
