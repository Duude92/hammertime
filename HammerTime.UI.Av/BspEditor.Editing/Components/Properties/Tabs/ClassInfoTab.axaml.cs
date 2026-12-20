using Avalonia.Controls;
using Sledge.BspEditor.Editing.Components.Properties;
using Sledge.BspEditor.Editing;
using UI.Shell;
using UI.Common;
using UI.BspEditor.Components;
using UI.BspEditor.Editing.Components.Properties.Tabs;
using Sledge.BspEditor.Editing.Components.Properties.Tabs;
using Avalonia.Data;
using IBrush = Avalonia.Media.IBrush;
using Sledge.BspEditor.Components;
using Sledge.BspEditor.Documents;
using Sledge.BspEditor.Modification;
using Sledge.BspEditor.Modification.Operations.Data;
using Sledge.BspEditor.Primitives.MapObjectData;
using Sledge.BspEditor.Primitives.MapObjects;
using Sledge.BspEditor.Rendering.ChangeHandlers;
using Sledge.Common;
using Sledge.Common.Shell.Context;
using Sledge.Common.Translations;
using Sledge.DataStructures.GameData;
using Sledge.Shell;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Composition;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Interactivity;
using UI.Common.UI;

namespace UI.BspEditor.Editing.Components.Properties.Tabs
{
    /// <summary>
    /// The class info tab allows entity classes and keyvalues to be edited.
    /// 
    /// SmartEdit is functionality which detects the type of keyvalues and shows
    /// an editor that should allow easier editing. Turning it off exposes all
    /// keyvalues as simple editable text boxes.
    /// 
    /// Editing keyvalues on multiple selections will work. If the keyvalue doesn't
    /// exist when applied, it will be added.
    /// </summary>
    [AutoTranslate]
    [Export(typeof(IAvaloniaObjectPropertyEditorTab))]
    public partial class ClassInfoTab : UserControl, IAvaloniaObjectPropertyEditorTab, IClassInfoTab
    {
        private readonly IEnumerable<Lazy<IObjectPropertyEditor>> _smartEditControls;
        private readonly IObjectPropertyEditor _defaultControl;

        private ClassValues _tableValues;
        private WeakReference<MapDocument> _document;
        private GameData _gameData;
        private IObjectPropertyEditor _currentEditor;
        private readonly Lazy<ClipboardManager> _clipboard;
        private string _newTarget = null;
        private bool _targetChanged = false;
        public string OrderHint => "D";
        public Control Control => this;

        private event PropertyChangedEventHandler _propertyChanged;
        event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
        {
            add => _propertyChanged += value;
            remove => _propertyChanged -= value;
        }

        #region Translations

        public string ClassLabel
        {
            get => lblClass.Text;
            set => this.InvokeLater(() => lblClass.Text = value);
        }

        public string AnglesLabel
        {
            get => angAngles.LabelText;
            set => this.InvokeLater(() => angAngles.LabelText = value);
        }

        public string KeyValuesLabel
        {
            get => lblKeyValues.Text;
            set => this.InvokeLater(() => lblKeyValues.Text = value);
        }

        public string PropertyNameLabel
        {
            get => lstKeyValues.Columns[0].Header?.ToString();
            set => this.InvokeLater(() => lstKeyValues.Columns[0].Header = value);
        }

        public string PropertyValueLabel
        {
            get => lstKeyValues.Columns[1].Header?.ToString();
            set => this.InvokeLater(() => lstKeyValues.Columns[1].Header = value);
        }

        public string HelpLabel
        {
            get => lblHelp.Content.ToString();
            set => this.InvokeLater(() => lblHelp.Content = value);
        }

        public string CommentsLabel
        {
            get => lblComments.Content.ToString();
            set => this.InvokeLater(() => lblComments.Content = value);
        }

        public string SmartEditButton
        {
            get => btnSmartEdit.Content.ToString();
            set => this.InvokeLater(() => btnSmartEdit.Content = value);
        }

        public string HelpButton
        {
            get => btnHelp.Content.ToString();
            set => this.InvokeLater(() => btnHelp.Content = value);
        }

        public string CopyButton
        {
            get => btnCopy.Content.ToString();
            set => this.InvokeLater(() => btnCopy.Content = value);
        }

        public string PasteButton
        {
            get => btnPaste.Content.ToString();
            set => this.InvokeLater(() => btnPaste.Content = value);
        }

        public string AddButton
        {
            get => btnAdd.Content.ToString();
            set => this.InvokeLater(() => btnAdd.Content = value);
        }

        public string DeleteButton
        {
            get => btnDelete.Content.ToString();
            set => this.InvokeLater(() => btnDelete.Content = value);
        }

        public string MultipleClassesText { get; set; }
        public string MultipleValuesText { get; set; }

        #endregion

        /// <inheritdoc />
        public bool HasChanges => _tableValues.ClassChanged || _tableValues.Any(x => x.IsAdded || x.IsModified || x.IsRemoved);

        // Used for designer
        public ClassInfoTab()
        {
            InitializeComponent();
        }

        [ImportingConstructor]
        public ClassInfoTab(
            [ImportMany] IEnumerable<Lazy<IObjectPropertyEditor>> smartEditControls,
            [Import("Default")] Lazy<IObjectPropertyEditor> defaultControl,
            [Import] Lazy<ClipboardManager> clipboard
        )
        {
            _clipboard = clipboard;
            _smartEditControls = smartEditControls;
            _defaultControl = defaultControl.Value;

            InitializeComponent();

            lstKeyValues.SelectionChanged += SelectedPropertyChanged;
            lstKeyValues.LoadingRow += (_, e) =>
                e.Row.Bind(Avalonia.Controls.Primitives.TemplatedControl.BackgroundProperty, new Binding(nameof(TableRow.Background)));

            _tableValues = new ClassValues();
            _document = new WeakReference<MapDocument>(null);
        }
        private void BtnCopy_Click(object? sender, RoutedEventArgs e)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append($"classname:{_tableValues.NewClass?.Name ?? _tableValues.OriginalClass}|");

            foreach (var tv in _tableValues)
            {
                sb.Append($"{tv.NewKey ?? tv.OriginalKey}:{tv.NewValue ?? tv.OriginalValue}|");
            }
            _clipboard.Value.Push(sb.ToString());
        }
        private void BtnPaste_Click(object? sender, RoutedEventArgs e)
        {
            _document.TryGetTarget(out var mapDocument);
            var strings = _clipboard.Value.GetPastedText(mapDocument);
            var content = strings.Split('|');
            if (content.Length > 0 && content[0].StartsWith("classname"))
            {
                var classname = content[0].Split(':')[1];

                var newClass = _gameData.Classes.FirstOrDefault(x => x.ClassType != ClassType.Base && (x.Name ?? "").ToLower() == classname) ?? new GameDataObject(classname, "", ClassType.Any);
                _tableValues.NewClass = newClass; string[] newContent = new string[content.Length - 2];

                var oldKeys = _tableValues.ToList();
                foreach (var item in oldKeys)
                {
                    _tableValues.Remove(item);
                }
                cmbClass.Text = classname;
                Array.Copy(content, 1, newContent, 0, content.Length - 2);
                foreach (var kv in newContent)
                {
                    var splitvalue = kv.Split(':');
                    var newKey = newClass.Properties.FirstOrDefault(x => (x.Name ?? "").ToLower() == splitvalue[0]);

                    // Brand new key, mark it as added and add it to the list.
                    if (newKey == null) newKey = new Property(splitvalue[0], VariableType.String);
                    var value = IClassInfoTab.GetDefaultOption(newKey);
                    _tableValues.Add(new TableValue(newKey, splitvalue[0], new[] { splitvalue[1] ?? "" }) { IsAdded = value != null ? true : false });
                }
                UpdateTable();
                _propertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasChanges)));
            }
        }
        public bool IsInContext(IContext context, List<IMapObject> objects)
        {
            return context.TryGet("ActiveDocument", out MapDocument _) &&
                   objects.Any(x => x.Data.GetOne<EntityData>() != null);
        }

        public async Task SetObjects(MapDocument document, List<IMapObject> objects)
        {
            _document = new WeakReference<MapDocument>(document);
            _gameData = null;
            if (document != null) _gameData = await document.Environment.GetGameData();
            if (_gameData == null) _gameData = new GameData();
            if (objects == null) objects = new List<IMapObject>();
            this.InvokeLater(() =>
            {
                UpdateObjects(objects);
            });
        }

        public IEnumerable<IOperation> GetChanges(MapDocument document, List<IMapObject> objects)
        {
            // Update the class if it has changed (this doesn't touch keyvalues)
            if (_tableValues.ClassChanged)
            {
                foreach (var o in objects)
                {
                    yield return new EditEntityDataName(o.ID, _tableValues.NewClass.Name);
                }
            }

            // Update the keyvalues if they have changed
            var values = new Dictionary<string, string>();
            foreach (var tv in _tableValues)
            {
                // Remove original key if it's changed
                if (tv.Key != tv.OriginalKey) values[tv.OriginalKey] = null;

                // Removed -> delete key, updated -> set key
                if (tv.IsRemoved) values[tv.Key] = null;
                else if (tv.IsAdded || tv.IsModified) values[tv.Key] = tv.Value;
            }

            // No changes - carry on
            if (values.Count == 0) yield break;

            // Only modify objects that already have entity data
            foreach (var obj in objects.Where(x => x.Data.GetOne<EntityData>() != null))
            {
                yield return new EditEntityDataProperties(obj.ID, values);
            }
        }

        private void UpdateObjects(List<IMapObject> objects)
        {
            if (_targetChanged)
            {
                List<Entity> cachedEntities = new List<Entity>();
                if (_document.TryGetTarget(out var document))
                {
                    Func<IMapObject, List<Entity>> GetObjects;
                    GetObjects = delegate (IMapObject parent)
                    {
                        List<Entity> retEntities = new List<Entity>();
                        if (parent is Entity entity) retEntities.Add(entity);
                        foreach (var item in parent.Hierarchy.OfType<Entity>())
                        {
                            retEntities.Add(item);
                        }

                        return retEntities;
                    };
                    cachedEntities = GetObjects(document.Map.Root).Distinct().ToList();
                }
                var newCachedEntities = cachedEntities.Where(x => x.EntityData.Properties.TryGetValue("targetname", out var targetName) && targetName == _newTarget).ToList();
                foreach (Entity obj in objects)
                {
                    foreach (var rel in obj.Relations.ToList())
                    {
                        if ((rel.Relation == Entity.EntityRelative.RelationType.TargetedByMain))
                        {
                            obj.Relations.Remove(rel);
                        }
                        var relatedEntity = rel.Entity.Relations.Find(x => x.Entity == obj);
                        if (relatedEntity != null)
                        {
                            rel.Entity.Relations.Remove(relatedEntity);
                        }
                        //&& rel.Entity.EntityData.Properties.TryGetValue("targetname", out var relativeTargetName) && relativeTargetName == obj.en)
                    }
                    if (!String.IsNullOrEmpty(_newTarget))
                        obj.Relations.AddRange(newCachedEntities.Select(x => new Entity.EntityRelative { Entity = x, Relation = Entity.EntityRelative.RelationType.TargetedByMain }));


                    //cachedEntities.ForEach(entity =>
                    //{
                    //	if (entity.EntityData.Properties.TryGetValue("target", out var target) && obj.EntityData.Properties.TryGetValue("targetname", out var targetname) && target == targetname)
                    //	{
                    //		entity.Relations.Add(new Entity.EntityRelative { Entity = obj, Relation = Entity.EntityRelative.RelationType.TargetsMain });
                    //	}
                    //});


                }
                // TODO: rework this
                if (!string.IsNullOrEmpty(_newTarget))
                    newCachedEntities = cachedEntities.Where(x => x.EntityData.Properties.TryGetValue("targetname", out var targetName) && targetName == _newTarget).ToList();
                else
                    newCachedEntities.Clear();
                newCachedEntities.ForEach(x => x.Relations.AddRange(objects.OfType<Entity>().Select(entit => new Entity.EntityRelative { Entity = entit, Relation = Entity.EntityRelative.RelationType.TargetsMain })));

                _newTarget = null;
                _targetChanged = false;
            }
            foreach (var obj in objects)
            {
                var skinId = 0;
                var bodyPart = 0;
                if (obj is Entity entity)
                {

                    if (entity.EntityData.Properties.TryGetValue("skin", out var skinString) && !String.IsNullOrEmpty(skinString))
                        skinId = int.Parse(skinString);
                    if (entity.EntityData.Properties.TryGetValue("body", out var body) && !String.IsNullOrEmpty(body))
                        bodyPart = int.Parse(body);
                    var em = obj.Data.GetOne<EntityModel>();
                    if (em != null)
                    {
                        em.Renderable.SkinId = skinId;
                        em.Renderable.BodyGroup = bodyPart;
                    }
                }


            }

            pnlSmartEdit.Children.Clear();

            // Update the keyvalues
            _tableValues = new ClassValues(_gameData, objects);

            var solidTypes = objects.FindAll(x => x is Entity && x.Hierarchy.HasChildren).Any();
            var pointTypes = objects.FindAll(x => x is Entity && !x.Hierarchy.HasChildren).Any();

            var gameDataClasses = _gameData.Classes
                .Where(x => x.ClassType != ClassType.Base)
                .Where(x => solidTypes || x.ClassType != ClassType.Solid)
                .Where(x => pointTypes || x.ClassType == ClassType.Solid)
                .OrderBy(x => x.Name, StringComparer.InvariantCultureIgnoreCase)
                .Select(x => x.Name)
                .OfType<object>()
                .ToArray();

            // Update the class list
            cmbClass.ItemsSource = gameDataClasses;

            var classes = _tableValues.OriginalClasses.ToHashSet();
            if (classes.Count == 0) cmbClass.Text = "";
            else if (classes.Count > 1) cmbClass.Text = MultipleClassesText + @" " + String.Join("; ", classes.Select(x => x.Name));
            else if (classes.Count == 1 && objects.Count == 1)
            {
                var entityClass = classes.First();
                cmbClass.Text = entityClass.Name;
                if (entityClass.ClassType == ClassType.Point)
                {
                    var location = objects.First().Data.GetOne<Origin>().Location.ToString().Trim('<', '>').Replace(",", "");
                    _tableValues.Add(new TableValue(new Property("Location", VariableType.Vector), "Location", new[] { location }));
                }
            }

            cmbClass.IsEnabled = !objects.Any(x => x is Root);

            UpdateTable();
        }

        /// <summary>
        /// When the list of table values has been altered, we need to update all the items in the table.
        /// </summary>
        private void UpdateTable()
        {
            var smartEdit = btnSmartEdit.IsChecked.HasValue && btnSmartEdit.IsChecked.Value;

            angAngles.IsEnabled = false;
            angAngles.Angle = 0;
            var rows = new List<TableRow>();
            foreach (var tv in _tableValues.OrderBy(x => x.IsAdded ? 1 : x.IsRemoved ? 2 : 0))
            {
                var row = new TableRow(tv);
                row.Refresh(smartEdit, lstKeyValues.Background);
                rows.Add(row);

                if (tv.Key == "angles")
                {
                    angAngles.IsEnabled = true;
                    angAngles.AnglePropertyString = tv.Value;
                }

            }
            lstKeyValues.ItemsSource = rows;
        }

        /// <summary>
        /// When only the properties of the table values have changed, we just need to update the display properties of the table.
        /// </summary>
        private void RefreshTable()
        {
            var smartEdit = btnSmartEdit.IsChecked.HasValue && btnSmartEdit.IsChecked.Value;

            foreach (var row in lstKeyValues.ItemsSource.OfType<TableRow>())
            {
                var tv = row.Data;
                row.Refresh(smartEdit, lstKeyValues.Background);

                if (tv.Key == "angles")
                {
                    angAngles.AnglePropertyString = tv.Value;
                }
            }
        }

        /// <summary>
        /// A keyvalue record has been selected, need to show the value editor
        /// </summary>
        private void SelectedPropertyChanged(object sender, EventArgs e)
        {
            var sel = lstKeyValues.SelectedItems.OfType<TableRow>().FirstOrDefault();
            var tv = sel?.Data;

            if (_currentEditor != null)
            {
                _currentEditor.NameChanged -= NameChanged;
                _currentEditor.ValueChanged -= ValueChanged;
                _currentEditor = null;
            }

            txtHelp.Text = "";
            pnlSmartEdit.Children.Clear();

            if (tv != null)
            {
                var prop = btnSmartEdit.IsChecked.HasValue && btnSmartEdit.IsChecked.Value ? tv.GameDataProperty : null;
                var type = prop?.VariableType ?? VariableType.Void;
                type = type is VariableType.Sprite ? _tableValues.OriginalClass == "env_sprite" ? type : VariableType.Studio : type;
                _currentEditor = _smartEditControls
                                     .Select(x => x.Value)
                                     .OrderBy(x => x.PriorityHint)
                                     .FirstOrDefault(x => x.SupportsType(type)) ?? _defaultControl;

                _document.TryGetTarget(out MapDocument doc);
                _currentEditor.SetProperty(doc, tv.OriginalKey, tv.NewKey, tv.Value, prop);
                pnlSmartEdit.Children.Add((_currentEditor as IAvaloniaObjectPropertyEditor).Control);

                _currentEditor.NameChanged += NameChanged;
                _currentEditor.ValueChanged += ValueChanged;

                if (prop != null && !String.IsNullOrWhiteSpace(prop.Description))
                {
                    txtHelp.Text = prop.Description.Trim();
                }
            }
        }

        /// <summary>
        /// User has changed the key of the selected property
        /// </summary>
        private void NameChanged(object sender, string key)
        {
            var sel = lstKeyValues.SelectedItems.OfType<TableRow>().FirstOrDefault();
            var tv = sel?.Data;
            if (tv == null) return;

            tv.NewKey = key;

            // The key of this item has changed, we need to update the gamedata as well
            tv.GameDataProperty = _tableValues.OriginalClasses.SelectMany(x => x.Properties)
                                      .FirstOrDefault(x => String.Equals(x.Name, key, StringComparison.InvariantCultureIgnoreCase))
                                  ?? new Property(key, VariableType.String);

            RefreshTable();
            _propertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasChanges)));
        }
        /// <summary>
        /// User has changed the value of the selected property
        /// </summary>
        private void ValueChanged(object sender, string value)
        {
            var sel = lstKeyValues.SelectedItems.OfType<TableRow>().FirstOrDefault();
            var tv = sel?.Data;
            if (tv == null) return;
            if (tv.Key == "target")
            {
                _newTarget = value;
                _targetChanged = true;
            }
            tv.NewValue = value;
            RefreshTable();
            _propertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasChanges)));
            if (tv.GameDataProperty.VariableType == VariableType.Studio || tv.GameDataProperty.VariableType == VariableType.Sprite) tv.IsAdded = false;
        }

        /// <summary>
        /// User has changed the angles via the circle widget
        /// </summary>
        private void SetAngleValue(object sender, EventArgs e)
        {
            var angles = _tableValues.FirstOrDefault(x => x.Key == "angles");
            if (angles == null) return;

            var ps = angAngles.AnglePropertyString;
            if (ps == angles.NewValue) return;

            angles.NewValue = ps;

            RefreshTable();
            _propertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasChanges)));
        }

        /// <summary>
        /// User has modified the class name, recalculate the keyvalues table.
        /// </summary>
        private void ClassChanged(object? sender, RoutedEventArgs e)
        {
            var txt = (cmbClass.Text ?? "").ToLower();
            ChangeClass(txt);
        }
        private void ChangeClass(string txt)
        {
            if (_tableValues.NewClass == null && string.Equals(txt, _tableValues.OriginalClass.ToLower(), StringComparison.InvariantCultureIgnoreCase)) return;

            var newClass = _gameData.Classes.FirstOrDefault(x => x.ClassType != ClassType.Base && (x.Name ?? "").ToLower() == txt) ?? new GameDataObject(txt, "", ClassType.Any);
            if (!txt.StartsWith(MultipleClassesText))
                _tableValues.NewClass = newClass;

            var keys = _tableValues.Select(x => x.NewKey.ToLower()).Union(newClass.Properties.Select(x => (x.Name ?? "").ToLower())).ToList();
            foreach (var key in keys)
            {
                // Never include spawnflags
                if (key == "spawnflags") continue;

                var origKey = _tableValues.FirstOrDefault(x => x.NewKey.ToLower() == key);
                var newKey = newClass.Properties.FirstOrDefault(x => (x.Name ?? "").ToLower() == key);
                // This should be fixed. Temporary code
                var classes = _tableValues.OriginalClasses;
                if (classes.Count > 1)
                {
                    if (classes.Select(x => x.Properties.Find(y => y.Name == origKey.OriginalKey)).Count(x => x != null) == classes.Count)
                    {
                        origKey.IsRemoved = false;

                    }
                    else
                    {
                        _tableValues.Remove(origKey);
                    }
                }
                else
                {
                    if (origKey != null && newKey != null)
                    {
                        // Key was present originally, so if it's marked as removed we should undo that.
                        origKey.IsRemoved = false;
                    }
                    else if (origKey != null)
                    {
                        // Key was present but isn't anymore. If it's a new key, remove it entirely, otherwise, mark it as removed.
                        if (origKey.IsAdded) _tableValues.Remove(origKey);
                        else origKey.IsRemoved = true;
                    }
                    else if (newKey != null)
                    {
                        // Brand new key, mark it as added and add it to the list.
                        var value = IClassInfoTab.GetDefaultOption(newKey);

                        _tableValues.Add(new TableValue(newKey, key, new[] { value }) { IsAdded = value != null ? true : false });
                    }
                }
            }

            UpdateTable();
            _propertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasChanges)));
        }

        /// <summary>
        /// User has toggled smart edit, update the table and the current value editor
        /// </summary>
        private void SmartEditToggled(object sender, RoutedEventArgs e)
        {
            RefreshTable();
            SelectedPropertyChanged(this, e);
        }

        /// <summary>
        /// User clicks the button to add a new key
        /// </summary>
        private void AddKeyClicked(object sender, RoutedEventArgs e)
        {
            // Add a new key with an automatically created name
            var key = "new";
            var tv = new TableValue(new Property(key, VariableType.String), key, new string[0])
            {
                IsAdded = true,
                NewValue = ""
            };
            _tableValues.Add(tv);

            UpdateTable();
            _propertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasChanges)));

            // Select the new key
            var sel = (lstKeyValues.ItemsSource as IEnumerable<TableRow>)?.FirstOrDefault(x => x.Data == tv);
            if (sel != null)
            {
                lstKeyValues.SelectedItem = sel;
                lstKeyValues.ScrollIntoView(sel, null);
            }
        }

        /// <summary>
        /// User clicks the button to remove the current key
        /// </summary>
        private void DeleteKeyClicked(object sender, RoutedEventArgs e)
        {
            var sel = lstKeyValues.SelectedItems.OfType<TableRow>().FirstOrDefault();
            var tv = sel?.Data;
            if (tv == null) return;

            if (tv.IsAdded) _tableValues.Remove(tv);
            else tv.IsRemoved = true;

            UpdateTable();
            _propertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasChanges)));
        }

        /// <summary>
        /// Stores the state of the selection before and after modifications have been made
        /// </summary>
        private class ClassValues : List<TableValue>
        {
            public List<GameDataObject> OriginalClasses { get; }
            public GameDataObject NewClass { get; set; }

            public string OriginalClass => String.Join(", ", OriginalClasses.Select(x => x.Name));
            public bool ClassChanged => NewClass != null && !string.Equals(NewClass.Name, OriginalClass, StringComparison.InvariantCultureIgnoreCase);

            public ClassValues()
            {
                OriginalClasses = new List<GameDataObject>();
                NewClass = null;
            }

            public ClassValues(GameData gameData, List<IMapObject> objects)
            {
                var datas = objects.Select(x => x.Data.GetOne<EntityData>()).Where(x => x != null).ToList();

                var gameDataClasses = gameData.Classes
                    .Where(x => x.ClassType != ClassType.Base)
                    .GroupBy(x => (x.Name ?? "").ToLower())
                    .ToDictionary(x => x.Key, x => x.First());

                // Gather information about the classes of the selection
                OriginalClasses = new List<GameDataObject>();
                NewClass = null;

                foreach (var d in datas)
                {
                    // For unknown classes, create a dummy object to represent them
                    var n = (d.Name ?? "").ToLower();
                    var cls = gameDataClasses.ContainsKey(n) ? gameDataClasses[n] : new GameDataObject(n, "", ClassType.Any);
                    OriginalClasses.Add(cls);
                }

                var keys = OriginalClasses.SelectMany(x => x.Properties)
                    .Select(x => (x.Name ?? ""))
                    .Union(datas.SelectMany(x => x.Properties.Keys))
                    .ToList();
                foreach (var key in keys)
                {
                    // Spawnflags are handled by the flags tab
                    if (key == "spawnflags") continue;

                    // Get the (first) property for this key
                    var prop = OriginalClasses.SelectMany(x => x.Properties).FirstOrDefault(x => String.Equals(x.Name, key, StringComparison.InvariantCultureIgnoreCase))
                               ?? new Property(key, VariableType.String);
                    var val = new TableValue(prop, key, datas.Select(x => x.Get<string>(key, prop.DefaultValue)));
                    Add(val);
                }
            }
        }

        private class TableRow : INotifyPropertyChanged
        {
            private string _key;
            private string _value;
            private IBrush _background;

            public TableValue Data { get; }
            public string Key
            {
                get => _key;
                private set
                {
                    if (_key == value) return;
                    _key = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Key)));
                }
            }

            public string Value
            {
                get => _value;
                private set
                {
                    if (_value == value) return;
                    _value = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
                }
            }

            public IBrush Background
            {
                get => _background;
                private set
                {
                    if (Equals(_background, value)) return;
                    _background = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Background)));
                }
            }

            public event PropertyChangedEventHandler PropertyChanged;

            public TableRow(TableValue data)
            {
                Data = data;
            }

            public void Refresh(bool smartEdit, IBrush defaultBackground)
            {
                var key = smartEdit ? Data.DisplayText : Data.Key;
                var value = smartEdit ? Data.DisplayValue : Data.Value;

                if (Data.IsAdded) key += " [+]";
                else if (Data.IsRemoved) key += " [-]";
                else if (Data.IsModified) key += " [*]";

                Key = key;
                Value = value;
                Background = Data.Colour == Color.Transparent ? defaultBackground : Data.Colour.ToBrush();
            }
        }

        /// <summary>
        /// An individual value in the keyvalues table. May represent multiple values.
        /// </summary>
        private class TableValue
        {
            public Property GameDataProperty { get; set; }

            public string OriginalKey { get; }
            public string NewKey { get; set; }
            public string Key => NewKey ?? OriginalKey;

            public List<string> OriginalValues { get; }
            public string NewValue { get; set; }

            public bool IsModified => NewValue != null && !String.Equals(OriginalValue, NewValue)
                                   || NewKey != null && !String.Equals(OriginalKey, NewKey);

            public bool IsAdded { get; set; }
            public bool IsRemoved { get; set; }

            public string Value => NewValue ?? OriginalValue;
            public string OriginalValue => String.Join(", ", OriginalValues.Where(x => !String.IsNullOrWhiteSpace(x)).Distinct());

            public string DisplayText => GameDataProperty?.DisplayText() ?? NewKey;

            public string DisplayValue => GetDisplayValue();

            public string GetDisplayValue()
            {
                if (String.IsNullOrWhiteSpace(Value) && GameDataProperty?.VariableType != VariableType.Choices)
                {
                    return GameDataProperty?.DefaultValue;
                }
                else
                {
                    return GameDataProperty?.Options.FirstOrDefault(x => x.Key == Value)?.Description ?? Value;
                }
            }

            public Color Colour
            {
                get
                {
                    if (IsAdded) return Color.LightBlue;
                    if (IsRemoved) return Color.LightPink;
                    if (IsModified) return Color.LightGreen;
                    return Color.Transparent;
                }
            }

            public TableValue(Property gameDataProperty, string key, IEnumerable<string> values)
            {
                GameDataProperty = gameDataProperty;
                OriginalKey = key;
                NewKey = key;
                OriginalValues = values.ToList();
                IsAdded = IsRemoved = false;
            }
        }

        private void btnCopy_Click(object? sender, RoutedEventArgs e)
        {
        }
    }
}
