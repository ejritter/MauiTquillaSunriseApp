namespace MauiTquillaSunrise.Pages;

public partial class GeneralAlertPopup : ContentView
{
    public GeneralAlertPopup(GeneralAlertPopupViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
