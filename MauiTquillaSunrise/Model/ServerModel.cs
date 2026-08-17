namespace MauiTquillaSunrise.Model;

public partial class ServerModel : ObservableObject, IComparable<ServerModel>
{
    [ObservableProperty]
    public partial string ServerName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DomainName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Port { get; set; } = string.Empty;

    public int CompareTo(ServerModel? other)
    {
        if (other is null)
        {
            return 1;
        }

        var domainNameComparison = string.Compare(DomainName, other.DomainName, StringComparison.Ordinal);
        if (domainNameComparison != 0)
        {
            return domainNameComparison;
        }

        var serverNameComparison = string.Compare(ServerName, other.ServerName, StringComparison.Ordinal);
        if (serverNameComparison != 0)
        {
            return serverNameComparison;
        }

        return string.Compare(Port, other.Port, StringComparison.Ordinal);
    }
}
