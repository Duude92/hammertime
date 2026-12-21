using Avalonia;
using UI.Rendering.Viewports;
using UI.Rendering;
using Sledge.Rendering;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Sledge.Rendering.Cameras;
using Sledge.Rendering.Engine;
using Sledge.Rendering.Overlay;
using Sledge.Rendering.Viewports;
using Sledge.Rendering.Viewports.ViewportResolver;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Veldrid;
namespace UI.Rendering;

public class ViewportAvHost : NativeControlHost
{
    private static int _nextId = 1;
    private static readonly IntPtr HInstance = Process.GetCurrentProcess().Handle;

    private bool _resizeRequired;
    private bool _forceRender;
    private bool _disposed;
    private TopLevel _attachedTopLevel;

    public int ID { get; private set; }

    public ICamera Camera
    {
        get => _camera;
        set
        {
            _camera = value;
            if (_camera != null)
            {
                _camera.Width = Width > 0 ? (int)Width : 800;
                _camera.Height = Height > 0 ? (int)Height : 600;
            }
        }
    }

    public Control Control => this.Parent as Control;
    public Framebuffer ViewportFramebuffer { get; private set; }
    public IViewportOverlay Overlay { get; set; }
    public Sledge.Rendering.Resources.Texture ViewportRenderTexture { get; private set; }
    public new bool IsFocused { get; set; }

    public IntPtr Hwnd { get; private set; }

    private int _unfocusedCounter = 0;
    private ICamera _camera;
    private GraphicsDevice _device;
    private GraphicsDeviceOptions _options;
    private TextureSampleCount _sampleCount;
    private IViewportResolver _viewportResolver;
    private Texture _mainSceneDepthTexture;
    private Texture _mainSceneColorTexture;
    private Texture _viewportResolvedTexture;
    private Veldrid.Viewport _viewport;

    public event EventHandler<long> OnUpdate;

    public new float Width { get; set; }
    public new float Height { get; set; }

    public Veldrid.Viewport GetViewport() => _viewport;

    public void InitViewport(GraphicsDevice graphics, GraphicsDeviceOptions options, TextureSampleCount sampleCount)
    {
        _device = graphics;
        _options = options;
        _sampleCount = sampleCount;
        ID = _nextId++;
        _viewport = new Veldrid.Viewport(0, 0, Math.Max(1, Width), Math.Max(1, Height), 0, 1);

        // Initialize the offscreen framebuffer immediately so ViewportOverlay can inspect its OutputDescription.
        InitFramebuffer(800, 600, sampleCount);
    }

    public void InitSwapchain()
    {
        var w = (uint)Math.Max(1, Bounds.Width > 0 ? Bounds.Width : Width);
        var h = (uint)Math.Max(1, Bounds.Height > 0 ? Bounds.Height : Height);
        if (w > 10000 || h > 10000) { w = 800; h = 600; }

        if (Camera != null)
        {
            Camera.Width = (int)w;
            Camera.Height = (int)h;
        }

        InitFramebuffer(w, h, _sampleCount);
        UpdateViewportRect(w, h);
        _forceRender = true;
    }

    private void UpdateViewportRect(uint w, uint h)
    {
        float x = 0;
        float y = 0;
        var host = Control;
        if (host != null)
        {
            var top = TopLevel.GetTopLevel(this);
            if (top != null)
            {
                var pt = this.TranslatePoint(new Avalonia.Point(0, 0), top);
                if (pt.HasValue)
                {
                    x = (float)pt.Value.X;
                    y = (float)pt.Value.Y;
                }
            }
        }
        _viewport = new Veldrid.Viewport(x, y, w, h, 0, 1);
    }

    public void InitFramebuffer(TextureSampleCount sampleCount)
    {
        var w = (uint)Math.Max(1, Width > 0 ? Width : Bounds.Width);
        var h = (uint)Math.Max(1, Height > 0 ? Height : Bounds.Height);
        InitFramebuffer(w, h, sampleCount);
    }

    private void InitFramebuffer(uint width, uint height, TextureSampleCount sampleCount)
    {
        _sampleCount = sampleCount;

        //FIXME: viewport/camera sizes
        if (width > 10000 && height > 10000) { width = 800; height = 600; }
        if (width < 1) width = 1;
        if (height < 1) height = 1;

        ViewportRenderTexture?.Dispose();
        ViewportFramebuffer?.Dispose();
        _mainSceneColorTexture?.Dispose();
        _viewportResolvedTexture?.Dispose();
        _mainSceneDepthTexture?.Dispose();

        _mainSceneDepthTexture = _device.ResourceFactory.CreateTexture(TextureDescription.Texture2D(
            width,
            height,
            1,
            1,
            Veldrid.PixelFormat.R32_Float,
            TextureUsage.DepthStencil,
             sampleCount));
        _viewportResolvedTexture = _device.ResourceFactory.CreateTexture(TextureDescription.Texture2D(width, height, 1, 1, Veldrid.PixelFormat.B8_G8_R8_A8_UNorm, TextureUsage.Sampled,
            TextureSampleCount.Count1));
        TextureDescription mainColorDesc = TextureDescription.Texture2D(
            width,
            height,
            1,
            1,
            Veldrid.PixelFormat.B8_G8_R8_A8_UNorm,
            TextureUsage.RenderTarget | TextureUsage.Sampled,
            sampleCount);
        _mainSceneColorTexture = _device.ResourceFactory.CreateTexture(ref mainColorDesc);
        ViewportFramebuffer = _device.ResourceFactory.CreateFramebuffer(new FramebufferDescription(_mainSceneDepthTexture, _mainSceneColorTexture));
        ViewportRenderTexture = new Sledge.Rendering.Resources.Texture(Sledge.Rendering.Engine.Engine.Instance.Context, _viewportResolvedTexture, Sledge.Rendering.Resources.TextureSampleType.Standard);
        if (sampleCount == TextureSampleCount.Count1)
        {
            _viewportResolver = new SingleSampleResolver();
        }
        else
        {
            _viewportResolver = new MultisampledResolver();
        }
    }
    //protected override bool IsInputKey(Keys keyData)
    //{
    //	// Force all keys to be passed to the regular key events
    //	return true;
    //}

    public void Update(long frame)
    {
        if (_resizeRequired)
        {
            var w = (uint)Math.Max(1, Bounds.Width);
            var h = (uint)Math.Max(1, Bounds.Height);
            InitFramebuffer(w, h, _sampleCount);
            UpdateViewportRect(w, h);
            _resizeRequired = false;
            _forceRender = true;
        }

        OnUpdate?.Invoke(this, frame);
    }
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        Focus();
        IsFocused = true;
        base.OnPointerEntered(e);
    }


    protected override void OnPointerExited(PointerEventArgs e)
    {
        IsFocused = false;
        base.OnPointerExited(e);
    }

    private void OnResize(object sender, SizeChangedEventArgs e)
    {
        Width = (float)base.Bounds.Width;
        Height = (float)base.Bounds.Height;
        _resizeRequired = true;
        if (Camera != null)
        {
            Camera.Width = (int)Bounds.Width;
            Camera.Height = (int)Bounds.Height;
        }
    }

    public bool ShouldRender(long frame)
    {
        if (_forceRender)
        {
            _forceRender = false;
            _unfocusedCounter = 0;
            return true;
        }

        if (!IsFocused)
        {
            _unfocusedCounter++;

            // Update every 10th frame
            if (_unfocusedCounter % 10 != 0)
            {
                return false;
            }
        }

        _unfocusedCounter = 0;
        return true;
    }

    protected void Dispose(bool disposing)
    {
        if (_disposed) return;
        _disposed = true;

        if (disposing)
        {
            this.SizeChanged -= OnResize;
            if (_attachedTopLevel != null)
            {
                _attachedTopLevel.PointerMoved -= Top_PointerMoved;
                _attachedTopLevel = null;
            }

            Overlay?.Dispose();
            ViewportRenderTexture?.Dispose();
            ViewportFramebuffer?.Dispose();
            _mainSceneColorTexture?.Dispose();
            _mainSceneDepthTexture?.Dispose();
            _viewportResolvedTexture?.Dispose();

            ViewportRenderTexture = null;
            ViewportFramebuffer = null;
            _mainSceneColorTexture = null;
            _mainSceneDepthTexture = null;
            _viewportResolvedTexture = null;
        }
    }

    public void ResolveRenderTexture(CommandList commandList)
    {
        _viewportResolver.ResolveTexture(commandList, _mainSceneColorTexture, _viewportResolvedTexture);
    }
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
    protected override IPlatformHandle CreateNativeControlCore(IPlatformHandle parent)
    {
        var parentHwnd = parent.Handle;
        var handle = base.CreateNativeControlCore(parent);
        var childHwnd = handle.Handle;

        // Keep hit testing routed through Avalonia. Avalonia's NativeControlHost parent
        // HWND is WS_EX_LAYERED; setting WS_EX_TRANSPARENT on it (and on the child HWND)
        // makes Win32 route all pointer and wheel events through to the Avalonia TopLevel.
        var parentExStyle = GetWindowLongPtr(parentHwnd, GwlExStyle);
        SetWindowLongPtr(parentHwnd, GwlExStyle,
            new IntPtr(parentExStyle.ToInt64() | WsExTransparent));

        var childExStyle = GetWindowLongPtr(childHwnd, GwlExStyle);
        SetWindowLongPtr(childHwnd, GwlExStyle,
            new IntPtr(childExStyle.ToInt64() | WsExTransparent));

        Hwnd = childHwnd;
        if (_device != null)
        {
            InitSwapchain();
        }

        return handle;
    }

    protected override void DestroyNativeControlCore(IPlatformHandle control)
    {
        using (Sledge.Rendering.Engine.Engine.Instance?.Pause())
        {
            Hwnd = IntPtr.Zero;
        }
        base.DestroyNativeControlCore(control);
    }

    public ViewportAvHost()
    {
        this.SizeChanged += OnResize;
        Camera = new PerspectiveCamera { Width = (int)800, Height = (int)600 };
        this.AttachedToLogicalTree += (s, e) =>
        {
            var top = e.Root as TopLevel;
            if (top != null)
            {
                _attachedTopLevel = top;
                top.PointerMoved += Top_PointerMoved;
            }
        };
        this.DetachedFromLogicalTree += (s, e) =>
        {
            if (_attachedTopLevel != null)
            {
                _attachedTopLevel.PointerMoved -= Top_PointerMoved;
                _attachedTopLevel = null;
            }
        };
    }
    private void Top_PointerMoved(object sender, PointerEventArgs e)
    {
        var pos = e.GetPosition(this);
        var inside = pos.X >= 0 && pos.Y >= 0 && pos.X <= Bounds.Width && pos.Y <= Bounds.Height;
        if (inside && !this.IsFocused)
        {
            this.OnPointerEntered(e);
        }
        else if (!inside && this.IsFocused)
        {
            this.OnPointerExited(e);
        }
    }
    private const int GwlExStyle = -20;
    private const int WsExTransparent = 0x00000020;

    private static IntPtr GetWindowLongPtr(IntPtr hwnd, int index) => IntPtr.Size == 8
        ? GetWindowLongPtr64(hwnd, index)
        : new IntPtr(GetWindowLong32(hwnd, index));

    private static IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value) => IntPtr.Size == 8
        ? SetWindowLongPtr64(hwnd, index, value)
        : new IntPtr(SetWindowLong32(hwnd, index, unchecked((int)value.ToInt64())));

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hwnd, int index, IntPtr value);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static extern int GetWindowLong32(IntPtr hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static extern int SetWindowLong32(IntPtr hwnd, int index, int value);
}
public partial class ViewportAv : UserControl, IAvaloniaViewport
{
    public ViewportAv()
    {
        InitializeComponent();
        this.Background = Brushes.Transparent;
        this.Focusable = true;
    }

    public int ID => ViewportHost.ID;

    public ICamera Camera { get => ViewportHost.Camera; set => ViewportHost.Camera = value; }

    public IViewportOverlay Overlay => ViewportHost.Overlay;

    public Framebuffer ViewportFramebuffer => ViewportHost.ViewportFramebuffer;

    public Sledge.Rendering.Resources.Texture ViewportRenderTexture => ViewportHost.ViewportRenderTexture;

    public Veldrid.Viewport GetViewport() => ViewportHost.GetViewport();

    public void InitSwapchain() => ViewportHost.InitSwapchain();

    int IViewport.Width => (int)ViewportHost.Width;

    int IViewport.Height => (int)ViewportHost.Height;

    public Control Control => ViewportHost.Control;

    public event EventHandler<long> OnUpdate
    {
        add => ViewportHost.OnUpdate += value;
        remove => ViewportHost.OnUpdate -= value;
    }
    public event EventHandler Disposed;

    public void CreateViewportHost(GraphicsDevice graphics, GraphicsDeviceOptions options, TextureSampleCount sampleCount)
    {
        ViewportHost.InitViewport(graphics, options, sampleCount);
        CreateOverlay();
    }
    public void CreateOverlay() => ViewportHost.Overlay = new ViewportOverlay(this);

    private bool _disposed;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Disposed?.Invoke(this, EventArgs.Empty);
        ViewportHost.Dispose();
    }

    public T GetControl<T>() where T : class => ViewportHost.Control is T ? ViewportHost.Control as T : null;
    public void InitFramebuffer(TextureSampleCount sampleCount) => ViewportHost.InitFramebuffer(sampleCount);

    public void ResolveRenderTexture(CommandList commandList) => ViewportHost.ResolveRenderTexture(commandList);

    public bool ShouldRender(long frame) => ViewportHost.ShouldRender(frame);

    public void Update(long frame) => ViewportHost.Update(frame);
}
