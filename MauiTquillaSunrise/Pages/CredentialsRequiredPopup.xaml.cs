namespace MauiTquillaSunrise.Pages;

public partial class CredentialsRequiredPopup : ContentView
{
    public CredentialsRequiredPopup(CredentialsRequiredPopupViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
