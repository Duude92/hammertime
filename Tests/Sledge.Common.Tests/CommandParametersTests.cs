using Sledge.Common.Shell.Commands;

namespace HammerTime.Tests.Common;

public class CommandParametersTests
{
    [Fact]
    public void AddAndGet_MatchingType_ReturnsValue()
    {
        var parameters = new CommandParameters();
        parameters.Add("name", "hammer");
        parameters.Add("count", 42);

        Assert.Equal(2, parameters.Count);
        Assert.Equal("hammer", parameters.Get<string>("name"));
        Assert.Equal(42, parameters.Get<int>("count"));
    }

    [Fact]
    public void Get_MissingKey_ReturnsDefaultValue()
    {
        var parameters = new CommandParameters();
        Assert.Equal("fallback", parameters.Get("missing", "fallback"));
        Assert.Equal(7, parameters.Get("missing", 7));
    }

    [Fact]
    public void Get_WrongType_ReturnsDefaultValue()
    {
        var parameters = new CommandParameters();
        parameters.Add("val", "not-an-int");

        Assert.Equal(-1, parameters.Get("val", -1));
    }

    [Fact]
    public void Add_DuplicateKey_OverwritesExistingValue()
    {
        var parameters = new CommandParameters();
        parameters.Add("key", 1);
        parameters.Add("key", 2);

        Assert.Equal(1, parameters.Count);
        Assert.Equal(2, parameters.Get<int>("key"));
    }
}
