using Sledge.DataStructures.GameData;
using System.Linq;

namespace Sledge.BspEditor.Editing.Components.Properties.Tabs
{
    public interface IClassInfoTab
    {
        public static string GetDefaultOption(Property key)
        {
            if (((string.IsNullOrEmpty(key.DefaultValue) || string.IsNullOrWhiteSpace(key.DefaultValue))) &&
                !((key.VariableType == VariableType.Sprite || key.VariableType == VariableType.Studio)))
                if (key.Options.Count > 0)
                    return key.Options.First().Key;
            if ((string.IsNullOrEmpty(key.DefaultValue) && key.VariableType == VariableType.Integer && key.Name == "renderamt"))
            {
                return "255";
            }

            return key.DefaultValue;
        }
    }
}
