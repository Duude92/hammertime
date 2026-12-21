using Sledge.Providers;

namespace Sledge.Providers.Tests;

public class ProviderExceptionTests
{
    [Fact]
    public void ProviderException_Constructors_PreserveMessageAndInner()
    {
        Assert.NotNull(new ProviderException());
        Assert.Equal("boom", new ProviderException("boom").Message);

        var inner = new InvalidOperationException("inner");
        var ex = new ProviderException("outer", inner);
        Assert.Equal("outer", ex.Message);
        Assert.Same(inner, ex.InnerException);
    }

    [Fact]
    public void ProviderNotFoundException_Constructors_PreserveMessageAndInner()
    {
        Assert.NotNull(new ProviderNotFoundException());
        Assert.Equal("not found", new ProviderNotFoundException("not found").Message);

        var inner = new KeyNotFoundException("missing");
        var ex = new ProviderNotFoundException("outer", inner);
        Assert.Equal("outer", ex.Message);
        Assert.Same(inner, ex.InnerException);
    }
}
