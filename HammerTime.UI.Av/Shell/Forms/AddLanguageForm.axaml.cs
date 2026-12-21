using Avalonia;
using UI.Common;
using UI.Shell;
using Sledge.Shell;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Sledge.Common;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace UI.Shell;

public partial class AddLanguageForm : Window
{
	private Window _parent;

	public string Code => txtCode.Text;
	public string Description => txtDescription.Text;

	public DialogResult DialogResult { get; private set; }
	public AddLanguageForm(Window parent)
	{
		_parent = parent;
		InitializeComponent();
		btnOK.IsEnabled = false;
		DialogResult = DialogResult.Cancel;
	}
	private void OKClicked(object sender, RoutedEventArgs e)
	{
		DialogResult = DialogResult.OK;
		Close();
	}

	private void CancelClicked(object sender, RoutedEventArgs e)
	{
		Close();
	}

	private void FormTextChanged(object sender, TextChangedEventArgs e)
	{
		btnOK.IsEnabled = Code.Length > 0 && Description.Length > 0;
	}
	public Task<DialogResult> ShowDialog()
	{
		return ShowDialog<DialogResult>(_parent);
	}
}
