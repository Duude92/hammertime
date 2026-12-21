using Sledge.QuickForms;

namespace Sledge.QuickForms.Api.Tests;

public class QuickFormOptionsTests
{
    [Fact]
    public void Defaults_AreExpected()
    {
        var options = new QuickFormOptions();
        Assert.False(options.UseShortcutKeys);
        Assert.Null(options.Width);
    }

    [Fact]
    public void Properties_RoundTripValues()
    {
        var options = new QuickFormOptions
        {
            UseShortcutKeys = true,
            Width = 420
        };

        Assert.True(options.UseShortcutKeys);
        Assert.Equal(420, options.Width);
    }
}
