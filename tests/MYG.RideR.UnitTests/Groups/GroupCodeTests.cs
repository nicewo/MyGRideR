using MYG.RideR.Application.Groups;

namespace MYG.RideR.UnitTests.Groups;

public sealed class GroupCodeTests
{
    [Theory]
    [InlineData("K7M4P2QX")]
    [InlineData("k7m4-p2qx")]
    [InlineData("  K7M4 p2qx ")]
    public void TryNormalize_AcceptsUserInput(string input)
    {
        Assert.True(GroupCode.TryNormalize(input, out var code));
        Assert.Equal("K7M4P2QX", code);
        Assert.Equal("K7M4-P2QX", GroupCode.Format(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("K7M4P2Q")]
    [InlineData("K7M4P2QXX")]
    [InlineData("K7M4P2Q0")]
    [InlineData("K7M4P2QO")]
    [InlineData("K7M4P2Q1")]
    [InlineData("K7M4P2QI")]
    [InlineData("K7M4P2Ql")]
    [InlineData("K7M4P2Qı")]
    [InlineData("K7M4_P2QX")]
    public void TryNormalize_RejectsInvalid(string? input)
    {
        Assert.False(GroupCode.TryNormalize(input, out var code));
        Assert.Empty(code);
    }
}
