using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LogicAndTrick.Oy;
using Sledge.BspEditor.Documents;
using Sledge.BspEditor.Modification;
using Sledge.BspEditor.Modification.Operations;
using Sledge.BspEditor.Modification.Operations.Data;
using Sledge.BspEditor.Primitives;
using Sledge.BspEditor.Primitives.MapData;
using Sledge.BspEditor.Primitives.MapObjectData;
using Sledge.BspEditor.Primitives.MapObjects;
using Sledge.BspEditor.Tools.Texture;
using Sledge.Common.Shell.Commands;
using Sledge.Common.Shell.Components;
using Sledge.Common.Shell.Context;
using Sledge.Common.Shell.Documents;
using Sledge.Common.Translations;
using Sledge.DataStructures.Geometric;
using Sledge.Shell;
using UI.Shell;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Reactive.Linq;
using System.Threading.Tasks;

namespace UI.BspEditor.Tools.Texture;

/// <summary>
/// This dialog is linked directly to the texture tool's context and provides useful operations for editing textures.
/// </summary>
[Export(typeof(IDialog))]
[AutoTranslate]
public partial class TextureApplicationForm : Window, IDialog, IManualTranslate
{
    // We want to use the shell for the parent
    [Import("Shell", typeof(Window))] private Lazy<Window> _shell;

    private readonly List<string> _recentTextures = new();

    // Event stopper to make sure we don't fire change events recursively
    private bool _freeze;

    // The current values of the texture property controls
    private readonly CurrentTextureProperties _currentTextureProperties;

    private WeakReference<MapDocument> _document = new(null);

    private event EventHandler DebouncedPropertiesChanged;
    private IDisposable _saveChanges;

    private TextureListPanel SelectedTexturesList;
    private TextureListPanel RecentTexturesList;
    public bool Visible { get; private set; }

    public MapDocument Document
    {
        get => _document.TryGetTarget(out var d) ? d : null;
        set
        {
            _document = new WeakReference<MapDocument>(value);
            const int precision = 4; // todo post-beta: environment-specific texture values precision
            this.InvokeLater(() =>
            {
                ScaleXValue.FormatString = ScaleYValue.FormatString = $"F{precision}";
            });
        }
    }

    public string LeftClick { get; set; } = "Left click";
    public string RightClick { get; set; } = "Right click";

    public string ActionLift { get; set; } = "Lift";
    public string ActionSelect { get; set; } = "Select";

    public string ActionApply { get; set; } = "Apply";
    public string ActionValues { get; set; } = "Values";
    public string ActionAxis { get; set; } = "Axis";
    public string ActionAlignToView { get; set; } = "Align to view";

    public TextureApplicationForm()
    {
        _freeze = true;

        InitializeComponent();
        InitialiseTextureLists();
        WireControlEvents();
        PopulateClickActionMenus();

        SelectedTexturesList.HighlightedTexturesChanged += TextureListHighlightedTexturesChanged;
        RecentTexturesList.HighlightedTexturesChanged += TextureListHighlightedTexturesChanged;

        _freeze = false;

        _currentTextureProperties = new CurrentTextureProperties();

        Oy.Subscribe<IDocument>("Document:Activated", SetDocument);
        Oy.Subscribe<Change>("MapDocument:Changed", DocumentChanged);
        Oy.Subscribe<object>("TextureTool:SelectionChanged", async _ => await FaceSelectionChanged());

        // Throttle property changes so they only apply after 500 ms, this should keep the undo stack clear
        _saveChanges = Observable.FromEventPattern(x => DebouncedPropertiesChanged += x, x => DebouncedPropertiesChanged -= x)
            .Throttle(TimeSpan.FromMilliseconds(500))
            .Subscribe(_ => ApplyPropertyChanges(false));
    }

    private void WireControlEvents()
    {
        ScaleXValue.ValueChanged += ScaleXValueChanged;
        ScaleYValue.ValueChanged += ScaleYValueChanged;
        ShiftXValue.ValueChanged += ShiftXValueChanged;
        ShiftYValue.ValueChanged += ShiftYValueChanged;
        RotationValue.ValueChanged += RotationValueChanged;
        LightmapValue.ValueChanged += LightmapValueChanged;

        BrowseButton.Click += BrowseButtonClicked;
        ReplaceButton.Click += ReplaceButtonClicked;
        ApplyButton.Click += ApplyButtonClicked;
        ResetButton.Click += ResetButton_Click;
        SmoothingGroupsButton.Click += SmoothingGroupsButtonClicked;
        apply_null.Click += apply_null_Click;

        AlignToWorldCheckbox.Click += AlignToWorldClicked;
        AlignToFaceCheckbox.Click += AlignToFaceClicked;

        JustifyTopButton.Click += JustifyTopClicked;
        JustifyLeftButton.Click += JustifyLeftClicked;
        JustifyCenterButton.Click += JustifyCenterClicked;
        JustifyRightButton.Click += JustifyRightClicked;
        JustifyBottomButton.Click += JustifyBottomClicked;
        JustifyFitButton.Click += JustifyFitClicked;
        RRightButton.Click += RRightButton_Click;
        RLeftButton.Click += RLeftButton_Click;

        TreatAsOneCheckbox.IsCheckedChanged += TreatAsOneCheckboxToggled;
        HideMaskCheckbox.IsCheckedChanged += HideMaskCheckboxToggled;
        RecentFilterTextbox.TextChanged += RecentFilterTextChanged;
    }

    private void PopulateClickActionMenus()
    {
        LeftClickActionButton.Content = $"{LeftClick}: {ActionLift}+{ActionSelect}";
        if (LeftClickActionButton.Flyout is MenuFlyout leftMenu)
        {
            leftMenu.Items.Clear();
            leftMenu.Items.Add(CreateActionMenuItem($"{ActionLift}+{ActionSelect}", ClickAction.Lift | ClickAction.Select, SetLeftClickAction));
            leftMenu.Items.Add(CreateActionMenuItem(ActionLift, ClickAction.Lift, SetLeftClickAction));
            leftMenu.Items.Add(CreateActionMenuItem(ActionSelect, ClickAction.Select, SetLeftClickAction));
        }

        RightClickActionButton.Content = $"{RightClick}: {ActionApply}+{ActionValues}";
        if (RightClickActionButton.Flyout is MenuFlyout rightMenu)
        {
            rightMenu.Items.Clear();
            rightMenu.Items.Add(CreateActionMenuItem(ActionApply, ClickAction.Apply, SetRightClickAction));
            rightMenu.Items.Add(CreateActionMenuItem($"{ActionApply}+{ActionValues}", ClickAction.Apply | ClickAction.Values, SetRightClickAction));
            rightMenu.Items.Add(CreateActionMenuItem($"{ActionApply}+{ActionValues}+{ActionAxis}", ClickAction.Apply | ClickAction.AlignToSample, SetRightClickAction));
            rightMenu.Items.Add(CreateActionMenuItem(ActionAlignToView, ClickAction.AlignToView, SetRightClickAction));
        }
    }

    private static MenuItem CreateActionMenuItem(string header, ClickAction action, EventHandler<RoutedEventArgs> handler)
    {
        var item = new MenuItem { Header = header, Tag = action };
        item.Click += handler;
        return item;
    }

    public void Translate(ITranslationStringProvider strings)
    {
        var prefix = GetType().FullName;
        this.InvokeLater(() =>
        {
            Title = strings.GetString(prefix, "Title") ?? Title;

            ScaleLabel.Text = strings.GetString(prefix, "Scale") ?? ScaleLabel.Text;
            ShiftLabel.Text = strings.GetString(prefix, "Shift") ?? ShiftLabel.Text;

            BrowseButton.Content = strings.GetString(prefix, "Browse") ?? BrowseButton.Content;
            ReplaceButton.Content = strings.GetString(prefix, "Replace") ?? ReplaceButton.Content;
            ApplyButton.Content = strings.GetString(prefix, "Apply") ?? ApplyButton.Content;

            RotationLabel.Text = strings.GetString(prefix, "Rotation") ?? RotationLabel.Text;
            LightmapLabel.Text = strings.GetString(prefix, "Lightmap") ?? LightmapLabel.Text;
            SmoothingGroupsButton.Content = strings.GetString(prefix, "SmoothingGroups") ?? SmoothingGroupsButton.Content;

            AlignGroup.Header = strings.GetString(prefix, "Align") ?? AlignGroup.Header;
            AlignToWorldCheckbox.Content = strings.GetString(prefix, "World") ?? AlignToWorldCheckbox.Content;
            AlignToFaceCheckbox.Content = strings.GetString(prefix, "Face") ?? AlignToFaceCheckbox.Content;

            JustifyGroup.Header = strings.GetString(prefix, "Justify") ?? JustifyGroup.Header;
            JustifyFitButton.Content = strings.GetString(prefix, "Fit") ?? JustifyFitButton.Content;
            TreatAsOneCheckbox.Content = strings.GetString(prefix, "TreatAsOne") ?? TreatAsOneCheckbox.Content;

            HideMaskCheckbox.Content = strings.GetString(prefix, "HideMask") ?? HideMaskCheckbox.Content;
            FilterRecentLabel.Text = strings.GetString(prefix, "FilterRecent") ?? FilterRecentLabel.Text;

            LeftClick = strings.GetString(prefix, "LeftClick") ?? LeftClick;
            RightClick = strings.GetString(prefix, "RightClick") ?? RightClick;
            ActionLift = strings.GetString(prefix, "ActionLift") ?? ActionLift;
            ActionSelect = strings.GetString(prefix, "ActionSelect") ?? ActionSelect;
            ActionApply = strings.GetString(prefix, "ActionApply") ?? ActionApply;
            ActionValues = strings.GetString(prefix, "ActionValues") ?? ActionValues;
            ActionAxis = strings.GetString(prefix, "ActionAxis") ?? ActionAxis;
            ActionAlignToView = strings.GetString(prefix, "ActionAlignToView") ?? ActionAlignToView;

            PopulateClickActionMenus();
        });
    }

    private void SetLeftClickAction(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item || item.Tag is not ClickAction action) return;

        LeftClickActionButton.Content = $"{LeftClick}: {item.Header}";
        Oy.Publish("BspEditor:TextureTool:SetLeftClickAction", action);
    }

    private void SetRightClickAction(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item || item.Tag is not ClickAction action) return;

        RightClickActionButton.Content = $"{RightClick}: {item.Header}";
        Oy.Publish("BspEditor:TextureTool:SetRightClickAction", action);
    }

    private void InitialiseTextureLists()
    {
        RecentTexturesList = new TextureListPanel
        {
            AllowMultipleHighlighting = false,
            AllowHighlighting = true,
            EnableDrag = false,
            ImageSize = 64
        };

        SelectedTexturesList = new TextureListPanel
        {
            AllowMultipleHighlighting = false,
            AllowHighlighting = true,
            EnableDrag = false,
            ImageSize = 64
        };

        RecentTexturesList.TextureSelected += TexturesListTextureSelected;
        SelectedTexturesList.TextureSelected += TexturesListTextureSelected;

        RecentTextureListPanel.Children.Add(RecentTexturesList);
        SelectedTextureListPanel.Children.Add(SelectedTexturesList);
    }

    private async Task SetDocument(IDocument doc)
    {
        var md = doc as MapDocument;
        Document = md;
        if (md != null)
        {
            var tc = await md.Environment.GetTextureCollection();
            SelectedTexturesList.Collection = tc;
            RecentTexturesList.Collection = tc;
            this.InvokeLater(() =>
            {
                lightmapGrp.IsVisible = md.Capabilities.Contains(TextureTool.TextureToolLightmapCapable);
            });
        }
        else
        {
            SelectedTexturesList.Collection = null;
            RecentTexturesList.Collection = null;
        }
    }

    private async Task DocumentChanged(Change change)
    {
        if (_document.TryGetTarget(out var t) && change.Document == t)
        {
            if (change.HasDataChanges && change.AffectedData.Any(x => x is ActiveTexture))
            {
                var at = t.Map.Data.GetOne<ActiveTexture>()?.Name;
                ActiveTextureChanged(at);
            }
            else if (change.HasObjectChanges && change.Updated.Intersect(GetFaceSelection().GetSelectedParents()).Any())
            {
                await FaceSelectionChanged();
            }
        }
    }

    public bool IsInContext(IContext context)
    {
        return context.TryGet("ActiveTool", out TextureTool _);
    }

    public void SetVisible(IContext context, bool visible)
    {
        this.InvokeLater(() =>
        {
            if (Visible == visible) return;
            Visible = visible;
            if (visible)
            {
                if (_shell?.Value != null) Show(_shell.Value);
                else Show();
                _shell?.Value?.Focus();
            }
            else
            {
                Hide();
            }
        });
    }

    private string GetFirstSelectedTexture()
    {
        return RecentTexturesList
            .GetHighlightedTextures()
            .Union(SelectedTexturesList.GetHighlightedTextures())
            .FirstOrDefault();
    }

    private IEnumerable<string> GetSelectedTextures()
    {
        return RecentTexturesList
            .GetHighlightedTextures()
            .Union(SelectedTexturesList.GetHighlightedTextures());
    }

    public FaceSelection GetFaceSelection()
    {
        var doc = Document;
        if (doc == null) return new FaceSelection();

        var fs = doc.Map.Data.GetOne<FaceSelection>();
        if (fs == null)
        {
            fs = new FaceSelection();
            doc.Map.Data.Add(fs);
        }
        return fs;
    }

    private async void TextureListHighlightedTexturesChanged(object sender, IEnumerable<string> sel)
    {
        if (_freeze) return;

        _freeze = true;

        var selection = sel.ToList();
        var item = selection.FirstOrDefault();

        if (selection.Any())
        {
            if (sender == SelectedTexturesList) RecentTexturesList.SetHighlightedTextures(Array.Empty<string>());
            if (sender == RecentTexturesList) SelectedTexturesList.SetHighlightedTextures(Array.Empty<string>());
        }
        else
        {
            item = RecentTexturesList
                .GetHighlightedTextures()
                .Union(SelectedTexturesList.GetHighlightedTextures())
                .FirstOrDefault();
        }

        var label = "";
        var d = Document;
        if (item != null && d != null)
        {
            var tex = await d.Environment.GetTextureCollection();
            var ti = await tex.GetTextureItem(item);
            if (ti != null)
            {
                label = $"{ti.WadName}/{ti.Name} ({ti.Width} x {ti.Height})";
            }

            var at = new ActiveTexture { Name = item };
            await MapDocumentOperation.Perform(d, new TrivialOperation(x => x.Map.Data.Replace(at), x => x.Update(at)));
        }

        this.InvokeLater(() =>
        {
            TextureDetailsLabel.Text = label;
        });

        _freeze = false;
    }

    private void UpdateRecentTextureList()
    {
        this.InvokeLater(() =>
        {
            var filter = (RecentFilterTextbox.Text ?? string.Empty).ToLower();
            RecentTexturesList.SetTextureList(_recentTextures.Where(x => x.ToLower().Contains(filter)));
        });
    }

    private void ActiveTextureChanged(string item)
    {
        if (_freeze) return;

        if (item == null)
        {
            SelectedTexturesList.SetHighlightedTextures(Array.Empty<string>());
            return;
        }

        _recentTextures.Remove(item);
        _recentTextures.Insert(0, item);
        if (_recentTextures.Count > 10) _recentTextures.RemoveRange(10, _recentTextures.Count - 10);
        UpdateRecentTextureList();

        // If the texture is in the list of selected faces, select the texture in that list
        var sl = SelectedTexturesList.GetTextureList();
        if (sl.Any(x => string.Equals(x, item, StringComparison.InvariantCultureIgnoreCase)))
        {
            SelectedTexturesList.SetHighlightedTextures(new[] { item });
            SelectedTexturesList.ScrollToTexture(item);
        }
        else if (RecentTexturesList.GetTextureList().Contains(item))
        {
            // Otherwise, select the texture in the recent list
            RecentTexturesList.SetHighlightedTextures(new[] { item });
            RecentTexturesList.ScrollToTexture(item);
        }
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        Focus();
        base.OnPointerEntered(e);
    }

    private async Task FaceSelectionChanged()
    {
        // The list of selected faces has changed - update the texture properties to match the selection
        _freeze = true;

        var faces = GetFaceSelection();
        _currentTextureProperties.Reset(faces);

        var textures = new List<string>();
        foreach (var face in faces)
        {
            var name = face.Texture.Name;
            if (textures.Any(x => string.Equals(x, name, StringComparison.InvariantCultureIgnoreCase))) continue;
            textures.Add(name);
        }

        var labelText = "";
        var d = Document;
        if (textures.Any() && d != null)
        {
            var t = textures[0];
            var tc = await d.Environment.GetTextureCollection();
            var ti = await tc.GetTextureItem(t);
            labelText = ti == null ? $"{t}" : $"{ti.Name} ({ti.Width} x {ti.Height})";
        }

        this.InvokeLater(() =>
        {
            ScaleXValue.Value = (decimal)_currentTextureProperties.XScale;
            ScaleYValue.Value = (decimal)_currentTextureProperties.YScale;
            ShiftXValue.Value = (decimal)_currentTextureProperties.XShift;
            ShiftYValue.Value = (decimal)_currentTextureProperties.YShift;
            RotationValue.Value = (decimal)_currentTextureProperties.Rotation;
            LightmapValue.Value = (decimal)(_currentTextureProperties.LightmapScale ?? 1);

            if (_currentTextureProperties.DifferentXScaleValues) ScaleXValue.Text = "";
            if (_currentTextureProperties.DifferentYScaleValues) ScaleYValue.Text = "";
            if (_currentTextureProperties.DifferentXShiftValues) ShiftXValue.Text = "";
            if (_currentTextureProperties.DifferentYShiftValues) ShiftYValue.Text = "";
            if (_currentTextureProperties.DifferentRotationValues) RotationValue.Text = "";

            if (_currentTextureProperties.AllAlignedToFace) AlignToFaceCheckbox.IsChecked = true;
            else if (_currentTextureProperties.NoneAlignedToFace) AlignToFaceCheckbox.IsChecked = false;
            else AlignToFaceCheckbox.IsChecked = null;

            if (_currentTextureProperties.AllAlignedToWorld) AlignToWorldCheckbox.IsChecked = true;
            else if (_currentTextureProperties.NoneAlignedToWorld) AlignToWorldCheckbox.IsChecked = false;
            else AlignToWorldCheckbox.IsChecked = null;

            TextureDetailsLabel.Text = labelText;
            SelectedTexturesList.SetTextureList(textures);
            SelectedTexturesList.SetHighlightedTextures(textures);
            RecentTexturesList.SetHighlightedTextures(Array.Empty<string>());
            HideMaskCheckbox.IsChecked = Document?.Map.Data.GetOne<HideFaceMask>()?.Hidden == true;

            _freeze = false;
        });
    }

    private void PropertiesChanged()
    {
        if (_freeze) return;

        if (!_currentTextureProperties.DifferentXScaleValues) _currentTextureProperties.XScale = (float)(ScaleXValue.Value ?? 1);
        if (!_currentTextureProperties.DifferentYScaleValues) _currentTextureProperties.YScale = (float)(ScaleYValue.Value ?? 1);
        if (!_currentTextureProperties.DifferentXShiftValues) _currentTextureProperties.XShift = (float)(ShiftXValue.Value ?? 0);
        if (!_currentTextureProperties.DifferentYShiftValues) _currentTextureProperties.YShift = (float)(ShiftYValue.Value ?? 0);
        if (!_currentTextureProperties.DifferentRotationValues) _currentTextureProperties.Rotation = (float)(RotationValue.Value ?? 0);
        if (!_currentTextureProperties.DifferentLightmapValues) _currentTextureProperties.LightmapScale = (float)(LightmapValue.Value ?? 1);

        ApplyPropertyChanges(true);
        DebouncedPropertiesChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyFaceValues(Face target)
    {
        if (!_currentTextureProperties.DifferentXScaleValues) target.Texture.XScale = _currentTextureProperties.XScale;
        if (!_currentTextureProperties.DifferentXShiftValues) target.Texture.XShift = _currentTextureProperties.XShift;
        if (!_currentTextureProperties.DifferentYScaleValues) target.Texture.YScale = _currentTextureProperties.YScale;
        if (!_currentTextureProperties.DifferentYShiftValues) target.Texture.YShift = _currentTextureProperties.YShift;
        if (!_currentTextureProperties.DifferentRotationValues) target.Texture.SetRotation(_currentTextureProperties.Rotation);
        if (!_currentTextureProperties.DifferentLightmapValues) target.Texture.LightmapScale = _currentTextureProperties.LightmapScale;
    }

    private Dictionary<Face, Sledge.BspEditor.Primitives.Texture> _memoTextures;

    private async void ApplyPropertyChanges(bool trivial)
    {
        var doc = Document;
        if (doc == null) return;

        var edit = new Transaction();
        var sel = GetFaceSelection();

        if (trivial)
        {
            // Remember the state before the last change
            _memoTextures ??= sel.ToDictionary(x => x, x => x.Texture.Clone());

            // Aggregate changes so they don't spam the undo stack
            edit.Add(new TrivialOperation(
                _ =>
                {
                    foreach (var it in sel.GetSelectedFaces())
                    {
                        ApplyFaceValues(it.Value);
                    }
                },
                x =>
                {
                    foreach (var p in sel.GetSelectedParents())
                    {
                        x.Update(p);
                    }
                }
            ));
        }
        else
        {
            foreach (var it in sel.GetSelectedFaces())
            {
                // Restore the last committed values
                if (_memoTextures != null && _memoTextures.TryGetValue(it.Value, out var k))
                {
                    it.Value.Texture.Unclone(k);
                }

                var clone = (Face)it.Value.Clone();
                ApplyFaceValues(clone);

                edit.Add(new RemoveMapObjectData(it.Key.ID, it.Value));
                edit.Add(new AddMapObjectData(it.Key.ID, clone));
            }

            // Reset the memory
            _memoTextures = null;
        }

        await MapDocumentOperation.Perform(doc, edit);
    }

    private async void ApplyButtonClicked(object sender, RoutedEventArgs e)
    {
        var item = GetFirstSelectedTexture();
        await ApplyTexture(item);
    }

    private async Task ApplyChanges(Func<IMapObject, Face, Task<bool>> apply)
    {
        var doc = Document;
        if (doc == null) return;

        var sel = GetFaceSelection();
        var edit = new Transaction();
        var found = false;

        foreach (var it in sel.GetSelectedFaces())
        {
            var clone = (Face)it.Value.Clone();
            var result = await apply(it.Key, clone);
            if (!result) continue;

            found = true;

            edit.Add(new RemoveMapObjectData(it.Key.ID, it.Value));
            edit.Add(new AddMapObjectData(it.Key.ID, clone));
        }

        if (found)
        {
            await MapDocumentOperation.Perform(doc, edit);
            await FaceSelectionChanged();
        }
    }

    private async Task ApplyTexture(string item)
    {
        if (string.IsNullOrWhiteSpace(item)) return;

        await ApplyChanges((_, f) =>
        {
            f.Texture.Name = item;
            ApplyFaceValues(f);
            return Task.FromResult(true);
        });
    }

    private void ScaleXValueChanged(object sender, NumericUpDownValueChangedEventArgs e)
    {
        if (_freeze) return;
        _currentTextureProperties.DifferentXScaleValues = false;
        PropertiesChanged();
    }

    private void ScaleYValueChanged(object sender, NumericUpDownValueChangedEventArgs e)
    {
        if (_freeze) return;
        _currentTextureProperties.DifferentYScaleValues = false;
        PropertiesChanged();
    }

    private void ShiftXValueChanged(object sender, NumericUpDownValueChangedEventArgs e)
    {
        if (_freeze) return;
        _currentTextureProperties.DifferentXShiftValues = false;
        PropertiesChanged();
    }

    private void ShiftYValueChanged(object sender, NumericUpDownValueChangedEventArgs e)
    {
        if (_freeze) return;
        _currentTextureProperties.DifferentYShiftValues = false;
        PropertiesChanged();
    }

    private void RotationValueChanged(object sender, NumericUpDownValueChangedEventArgs e)
    {
        if (_freeze) return;
        _currentTextureProperties.DifferentRotationValues = false;
        PropertiesChanged();
    }

    private void LightmapValueChanged(object sender, NumericUpDownValueChangedEventArgs e)
    {
        if (_freeze) return;
        _currentTextureProperties.DifferentLightmapValues = false;
        PropertiesChanged();
    }

    private async void JustifyTopClicked(object sender, RoutedEventArgs e)
    {
        await Justify(BoxAlignMode.Top, false);
    }

    private async Task Justify(BoxAlignMode mode, bool fit)
    {
        var doc = Document;
        if (doc == null) return;

        var sel = GetFaceSelection();
        if (sel.IsEmpty) return;

        Cloud cloud = null;
        if (ShouldTreatAsOne()) cloud = new Cloud(sel.GetSelectedFaces().SelectMany(x => x.Value.Vertices));

        var tc = await doc.Environment.GetTextureCollection();
        if (tc == null) return;

        await ApplyChanges(async (_, f) =>
        {
            var tex = await tc.GetTextureItem(f.Texture.Name);
            if (tex == null) return false;

            if (fit) f.Texture.FitToPointCloud(tex.Width, tex.Height, cloud ?? new Cloud(f.Vertices), 1, 1);
            else f.Texture.AlignWithPointCloud(tex.Width, tex.Height, cloud ?? new Cloud(f.Vertices), mode);

            return true;
        });
    }

    private async void JustifyLeftClicked(object sender, RoutedEventArgs e)
    {
        await Justify(BoxAlignMode.Left, false);
    }

    private async void JustifyCenterClicked(object sender, RoutedEventArgs e)
    {
        await Justify(BoxAlignMode.Center, false);
    }

    private async void JustifyRightClicked(object sender, RoutedEventArgs e)
    {
        await Justify(BoxAlignMode.Right, false);
    }

    private async void JustifyBottomClicked(object sender, RoutedEventArgs e)
    {
        await Justify(BoxAlignMode.Bottom, false);
    }

    private async void JustifyFitClicked(object sender, RoutedEventArgs e)
    {
        await Justify(BoxAlignMode.Center, true);
    }

    private async void HideMaskCheckboxToggled(object sender, RoutedEventArgs e)
    {
        if (_freeze) return;
        var doc = Document;
        if (doc == null) return;

        var data = doc.Map.Data.GetOne<HideFaceMask>() ?? new HideFaceMask();
        data = new HideFaceMask { Hidden = !data.Hidden };
        await MapDocumentOperation.Perform(doc, new TrivialOperation(x => x.Map.Data.Replace(data), x => x.Update(data)));
    }

    private void RecentFilterTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_freeze) return;
        UpdateRecentTextureList();
    }

    private async void AlignToWorldClicked(object sender, RoutedEventArgs e)
    {
        await ApplyChanges((_, f) =>
        {
            f.Texture.AlignToNormal(f.Plane.GetClosestAxisToNormal());
            return Task.FromResult(true);
        });
    }

    private async void AlignToFaceClicked(object sender, RoutedEventArgs e)
    {
        await ApplyChanges((_, f) =>
        {
            f.Texture.AlignToNormal(f.Plane.Normal);
            return Task.FromResult(true);
        });
    }

    private void BrowseButtonClicked(object sender, RoutedEventArgs e)
    {
        Oy.Publish("Command:Run", new CommandMessage("BspEditor:BrowseActiveTexture"));
    }

    private async void TexturesListTextureSelected(object sender, string item)
    {
        await ApplyTexture(item);
    }

    private void TreatAsOneCheckboxToggled(object sender, RoutedEventArgs e)
    {
        if (_freeze) return;
        // Nothing required here
    }

    private void ReplaceButtonClicked(object sender, RoutedEventArgs e)
    {
        Oy.Publish("Command:Run", new CommandMessage("BspEditor:ReplaceTextures"));
    }

    private void SmoothingGroupsButtonClicked(object sender, RoutedEventArgs e)
    {
        // TODO Source: Texture Smoothing Groups
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (!e.IsProgrammatic)
        {
            e.Cancel = true;
            Oy.Publish("ActivateTool", "SelectTool");
        }
        _shell?.Value?.Focus();
        base.OnClosing(e);
    }

    public bool ShouldTreatAsOne()
    {
        return TreatAsOneCheckbox.IsChecked == true;
    }

    private async void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        RotationValue.Value = 0;
        ScaleXValue.Value = ScaleYValue.Value = 1;
        ShiftXValue.Value = ShiftYValue.Value = 0;

        var faces = GetFaceSelection();
        _currentTextureProperties.ResetTexture(faces);

        await ApplyChanges((_, f) =>
        {
            ApplyFaceValues(f);
            return Task.FromResult(true);
        });
    }

    private async void RRightButton_Click(object sender, RoutedEventArgs e)
    {
        await RotateFaceTexture(90);
    }

    private async Task RotateFaceTexture(float degree)
    {
        var faces = GetFaceSelection();
        _currentTextureProperties.Rotation += degree;
        foreach (var face in faces)
        {
            face.Texture.SetRotation(face.Texture.Rotation + degree);
        }
        await ApplyChanges((_, f) =>
        {
            ApplyFaceValues(f);
            return Task.FromResult(true);
        });
    }

    private async void RLeftButton_Click(object sender, RoutedEventArgs e)
    {
        await RotateFaceTexture(-90);
    }

    private async void apply_null_Click(object sender, RoutedEventArgs e)
    {
        await ApplyTexture("null");
    }

    private class CurrentTextureProperties : Sledge.BspEditor.Primitives.Texture
    {
        public bool DifferentXScaleValues { get; set; }
        public bool DifferentYScaleValues { get; set; }

        public bool DifferentXShiftValues { get; set; }
        public bool DifferentYShiftValues { get; set; }

        public bool DifferentRotationValues { get; set; }

        public bool AllAlignedToFace { get; set; }
        public bool NoneAlignedToFace { get; set; }

        public bool AllAlignedToWorld { get; set; }
        public bool NoneAlignedToWorld { get; set; }
        public bool DifferentLightmapValues { get; set; }

        public CurrentTextureProperties()
        {
            Reset();
        }

        public void ResetTexture(IEnumerable<Face> faces)
        {
            Reset();
            foreach (var face in faces)
            {
                face.Texture.XScale = face.Texture.YScale = 1;
                face.Texture.XShift = face.Texture.YShift = 0;
                face.Texture.SetRotation(0);
            }
        }

        public void Reset()
        {
            Rotation = XShift = YShift = 0;
            XScale = YScale = 1;
            DifferentXScaleValues = DifferentYScaleValues = DifferentXShiftValues = DifferentYShiftValues = false;
            DifferentRotationValues = DifferentLightmapValues = false;
            AllAlignedToFace = AllAlignedToWorld = false;
            NoneAlignedToFace = NoneAlignedToWorld = true;
        }

        public void Reset(IEnumerable<Face> faces)
        {
            Reset();
            var num = 0;
            AllAlignedToWorld = NoneAlignedToWorld = AllAlignedToFace = NoneAlignedToFace = true;
            foreach (var face in faces)
            {
                if (face.Texture.IsAlignedToNormal(face.Plane.Normal)) NoneAlignedToFace = false;
                else AllAlignedToFace = false;

                if (face.Texture.IsAlignedToNormal(face.Plane.GetClosestAxisToNormal())) NoneAlignedToWorld = false;
                else AllAlignedToWorld = false;

                if (num == 0)
                {
                    if (!float.IsNaN(face.Texture.XScale)) XScale = face.Texture.XScale;
                    if (!float.IsNaN(face.Texture.YScale)) YScale = face.Texture.YScale;
                    if (!float.IsNaN(face.Texture.XShift)) XShift = face.Texture.XShift;
                    if (!float.IsNaN(face.Texture.YShift)) YShift = face.Texture.YShift;
                    if (!float.IsNaN(face.Texture.Rotation)) Rotation = face.Texture.Rotation;
                    if (float.IsNaN(face.Texture.LightmapScale ?? float.NaN)) LightmapScale = 1;
                    if (!float.IsNaN(face.Texture.LightmapScale ?? float.NaN)) LightmapScale = face.Texture.LightmapScale;
                }
                else
                {
                    if (face.Texture.XScale != XScale) DifferentXScaleValues = true;
                    if (face.Texture.YScale != YScale) DifferentYScaleValues = true;
                    if (face.Texture.XShift != XShift) DifferentXShiftValues = true;
                    if (face.Texture.YShift != YShift) DifferentYShiftValues = true;
                    if (face.Texture.Rotation != Rotation) DifferentRotationValues = true;
                    if (face.Texture.LightmapScale != LightmapScale) DifferentLightmapValues = true;
                }
                num++;
            }

            if (DifferentXScaleValues) XScale = 1.000001f;
            if (DifferentYScaleValues) YScale = 1.000001f;
            if (DifferentXShiftValues) XShift = 0.000001f;
            if (DifferentYShiftValues) YShift = 0.000001f;
            if (DifferentRotationValues) Rotation = 0.000001f;

            if (XScale < -4096 || XScale > 4096) XScale = 1;
            if (YScale < -4096 || YScale > 4096) YScale = 1;
            if (XShift < -4096 || XShift > 4096) XShift = 1;
            if (YShift < -4096 || YShift > 4096) YShift = 1;
            Rotation = (Rotation % 360 + 360) % 360;
        }
    }
}
