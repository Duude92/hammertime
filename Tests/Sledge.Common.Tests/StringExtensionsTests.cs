using Sledge.Common.Extensions;

namespace HammerTime.Tests.Common;

public class StringExtensionsTests
{
    [Fact]
    public void SplitWithQuotes_BasicSpaces_SplitsTokens()
    {
        var result = "one two three".SplitWithQuotes();
        Assert.Equal(new[] { "one", "two", "three" }, result);
    }

    [Fact]
    public void SplitWithQuotes_QuotedSection_PreservesSpaces()
    {
        var result = "\"classname\" \"info_player_start\" \"hello world\"".SplitWithQuotes();
        Assert.Equal(new[] { "classname", "info_player_start", "hello world" }, result);
    }

    [Fact]
    public void SplitWithQuotes_CustomDelimiterAndQuote_SplitsCorrectly()
    {
        var result = "a,'b,c',d".SplitWithQuotes(new[] { ',' }, '\'');
        Assert.Equal(new[] { "a", "b,c", "d" }, result);
    }

    [Fact]
    public void SplitWithQuotes_EmptyString_ReturnsEmptyArray()
    {
        var result = "".SplitWithQuotes();
        Assert.Empty(result);
    }

    [Fact]
    public void SplitWithQuotes_MultipleConsecutiveDelimiters_SkipsEmpties()
    {
        var result = "alpha   \t  beta".SplitWithQuotes();
        Assert.Equal(new[] { "alpha", "beta" }, result);
    }
}
