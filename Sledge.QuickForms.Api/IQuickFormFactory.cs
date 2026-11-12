namespace Sledge.QuickForms
{
    /// <summary>Creates dialogs using the UI toolkit selected by the host application.</summary>
    public interface IQuickFormFactory
    {
        IQuickForm Create(string title);

        /// <summary>Creates a dialog with the specified initial properties.</summary>
        IQuickForm Create(string title, QuickFormOptions options);
    }

    /// <summary>UI-independent access point registered by the application composition root.</summary>
    public static class QuickFormFactory
    {
        public static IQuickFormFactory Current { get; set; }

        public static IQuickForm Create(string title)
        {
            var factory = Current;
            if (factory == null) throw new System.InvalidOperationException("No QuickForm UI factory has been registered.");
            return factory.Create(title);
        }

        public static IQuickForm Create(string title, QuickFormOptions options)
        {
            var form = Create(title);
            if (options != null)
            {
                form.UseShortcutKeys = options.UseShortcutKeys;
                if (options.Width.HasValue) form.Width = options.Width.Value;
            }
            return form;
        }
    }
}
