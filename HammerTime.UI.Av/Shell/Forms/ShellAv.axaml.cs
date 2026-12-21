using Avalonia;
using UI.Shell.Input;
using UI.Shell.Registers;
using UI.Common;
using Sledge.Shell;
using UI.Shell.Forms;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Shapes;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using LogicAndTrick.Oy;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using Sledge.Common.Shell.Documents;
using Sledge.Common.Shell.Settings;
using Sledge.Common.Translations;
using Sledge.Common.Transport;
using Sledge.Common;
using UI.Shell.FileDialog;
using Sledge.Shell.Registers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Sledge.Shell.Input;
using Avalonia.Input;
using Avalonia.Diagnostics;
using Path = System.IO.Path;

namespace UI.Shell.Forms
{
    /// <summary>
    /// The application's base window
    /// </summary>
    [Export]
    [Export("Shell", typeof(Window))]
    [Export("Shell", typeof(IApp))]
    [Export(typeof(ISettingsContainer))]
    [AutoTranslate]
    internal partial class Shell : BaseForm, ISettingsContainer, IApp
    {
        private readonly object _lock = new object();

        private readonly Lazy<Bootstrapper> _bootstrapper;
        private readonly Lazy<DocumentRegister> _documentRegister;
        private readonly Lazy<ITranslationStringProvider> _translation;
        private AvaloniaKeyboardState _keyboardState => KeyboardState.Provider as AvaloniaKeyboardState;
        private event EventHandler _applicationExit;

        public new string Title { get; set; } = "Sledge Shell";

        private bool _suppressTabChanged;
        private ShellDockRegion _rightDockRegion;
        private ShellDockRegion _bottomDockRegion;

        public string UnsavedChanges { get; set; } = "Unsaved changes in file";
        public string SaveChangesToFile { get; set; } = "Save changes to {0}?";
        public bool ValuesLoaded { get; private set; } = false;

        internal StackPanel ToolStrip => TopToolStripPanel;

        public Shell()
        {

            InitializeComponent();
        }

        [ImportingConstructor]
        public Shell(
            [Import] Lazy<Bootstrapper> bootstrapper,
            [Import] Lazy<DocumentRegister> documentRegister,
            [Import] Lazy<ITranslationStringProvider> translation
        )
        {
#if DEBUG
            this.AttachDevTools();
#endif
            _bootstrapper = bootstrapper;
            _documentRegister = documentRegister;
            _translation = translation;

            AvaloniaXamlLoader.Load(this);

            InitializeComponent();
            KeyboardState.Provider = _keyboardState;
            InitializeShell();
            if (Application.Current?.ApplicationLifetime is IControlledApplicationLifetime lifetime)
            {
                lifetime.Exit += (sender, args) => _applicationExit?.Invoke(sender, args);
            }
            this.Opened += (s, e) => OnLoaded1(null);
            this.KeyDown += (s, e) =>
            {
                _keyboardState.KeyDown(e.Key, e.KeyModifiers);

            };
            this.KeyUp += (s, e) =>
            {
                _keyboardState.KeyUp(e.Key, e.KeyModifiers);
            };
            this.Deactivated += (s, e) =>
            {
                _keyboardState?.Clear();
            };
            this.PointerPressed += (s, e) =>
            {
                _keyboardState?.UpdateModifiers(e.KeyModifiers);
                if (e.Properties.IsLeftButtonPressed) _keyboardState.MouseButtons |= EditorMouseButtons.Left;
                if (e.Properties.IsRightButtonPressed) _keyboardState.MouseButtons |= EditorMouseButtons.Right;
                if (e.Properties.IsMiddleButtonPressed) _keyboardState.MouseButtons |= EditorMouseButtons.Middle;
            };
            this.PointerReleased += (s, e) =>
            {
                _keyboardState?.UpdateModifiers(e.KeyModifiers);
                var released = e.Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonReleased ? EditorMouseButtons.Left :
                    e.Properties.PointerUpdateKind == PointerUpdateKind.RightButtonReleased ? EditorMouseButtons.Right :
                    e.Properties.PointerUpdateKind == PointerUpdateKind.MiddleButtonReleased ? EditorMouseButtons.Middle : EditorMouseButtons.None;
                _keyboardState.MouseButtons &= ~released;
            };
        }

        public event EventHandler ApplicationExit
        {
            add => _applicationExit += value;
            remove => _applicationExit -= value;
        }

        bool IControl.InvokeRequired => !Dispatcher.UIThread.CheckAccess();
        bool IControl.IsHandleCreated => IsLoaded;

        object IControl.Invoke(Delegate method)
        {
            return ((IControl)this).InvokeRequired
                ? InvokeOnUiThread(method).GetAwaiter().GetResult()
                : method.DynamicInvoke();
        }

        object IControl.EndInvoke(IAsyncResult result)
        {
            return ((Task<object>)result).GetAwaiter().GetResult();
        }

        IAsyncResult IControl.BeginInvoke(Delegate method)
        {
            return InvokeOnUiThread(method);
        }

        private static async Task<object> InvokeOnUiThread(Delegate method)
        {
            return await Dispatcher.UIThread.InvokeAsync(() => method.DynamicInvoke());
        }

        Sledge.Common.DialogResult IForm.ShowDialog()
        {
            Show();
            return Sledge.Common.DialogResult.None;
        }
        /// <summary>
        /// Setup the shell pre-startup
        /// </summary>
        private void InitializeShell()
        {
            DocumentTabs.Items.Clear();
            DocumentTabs.SelectionChanged += TabChanged;

            _rightDockRegion = new ShellDockRegion(
                "RightSidebar",
                RightSidebar,
                RightSplitter,
                RightToggleButton,
                () => WorkspaceGrid.ColumnDefinitions[2].Width,
                v => WorkspaceGrid.ColumnDefinitions[2].Width = v,
                260,
                "▸",
                "◂");
            _bottomDockRegion = new ShellDockRegion(
                "BottomSidebar",
                BottomSidebar,
                BottomSplitter,
                BottomToggleButton,
                () => DocumentAreaGrid.RowDefinitions[2].Height,
                v => DocumentAreaGrid.RowDefinitions[2].Height = v,
                115,
                "▾",
                "▴");

            Oy.Subscribe<List<string>>("Shell:InstanceOpened", async a => await Dispatcher.UIThread.InvokeAsync(() => InstanceOpened(a)));

            Oy.Subscribe<IDocument>("Document:Opened", async d => await Dispatcher.UIThread.InvokeAsync(() => OpenDocument(d)));
            Oy.Subscribe<IDocument>("Document:Closed", async d => await Dispatcher.UIThread.InvokeAsync(() => CloseDocument(d)));
            Oy.Subscribe<IDocument>("Document:Changed", async d => await Dispatcher.UIThread.InvokeAsync(() => DocumentChanged(d)));
            Oy.Subscribe<IDocument>("Document:Activated", async d => await Dispatcher.UIThread.InvokeAsync(() => DocumentActivated(d)));
            Oy.Subscribe<DocumentCloseMessage>("Document:RequestClose", async d => await Dispatcher.UIThread.InvokeAsync(() => DocumentRequestClose(d)));

            Oy.Subscribe<string>("Shell:OpenCommandBox", async o => await Dispatcher.UIThread.InvokeAsync(() => OpenCommandBox(o)));

            Oy.Subscribe<Exception>("Shell:UnhandledException", ShowExceptionDialog);
            Oy.Subscribe<Exception>("Shell:UnhandledExceptionOnce", ShowExceptionDialogOnce);
        }

        // Error handling

        internal IEnumerable<ShellDockRegion> GetDockPanels()
        {
            if (_rightDockRegion != null) yield return _rightDockRegion;
            if (_bottomDockRegion != null) yield return _bottomDockRegion;
        }

        internal sealed class ShellDockRegion
        {
            private readonly Control _panel;
            private readonly GridSplitter _splitter;
            private readonly Button _toggleButton;
            private readonly Func<GridLength> _getLength;
            private readonly Action<GridLength> _setLength;
            private readonly string _expandedGlyph;
            private readonly string _collapsedGlyph;
            private bool _hidden;
            private int _savedDimension;

            public string Name { get; }

            public bool Hidden
            {
                get => _hidden;
                set
                {
                    if (_hidden == value) return;
                    if (value)
                    {
                        var current = (int)Math.Round(_getLength().Value);
                        if (current >= 60) _savedDimension = current;
                    }
                    _hidden = value;
                    Apply();
                }
            }

            public int DockDimension
            {
                get
                {
                    if (!_hidden)
                    {
                        var current = (int)Math.Round(_getLength().Value);
                        if (current >= 60) _savedDimension = current;
                    }
                    return _savedDimension;
                }
                set
                {
                    if (value < 60) return;
                    _savedDimension = value;
                    if (!_hidden)
                    {
                        _setLength(new GridLength(_savedDimension, GridUnitType.Pixel));
                    }
                }
            }

            public ShellDockRegion(
                string name,
                Control panel,
                GridSplitter splitter,
                Button toggleButton,
                Func<GridLength> getLength,
                Action<GridLength> setLength,
                int defaultDimension,
                string expandedGlyph,
                string collapsedGlyph)
            {
                Name = name;
                _panel = panel;
                _splitter = splitter;
                _toggleButton = toggleButton;
                _getLength = getLength;
                _setLength = setLength;
                _savedDimension = defaultDimension;
                _expandedGlyph = expandedGlyph;
                _collapsedGlyph = collapsedGlyph;

                _toggleButton.Click += (_, _) => Hidden = !Hidden;
                Apply();
            }

            private void Apply()
            {
                _panel.IsVisible = !_hidden;
                _splitter.IsVisible = !_hidden;
                _setLength(_hidden
                    ? new GridLength(0, GridUnitType.Pixel)
                    : new GridLength(_savedDimension, GridUnitType.Pixel));
                _toggleButton.Content = _hidden ? _collapsedGlyph : _expandedGlyph;
            }
        }

        private readonly object _exceptionQueueLock = new object();
        private readonly Queue<Exception> _exceptionQueue = new Queue<Exception>();
        private bool _isShowingExceptionDialog;

        private Task ShowExceptionDialog(Exception obj)
        {
            if (obj == null) return Task.CompletedTask;

            lock (_exceptionQueueLock)
            {
                _exceptionQueue.Enqueue(obj);
                if (_isShowingExceptionDialog) return Task.CompletedTask;
                _isShowingExceptionDialog = true;
            }

            Dispatcher.UIThread.Post(async () =>
            {
                while (true)
                {
                    Exception next;
                    lock (_exceptionQueueLock)
                    {
                        if (_exceptionQueue.Count == 0)
                        {
                            _isShowingExceptionDialog = false;
                            return;
                        }
                        next = _exceptionQueue.Dequeue();
                    }

                    try
                    {
                        var ed = new ExceptionWindowAv(next);
                        if (IsVisible)
                        {
                            await ed.ShowDialog(this);
                        }
                        else
                        {
                            var tcs = new TaskCompletionSource<bool>();
                            ed.Closed += (s, e) => tcs.TrySetResult(true);
                            ed.Show();
                            await tcs.Task;
                        }
                    }
                    catch
                    {
                        // Avoid crashing the UI thread if showing the exception window itself fails
                    }
                }
            }, DispatcherPriority.Send);

            return Task.CompletedTask;
        }

        private Task ShowExceptionDialogOnce(Exception obj)
        {
            return ShowException(obj) ? ShowExceptionDialog(obj) : Task.CompletedTask;
        }

        private readonly HashSet<string> _shownExceptions = new HashSet<string>(StringComparer.InvariantCultureIgnoreCase);

        private string GetExceptionData(Exception exception)
        {
            return exception == null ? "" : $"{exception.Message}|{exception.StackTrace}|{GetExceptionData(exception.InnerException)}";
        }

        private bool ShowException(Exception exception)
        {
            var exData = GetExceptionData(exception);
            lock (_shownExceptions)
            {
                if (_shownExceptions.Contains(exData)) return false;

                _shownExceptions.Add(exData);
                return true;
            }
        }

        // Lifecycle

        private async Task InstanceOpened(IEnumerable<string> args)
        {
            foreach (var arg in args.Skip(1))
            {
                Sledge.Common.Logging.Log.Debug(nameof(Shell), $"Command line: `{arg}`");
                if (!File.Exists(arg)) continue;

                await _documentRegister.Value.OpenDocument(arg);
            }
        }

        protected async void OnLoaded1(RoutedEventArgs e)
        {
            // Bootstrap the shell
            _bootstrapper.Value.UIStartup();

            await _bootstrapper.Value.Startup();
            await _bootstrapper.Value.Initialise();
            await PostLoad();

            // Set up bootstrapping for shutdown
            Closing += DoClosing;

            base.Title = Title;
        }

        private async Task PostLoad()
        {
            if (_openDocuments != null && _openLastFiles)
            {
                foreach (var dp in _openDocuments)
                {
                    await _documentRegister.Value.OpenDocument(dp.ToPointer(), dp.Loader);
                }
            }
            await Oy.Publish("Shell:InstanceOpened", Environment.GetCommandLineArgs().ToList());
        }

        private void PersistCurrentOpenDocumentList()
        {
            _openDocuments = new List<LoadedDocument>();
            lock (_lock)
            {
                foreach (var d in _documentRegister.Value.OpenDocuments)
                {
                    var pointer = _documentRegister.Value.GetDocumentPointer(d);
                    if (pointer == null) continue;

                    var dp = new LoadedDocument(pointer);
                    _openDocuments.Add(dp);
                }
            }
        }

        private void CancelClose(object sender, CancelEventArgs e) => e.Cancel = true;

        private async void DoClosing(object sender, CancelEventArgs e)
        {
            e.Cancel = true;
            Closing -= DoClosing;
            Closing += CancelClose;

            await Task.Yield();

            // Save any unsaved documents
            if (!await SaveUnsavedDocuments())
            {
                Closing += DoClosing;
                Closing -= CancelClose;
                return;
            }

            // Save the list of documents so we can re-open them next time
            PersistCurrentOpenDocumentList();

            // We've already asked the user if they want to save and they've either saved
            // or chosen to discard changes, so we force the close now.
            foreach (var doc in _documentRegister.Value.OpenDocuments.ToList())
            {
                await _documentRegister.Value.ForceCloseDocument(doc);
            }

            // Close anything else
            if (!await _bootstrapper.Value.ShuttingDown())
            {
                Closing += DoClosing;
                Closing -= CancelClose;
                return;
            }

            // Unsubscribe the event (no infinite loops!) and close for good
            Closing -= CancelClose;
            //Enabled = false;
            await _bootstrapper.Value.Shutdown();
            //Dispatcher.UIThread.InvokeSync(() => {
            Dispatcher.UIThread.Invoke(() =>
            {
                _bootstrapper.Value.UIShutdown();
            });
            Close();
        }

        private async Task<bool> SaveUnsavedDocuments()
        {
            var unsaved = _documentRegister.Value.OpenDocuments.Where(x => x.HasUnsavedChanges).ToList();
            if (!unsaved.Any()) return true; // nothing unsaved

            DialogResult result;

            var d = new SaveChangesForm(unsaved);

            d.Translate(_translation.Value);
            //d.Owner = this;
            result = await d.ShowDialogAsync(this);


            // Don't continue
            if (result == DialogResult.Cancel) return false;

            // Discard changes and continue
            if (result == DialogResult.No) return true;

            // Save changes and continue
            foreach (var doc in unsaved)
            {
                await SaveDocument(doc);
            }

            return true;
        }

        /// <summary>
        /// Get the list of docking panels in the shell
        /// </summary>
        /// <returns>The list of docking panels</returns>
        //internal IEnumerable<DockedPanelAv> GetDockPanels()
        //{
        //	yield return LeftSidebar;
        //	yield return RightSidebar;
        //	yield return BottomSidebar;
        //}

        // Subscriptions

        /// <summary>
        /// A document has been opened, add a tab for it
        /// </summary>
        private Task OpenDocument(IDocument document)
        {
            lock (_lock)
            {
                TabItem page = null;
                var header = new DocumentTabHeader(document, () =>
                {
                    if (page != null) RequestClose(DocumentTabs, DocumentTabs.Items.IndexOf(page));
                });

                page = new TabItem
                {
                    Header = header,
                    Tag = document
                };
                page.PointerPressed += (s, e) =>
                {
                    if (e.GetCurrentPoint(page).Properties.IsMiddleButtonPressed)
                    {
                        e.Handled = true;
                        RequestClose(DocumentTabs, DocumentTabs.Items.IndexOf(page));
                    }
                };

                _suppressTabChanged = true;
                try
                {
                    DocumentTabs.Items.Add(page);
                }
                finally
                {
                    _suppressTabChanged = false;
                }
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// A document has been activated, ensure the correct tab is selected
        /// </summary>
        private void DocumentActivated(IDocument document)
        {
            var tab = DocumentTabs.Items.OfType<TabItem>().FirstOrDefault(x => x.Tag == document);
            if (tab != null)
            {
                var idx = DocumentTabs.Items.IndexOf(tab);
                if (idx >= 0 && DocumentTabs.SelectedIndex != idx)
                {
                    _suppressTabChanged = true;
                    try
                    {
                        DocumentTabs.SelectedIndex = idx;
                    }
                    finally
                    {
                        _suppressTabChanged = false;
                    }
                }
            }

            // Update the window title & other things
            if (document == null || document is NoDocument)
            {
                DocumentContainer.Children.Clear();
                base.Title = Title;
            }
            else
            {
                var currentControl = DocumentContainer.Children.OfType<Avalonia.Controls.Control>().FirstOrDefault();
                if (currentControl != document.Control)
                {
                    DocumentContainer.Children.Clear();
                    DocumentContainer.Children.Add((Control)document.Control);
                    //DocumentContainer.Children[0].Dock = DockStyle.Fill;
                }

                base.Title = Title + @" - " + document.Name;
            }
        }

        /// <summary>
        /// A document has been closed, remove the tab for it
        /// </summary>
        private Task CloseDocument(IDocument document)
        {
            var page = DocumentTabs.Items.OfType<TabItem>().FirstOrDefault(x => x.Tag == document);
            if (page != null)
            {
                var wasSelected = ReferenceEquals(DocumentTabs.SelectedItem, page);
                var index = DocumentTabs.Items.IndexOf(page);
                DocumentTabs.Items.Remove(page);

                if (wasSelected && DocumentTabs.Items.Count > 0 && DocumentTabs.SelectedIndex < 0)
                {
                    DocumentTabs.SelectedIndex = Math.Min(index, DocumentTabs.Items.Count - 1);
                }
            }
            return Task.CompletedTask;
        }

        /// <summary>
        /// A document has changed, make sure the tab has the correct properties
        /// </summary>
        private Task DocumentChanged(IDocument document)
        {
            var page = DocumentTabs.Items.OfType<TabItem>().FirstOrDefault(x => x.Tag == document);
            if (page != null && document != null)
            {
                if (page.Header is DocumentTabHeader header)
                {
                    header.Update(document);
                }
                else
                {
                    page.Header = document.Name;
                }
            }

            if ((DocumentTabs.SelectedItem as TabItem)?.Tag is IDocument sd)
            {
                base.Title = Title + @" - " + sd.Name;
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// A request to close a document has been made, prompt the user to save changes
        /// or cancel the request.
        /// </summary>
        private async Task DocumentRequestClose(DocumentCloseMessage msg)
        {
            var doc = msg.Document;
            if (doc.HasUnsavedChanges)
            {
                var box = MessageBoxManager.GetMessageBoxStandard(
                    UnsavedChanges,
                    String.Format(SaveChangesToFile, doc.Name),
                    ButtonEnum.YesNoCancel,
                    MsBox.Avalonia.Enums.Icon.Question);
                var r = await box.ShowWindowDialogAsync(this);
                if (r == ButtonResult.Cancel || r == ButtonResult.None)
                {
                    msg.Cancel();
                    return;
                }

                if (r == ButtonResult.Yes)
                {
                    if (!await SaveDocument(doc))
                    {
                        msg.Cancel();
                    }
                }
            }
        }

        /// <summary>
        /// Save a document, prompting for a file name if needed
        /// </summary>
        private async Task<bool> SaveDocument(IDocument doc)
        {
            var filename = doc.FileName;

            if (String.IsNullOrWhiteSpace(filename) || !Directory.Exists(Path.GetDirectoryName(filename)))
            {
                var filter = _documentRegister.Value.GetSupportedFileExtensions(doc)
                    .Select(x => x.Description + "|" + String.Join(";", x.Extensions.Select(ex => "*" + ex)))
                    .ToList();

                var sfd = new FileDialogAdapter(true) { Filter = String.Join("|", filter) };
                if (await sfd.ShowDialogAsync() != DialogResult.OK) return false;
                filename = sfd.FileName;
            }

            return await _documentRegister.Value.SaveDocument(doc, filename);
        }

        private Task OpenCommandBox(string obj)
        {
            var cb = new CommandBox();
            var scaling = RenderScaling > 0 ? RenderScaling : 1.0;
            var x = Position.X + (int)Math.Round(((Bounds.Width - cb.Width) / 2.0) * scaling);
            var y = Position.Y + (int)Math.Round(((Bounds.Height - 300) / 4.0) * scaling);
            cb.WindowStartupLocation = WindowStartupLocation.Manual;
            cb.Position = new PixelPoint(x, y);
            cb.Show(this);
            return Task.CompletedTask;
        }

        // Form events

        private void TabChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressTabChanged) return;
            _documentRegister.Value.ActivateDocument((DocumentTabs.SelectedItem as TabItem)?.Tag as IDocument);
        }

        private void RequestClose(object sender, int index)
        {
            if (index >= 0 && index < DocumentTabs.Items.Count && DocumentTabs.Items[index] is TabItem tab && tab.Tag is IDocument doc)
            {
                _documentRegister.Value.RequestCloseDocument(doc);
            }
        }

        private sealed class DocumentTabHeader : StackPanel
        {
            private readonly Ellipse _dirtyIndicator;
            private readonly TextBlock _titleText;

            public DocumentTabHeader(IDocument document, Action onClose)
            {
                Orientation = Orientation.Horizontal;
                Spacing = 6;
                VerticalAlignment = VerticalAlignment.Center;

                _dirtyIndicator = new Ellipse
                {
                    Width = 6,
                    Height = 6,
                    Fill = Brushes.OrangeRed,
                    VerticalAlignment = VerticalAlignment.Center,
                    IsVisible = document.HasUnsavedChanges
                };

                _titleText = new TextBlock
                {
                    Text = document.Name,
                    VerticalAlignment = VerticalAlignment.Center
                };

                var closeIcon = new Avalonia.Controls.Shapes.Path
                {
                    Data = Geometry.Parse("M 0,0 L 7,7 M 7,0 L 0,7"),
                    StrokeThickness = 1.2,
                    Width = 7,
                    Height = 7
                };

                var closeButton = new Button
                {
                    Content = closeIcon
                };
                closeButton.Classes.Add("tab-close-button");
                closeButton.Click += (s, e) =>
                {
                    e.Handled = true;
                    onClose();
                };

                Children.Add(_dirtyIndicator);
                Children.Add(_titleText);
                Children.Add(closeButton);
            }

            public void Update(IDocument document)
            {
                _titleText.Text = document.Name;
                _dirtyIndicator.IsVisible = document.HasUnsavedChanges;
            }
        }

        // Settings
        private List<LoadedDocument> _openDocuments;
        [Setting("OpenLastFiles")] public bool _openLastFiles = false;

        string ISettingsContainer.Name => "Sledge.Shell";

        public IEnumerable<SettingKey> GetKeys()
        {
            yield return new SettingKey("Autosaving", "OpenLastFiles", typeof(bool));
        }

        public void LoadValues(ISettingsStore store)
        {
            _openDocuments = store.Get<LoadedDocument[]>("OpenDocuments")?.ToList();
            _openLastFiles = store.Get<bool>("OpenLastFiles");
            ValuesLoaded = true;
        }

        public void StoreValues(ISettingsStore store)
        {
            store.Set("OpenDocuments", _openDocuments?.ToArray());
            store.Set("OpenLastFiles", _openLastFiles);
        }

        private class LoadedDocument
        {
            public string Loader { get; set; }
            public string FileName { get; set; }
            public Dictionary<string, string> Metadata { get; set; }

            // ReSharper disable once UnusedMember.Local
            // Don't delete this, it's used for reflection
            public LoadedDocument()
            {
                Metadata = new Dictionary<string, string>();
            }

            public LoadedDocument(SerialisedObject pointer)
            {
                Metadata = new Dictionary<string, string>();
                Loader = pointer.Name;
                foreach (var pp in pointer.Properties) Metadata[pp.Key] = pp.Value;
                FileName = pointer.Get<string>("FileName");
            }

            public DocumentPointer ToPointer()
            {
                var so = new DocumentPointer(Loader);
                foreach (var m in Metadata) so.Set(m.Key, m.Value);
                so.FileName = FileName;
                return so;
            }
        }

    }
}
