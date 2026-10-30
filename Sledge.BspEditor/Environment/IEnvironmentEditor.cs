using System;
using Sledge.Common.Translations;

namespace Sledge.BspEditor.Environment
{
    public interface IEnvironmentEditor : IManualTranslate
    {
        event EventHandler EnvironmentChanged;
        object Control { get; }
        IEnvironment Environment { get; set; }
    }
}