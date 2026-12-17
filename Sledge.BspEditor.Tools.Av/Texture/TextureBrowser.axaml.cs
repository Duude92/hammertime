using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using LogicAndTrick.Oy;
using Sledge.BspEditor.Documents;
using Sledge.BspEditor.Environment;
using Sledge.BspEditor.Modification;
using Sledge.BspEditor.Modification.Operations.Selection;
using Sledge.BspEditor.Primitives;
using Sledge.BspEditor.Primitives.MapData;
using Sledge.BspEditor.Primitives.MapObjects;
using Sledge.Common;
using Sledge.Common.Shell.Settings;
using Sledge.Common.Translations;
using Sledge.Providers.Texture;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Composition;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DrawingBitmap = System.Drawing.Bitmap;

namespace Sledge.BspEditor.Tools.Texture;

public partial class TextureBrowser : Window, ITextureBrowser, IManualTranslate
{
    private readonly MapDocument _document;
    private readonly List<string> _textures = new();
    private TextureCollection _collection;
    private ITextureStreamSource _streamSource;
    private FavouriteTextureEnvironmentCollection _settingsManager;
    private Bitmap _previewBitmap;
    private string _selectedTexture;
    private bool _updatingLists;

    public string SelectedTexture
    {
        get => _selectedTexture;
        set => _selectedTexture = value;
    }
    public TextureBrowser()
    {
        InitializeComponent();
    }
    public TextureBrowser(MapDocument document)
    {
        _document = document ?? throw new ArgumentNullException(nameof(document));
        InitializeComponent();

        FilterTextbox.Text = GetMemory("Filter", string.Empty);
        UsedTexturesOnlyBox.IsChecked = GetMemory("UsedTexturesOnly", false);
        SortDescendingCheckbox.IsChecked = GetMemory("SortDescending", false);
        SizeCombo.SelectedIndex = Math.Clamp(GetMemory("SizeMode", 1), 0, SizeCombo.ItemCount - 1);

        _settingsManager = SettingsManager.GetInstance()?.FavouriteTextureFolders.FirstOrDefault(x => x.EnvironmentId == document.Environment.ID);
        if (_settingsManager == null)
        {
            _settingsManager = new FavouriteTextureEnvironmentCollection { EnvironmentId = document.Environment.ID };
            SettingsManager.GetInstance()?.FavouriteTextureFolders.Add(_settingsManager);
        }

        Closed += (_, _) => DisposePreviewResources();
    }

    public async Task Initialise(ITranslationStringProvider translation)
    {
        _collection = await _document.Environment.GetTextureCollection();
        _textures.Clear();
        _textures.AddRange(_collection.GetBrowsableTextures());
        _streamSource?.Dispose();
        _streamSource = _collection.GetStreamSource();

        _updatingLists = true;
        try
        {
            var packages = _collection.Packages.Select(x => x.ToString()).Distinct().OrderBy(x => x).ToList();
            packages.Insert(0, "All Packages");
            PackageCombo.ItemsSource = packages;
            var packageIndex = packages.IndexOf(GetMemory("SelectedPackage", "All Packages"));
            PackageCombo.SelectedIndex = packageIndex < 0 ? 0 : packageIndex;
            PopulateFavourites();
        }
        finally { _updatingLists = false; }

        await UpdateTextureList();
        translation.Translate(this);
    }

    public void Translate(ITranslationStringProvider strings)
    {
        var prefix = GetType().FullName;
        Dispatcher.UIThread.Post(() =>
        {
            Title = strings.GetString(prefix, "Title");
            FavouriteTexturesLabel.Text = strings.GetString(prefix, "FavouriteTextures");
            AddFavouriteFolderButton.Content = strings.GetString(prefix, "AddFolder");
            DeleteFavouriteFolderButton.Content = strings.GetString(prefix, "DeleteFolder");
            RemoveFavouriteItemButton.Content = strings.GetString(prefix, "RemoveSelected");
            FilterLabel.Text = strings.GetString(prefix, "Filter");
            SizeLabel.Text = strings.GetString(prefix, "Size");
            UsedTexturesOnlyBox.Content = strings.GetString(prefix, "UsedTexturesOnly");
            ChooseButton.Content = strings.GetString(prefix, "Select");
            SortDescendingCheckbox.Content = strings.GetString(prefix, "SortDescending");
        });
    }

    public async Task<DialogResult> ShowDialogAsync()
    {
        var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (owner == null) throw new InvalidOperationException("The Avalonia application has no main window to own the texture browser.");
        return await ShowDialog<DialogResult>(owner);
    }

    public void SetTextureList(IEnumerable<string> items)
    {
        _textures.Clear();
        _textures.AddRange(items ?? Enumerable.Empty<string>());
        _ = UpdateTextureList();
    }

    public void SetSelectedTextures(IEnumerable<string> items)
    {
        var names = new HashSet<string>(items ?? Enumerable.Empty<string>(), StringComparer.InvariantCultureIgnoreCase);
        TextureList.SelectedItems.Clear();
        foreach (var item in TextureList.Items.Cast<string>().Where(names.Contains)) TextureList.SelectedItems.Add(item);
    }

    private async Task UpdateTextureList()
    {
        var source = GetSourceTextures();
        var filter = FilterTextbox.Text?.Trim();
        if (!string.IsNullOrEmpty(filter))
            source = source.Where(x => x.Contains(filter, StringComparison.InvariantCultureIgnoreCase));

        if (UsedTexturesOnlyBox.IsChecked == true)
        {
            var used = new HashSet<string>(_document.Map.Root.FindAll()
                .SelectMany(x => x.Data.OfType<ITextured>())
                .Select(x => x.Texture.Name), StringComparer.InvariantCultureIgnoreCase);
            source = source.Where(used.Contains);
        }

        var descending = SortDescendingCheckbox.IsChecked == true;
        var results = descending
            ? source.OrderByDescending(x => x, StringComparer.InvariantCultureIgnoreCase).ToList()
            : source.OrderBy(x => x, StringComparer.InvariantCultureIgnoreCase).ToList();

        var current = TextureList.SelectedItem as string;
        TextureList.ItemsSource = results;
        if (current != null && results.Contains(current, StringComparer.InvariantCultureIgnoreCase))
            TextureList.SelectedItem = results.First(x => x.Equals(current, StringComparison.InvariantCultureIgnoreCase));
        else if (results.Count > 0)
            TextureList.SelectedIndex = 0;
        else
            await UpdateTextureDetails(null);
    }

    private IEnumerable<string> GetSourceTextures()
    {
        var favourite = FavouriteCombo.SelectedItem as FolderChoice;
        if (favourite?.Folder != null)
        {
            var nodes = new List<FavouriteTextureFolder>();
            CollectFolders(nodes, new[] { favourite.Folder });
            var names = new HashSet<string>(nodes.SelectMany(x => x.Items), StringComparer.InvariantCultureIgnoreCase);
            return _textures.Where(names.Contains);
        }

        var packageName = PackageCombo.SelectedItem as string;
        if (string.IsNullOrEmpty(packageName) || packageName == "All Packages") return _textures;
        var package = _collection?.Packages.FirstOrDefault(x => x.ToString() == packageName);
        if (package == null) return Enumerable.Empty<string>();
        var packageTextures = new HashSet<string>(package.Textures, StringComparer.InvariantCultureIgnoreCase);
        return _textures.Where(packageTextures.Contains);
    }

    private async Task UpdateTextureDetails(string name)
    {
        _selectedTexture = name;
        TextureNameLabel.Text = name ?? string.Empty;
        TextureSizeLabel.Text = string.Empty;
        _previewBitmap?.Dispose();
        _previewBitmap = null;
        TexturePreview.Source = null;
        if (string.IsNullOrWhiteSpace(name) || _collection == null) return;

        var item = await _collection.GetTextureItem(name);
        if (item != null)
        {
            TextureNameLabel.Text = string.IsNullOrWhiteSpace(item.WadName) ? item.Name : $"{item.WadName}/{item.Name}";
            TextureSizeLabel.Text = $"{item.Width} x {item.Height}";
        }

        var imageSize = int.TryParse((SizeCombo.SelectedItem as string) ?? SizeCombo.SelectedItem?.ToString(), out var parsedSize)
            ? parsedSize : 128;
        var images = await _streamSource?.GetImage(name, imageSize, imageSize);
        var image = images?.FirstOrDefault();
        if (image != null)
        {
            try
            {
                using var stream = new MemoryStream();
                image.Save(stream, ImageFormat.Png);
                stream.Position = 0;
                _previewBitmap = new Bitmap(stream);
                TexturePreview.Source = _previewBitmap;
            }
            finally
            {
                foreach (var bitmap in images)
                    bitmap.Dispose();
                (images as IDisposable)?.Dispose();
            }
        }
    }

    private void PopulateFavourites(FavouriteTextureFolder select = null)
    {
        var all = new List<FolderChoice> { new("All Favourites", null, null) };
        AddFolderChoices(all, _settingsManager?.Folders ?? new List<FavouriteTextureFolder>(), string.Empty);
        FavouriteCombo.ItemsSource = all;
        FavouriteCombo.SelectedItem = select == null
            ? all[0]
            : all.FirstOrDefault(x => x.Folder == select) ?? all[0];
    }

    private static void AddFolderChoices(List<FolderChoice> choices, IEnumerable<FavouriteTextureFolder> folders, string parent)
    {
        foreach (var folder in folders)
        {
            var path = string.IsNullOrEmpty(parent) ? folder.Name : parent + "/" + folder.Name;
            choices.Add(new FolderChoice(path, folder, parent));
            AddFolderChoices(choices, folder.Children, path);
        }
    }

    private static void CollectFolders(List<FavouriteTextureFolder> result, IEnumerable<FavouriteTextureFolder> folders)
    {
        foreach (var folder in folders)
        {
            result.Add(folder);
            CollectFolders(result, folder.Children);
        }
    }

    private void PackageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingLists) return;
        _updatingLists = true;
        FavouriteCombo.SelectedIndex = 0;
        _updatingLists = false;
        SetMemory("SelectedPackage", PackageCombo.SelectedItem?.ToString());
        _ = UpdateTextureList();
    }

    private void FavouriteChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingLists) return;
        _updatingLists = true;
        PackageCombo.SelectedIndex = 0;
        _updatingLists = false;
        _ = UpdateTextureList();
    }

    private void FilterChanged(object sender, TextChangedEventArgs e)
    {
        SetMemory("Filter", FilterTextbox.Text);
        _ = UpdateTextureList();
    }

    private void UsedTexturesOnlyChanged(object sender, RoutedEventArgs e)
    {
        SetMemory("UsedTexturesOnly", UsedTexturesOnlyBox.IsChecked == true);
        _ = UpdateTextureList();
    }

    private void SortChanged(object sender, RoutedEventArgs e)
    {
        SetMemory("SortDescending", SortDescendingCheckbox.IsChecked == true);
        _ = UpdateTextureList();
    }

    private void SizeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SizeCombo == null || TextureList == null || _document == null) return;
        SetMemory("SizeMode", SizeCombo.SelectedIndex);
        if (TextureList.SelectedItem is string name) _ = UpdateTextureDetails(name);
    }

    private void TextureSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TextureList.SelectedItem is string name) _ = UpdateTextureDetails(name);
    }

    private void ChooseTexture(object sender, RoutedEventArgs e)
    {
        if (TextureList.SelectedItem is string name)
        {
            _selectedTexture = name;
            Close(DialogResult.OK);
        }
    }

    private void Cancel(object sender, RoutedEventArgs e) => Close(DialogResult.Cancel);

    private void SelectInMap(object sender, RoutedEventArgs e)
    {
        var textures = new HashSet<string>(TextureList.SelectedItems.Cast<string>(), StringComparer.InvariantCultureIgnoreCase);
        if (textures.Count == 0) return;
        var selectedObjects = _document.Map.Root.Find(x => x.Data.OfType<ITextured>().Any(t => textures.Contains(t.Texture.Name))).ToList();
        var deselectedObjects = _document.Selection.Except(selectedObjects).ToList();
        MapDocumentOperation.Perform(_document, new Transaction(new Select(selectedObjects), new Deselect(deselectedObjects)));
        Close(DialogResult.None);
    }

    private void AddFavouriteFolder(object sender, RoutedEventArgs e)
    {
        var name = NewFolderName.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name) || _settingsManager == null) return;
        var selected = (FavouriteCombo.SelectedItem as FolderChoice)?.Folder;
        var folders = selected?.Children ?? _settingsManager.Folders;
        var uniqueName = name;
        var counter = 1;
        while (folders.Any(x => string.Equals(x.Name, uniqueName, StringComparison.InvariantCultureIgnoreCase)))
            uniqueName = $"{name}_{counter++}";
        var folder = new FavouriteTextureFolder { Name = uniqueName };
        folders.Add(folder);
        NewFolderName.Text = string.Empty;
        PopulateFavourites(folder);
    }

    private void DeleteFavouriteFolder(object sender, RoutedEventArgs e)
    {
        var choice = FavouriteCombo.SelectedItem as FolderChoice;
        if (choice?.Folder == null || _settingsManager == null) return;
        var parent = FindParent(_settingsManager.Folders, choice.Folder);
        parent?.Remove(choice.Folder);
        PopulateFavourites();
        _ = UpdateTextureList();
    }

    private void AddFavouriteItems(object sender, RoutedEventArgs e)
    {
        var folder = (FavouriteCombo.SelectedItem as FolderChoice)?.Folder;
        if (folder == null) return;
        foreach (var name in TextureList.SelectedItems.Cast<string>())
            if (!folder.Items.Contains(name, StringComparer.InvariantCultureIgnoreCase)) folder.Items.Add(name);
        _ = UpdateTextureList();
    }

    private void RemoveFavouriteItems(object sender, RoutedEventArgs e)
    {
        var folder = (FavouriteCombo.SelectedItem as FolderChoice)?.Folder;
        if (folder == null) return;
        var names = new HashSet<string>(TextureList.SelectedItems.Cast<string>(), StringComparer.InvariantCultureIgnoreCase);
        folder.Items.RemoveAll(names.Contains);
        _ = UpdateTextureList();
    }

    private static List<FavouriteTextureFolder> FindParent(IEnumerable<FavouriteTextureFolder> folders, FavouriteTextureFolder target)
    {
        foreach (var folder in folders)
        {
            if (folder.Children.Contains(target)) return folder.Children;
            var parent = FindParent(folder.Children, target);
            if (parent != null) return parent;
        }
        return folders as List<FavouriteTextureFolder>;
    }

    private void SetMemory<T>(string key, T value)
    {
        var id = _document.Environment.ID;
        if (!_memory.TryGetValue(id, out var memory)) _memory[id] = memory = new Memory();
        memory.Values[key] = value;
    }

    private T GetMemory<T>(string key, T fallback = default)
    {
        var id = _document.Environment.ID;
        return _memory.TryGetValue(id, out var memory) && memory.Values.TryGetValue(key, out var value) && value is T typed
            ? typed : fallback;
    }

    private static readonly Dictionary<string, Memory> _memory = new();
    private sealed class Memory { public Dictionary<string, object> Values { get; } = new(); }
    private sealed class FolderChoice
    {
        public string Name { get; }
        public FavouriteTextureFolder Folder { get; }
        public string ParentPath { get; }
        public FolderChoice(string name, FavouriteTextureFolder folder, string parentPath)
        {
            Name = name;
            Folder = folder;
            ParentPath = parentPath;
        }
        public override string ToString() => Name;
    }

    private void DisposePreviewResources()
    {
        _previewBitmap?.Dispose();
        _previewBitmap = null;
        _streamSource?.Dispose();
        _streamSource = null;
    }

    [Export]
    [Export(typeof(ISettingsContainer))]
    public sealed class SettingsManager : ISettingsContainer
    {
        private static SettingsManager _instance;
        [Setting("FavouriteFolders")]
        public List<FavouriteTextureEnvironmentCollection> FavouriteTextureFolders { get; private set; } = new();
        public string Name => "Sledge.BspEditor.Tools.Texture.TextureBrowser.SettingsManager";
        public bool ValuesLoaded { get; set; }
        public SettingsManager() => _instance = this;
        public IEnumerable<SettingKey> GetKeys() => Enumerable.Empty<SettingKey>();
        public void LoadValues(ISettingsStore store)
        {
            FavouriteTextureFolders = store.Get<FavouriteTextureEnvironmentCollection[]>("FavouriteFolders")?.ToList() ?? new();
            ValuesLoaded = true;
        }
        public void StoreValues(ISettingsStore store) => store.Set("FavouriteFolders", FavouriteTextureFolders);
        internal static SettingsManager GetInstance() => _instance;
    }

    private void RemoveSelection(object? sender, RoutedEventArgs e)
    {
    }

    private void RenameFolder(object? sender, RoutedEventArgs e)
    {
    }
}
