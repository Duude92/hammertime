using System.ComponentModel.Composition;
using Sledge.BspEditor.Environment;
using HammerTime.Source.BspEditor.Environment;

namespace HammerTime.Source.Wf;

[Export(typeof(IEnvironmentEditorFactory))]
public sealed class SourceEnvironmentEditorFactory : IEnvironmentEditorFactory
{
    public string TypeName => "SourceEnvironment";
    public IEnvironmentEditor CreateEditor() => new SourceEnvironmentEditor();
}
