namespace MauiTquillaSunrise.Model;

public partial class UserModel : ObservableObject
{
    [ObservableProperty]
    public partial string UserName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;
}
