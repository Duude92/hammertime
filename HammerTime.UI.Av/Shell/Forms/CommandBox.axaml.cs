using System;
using UI.Shell.Commands;
using UI.Shell.Forms;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Sledge.Shell.Commands;

namespace UI.Shell.Forms
{
    public partial class CommandBox : Window
    {
        private int _activeComponentIndex;
        private bool _activating;
        private readonly List<IActivatorProvider> _providers;

        public CommandBox()
        {
            InitializeComponent();
            if (Design.IsDesignMode)
            {
                return;
            }
            _providers = Sledge.Common.Container.GetMany<IActivatorProvider>().ToList();

            SearchBox.TextChanged += SearchBoxTextChanged;
            AddHandler(KeyDownEvent, SearchBoxKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);

            Opened += (_, _) =>
            {
                UpdateFilter();
                SearchBox.Focus();
            };
            Deactivated += (_, _) =>
            {
                if (!_activating) Close();
            };
        }

        private void SearchBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
                return;
            }

            if (e.Key == Key.Down)
            {
                e.Handled = true;
                var max = SearchResults.Children.OfType<CommandItem>().Count() - 1;
                if (_activeComponentIndex < max) _activeComponentIndex++;
                UpdateActiveComponent();
                return;
            }

            if (e.Key == Key.Up)
            {
                e.Handled = true;
                if (_activeComponentIndex > 0) _activeComponentIndex--;
                UpdateActiveComponent();
                return;
            }

            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                var list = SearchResults.Children.OfType<CommandItem>().ToList();
                if (_activeComponentIndex >= 0 && _activeComponentIndex < list.Count)
                {
                    var item = list[_activeComponentIndex];
                    _ = Activate(item.Activator);
                }
            }
        }

        private void SearchBoxTextChanged(object sender, TextChangedEventArgs e)
        {
            _activeComponentIndex = 0;
            UpdateFilter();
        }

        private void UpdateFilter()
        {
            SearchResults.Children.Clear();

            if (string.IsNullOrWhiteSpace(SearchBox.Text))
            {
                SearchResults.Children.Add(new TextBlock
                {
                    Text = "Search results will appear here",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(4, 6),
                    Opacity = 0.7
                });
                return;
            }

            var keywords = SearchBox.Text.Trim();
            var result = _providers.SelectMany(p => p.SearchActivators(keywords)).Take(10).ToList();

            if (result.Count == 0)
            {
                SearchResults.Children.Add(new TextBlock
                {
                    Text = "No matching commands",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(4, 6),
                    Opacity = 0.7
                });
                return;
            }

            foreach (var x in result)
            {
                SearchResults.Children.Add(new CommandItem(x, this));
            }

            UpdateActiveComponent();
        }

        public void SetActiveComponent(CommandItem item)
        {
            var idx = SearchResults.Children.OfType<CommandItem>().ToList().IndexOf(item);
            if (idx >= 0)
            {
                _activeComponentIndex = idx;
                UpdateActiveComponent();
            }
        }

        private void UpdateActiveComponent()
        {
            var list = SearchResults.Children.OfType<CommandItem>().ToList();
            for (var i = 0; i < list.Count; i++)
            {
                list[i].Active = i == _activeComponentIndex;
            }
        }

        public async Task Activate(IActivator activator)
        {
            if (_activating) return;
            _activating = true;
            Hide();
            try
            {
                await activator.Activate();
            }
            finally
            {
                Close();
            }
        }

        public sealed class CommandItem : Border
        {
            public IActivator Activator { get; }

            private readonly CommandBox _owner;
            private bool _active;

            public bool Active
            {
                get => _active;
                set
                {
                    _active = value;
                    UpdateActive();
                }
            }
            public CommandItem()
            {
            }
            public CommandItem(IActivator activator, CommandBox owner)
            {
                Activator = activator;
                _owner = owner;
                Height = 26;
                Padding = new Thickness(6, 0);
                BorderThickness = new Thickness(1);
                CornerRadius = new CornerRadius(2);
                Cursor = new Cursor(StandardCursorType.Hand);
                Classes.Add("command-item");

                Child = new TextBlock
                {
                    Text = activator.Name,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };

                PointerEntered += (_, _) => _owner.SetActiveComponent(this);
                PointerPressed += (_, e) =>
                {
                    if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                    {
                        e.Handled = true;
                        _ = _owner.Activate(Activator);
                    }
                };
            }

            private void UpdateActive()
            {
                Classes.Set("active", _active);
            }
        }
    }
}
