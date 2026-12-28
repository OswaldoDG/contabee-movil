namespace ContaBeeMovil.Pages;

public partial class PaginaCargando : ContentPage
{
    public PaginaCargando()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = Helpers.AnimacionEntrada.TerminarAsync();
    }
}
