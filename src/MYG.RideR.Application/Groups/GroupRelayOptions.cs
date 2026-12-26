namespace MYG.RideR.Application.Groups;

/// <summary>Relay address. Empty or not acceptable means the group ride feature is off.</summary>
public sealed class GroupRelayOptions
{
    /// <summary>Address used when the user has not set one; filled in after the relay is published.</summary>
    public const string DefaultAddress = "";

    public string Address { get; set; } = DefaultAddress;

    public bool IsEnabled => BaseUri is not null;

    /// <summary>https only; plain http is accepted for localhost and 127.0.0.1 (tests).</summary>
    public Uri? BaseUri =>
        Uri.TryCreate(Address?.Trim(), UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps
            || (uri.Scheme == Uri.UriSchemeHttp && uri.Host is "localhost" or "127.0.0.1"))
        && uri.Query.Length == 0 && uri.Fragment.Length == 0
            ? uri
            : null;
}
