namespace MauiTquillaSunrise.Model;

public partial class DomainModel : ObservableObject, IComparable<DomainModel>
{
    [ObservableProperty]
    public partial string DomainName { get; set; } = string.Empty;

    public int CompareTo(DomainModel? other)
    {
        if (other is null)
        {
            return 1;
        }

        return string.Compare(DomainName, other.DomainName, StringComparison.Ordinal);
    }
}
