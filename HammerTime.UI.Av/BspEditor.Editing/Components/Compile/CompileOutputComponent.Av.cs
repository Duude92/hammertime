using System;
using Sledge.BspEditor.Editing;
using UI.Shell;
using UI.BspEditor.Editing.Components.Compile;
using System.Collections.Concurrent;
using System.ComponentModel.Composition;
using System.Drawing;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using LogicAndTrick.Oy;
using Sledge.BspEditor.Compile;
using Sledge.Common.Shell.Components;
using Sledge.Common.Shell.Context;
using Sledge.Common.Translations;
using Sledge.Shell;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using System.Linq;
using Color = System.Drawing.Color;
using FontFamily = Avalonia.Media.FontFamily;

namespace UI.BspEditor.Editing.Components.Compile
{
	[AutoTranslate]
	[Export(typeof(IBottomTabComponent))]
	public class CompileOutputComponent : IBottomTabComponent
	{
		private readonly Border _container;
		private readonly ScrollViewer _scrollViewer;
		private readonly SelectableTextBlock _textBlock;

		public string Title { get; set; } = "Compile";
		public string OrderHint => "D";
		public object Control => _container;

		public string CompileCompletedSuccessfully { get; set; }
		public string CompileFailed { get; set; }

		private BufferQueue<Output> _buffer;
		private readonly Subject<int> _queue;

		private async void CopyMenuItem_Click(object sender, EventArgs e)
		{
			var text = _textBlock.SelectedText;
			if (!string.IsNullOrEmpty(text))
			{
				var clipboard = TopLevel.GetTopLevel(_textBlock)?.Clipboard;
				if (clipboard != null) await clipboard.SetTextAsync(text);
			}
		}

		public CompileOutputComponent()
		{
			_textBlock = new SelectableTextBlock
			{
				FontFamily = new FontFamily("Consolas, Courier New, monospace"),
				FontSize = 12,
				TextWrapping = TextWrapping.NoWrap,
				Padding = new Thickness(4)
			};

			var copyMenuItem = new MenuItem { Header = "Copy" };
			copyMenuItem.Click += CopyMenuItem_Click;
			_textBlock.ContextMenu = new ContextMenu
			{
				Items = { copyMenuItem }
			};

			_scrollViewer = new ScrollViewer
			{
				Content = _textBlock,
				HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
				VerticalScrollBarVisibility = ScrollBarVisibility.Auto
			};

			_container = new Border
			{
				Child = _scrollViewer,
				BorderThickness = new Thickness(1),
				BorderBrush = Avalonia.Media.Brushes.Gray
			};


			_buffer = new BufferQueue<Output>();

			Oy.Subscribe<Batch>("Compile:Started", async b =>
			{
				Clear();
				await Oy.Publish("?", this);
			});

			Oy.Subscribe<string>("Compile:Output", async data => Append(Color.Black, data));
			Oy.Subscribe<string>("Compile:Error", async data => Append(Color.Red, data));
			Oy.Subscribe<string>("Compile:Information", async data => Append(Color.DodgerBlue, data));
			Oy.Subscribe<string>("Compile:Success", async data => Append(Color.Green, data));
			Oy.Subscribe<string>("Compile:Debug", async data => Append(Color.Magenta, data));

			Oy.Subscribe<Batch>("Compile:Finished", async b =>
			{
				var msg = b.Successful ? CompileCompletedSuccessfully : CompileFailed;
				var col = b.Successful ? Color.Green : Color.Red;
				var flowerbox = new string('*', msg.Length + 4);
				Append(col, $"{flowerbox}\r\n* {msg} *\r\n{flowerbox}\r\n");
			});

			_queue = new Subject<int>();
			_queue.Publish().RefCount()
				.Sample(TimeSpan.FromMilliseconds(1000))
				.Subscribe(_ => _scrollViewer.InvokeLater(UpdateText));
		}

		private void UpdateText()
		{
			_textBlock.Inlines?.Clear();
			foreach (var output in _buffer)
			{
				var run = new Run(output.Data);
				if (output.Color != Color.Black)
				{
					run.Foreground = new SolidColorBrush(Avalonia.Media.Color.FromArgb(output.Color.A, output.Color.R, output.Color.G, output.Color.B));
				}
				_textBlock.Inlines?.Add(run);
			}

			_scrollViewer.ScrollToEnd();
		}

		private void Clear()
		{
			_buffer = new BufferQueue<Output>();
			_queue.OnNext(0);
		}

		private void Append(Color color, string data)
		{
			if (string.IsNullOrWhiteSpace(data)) return;
			_buffer.Push(new Output(color, data));
			_queue.OnNext(0);
		}

		public bool IsInContext(IContext context)
		{
			return true;
		}

		private class Output
		{
			public Color Color { get; set; }
			public string Data { get; set; }

			public Output(Color color, string data)
			{
				Color = color;
				Data = data;
			}
		}

		private class BufferQueue<T> : ConcurrentQueue<T>
		{
			private readonly object _lock = new object();

			public int Size { get; private set; }

			public BufferQueue(int size = 300)
			{
				Size = size;
			}

			public void Push(T obj)
			{
				Enqueue(obj);
				lock (_lock)
				{
					while (Count > Size) TryDequeue(out T _);
				}
			}
		}
	}
}
