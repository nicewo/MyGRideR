using System.Globalization;
using System.Text;
using System.Text.Json;
using MYG.RideR.Application.Groups;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Groups;

public sealed class GroupProtocolTests
{
    private const string Id = "11111111-1111-1111-1111-111111111111";

    private static LocationSample Sample() => new(
        39.4193612, 29.9951389, DateTimeOffset.UnixEpoch, speedMetersPerSecond: 12.34, courseDegrees: 271.5);

    [Fact]
    public void Numbers_AreCultureIndependent_InTurkish()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            var json = GroupProtocol.Location(Sample());
            var parsed = GroupProtocol.Parse($$"""{"t":"loc","id":"{{Id}}","la":39.5,"lo":29.25}""");

            Assert.Equal("""{"v":1,"t":"loc","la":39.41936,"lo":29.99514,"s":12.3,"h":271.5}""", json);
            var moved = Assert.IsType<GroupMoved>(parsed);
            Assert.Equal(39.5, moved.Position.Latitude);
            Assert.Equal(29.25, moved.Position.Longitude);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Hello_WritesAllFields_WithinSizeLimit()
    {
        var name = new string('ş', 20);

        var json = GroupProtocol.Hello(Guid.Parse(Id), Guid.NewGuid(), name, 7);

        Assert.NotNull(json);
        Assert.True(Encoding.UTF8.GetByteCount(json) <= GroupLimits.MaxClientMessageBytes);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(1, doc.RootElement.GetProperty("v").GetInt32());
        Assert.Equal("hello", doc.RootElement.GetProperty("t").GetString());
        Assert.Equal(Id, doc.RootElement.GetProperty("id").GetString());
        Assert.Equal(name, doc.RootElement.GetProperty("n").GetString());
        Assert.Equal(7, doc.RootElement.GetProperty("c").GetInt32());
        Assert.True(doc.RootElement.TryGetProperty("k", out _));
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("123456789012345678901", 0)]
    [InlineData("Ali", -1)]
    [InlineData("Ali", 8)]
    public void Hello_RejectsBadInput(string name, int color) =>
        Assert.Null(GroupProtocol.Hello(Guid.NewGuid(), Guid.NewGuid(), name, color));

    [Fact]
    public void StopAndBye_CarryOnlyVersionAndType()
    {
        Assert.Equal("""{"v":1,"t":"stop"}""", GroupProtocol.Stop());
        Assert.Equal("""{"v":1,"t":"bye"}""", GroupProtocol.Bye());
    }

    [Theory]
    [InlineData("\"la\":-90,\"lo\":-180,\"s\":0,\"h\":0")]
    [InlineData("\"la\":90,\"lo\":180,\"s\":100,\"h\":360")]
    [InlineData("\"la\":0,\"lo\":0,\"s\":null")]
    public void Parse_AcceptsRangeLimits(string fields) =>
        Assert.IsType<GroupMoved>(GroupProtocol.Parse($$"""{"t":"loc","id":"{{Id}}",{{fields}}}"""));

    [Theory]
    [InlineData("\"la\":90.1,\"lo\":0")]
    [InlineData("\"la\":-90.1,\"lo\":0")]
    [InlineData("\"la\":0,\"lo\":180.1")]
    [InlineData("\"la\":0,\"lo\":-180.1")]
    [InlineData("\"la\":NaN,\"lo\":0")]
    [InlineData("\"la\":\"NaN\",\"lo\":0")]
    [InlineData("\"la\":1e999,\"lo\":0")]
    [InlineData("\"la\":\"1\",\"lo\":0")]
    [InlineData("\"lo\":0")]
    [InlineData("\"la\":0")]
    [InlineData("\"la\":0,\"lo\":0,\"s\":-1")]
    [InlineData("\"la\":0,\"lo\":0,\"s\":1e999")]
    [InlineData("\"la\":0,\"lo\":0,\"h\":-1")]
    [InlineData("\"la\":0,\"lo\":0,\"h\":360.1")]
    public void Parse_RejectsBadPosition(string fields) =>
        Assert.Null(GroupProtocol.Parse($$"""{"t":"loc","id":"{{Id}}",{{fields}}}"""));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"t":"future"}""")]
    [InlineData("""{"t":"stop"}""")]
    [InlineData("""{"t":"left","id":"abc"}""")]
    [InlineData("""{"t":"off","id":"00000000-0000-0000-0000-000000000000"}""")]
    [InlineData("""{"t":"err"}""")]
    [InlineData("""{"t":"welcome","m":[]}""")]
    [InlineData("""{"t":"welcome","exp":100}""")]
    [InlineData("""{"t":"welcome","exp":0,"m":[]}""")]
    [InlineData("""{"t":"welcome","exp":999999999999999,"m":[]}""")]
    [InlineData("""{"t":"join","id":"11111111-1111-1111-1111-111111111111","c":0}""")]
    [InlineData("""{"t":"join","id":"11111111-1111-1111-1111-111111111111","n":"Ali"}""")]
    [InlineData("""{"t":"join","id":"11111111-1111-1111-1111-111111111111","n":"Ali","c":8}""")]
    [InlineData("""{"t":"join","id":"11111111-1111-1111-1111-111111111111","n":"123456789012345678901","c":0}""")]
    [InlineData("""{"t":"join","id":"11111111-1111-1111-1111-111111111111","n":"\n\t","c":0}""")]
    [InlineData("""{"t":"join","id":"11111111-1111-1111-1111-111111111111","n":"\uD800","c":0}""")]
    public void Parse_RejectsWithoutThrowing(string? json) => Assert.Null(GroupProtocol.Parse(json));

    [Theory]
    [InlineData(0x0007)]
    [InlineData(0x061C)]
    [InlineData(0x200F)]
    [InlineData(0x2028)]
    [InlineData(0x202E)]
    [InlineData(0x2066)]
    [InlineData(0x2069)]
    public void CleanNickname_DropsControlAndDirectionCharacters(int code)
    {
        var hidden = ((char)code).ToString();

        Assert.Equal("Ali", GroupProtocol.CleanNickname($" A{hidden}li{hidden} "));
        Assert.Null(GroupProtocol.CleanNickname(hidden));
    }

    [Fact]
    public void Parse_CleansNickname()
    {
        var join = Assert.IsType<GroupJoined>(GroupProtocol.Parse(
            $$"""{"t":"join","id":"{{Id}}","n":" Al\ni ","c":2}"""));

        Assert.Equal("Ali", join.Nickname);
    }

    [Fact]
    public void Parse_Welcome_SkipsBadMembersAndPositions()
    {
        var welcome = Assert.IsType<GroupWelcome>(GroupProtocol.Parse("""
            {"t":"welcome","exp":1800000000,"m":[
              {"id":"11111111-1111-1111-1111-111111111111","n":"Ali","c":1,"loc":{"la":39.4,"lo":29.9,"a":12}},
              {"id":"22222222-2222-2222-2222-222222222222","n":"Veli","c":2,"loc":{"la":99,"lo":0,"a":1}},
              {"id":"33333333-3333-3333-3333-333333333333","n":"Can","c":3,"loc":{"la":1,"lo":1,"a":-1}},
              {"id":"44444444-4444-4444-4444-444444444444","n":"","c":3},
              null
            ]}
            """));

        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1800000000), welcome.ExpiresAt);
        Assert.Equal(["Ali", "Veli", "Can"], welcome.Members.Select(m => m.Nickname));
        Assert.Equal(TimeSpan.FromSeconds(12), welcome.Members[0].PositionAge);
        Assert.Null(welcome.Members[1].Position);
        Assert.Null(welcome.Members[2].Position);
    }

    [Theory]
    [InlineData("full", GroupError.Full)]
    [InlineData("notfound", GroupError.NotFound)]
    [InlineData("expired", GroupError.Expired)]
    [InlineData("disabled", GroupError.Disabled)]
    [InlineData("version", GroupError.Version)]
    [InlineData("bad", GroupError.Bad)]
    [InlineData("idtaken", GroupError.IdTaken)]
    [InlineData("other", GroupError.Unknown)]
    public void Parse_ReadsErrorCodes(string code, GroupError expected) =>
        Assert.Equal(new GroupFailed(expected), GroupProtocol.Parse($$"""{"t":"err","e":"{{code}}"}"""));

    [Fact]
    public void Parse_ReadsSimpleMessages()
    {
        var id = Guid.Parse(Id);

        Assert.Equal(new GroupStopped(id), GroupProtocol.Parse($$"""{"t":"stop","id":"{{Id}}"}"""));
        Assert.Equal(new GroupLeft(id), GroupProtocol.Parse($$"""{"t":"left","id":"{{Id}}"}"""));
        Assert.Equal(new GroupOffline(id), GroupProtocol.Parse($$"""{"t":"off","id":"{{Id}}"}"""));
        Assert.IsType<GroupEnded>(GroupProtocol.Parse("""{"t":"end"}"""));
    }
}
