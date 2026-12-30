using ContaBeeMovil.Helpers;

namespace ContaBeeMovil.Pages.Reportes;

public partial class ReportesPage : ContentPage
{
    private readonly ReportesViewModel _viewModel;

    public ReportesPage(ReportesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Activar();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel.Desactivar();
    }

    private async void OnNuevoTapped(object? sender, TappedEventArgs e)
        => await IconoCargando.EjecutarAsync(sender, () => Shell.Current.GoToAsync(nameof(PedirReportePage)));
}
