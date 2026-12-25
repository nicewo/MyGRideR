namespace MYG.RideR.Application.Navigation;

/// <summary>Turkish texts and arrows of the turn card and the spoken warnings.</summary>
public static class TurnText
{
    public const string ArrivedSpeech = "Hedefe vardınız.";

    public static string Arrow(RouteManeuver maneuver) => maneuver.Type switch
    {
        "arrive" => "⚑",
        "roundabout" or "rotary" => "⟳",
        _ => maneuver.Modifier switch
        {
            "left" or "sharp left" => "←",
            "right" or "sharp right" => "→",
            "slight left" => "↖",
            "slight right" => "↗",
            "uturn" => "↶",
            _ => "↑"
        }
    };

    public static string Instruction(RouteManeuver maneuver, double meters)
    {
        var action = Action(maneuver);
        var rounded = Math.Round(meters / 10) * 10;
        return rounded < 10
            ? $"Şimdi {action}"
            : $"{RouteText.Distance(rounded)} sonra {action}";
    }

    public static string Speech(RouteManeuver maneuver, double meters) =>
        $"{Math.Max(10, Math.Round(meters / 10) * 10):0} metre sonra {Action(maneuver)}.";

    private static string Action(RouteManeuver maneuver) => maneuver.Type switch
    {
        "arrive" => "hedef",
        "roundabout" or "rotary" => maneuver.Exit is { } exit
            ? $"döner kavşaktan {exit}. çıkış"
            : "döner kavşak",
        _ => maneuver.Modifier switch
        {
            "left" => "sola",
            "right" => "sağa",
            "slight left" => "hafif sola",
            "slight right" => "hafif sağa",
            "sharp left" => "keskin sola",
            "sharp right" => "keskin sağa",
            "uturn" => "U dönüşü",
            _ => "düz devam"
        }
    };
}
