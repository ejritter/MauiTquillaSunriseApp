namespace MauiTquillaSunrise.Pages;

public partial class UserInfoPage : ContentPage
{
    public UserInfoPage(UserInfoViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
