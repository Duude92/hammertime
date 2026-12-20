using Sledge.Common.Shell.Documents;

namespace HammerTime.Source;

/// <summary>Capabilities supplied by the Source engine implementation.</summary>
public static class SourceCapabilities
{
    public static readonly Capability Inputs = Capability.Create("ObjectProperty.Inputs");
    public static readonly Capability Outputs = Capability.Create("ObjectProperty.Outputs");
}
