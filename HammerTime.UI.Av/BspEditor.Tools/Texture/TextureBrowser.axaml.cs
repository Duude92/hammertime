using Avalonia;
using Sledge.BspEditor.Tools;
using UI.QuickForms;
using UI.Common;
using UI.BspEditor.Tools.Texture;
using Sledge.BspEditor.Tools.Texture;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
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
using Sledge.QuickForms;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.Composition;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace UI.BspEditor.Tools.Texture;

public partial class TextureBrowser : Window, ITextureBrowser, IManualTranslate
{
    private readonly MapDocument _document;
    private readonly List<string> _textures = new();
    private readonly ConcurrentDictionary<string, Bitmap> _thumbnailCache = new(StringComparer.InvariantCultureIgnoreCase);
    private readonly ConcurrentDictionary<string, byte> _loadingThumbnails = new(StringComparer.InvariantCultureIgnoreCase);
    private readonly SemaphoreSlim _loadSemaphore = new(4, 4);
    private readonly HashSet<string> _selectedNames = new(StringComparer.InvariantCultureIgnoreCase);
    private List<TextureTile> _currentTiles = new();
    private HashSet<string> _usedTextureNames;
    private TextureCollection _collection;
    private ITextureStreamSource _streamSource;
    private FavouriteTextureEnvironmentCollection _settingsManager;
    private CancellationTokenSource _loadCts;
    private CancellationTokenSource _filterDebounceCts;
    private string _selectedTexture;
    private string _lastSelectedTileName;
    private bool _updatingLists;
    private int _imageSize = 128;
    private int _columnsPerRow = 5;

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

        _updatingLists = true;
        try
        {
            SortOrderCombo.ItemsSource = new[] { "Name" };
            SortOrderCombo.IsEnabled = false;
            SortOrderCombo.SelectedIndex = Math.Clamp(GetMemory("SortBy", 0), 0, 0);

            FilterTextbox.Text = GetMemory("Filter", string.Empty);
            UsedTexturesOnlyBox.IsChecked = GetMemory("UsedTexturesOnly", false);
            SortDescendingCheckbox.IsChecked = GetMemory("SortDescending", false);
            SizeCombo.SelectedIndex = Math.Clamp(GetMemory("SizeMode", 1), 0, Math.Max(0, SizeCombo.ItemCount - 1));
            _imageSize = ParseSelectedImageSize();
        }
        finally
        {
            _updatingLists = false;
        }

        _settingsManager = SettingsManager.GetInstance()?.FavouriteTextureFolders.FirstOrDefault(x => x.EnvironmentId == document.Environment.ID);
        if (_settingsManager == null)
        {
            _settingsManager = new FavouriteTextureEnvironmentCollection { EnvironmentId = document.Environment.ID };
            SettingsManager.GetInstance()?.FavouriteTextureFolders.Add(_settingsManager);
        }

        Opened += (_, _) =>
        {
            FilterTextbox.Focus();
            FilterTextbox.SelectAll();
        };
        Closed += (_, _) => DisposeResources();
    }

    public async Task Initialise(ITranslationStringProvider translation)
    {
        _collection = await _document.Environment.GetTextureCollection();
        _textures.Clear();
        _textures.AddRange(_collection.GetBrowsableTextures());
        _usedTextureNames = null;
        _streamSource?.Dispose();
        _streamSource = _collection.GetStreamSource();
        _loadCts = new CancellationTokenSource();

        _updatingLists = true;
        try
        {
            UpdatePackageList();
            PopulateFavourites();
        }
        finally
        {
            _updatingLists = false;
        }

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
            RemoveSelectionButton.Content = strings.GetString(prefix, "RemoveSelected");
            FilterLabel.Text = strings.GetString(prefix, "Filter");
            SizeLabel.Text = strings.GetString(prefix, "Size");
            UsedTexturesOnlyBox.Content = strings.GetString(prefix, "UsedTexturesOnly");
            SelectButton.Content = strings.GetString(prefix, "Select");
            SortByLabel.Text = strings.GetString(prefix, "SortBy");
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
        UpdatePackageList();
        PopulateFavourites();
        _ = UpdateTextureList();
    }

    public void SetSelectedTextures(IEnumerable<string> items)
    {
        _selectedNames.Clear();
        if (items != null)
        {
            foreach (var item in items) _selectedNames.Add(item);
        }

        TextureTile firstMatch = null;
        foreach (var tile in _currentTiles)
        {
            var isSelected = _selectedNames.Contains(tile.Name);
            tile.IsSelected = isSelected;
            if (isSelected && firstMatch == null) firstMatch = tile;
        }

        if (firstMatch != null) ScrollToTile(firstMatch);
        _ = UpdateHighlightedTextureDetails();
    }

    public void SetFilterText(string text)
    {
        if (text != null) FilterTextbox.Text = text;
    }

    private void UpdatePackageList()
    {
        if (_collection == null) return;

        var selectedKey = (PackageTree.SelectedItem as PackageNode)?.Key ?? GetMemory<string>("SelectedPackage");
        var textureSet = new HashSet<string>(_textures, StringComparer.InvariantCultureIgnoreCase);
        var packages = _collection.Packages
            .Where(p => p.Textures.Any(textureSet.Contains))
            .OrderBy(x => x.ToString(), StringComparer.InvariantCultureIgnoreCase)
            .ToList();

        var root = new PackageNode(null, "All Packages");
        PackageNode reselect = root;

        foreach (var tp in packages)
        {
            var key = tp.ToString();
            var child = new PackageNode(key, $"{key} ({tp.Textures.Count})");
            root.Children.Add(child);
            if (!string.IsNullOrEmpty(selectedKey) && string.Equals(selectedKey, key, StringComparison.InvariantCultureIgnoreCase))
            {
                reselect = child;
            }
        }

        PackageTree.ItemsSource = new[] { root };
        PackageTree.SelectedItem = reselect;
    }

    private async Task UpdateTextureList()
    {
        if (_collection == null) return;

        var source = GetSourceTextures();
        var filter = FilterTextbox.Text?.Trim();
        if (!string.IsNullOrEmpty(filter))
        {
            source = source.Where(x => x.Contains(filter, StringComparison.InvariantCultureIgnoreCase));
        }

        if (UsedTexturesOnlyBox.IsChecked == true && _document != null)
        {
            _usedTextureNames ??= new HashSet<string>(
                _document.Map.Root.FindAll()
                    .SelectMany(x => x.Data.OfType<ITextured>())
                    .Select(x => x.Texture.Name),
                StringComparer.InvariantCultureIgnoreCase);
            source = source.Where(_usedTextureNames.Contains);
        }

        var descending = SortDescendingCheckbox.IsChecked == true;
        var results = descending
            ? source.OrderByDescending(x => x, StringComparer.InvariantCultureIgnoreCase).ToList()
            : source.OrderBy(x => x, StringComparer.InvariantCultureIgnoreCase).ToList();

        _selectedNames.Clear();
        _lastSelectedTileName = null;

        var active = _document?.Map.Data.GetOne<ActiveTexture>()?.Name;
        if (!string.IsNullOrEmpty(active))
        {
            _selectedNames.Add(active);
        }

        _currentTiles = results.Select(name =>
        {
            _thumbnailCache.TryGetValue(name, out var cached);
            return new TextureTile(name, _imageSize, cached, _selectedNames.Contains(name));
        }).ToList();

        _columnsPerRow = CalculateColumnsPerRow();
        RebuildRows();

        if (!string.IsNullOrEmpty(active))
        {
            var match = _currentTiles.FirstOrDefault(x => x.Name.Equals(active, StringComparison.InvariantCultureIgnoreCase));
            if (match != null) ScrollToTile(match);
        }

        await UpdateHighlightedTextureDetails();
    }

    private int CalculateColumnsPerRow()
    {
        var width = TextureGrid?.Bounds.Width ?? 0;
        if (width <= 0) width = Math.Max(400, Width - 260);
        var tileOuterWidth = _imageSize + 14; // image + padding + margin
        return Math.Max(1, (int)((width - 20) / tileOuterWidth));
    }

    private void RebuildRows()
    {
        var cols = Math.Max(1, _columnsPerRow);
        var rows = new List<TextureRow>((_currentTiles.Count + cols - 1) / cols);
        for (var i = 0; i < _currentTiles.Count; i += cols)
        {
            var count = Math.Min(cols, _currentTiles.Count - i);
            rows.Add(new TextureRow(_currentTiles.GetRange(i, count)));
        }
        TextureGrid.ItemsSource = rows;
    }

    private void ScrollToTile(TextureTile tile)
    {
        if (TextureGrid.ItemsSource is not List<TextureRow> rows) return;
        var row = rows.FirstOrDefault(r => r.Tiles.Contains(tile));
        if (row != null) TextureGrid.ScrollIntoView(row);
    }

    private void TextureGridSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_currentTiles.Count == 0) return;
        var newCols = CalculateColumnsPerRow();
        if (newCols == _columnsPerRow) return;
        _columnsPerRow = newCols;
        RebuildRows();
    }

    private void TextureTileAttachedToVisualTree(object sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Control { DataContext: TextureTile tile })
        {
            RequestThumbnail(tile);
        }
    }

    private void RequestThumbnail(TextureTile tile)
    {
        if (tile == null || tile.Thumbnail != null || _streamSource == null) return;

        if (_thumbnailCache.TryGetValue(tile.Name, out var cached))
        {
            tile.Thumbnail = cached;
            return;
        }

        if (!_loadingThumbnails.TryAdd(tile.Name, 0)) return;

        var token = _loadCts?.Token ?? CancellationToken.None;
        var streamSource = _streamSource;
        var size = _imageSize;

        _ = Task.Run(async () =>
        {
            try
            {
                await _loadSemaphore.WaitAsync(token);
                try
                {
                    if (token.IsCancellationRequested) return;
                    if (_thumbnailCache.TryGetValue(tile.Name, out var existing))
                    {
                        Dispatcher.UIThread.Post(() => tile.Thumbnail = existing);
                        return;
                    }

                    var images = await streamSource.GetImage(tile.Name, size, size);
                    if (token.IsCancellationRequested)
                    {
                        DisposeDrawingImages(images);
                        return;
                    }

                    var first = images?.FirstOrDefault();
                    Bitmap avBitmap = null;
                    try
                    {
                        if (first != null)
                        {
                            using var ms = new MemoryStream();
                            first.Save(ms, ImageFormat.Png);
                            ms.Position = 0;
                            avBitmap = new Bitmap(ms);
                        }
                    }
                    finally
                    {
                        DisposeDrawingImages(images);
                    }

                    if (avBitmap != null)
                    {
                        if (_thumbnailCache.TryAdd(tile.Name, avBitmap))
                        {
                            var bmp = avBitmap;
                            Dispatcher.UIThread.Post(() => tile.Thumbnail = bmp);
                        }
                        else
                        {
                            avBitmap.Dispose();
                            if (_thumbnailCache.TryGetValue(tile.Name, out var prev))
                            {
                                Dispatcher.UIThread.Post(() => tile.Thumbnail = prev);
                            }
                        }
                    }
                }
                finally
                {
                    _loadSemaphore.Release();
                }
            }
            catch (OperationCanceledException)
            {
                // Cancelled on close or size change
            }
            catch
            {
                // Ignore individual texture decode failures
            }
            finally
            {
                _loadingThumbnails.TryRemove(tile.Name, out _);
            }
        }, token);
    }

    private static void DisposeDrawingImages(IEnumerable<System.Drawing.Bitmap> images)
    {
        if (images == null) return;
        foreach (var bmp in images) bmp?.Dispose();
        (images as IDisposable)?.Dispose();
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

        var packageNode = PackageTree.SelectedItem as PackageNode;
        var key = packageNode?.Key;
        if (string.IsNullOrWhiteSpace(key)) return _textures;

        var package = _collection?.Packages.FirstOrDefault(x => string.Equals(x.ToString(), key, StringComparison.InvariantCultureIgnoreCase));
        if (package == null) return Enumerable.Empty<string>();
        var packageTextures = new HashSet<string>(package.Textures, StringComparer.InvariantCultureIgnoreCase);
        return _textures.Where(packageTextures.Contains);
    }

    private async Task UpdateHighlightedTextureDetails()
    {
        var selected = _selectedNames.ToList();
        TextureNameLabel.Text = string.Empty;
        TextureSizeLabel.Text = string.Empty;

        if (selected.Count == 1 && _collection != null)
        {
            var name = selected[0];
            _selectedTexture = name;
            TextureNameLabel.Text = name;
            var item = await _collection.GetTextureItem(name);
            if (item != null && _selectedNames.Count == 1 && _selectedNames.Contains(name))
            {
                TextureNameLabel.Text = string.IsNullOrWhiteSpace(item.WadName) ? item.Name : $"{item.WadName}/{item.Name}";
                TextureSizeLabel.Text = $"{item.Width} x {item.Height}";
            }
        }
        else if (selected.Count > 1)
        {
            _selectedTexture = selected[0];
            TextureNameLabel.Text = $"{selected.Count} textures selected";
            TextureSizeLabel.Text = string.Empty;
        }
    }

    private int ParseSelectedImageSize()
    {
        return int.TryParse((SizeCombo.SelectedItem as string) ?? SizeCombo.SelectedItem?.ToString(), out var parsed)
            ? parsed
            : 128;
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

    private void SelectedPackageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingLists) return;
        _updatingLists = true;
        try
        {
            FavouriteCombo.SelectedIndex = 0;
        }
        finally
        {
            _updatingLists = false;
        }
        var key = (PackageTree.SelectedItem as PackageNode)?.Key;
        SetMemory("SelectedPackage", key);
        SetMemory("SelectedFavourite", (string)null);
        _ = UpdateTextureList();
    }

    private void FavouriteChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingLists) return;
        var choice = FavouriteCombo.SelectedItem as FolderChoice;
        SetMemory("SelectedFavourite", choice?.Folder?.Name);
        if (choice?.Folder != null)
        {
            SetMemory("SelectedPackage", (string)null);
        }
        _ = UpdateTextureList();
    }

    private void FilterChanged(object sender, TextChangedEventArgs e)
    {
        if (_updatingLists) return;
        SetMemory("Filter", FilterTextbox.Text);

        _filterDebounceCts?.Cancel();
        _filterDebounceCts?.Dispose();
        var cts = new CancellationTokenSource();
        _filterDebounceCts = cts;
        var token = cts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(80, token);
                if (!token.IsCancellationRequested)
                {
                    await Dispatcher.UIThread.InvokeAsync(UpdateTextureList);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }, token);
    }

    private void UsedTexturesOnlyChanged(object sender, RoutedEventArgs e)
    {
        if (_updatingLists) return;
        SetMemory("UsedTexturesOnly", UsedTexturesOnlyBox.IsChecked == true);
        _ = UpdateTextureList();
    }

    private void SortOrderComboIndexChanged(object sender, SelectionChangedEventArgs e)
    {
        // Only "Name" sort is supported for now, matching legacy WinForms
    }

    private void SortChanged(object sender, RoutedEventArgs e)
    {
        if (_updatingLists) return;
        SetMemory("SortDescending", SortDescendingCheckbox.IsChecked == true);
        _ = UpdateTextureList();
    }

    private void SizeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingLists || SizeCombo == null || TextureGrid == null || _document == null) return;
        SetMemory("SizeMode", SizeCombo.SelectedIndex);
        var newSize = ParseSelectedImageSize();
        if (newSize == _imageSize) return;
        _imageSize = newSize;
        ClearThumbnailCache();
        _loadCts = new CancellationTokenSource();
        _ = UpdateTextureList();
    }

    private void TextureTilePointerPressed(object sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { DataContext: TextureTile tile }) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        TextureGrid.Focus();
        var modifiers = e.KeyModifiers;
        var ctrl = modifiers.HasFlag(KeyModifiers.Control);
        var shift = modifiers.HasFlag(KeyModifiers.Shift);

        if (ctrl)
        {
            if (_selectedNames.Contains(tile.Name))
            {
                _selectedNames.Remove(tile.Name);
                tile.IsSelected = false;
                _lastSelectedTileName = null;
            }
            else
            {
                _selectedNames.Add(tile.Name);
                tile.IsSelected = true;
                _lastSelectedTileName = tile.Name;
            }
        }
        else if (shift && _lastSelectedTileName != null)
        {
            var prevIndex = _currentTiles.FindIndex(x => x.Name.Equals(_lastSelectedTileName, StringComparison.InvariantCultureIgnoreCase));
            var currIndex = _currentTiles.IndexOf(tile);
            if (prevIndex >= 0 && currIndex >= 0)
            {
                var start = Math.Min(prevIndex, currIndex);
                var end = Math.Max(prevIndex, currIndex);
                for (var i = start; i <= end; i++)
                {
                    _selectedNames.Add(_currentTiles[i].Name);
                    _currentTiles[i].IsSelected = true;
                }
            }
        }
        else
        {
            foreach (var t in _currentTiles)
            {
                if (t.IsSelected && !ReferenceEquals(t, tile)) t.IsSelected = false;
            }
            _selectedNames.Clear();
            _selectedNames.Add(tile.Name);
            tile.IsSelected = true;
            _lastSelectedTileName = tile.Name;
        }

        _ = UpdateHighlightedTextureDetails();
    }

    private void TextureTileDoubleTapped(object sender, TappedEventArgs e)
    {
        if (sender is Control { DataContext: TextureTile tile })
        {
            _selectedTexture = tile.Name;
            Close(DialogResult.OK);
        }
    }

    private void TextureGridKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && _selectedNames.Count > 0)
        {
            _selectedTexture = _selectedNames.First();
            e.Handled = true;
            Close(DialogResult.OK);
        }
        else if (e.Key == Key.Back && !string.IsNullOrEmpty(FilterTextbox.Text))
        {
            FilterTextbox.Text = FilterTextbox.Text[..^1];
            e.Handled = true;
        }
    }

    private void SelectInMap(object sender, RoutedEventArgs e)
    {
        if (_selectedNames.Count == 0) return;

        var selectedObjects = _document.Map.Root.Find(x => x.Data.OfType<ITextured>().Any(t => _selectedNames.Contains(t.Texture.Name))).ToList();
        var deselectedObjects = _document.Selection.Except(selectedObjects).ToList();
        MapDocumentOperation.Perform(_document, new Transaction(new Select(selectedObjects), new Deselect(deselectedObjects)));
        Close(DialogResult.None);
    }

    private async void AddFavouriteFolder(object sender, RoutedEventArgs e)
    {
        if (_settingsManager == null) return;
        var name = NewFolderName.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            using var qf = QuickFormFactory.Create("Enter Folder Name")
                .TextBox("Name", "Name")
                .OkCancel("Ok", "Cancel");
            qf.UseShortcutKeys = true;
            if (await qf.ShowDialogAsync() != DialogResult.OK) return;
            name = qf.String("Name")?.Trim();
            if (string.IsNullOrWhiteSpace(name)) return;
        }

        var selected = (FavouriteCombo.SelectedItem as FolderChoice)?.Folder;
        var folders = selected?.Children ?? _settingsManager.Folders;
        var uniqueName = MakeUniqueFolderName(folders, name);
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

    private void RemoveSelection(object sender, RoutedEventArgs e)
    {
        if (_settingsManager == null || _selectedNames.Count == 0) return;

        var selectedFolder = (FavouriteCombo.SelectedItem as FolderChoice)?.Folder;
        var nodes = new List<FavouriteTextureFolder>();
        CollectFolders(nodes, selectedFolder == null ? _settingsManager.Folders : selectedFolder.Children);
        if (selectedFolder != null) nodes.Add(selectedFolder);

        foreach (var node in nodes)
        {
            node.Items.RemoveAll(_selectedNames.Contains);
        }

        PopulateFavourites(selectedFolder);
        _ = UpdateTextureList();
    }

    private async void RenameFolder(object sender, RoutedEventArgs e)
    {
        var choice = FavouriteCombo.SelectedItem as FolderChoice;
        var item = choice?.Folder;
        if (item == null || _settingsManager == null) return;

        var name = NewFolderName.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            using var qf = QuickFormFactory.Create("Rename Folder")
                .TextBox("Name", "Name", item.Name)
                .OkCancel("Ok", "Cancel");
            qf.UseShortcutKeys = true;
            if (await qf.ShowDialogAsync() != DialogResult.OK) return;
            name = qf.String("Name")?.Trim();
            if (string.IsNullOrWhiteSpace(name)) return;
        }

        var siblings = FindParent(_settingsManager.Folders, item) ?? _settingsManager.Folders;
        item.Name = MakeUniqueFolderName(siblings.Where(x => x != item), name);
        NewFolderName.Text = string.Empty;
        PopulateFavourites(item);
    }

    private static string MakeUniqueFolderName(IEnumerable<FavouriteTextureFolder> siblings, string baseName)
    {
        var list = siblings.ToList();
        var uniqueName = baseName;
        var counter = 1;
        while (list.Any(x => string.Equals(x.Name, uniqueName, StringComparison.InvariantCultureIgnoreCase)))
        {
            uniqueName = $"{baseName}_{counter++}";
        }
        return uniqueName;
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
        var id = _document?.Environment?.ID;
        if (id == null) return;
        if (!_memory.TryGetValue(id, out var memory)) _memory[id] = memory = new Memory();
        memory.Values[key] = value;
    }

    private T GetMemory<T>(string key, T fallback = default)
    {
        var id = _document?.Environment?.ID;
        if (id == null) return fallback;
        return _memory.TryGetValue(id, out var memory) && memory.Values.TryGetValue(key, out var value) && value is T typed
            ? typed : fallback;
    }

    private void ClearThumbnailCache()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = null;
        _loadingThumbnails.Clear();
        foreach (var kv in _thumbnailCache)
        {
            kv.Value?.Dispose();
        }
        _thumbnailCache.Clear();
    }

    private void DisposeResources()
    {
        _filterDebounceCts?.Cancel();
        _filterDebounceCts?.Dispose();
        _filterDebounceCts = null;
        ClearThumbnailCache();
        _streamSource?.Dispose();
        _streamSource = null;
        _loadSemaphore.Dispose();
    }

    private static readonly Dictionary<string, Memory> _memory = new();
    private sealed class Memory { public Dictionary<string, object> Values { get; } = new(); }

    private sealed class PackageNode
    {
        public string Key { get; }
        public string DisplayText { get; }
        public ObservableCollection<PackageNode> Children { get; } = new();

        public PackageNode(string key, string displayText)
        {
            Key = key;
            DisplayText = displayText;
        }
    }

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

    private sealed class TextureRow
    {
        public List<TextureTile> Tiles { get; }
        public TextureRow(List<TextureTile> tiles) => Tiles = tiles;
    }

    private sealed class TextureTile : INotifyPropertyChanged
    {
        private static readonly IBrush NormalBorderBrush = Brushes.Gray;
        private static readonly IBrush SelectedBorderBrush = Brushes.Red;
        private static readonly IBrush NormalBackground = Brushes.Transparent;
        private static readonly IBrush SelectedBackground = new SolidColorBrush(Color.FromArgb(64, 255, 64, 64));
        private static readonly Thickness NormalThickness = new(1);
        private static readonly Thickness SelectedThickness = new(2);

        private Bitmap _thumbnail;
        private bool _isSelected;

        public string Name { get; }
        public int ImageSize { get; }
        public int TileWidth => ImageSize + 10;

        public Bitmap Thumbnail
        {
            get => _thumbnail;
            set
            {
                if (ReferenceEquals(_thumbnail, value)) return;
                _thumbnail = value;
                OnPropertyChanged();
            }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TileBorderBrush));
                OnPropertyChanged(nameof(TileBackground));
                OnPropertyChanged(nameof(TileBorderThickness));
            }
        }

        public IBrush TileBorderBrush => _isSelected ? SelectedBorderBrush : NormalBorderBrush;
        public IBrush TileBackground => _isSelected ? SelectedBackground : NormalBackground;
        public Thickness TileBorderThickness => _isSelected ? SelectedThickness : NormalThickness;

        public TextureTile(string name, int imageSize, Bitmap thumbnail, bool isSelected)
        {
            Name = name;
            ImageSize = imageSize;
            _thumbnail = thumbnail;
            _isSelected = isSelected;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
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
}
