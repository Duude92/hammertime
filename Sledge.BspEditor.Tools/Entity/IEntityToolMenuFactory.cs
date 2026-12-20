using System;
using System.Collections.Generic;
using Sledge.DataStructures.GameData;

namespace Sledge.BspEditor.Tools.Entity
{
    /// <summary>Creates UI-native entity menu items for the active editor.</summary>
    public interface IEntityToolMenuFactory
    {
        object[] CreateMenuItems(IEnumerable<GameDataObject> classes, Action<string> onEntitySelected);
    }
}
