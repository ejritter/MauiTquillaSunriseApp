namespace MauiTquillaSunrise.Pages;

public partial class ServersPage : ContentPage
{
    public ServersPage(ServersViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
