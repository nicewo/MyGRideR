using System.Text.Json;

namespace MYG.RideR.Application.Dashboard;

public enum CardSize
{
    S,
    M,
    L
}

public sealed record DashboardCard(string Id, bool Visible, int Order, CardSize Size);

/// <summary>Kartın ızgaradaki yeri (iki sütunlu).</summary>
public sealed record CardPlacement(DashboardCard Card, int Row, int Column, int ColumnSpan);

public sealed record CardArrangement(IReadOnlyList<CardPlacement> Cards, int GaugeRow, int RowCount);

/// <summary>Gösterge kartları: katalog, JSON, düzenleme ve yerleşim. Hız kadranı kart değildir, her zaman görünür.</summary>
public static class DashboardCards
{
    public const string PreferenceKey = "dashboard_cards_v1";

    public const string Clock = "clock";
    public const string Heading = "heading";
    public const string Duration = "duration";
    public const string Distance = "distance";
    public const string AverageSpeed = "average_speed";
    public const string MaximumSpeed = "maximum_speed";
    public const string Odometer = "odometer";
    public const string Map = "map";
    public const string Altitude = "altitude";
    public const string GpsAccuracy = "gps_accuracy";

    // Sıra ve görünürlük varsayılan görünümü belirler.
    private static readonly (string Id, string Title, bool Visible)[] Catalog =
    [
        (Clock, "Saat", true),
        (Heading, "Yön", true),
        (Duration, "Süre", true),
        (Distance, "Mesafe", true),
        (AverageSpeed, "Ort. hız", true),
        (MaximumSpeed, "Azami hız", true),
        (Odometer, "Kilometre sayacı", true),
        (Map, "Harita", true),
        (Altitude, "İrtifa", true),
        (GpsAccuracy, "GPS doğruluğu", false)
    ];

    public static IReadOnlyList<DashboardCard> Default() =>
        Catalog.Select((c, i) => new DashboardCard(c.Id, c.Visible, i, CardSize.M)).ToList();

    public static string Title(string id) => Catalog.FirstOrDefault(c => c.Id == id).Title ?? id;

    public static string Serialize(IEnumerable<DashboardCard> cards) =>
        JsonSerializer.Serialize(cards.Select(c => new StoredCard(c.Id, c.Visible, c.Order, c.Size.ToString())));

    /// <summary>
    /// Bozuk ya da boş kayıt varsayılana döner. Bilinmeyen kartlar atlanır,
    /// kayıtta olmayan kartlar varsayılan ayarlarıyla sona eklenir.
    /// </summary>
    public static IReadOnlyList<DashboardCard> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return Default();

        List<StoredCard?>? stored;
        try
        {
            stored = JsonSerializer.Deserialize<List<StoredCard?>>(json);
        }
        catch (JsonException)
        {
            return Default();
        }

        if (stored is null)
            return Default();

        var defaults = Default().ToDictionary(c => c.Id);
        var result = new List<DashboardCard>();
        foreach (var item in stored.OfType<StoredCard>().OrderBy(c => c.Order ?? int.MaxValue))
        {
            if (item.Id is null || !defaults.Remove(item.Id, out var card))
                continue;

            result.Add(card with
            {
                Visible = item.Visible ?? card.Visible,
                Size = Enum.TryParse<CardSize>(item.Size, out var size) && Enum.IsDefined(size) ? size : card.Size
            });
        }

        result.AddRange(defaults.Values.OrderBy(c => c.Order));
        return Renumber(result);
    }

    /// <summary>Kartı bir yukarı (-1) ya da aşağı (+1) taşır; uçlarda değişiklik olmaz.</summary>
    public static IReadOnlyList<DashboardCard> Move(IReadOnlyList<DashboardCard> cards, string id, int offset)
    {
        var list = cards.OrderBy(c => c.Order).ToList();
        var from = list.FindIndex(c => c.Id == id);
        var to = from + offset;
        if (from >= 0 && to >= 0 && to < list.Count)
        {
            var card = list[from];
            list.RemoveAt(from);
            list.Insert(to, card);
        }

        return Renumber(list);
    }

    public static IReadOnlyList<DashboardCard> SetVisible(IReadOnlyList<DashboardCard> cards, string id, bool visible) =>
        cards.Select(c => c.Id == id ? c with { Visible = visible } : c).ToList();

    /// <summary>S → M → L → S.</summary>
    public static IReadOnlyList<DashboardCard> CycleSize(IReadOnlyList<DashboardCard> cards, string id) =>
        cards.Select(c => c.Id == id ? c with { Size = (CardSize)(((int)c.Size + 1) % 3) } : c).ToList();

    public static bool IsFullWidth(DashboardCard card) =>
        card.Id is Map or Odometer or Altitude || card.Size == CardSize.L;

    /// <summary>Yazı boyutu çarpanı; M bugünkü görünümdür.</summary>
    public static double FontScale(CardSize size) => size switch
    {
        CardSize.S => 0.75,
        CardSize.L => 1.3,
        _ => 1
    };

    public static double MapHeight(CardSize size) => size switch
    {
        CardSize.S => 180,
        CardSize.L => 360,
        _ => DashboardLayout.PortraitMapHeight
    };

    /// <summary>
    /// Görünen kartları iki sütuna dizer. Dikeyde kadran ilk kart satırının altına girer;
    /// yatayda kadran ayrı sütunda olduğu için satır ayrılmaz.
    /// </summary>
    public static CardArrangement Arrange(IEnumerable<DashboardCard> cards, bool gaugeInline)
    {
        var placements = new List<CardPlacement>();
        var row = 0;
        var column = 0;
        foreach (var card in cards.Where(c => c.Visible).OrderBy(c => c.Order))
        {
            var span = IsFullWidth(card) ? 2 : 1;
            if (column + span > 2)
            {
                row++;
                column = 0;
            }

            placements.Add(new CardPlacement(card, row, column, span));
            column += span;
            if (column == 2)
            {
                row++;
                column = 0;
            }
        }

        var rows = column == 0 ? row : row + 1;
        if (!gaugeInline)
            return new CardArrangement(placements, 0, rows);

        var gaugeRow = rows > 0 ? 1 : 0;
        var shifted = placements.Select(p => p.Row >= gaugeRow ? p with { Row = p.Row + 1 } : p).ToList();
        return new CardArrangement(shifted, gaugeRow, rows + 1);
    }

    private static List<DashboardCard> Renumber(IEnumerable<DashboardCard> cards) =>
        cards.Select((c, i) => c with { Order = i }).ToList();

    private sealed record StoredCard(string? Id, bool? Visible, int? Order, string? Size);
}
