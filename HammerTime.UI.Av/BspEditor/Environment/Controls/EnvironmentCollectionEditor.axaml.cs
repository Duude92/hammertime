using Avalonia;
using Sledge.BspEditor.Environment;
using UI.BspEditor.Environment.Controls;
using Sledge.BspEditor.Environment.Controls;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Media;
using Sledge.Common.Shell.Settings;
using Sledge.Common.Translations;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace UI.BspEditor.Environment.Controls;

public partial class EnvironmentCollectionEditor : UserControl, ISettingEditor, IManualTranslate
{
	private readonly List<IEnvironmentFactory> _factories;
	private readonly List<IEnvironmentEditorFactory> _editorFactories;
	private EnvironmentCollection _value;
	public event EventHandler<SettingKey> OnValueChanged;

	public string Label { get; set; }

	public object Value
	{
		get => _value;
		set
		{
			_value = value as EnvironmentCollection;
			UpdateTreeNodes();
		}
	}

	public object Control => this;

	public SettingKey Key { get; set; }

	private Label _nameLabel;
	private TextBox _nameBox;
	private ContextMenu ctxEnvironmentMenu =>btnAdd.ContextMenu;

    // Used for designer support
    public EnvironmentCollectionEditor()
    {
        InitializeComponent();
    }

    public EnvironmentCollectionEditor(IEnumerable<IEnvironmentFactory> factories, IEnumerable<IEnvironmentEditorFactory> editorFactories)
	{
		_factories = factories.ToList();
		_editorFactories = editorFactories.ToList();
		InitializeComponent();
		//Anchor = AnchorStyles.Top | AnchorStyles.Bottom;

		_nameLabel = new Label { Content = "Name", Padding = new Thickness(0, 6, 0, 0), /*AutoSize = true*/ };
		_nameBox = new TextBox { Width = 250 };
		_nameBox.TextChanged += UpdateEnvironment;

		if (_factories.Any())
		{
			btnAdd.ContextMenu = new ContextMenu();
			ctxEnvironmentMenu.Items.Clear();
			foreach (var ef in _factories)
			{
				var mi = new MenuItem() { Tag = ef, Name = ef.Description };
				mi.Click += AddEnvironment;
				ctxEnvironmentMenu.Items.Add(mi);
			}
		}

		var translate = Sledge.Common.Container.Get<ITranslationStringProvider>();
		translate.Translate(this);
	}

	public void Translate(ITranslationStringProvider strings)
	{
		var prefix = GetType().FullName;
		btnAdd.Content = strings.GetString(prefix, "Add");
		btnRemove.Content = strings.GetString(prefix, "Remove");
		_nameLabel.Content = strings.GetString(prefix, "Name");
	}

	private void UpdateTreeNodes()
	{
		treEnvironments.Items.Clear();
		if (_value == null) return;

		foreach (var g in _value.GroupBy(x => x.Type))
		{
			var ef = _factories.FirstOrDefault(x => x.TypeName == g.Key)?.Description ?? g.Key;

			var groupNode = new TreeNode(ef) { IsExpanded = true };
			foreach (var se in g)
			{
				var envNode = new TreeNode(se.Name) { Tag = se };
				groupNode.Nodes.Add(envNode);
			}
			treEnvironments.Items.Add(groupNode);
		}
	}

	private void AddEnvironment(object sender, RoutedEventArgs e)
	{
		var factory = (sender as MenuItem)?.Tag as IEnvironmentFactory;
		if (factory != null && _value != null)
		{
			var newEnv = new SerialisedEnvironment
			{
				ID = Guid.NewGuid().ToString("N"),
				Name = "New Environment",
				Type = factory.TypeName
			};
			_value.Add(newEnv);
			UpdateTreeNodes();

			var nodeToSelect = treEnvironments.Items.OfType<TreeNode>().SelectMany(x => x.Nodes.OfType<TreeNode>()).FirstOrDefault(x => x.Tag == newEnv);
			if (nodeToSelect != null) treEnvironments.SelectedItem = nodeToSelect;

			OnValueChanged?.Invoke(this, Key);
		}
	}

	private void RemoveEnvironment(object sender, RoutedEventArgs e)
	{
		var node = (treEnvironments.SelectedItem as TreeNode)?.Tag as SerialisedEnvironment;
		if (node != null && _value != null)
		{
			_value.Remove(node);
			UpdateTreeNodes();
			OnValueChanged?.Invoke(this, Key);
			EnvironmentSelected(null, null);
		}
	}

	private IEnvironmentEditor _currentEditor = null;

	private void EnvironmentSelected(object sender, SelectionChangedEventArgs e)
	{
		if (_currentEditor != null) _currentEditor.EnvironmentChanged -= UpdateEnvironment;

		var translate = Sledge.Common.Container.Get<ITranslationStringProvider>();

		_currentEditor = null;
		pnlSettings.Children.Clear();

		var node = (treEnvironments.SelectedItem as TreeNode)?.Tag as SerialisedEnvironment;
		if (node != null)
		{
			var factory = _factories.FirstOrDefault(x => x.TypeName == node.Type);
			if (factory != null)
			{
				var fp = new WrapPanel
				{
					Height = 30,
					Width = 400,
					FlowDirection = FlowDirection.LeftToRight,
					//Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top
				};
				fp.Children.Add(_nameLabel);
				fp.Children.Add(_nameBox);
				pnlSettings.Children.Add(fp);

				_nameBox.Text = node.Name;

				var des = factory.Deserialise(node);
				_currentEditor = _editorFactories.FirstOrDefault(x => x.TypeName == factory.TypeName)?.CreateEditor();
				if (_currentEditor == null) return;
				translate.Translate(_currentEditor);
				//pnlSettings.Children.Add(_currentEditor.Control);
				_currentEditor.Environment = des;
				if (_currentEditor.Control is Control editorControl) pnlSettings.Children.Add(editorControl);
				_currentEditor.EnvironmentChanged += UpdateEnvironment;
			}
		}
	}

	private void UpdateEnvironment(object sender, EventArgs e)
	{
		var node = (treEnvironments.SelectedItem as TreeNode)?.Tag as SerialisedEnvironment;
		if (node != null && _currentEditor != null)
		{
			(treEnvironments.SelectedItem as TreeNode).Name = _nameBox.Text;
			var factory = _factories.FirstOrDefault(x => x.TypeName == node.Type);
			if (factory != null)
			{
				var ser = factory.Serialise(_currentEditor.Environment);
				node.Name = _nameBox.Text;
				node.Properties = ser.Properties;
			}
			OnValueChanged?.Invoke(this, Key);
		}
	}

	private async void importProfileToolStripMenuItem_Click(object sender, RoutedEventArgs e)
	{
		var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
		if (storage == null || _value == null) return;

		var importFile = await storage.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
		{
			FileTypeFilter = new[] { new Avalonia.Platform.Storage.FilePickerFileType("JSON file") { Patterns = new[] { "*.json" } } },
			AllowMultiple = false
		});

		if (importFile == null || !importFile.Any()) return;
		var fileDialog = importFile.First();

		var gameFolder = await storage.OpenFolderPickerAsync(new Avalonia.Platform.Storage.FolderPickerOpenOptions
		{
			Title = "Select game base folder"
		});

		if (gameFolder == null || !gameFolder.Any()) return;
		var folder = gameFolder.First();

		await using var stream = await fileDialog.OpenReadAsync();
		using var reader = new StreamReader(stream);
		var invSer = await reader.ReadToEndAsync();
		var store = new JsonSettingsStore(invSer);
		var ser = store.Get<SerialisedEnvironment>("Environment");
		if (ser == null) return;

		if (_value.Any(x => x.Name == ser.Name)) ser.Name += "_copy";
		if (_value.Any(x => x.ID == ser.ID)) ser.ID = Guid.NewGuid().ToString();

		var factory = _factories.FirstOrDefault(x => x.TypeName == ser.Type);
		if (factory == null) return;

		ser.Properties["BaseDirectory"] = folder.Path.LocalPath;
		var env = factory.Deserialise(ser);
		var added = factory.Serialise(env);
		added.Name = ser.Name;
		added.ID = ser.ID;
		_value.Add(added);

		UpdateTreeNodes();

		var nodeToSelect = treEnvironments.Items.OfType<TreeNode>().SelectMany(x => x.Nodes).FirstOrDefault(x => x.Tag == added);
		if (nodeToSelect != null) treEnvironments.SelectedItem = nodeToSelect;

		OnValueChanged?.Invoke(this, Key);
	}

	private async void exportProfileToolStripMenuItem_Click(object sender, RoutedEventArgs e)
	{
		var selectedTreeNode = treEnvironments.SelectedItem as TreeNode;
		var node = selectedTreeNode?.Tag as SerialisedEnvironment;
		if (node == null || _currentEditor == null) return;

		var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
		if (storage == null) return;

		selectedTreeNode.Name = _nameBox.Text;
		var factory = _factories.FirstOrDefault(x => x.TypeName == node.Type);
		if (factory == null) return;

		var ser = factory.Serialise(_currentEditor.Environment);
		ser.Name = node.Name;
		ser.ID = node.ID;

		var saveFile = await storage.SaveFilePickerAsync(new Avalonia.Platform.Storage.FilePickerSaveOptions
		{
			DefaultExtension = "json",
			SuggestedFileName = $"{node.Name}.json",
			FileTypeChoices = new[] { new Avalonia.Platform.Storage.FilePickerFileType("JSON file") { Patterns = new[] { "*.json" } } }
		});

		if (saveFile == null) return;

		await using var stream = await saveFile.OpenWriteAsync();
		using var writer = new StreamWriter(stream);
		var store = new JsonSettingsStore();
		store.Set("Environment", ser);
		await writer.WriteAsync(store.ToJson());
	}

	public void Dispose()
	{
		if (_nameBox != null) _nameBox.TextChanged -= UpdateEnvironment;
		if (_currentEditor != null) _currentEditor.EnvironmentChanged -= UpdateEnvironment;
	}
}

public class TreeNode
{
	public string Name { get; set; }
	public object Tag { get; set; }
	public NodeList Nodes { get; set; } = new NodeList();
	public bool IsExpanded { get; set; }
	public TreeNode(string name)
	{
		Name = name;
	}
	public class NodeList : ObservableCollection<TreeNode>
	{
		public TreeNode Add(string name)
		{
			var node = new TreeNode(name);
			base.Add(node);
			return node;
		}
		public void AddRange(TreeNode[] nodes)
		{
			foreach (var n in nodes) base.Add(n);
		}
	}
}
