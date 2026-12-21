using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Sledge.BspEditor.Environment;
using Sledge.Providers.Texture;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace UI.BspEditor.Tools.Texture;

/// <summary>
/// Avalonia list of textures rendered from a <see cref="TextureCollection"/> stream source.
/// </summary>
public sealed class TextureListPanel : UserControl, IDisposable
{
    public event EventHandler<string> TextureSelected;
    public event EventHandler<IEnumerable<string>> HighlightedTexturesChanged;

    private readonly ScrollViewer _scrollViewer;
    private readonly WrapPanel _wrapPanel;
    private readonly List<string> _textures = new();
    private readonly HashSet<string> _selection = new(StringComparer.InvariantCultureIgnoreCase);
    private readonly Dictionary<string, TextureTile> _tiles = new(StringComparer.InvariantCultureIgnoreCase);
    private readonly ConcurrentDictionary<string, Bitmap> _thumbnailCache = new(StringComparer.InvariantCultureIgnoreCase);
    private readonly ConcurrentDictionary<string, byte> _loadingThumbnails = new(StringComparer.InvariantCultureIgnoreCase);
    private readonly SemaphoreSlim _loadSemaphore = new(4, 4);

    private TextureCollection _collection;
    private ITextureStreamSource _streamSource;
    private CancellationTokenSource _loadCts = new();
    private string _lastSelectedItem;
    private int _imageSize = 64;
    private bool _allowHighlighting = true;
    private bool _allowMultipleHighlighting;

    public TextureCollection Collection
    {
        get => _collection;
        set
        {
            if (value == _collection) return;
            ResetStreamAndCache();
            _collection = value;
            RebuildTiles();
        }
    }

    public bool AllowHighlighting
    {
        get => _allowHighlighting;
        set
        {
            _allowHighlighting = value;
            if (!_allowHighlighting && _selection.Count > 0)
            {
                _selection.Clear();
                UpdateTileSelectionVisuals();
            }
        }
    }

    public bool AllowMultipleHighlighting
    {
        get => _allowMultipleHighlighting;
        set
        {
            _allowMultipleHighlighting = value;
            if (!_allowMultipleHighlighting && _selection.Count > 1)
            {
                var first = _selection.First();
                _selection.Clear();
                _selection.Add(first);
                UpdateTileSelectionVisuals();
            }
        }
    }

    public int ImageSize
    {
        get => _imageSize;
        set
        {
            if (_imageSize == value) return;
            _imageSize = Math.Max(16, value);
            ClearThumbnailCache();
            RebuildTiles();
        }
    }

    public bool EnableDrag { get; set; }

    public TextureListPanel()
    {
        Background = Brushes.Black;

        _wrapPanel = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            Background = Brushes.Black
        };

        _scrollViewer = new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Background = Brushes.Black,
            Content = _wrapPanel
        };

        Content = _scrollViewer;
    }

    public IEnumerable<string> GetTextureList()
    {
        return _textures.ToList();
    }

    public void SetTextureList(IEnumerable<string> items)
    {
        var list = items?.Where(x => !string.IsNullOrWhiteSpace(x)).ToList() ?? new List<string>();
        _textures.Clear();
        _textures.AddRange(list);

        _selection.IntersectWith(_textures);
        RebuildTiles();
    }

    public IEnumerable<string> GetHighlightedTextures()
    {
        return _selection.ToList();
    }

    public void SetHighlightedTextures(IEnumerable<string> items)
    {
        _selection.Clear();
        if (items != null)
        {
            foreach (var item in items.Where(x => !string.IsNullOrWhiteSpace(x)))
            {
                _selection.Add(item);
                if (!AllowMultipleHighlighting) break;
            }
        }

        Dispatcher.UIThread.Post(UpdateTileSelectionVisuals);
    }

    public void ScrollToTexture(string item)
    {
        if (string.IsNullOrWhiteSpace(item)) return;
        Dispatcher.UIThread.Post(() =>
        {
            if (_tiles.TryGetValue(item, out var tile))
            {
                tile.Container.BringIntoView();
            }
        });
    }

    private void RebuildTiles()
    {
        Dispatcher.UIThread.Post(() =>
        {
            _wrapPanel.Children.Clear();
            _tiles.Clear();

            var size = _imageSize;
            foreach (var name in _textures)
            {
                if (_tiles.ContainsKey(name)) continue;

                var image = new Image
                {
                    Width = size,
                    Height = size,
                    Stretch = Stretch.Uniform,
                    StretchDirection = StretchDirection.DownOnly
                };
                RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.LowQuality);

                var label = new TextBlock
                {
                    Text = name,
                    Foreground = Brushes.White,
                    FontSize = 10,
                    MaxWidth = size + 8,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center
                };

                var stack = new StackPanel
                {
                    Spacing = 2,
                    Children = { image, label }
                };

                var border = new Border
                {
                    Padding = new Thickness(3),
                    Margin = new Thickness(2),
                    BorderThickness = new Thickness(2),
                    BorderBrush = _selection.Contains(name) ? Brushes.DodgerBlue : Brushes.Transparent,
                    Background = _selection.Contains(name) ? new SolidColorBrush(Color.FromArgb(80, 30, 144, 255)) : Brushes.Transparent,
                    Child = stack,
                    Cursor = new Cursor(StandardCursorType.Hand)
                };

                var texName = name;
                border.PointerPressed += (_, e) => OnTilePointerPressed(texName, e);

                var tile = new TextureTile(texName, border, image);
                _tiles[name] = tile;
                _wrapPanel.Children.Add(border);

                if (_thumbnailCache.TryGetValue(name, out var cached))
                {
                    image.Source = cached;
                }
                else
                {
                    _ = LoadThumbnailAsync(texName, image, _loadCts.Token);
                }
            }
        });
    }

    private void OnTilePointerPressed(string item, PointerPressedEventArgs e)
    {
        if (!AllowHighlighting) return;

        var point = e.GetCurrentPoint(this);
        if (!point.Properties.IsLeftButtonPressed) return;

        if (e.ClickCount == 2)
        {
            if (_selection.Contains(item))
            {
                TextureSelected?.Invoke(this, item);
            }
            return;
        }

        var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);

        if (!AllowMultipleHighlighting || (!ctrl && !shift))
        {
            _selection.Clear();
            _selection.Add(item);
            _lastSelectedItem = item;
        }
        else if (ctrl)
        {
            if (!_selection.Add(item))
            {
                _selection.Remove(item);
                _lastSelectedItem = null;
            }
            else
            {
                _lastSelectedItem = item;
            }
        }
        else if (shift && _lastSelectedItem != null)
        {
            var startIdx = _textures.FindIndex(x => string.Equals(x, _lastSelectedItem, StringComparison.InvariantCultureIgnoreCase));
            var endIdx = _textures.FindIndex(x => string.Equals(x, item, StringComparison.InvariantCultureIgnoreCase));
            if (startIdx >= 0 && endIdx >= 0)
            {
                var start = Math.Min(startIdx, endIdx);
                var count = Math.Abs(endIdx - startIdx) + 1;
                for (var i = start; i < start + count; i++)
                {
                    _selection.Add(_textures[i]);
                }
            }
        }

        UpdateTileSelectionVisuals();
        HighlightedTexturesChanged?.Invoke(this, _selection.ToList());
    }

    private void UpdateTileSelectionVisuals()
    {
        foreach (var tile in _tiles.Values)
        {
            var selected = _selection.Contains(tile.Name);
            tile.Container.BorderBrush = selected ? Brushes.DodgerBlue : Brushes.Transparent;
            tile.Container.Background = selected
                ? new SolidColorBrush(Color.FromArgb(80, 30, 144, 255))
                : Brushes.Transparent;
        }
    }

    private async Task LoadThumbnailAsync(string name, Image target, CancellationToken token)
    {
        var collection = _collection;
        if (collection == null || token.IsCancellationRequested) return;
        if (!_loadingThumbnails.TryAdd(name, 0)) return;

        var acquired = false;
        try
        {
            await _loadSemaphore.WaitAsync(token).ConfigureAwait(false);
            acquired = true;
            if (token.IsCancellationRequested) return;

            var ss = _streamSource;
            if (ss == null)
            {
                ss = collection.GetStreamSource();
                _streamSource = ss;
            }

            if (ss == null) return;

            var size = _imageSize;
            var images = await ss.GetImage(name, size, size).ConfigureAwait(false);
            using var sysbmp = images?.FirstOrDefault();
            if (sysbmp == null || token.IsCancellationRequested) return;

            using var ms = new MemoryStream();
            sysbmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            ms.Seek(0, SeekOrigin.Begin);
            var bmp = new Bitmap(ms);

            if (token.IsCancellationRequested)
            {
                bmp.Dispose();
                return;
            }

            var stored = _thumbnailCache.GetOrAdd(name, bmp);
            if (!ReferenceEquals(stored, bmp))
            {
                bmp.Dispose();
            }

            Dispatcher.UIThread.Post(() =>
            {
                if (!token.IsCancellationRequested && _tiles.TryGetValue(name, out var tile) && ReferenceEquals(tile.Image, target))
                {
                    target.Source = stored;
                }
            });
        }
        catch
        {
            // Ignore thumbnail load failures or cancellation during rapid collection switches.
        }
        finally
        {
            _loadingThumbnails.TryRemove(name, out _);
            if (acquired) _loadSemaphore.Release();
        }
    }

    private void ResetStreamAndCache()
    {
        var oldCts = _loadCts;
        _loadCts = new CancellationTokenSource();
        try { oldCts?.Cancel(); } catch { }
        oldCts?.Dispose();

        _streamSource?.Dispose();
        _streamSource = null;

        ClearThumbnailCache();
    }

    private void ClearThumbnailCache()
    {
        foreach (var tile in _tiles.Values)
        {
            tile.Image.Source = null;
        }

        foreach (var kv in _thumbnailCache.ToArray())
        {
            if (_thumbnailCache.TryRemove(kv.Key, out var bmp))
            {
                bmp?.Dispose();
            }
        }
    }

    public void Dispose()
    {
        ResetStreamAndCache();
        _loadCts?.Dispose();
        _loadSemaphore?.Dispose();
    }

    private sealed class TextureTile
    {
        public string Name { get; }
        public Border Container { get; }
        public Image Image { get; }

        public TextureTile(string name, Border container, Image image)
        {
            Name = name;
            Container = container;
            Image = image;
        }
    }
}
