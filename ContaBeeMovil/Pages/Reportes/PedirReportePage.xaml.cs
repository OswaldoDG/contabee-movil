namespace ContaBeeMovil.Pages.Reportes;

public partial class PedirReportePage : ContentPage
{
    private readonly PedirReporteViewModel _viewModel;

    public PedirReportePage(PedirReporteViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InicializarAsync();
    }
}
