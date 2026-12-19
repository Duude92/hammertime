using Avalonia.Controls;
using UI.Common;
using UI.QuickForms.Items;
using Sledge.Common;
using System;
using System.Collections.Generic;
using System.Linq;

namespace UI.QuickForms.Items
{
	/// <summary>
	/// A control that shows a number of buttons.
	/// </summary>
	public class QuickFormButtonSet : QuickFormItem
	{
	    public override object Value => null;

	    public QuickFormButtonSet(IEnumerable<(string, DialogResult, Action)> buttons)
		{
		    FlowDirection = Avalonia.Media.FlowDirection.RightToLeft;
			LastChildFill = false;

		    // Add in reverse since the direction is RTL
		    foreach (var b in buttons.Reverse())
		    {
		        var btn = new Button
		        {
		            Content = b.Item1,
					MinHeight = 0,
					MinWidth = 80,
					FlowDirection = Avalonia.Media.FlowDirection.RightToLeft,
					Tag = b.Item2,
				};

		        btn.Click += (s, e) =>
		        {
		            b.Item3?.Invoke();
		            if (b.Item2 != DialogResult.None && TopLevel.GetTopLevel(this) is QuickForm form)
		            {
		                form.CloseWithResult(b.Item2);
		            }
		        };
		        Controls.Add(btn);
		    }
		}
	}
}
