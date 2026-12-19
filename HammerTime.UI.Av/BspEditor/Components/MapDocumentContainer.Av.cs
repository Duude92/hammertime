using System;
using UI.Shell;
using UI.BspEditor.Controls;
using UI.BspEditor.Components;
using Sledge.BspEditor.Components;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using LogicAndTrick.Oy;
using Sledge.BspEditor.Controls;
using Sledge.Shell;

namespace UI.BspEditor.Components
{
    public class MapDocumentContainer : Avalonia.Controls.Panel, IDisposable
    {
        public int WindowID { get; }
        public TableSplitControl Table { get; }
        public List<CellReference> MapDocumentControls { get; }

        private readonly List<Subscription> _subscriptions;

        public MapDocumentContainer(int windowId)
        {
            WindowID = windowId;
            MapDocumentControls = new List<CellReference>();
            Table = new TableSplitControl
            {
                //Dock = DockStyle.Fill
            };

            Children.Add(Table);

            _subscriptions = new List<Subscription>
            {
                Oy.Subscribe("BspEditor:SplitView:Autosize", () => this.InvokeLater(() => Table.ResetViews())),
                Oy.Subscribe("BspEditor:SplitView:FocusCurrent", () => this.InvokeLater(FocusOnActiveView))
            };
        }

        private void FocusOnActiveView()
        {
            if (Table.IsFocusing()) Table.Unfocus();
            else
            {
                var focused = MapDocumentControls.FirstOrDefault(x => x.Control.IsFocused);
                if (focused != null) Table.FocusOn(focused.Control.Control as Control);
            }
        }

        public void SetControl(IMapDocumentControl control, int column, int row)
        {
            var controlAt = Table.GetControlFromPosition(column, row);
            if (controlAt != null) Table.Children.Remove(controlAt);

            foreach (var rem in MapDocumentControls.Where(x => x.Row == row && x.Column == column).ToList())
            {
                rem.Dispose();
                MapDocumentControls.Remove(rem);
            }

            MapDocumentControls.Add(new CellReference(control, column, row));
            var avControl = control.Control as Control;
            if (avControl != null)
            {
                Avalonia.Controls.Grid.SetRow(avControl, row);
                Avalonia.Controls.Grid.SetColumn(avControl, column);
                if (Table.Configuration != null)
                {
                    var rec = Table.Configuration.Rectangles.FirstOrDefault(r => r.X == column && r.Y == row);
                    if (!rec.IsEmpty)
                    {
                        Avalonia.Controls.Grid.SetRowSpan(avControl, rec.Height);
                        Avalonia.Controls.Grid.SetColumnSpan(avControl, rec.Width);
                    }
                }
                Table.Children.Add(avControl);
            }
        }
        public void Dispose() => Dispose(true);
        protected void Dispose(bool disposing)
        {
            if (disposing)
            {
                _subscriptions.ForEach(x => x.Dispose());
                _subscriptions.Clear();
                MapDocumentControls.ForEach(x => x.Dispose());
                MapDocumentControls.Clear();
            }
        }

        public class CellReference : IDisposable
        {
            public IMapDocumentControl Control { get; }
            public int Column { get; }
            public int Row { get; }

            public CellReference(IMapDocumentControl control, int column, int row)
            {
                Control = control;
                Column = column;
                Row = row;
            }

            public void Dispose()
            {
                Control?.Dispose();
            }
        }
    }
}
