using System;
using Sledge.BspEditor.Tools;
using UI.BspEditor.Tools.Entity;
using UI.BspEditor.Tools.Wf.Entity;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Windows.Forms;
using Sledge.BspEditor.Tools.Entity;
using Sledge.DataStructures.GameData;

namespace UI.BspEditor.Tools.Wf.Entity
{
    [Export(typeof(IEntityToolMenuFactory))]
    internal sealed class EntityToolMenuFactory : IEntityToolMenuFactory
    {
        public object[] CreateMenuItems(IEnumerable<GameDataObject> classes, Action<string> onEntitySelected)
        {
            return classes
                .GroupBy(x => x.Name.Split('_')[0])
                .Select(group => CreateGroup(group.Key, group.ToList(), onEntitySelected))
                .Cast<object>()
                .ToArray();
        }

        private static ToolStripMenuItem CreateGroup(string name, IReadOnlyList<GameDataObject> classes, Action<string> onEntitySelected)
        {
            if (classes.Count == 1)
            {
                var entityClass = classes[0];
                var item = new ToolStripMenuItem(entityClass.Name) { Tag = entityClass };
                item.Click += (sender, args) => onEntitySelected(entityClass.Name);
                return item;
            }

            var group = new ToolStripMenuItem(name);
            foreach (var entityClass in classes)
            {
                var item = new ToolStripMenuItem(entityClass.Name) { Tag = entityClass };
                item.Click += (sender, args) => onEntitySelected(entityClass.Name);
                group.DropDownItems.Add(item);
            }
            return group;
        }
    }
}
