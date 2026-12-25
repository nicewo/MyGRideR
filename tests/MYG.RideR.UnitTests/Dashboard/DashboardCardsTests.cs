using MYG.RideR.Application.Dashboard;

namespace MYG.RideR.UnitTests.Dashboard;

public class DashboardCardsTests
{
    [Fact]
    public void Json_RoundTrips()
    {
        var cards = DashboardCards.Move(DashboardCards.Default(), DashboardCards.Map, -3);
        cards = DashboardCards.SetVisible(cards, DashboardCards.Clock, false);
        cards = DashboardCards.CycleSize(cards, DashboardCards.Distance);

        Assert.Equal(cards, DashboardCards.Parse(DashboardCards.Serialize(cards)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{bozuk")]
    [InlineData("null")]
    [InlineData("42")]
    [InlineData("[{\"Id\":5}]")]
    public void Parse_InvalidJson_ReturnsDefault(string? json) =>
        Assert.Equal(DashboardCards.Default(), DashboardCards.Parse(json));

    [Fact]
    public void Parse_AppendsMissingCardsAndSkipsUnknown()
    {
        var cards = DashboardCards.Parse(
            """[{"Id":"map","Visible":false,"Order":0,"Size":"L"},{"Id":"yok","Order":1},null,{"Id":"map","Order":2},{"Id":"clock","Order":3,"Size":"9"}]""");

        Assert.Equal(DashboardCards.Default().Count, cards.Count);
        Assert.Equal(new DashboardCard(DashboardCards.Map, false, 0, CardSize.L), cards[0]);
        Assert.Equal(new DashboardCard(DashboardCards.Clock, true, 1, CardSize.M), cards[1]);
        Assert.Equal(DashboardCards.Heading, cards[2].Id);
        Assert.False(cards.Single(c => c.Id == DashboardCards.GpsAccuracy).Visible);
        Assert.Equal(Enumerable.Range(0, cards.Count), cards.Select(c => c.Order));
    }

    [Fact]
    public void Move_AtEnds_DoesNothing()
    {
        var cards = DashboardCards.Default();

        Assert.Equal(cards, DashboardCards.Move(cards, cards[0].Id, -1));
        Assert.Equal(cards, DashboardCards.Move(cards, cards[^1].Id, 1));
        Assert.Equal(cards, DashboardCards.Move(cards, "yok", 1));
    }

    [Fact]
    public void Move_SwapsWithNeighbour()
    {
        var cards = DashboardCards.Move(DashboardCards.Default(), DashboardCards.Heading, -1);

        Assert.Equal(DashboardCards.Heading, cards[0].Id);
        Assert.Equal(DashboardCards.Clock, cards[1].Id);
        Assert.Equal(1, cards[1].Order);
    }

    [Fact]
    public void CycleSize_GoesSmallMediumLarge()
    {
        var cards = DashboardCards.Default();
        var sizes = new List<CardSize>();
        for (var i = 0; i < 3; i++)
        {
            cards = DashboardCards.CycleSize(cards, DashboardCards.Clock);
            sizes.Add(cards[0].Size);
        }

        Assert.Equal([CardSize.L, CardSize.S, CardSize.M], sizes);
    }

    [Fact]
    public void Arrange_Default_KeepsGaugeUnderClockAndHeading()
    {
        var result = DashboardCards.Arrange(DashboardCards.Default(), gaugeInline: true);

        Assert.Equal(1, result.GaugeRow);
        Assert.Equal(7, result.RowCount);
        Assert.Equal(
            [(0, 0, 1), (0, 1, 1), (2, 0, 1), (2, 1, 1), (3, 0, 1), (3, 1, 1), (4, 0, 2), (5, 0, 2), (6, 0, 2)],
            result.Cards.Select(p => (p.Row, p.Column, p.ColumnSpan)));
    }

    [Fact]
    public void Arrange_FullWidthCardStartsNewRow()
    {
        DashboardCard[] cards =
        [
            new(DashboardCards.Clock, true, 0, CardSize.M),
            new(DashboardCards.Distance, true, 1, CardSize.L),
            new(DashboardCards.Duration, true, 2, CardSize.S)
        ];

        var result = DashboardCards.Arrange(cards, gaugeInline: false);

        Assert.Equal(3, result.RowCount);
        Assert.Equal([0, 1, 2], result.Cards.Select(p => p.Row));
    }

    [Fact]
    public void Arrange_AllHidden_LeavesOnlyGauge()
    {
        var hidden = DashboardCards.Default().Select(c => c with { Visible = false });

        var result = DashboardCards.Arrange(hidden, gaugeInline: true);

        Assert.Empty(result.Cards);
        Assert.Equal(0, result.GaugeRow);
        Assert.Equal(1, result.RowCount);
    }
}
