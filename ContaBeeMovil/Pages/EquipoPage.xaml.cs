using ContaBeeMovil.Helpers;
using System.ComponentModel;
using ContaBeeMovil.Pages.Equipo;
using ContaBeeMovil.Services.Device;

namespace ContaBeeMovil.Pages;

public partial class EquipoPage : ContentPage
{
    private readonly EquipoViewModel _viewModel;

    public EquipoPage(EquipoViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;

        SubBotonesPanel.AnchorX = 1;
        SubBotonesPanel.AnchorY = 1;

        viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private async void OnAgregarSinCuenta(object? sender, TappedEventArgs e)
        => await IconoCargando.EjecutarAsync(sender, () => _viewModel.AgregarAsync(esConCuenta: false));

    private async void OnAgregarConCuenta(object? sender, TappedEventArgs e)
        => await IconoCargando.EjecutarAsync(sender, () => _viewModel.AgregarAsync(esConCuenta: true));

    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(EquipoViewModel.FabExpandido)) return;
        await AnimarSubBotones(_viewModel.FabExpandido);
    }

    private async Task AnimarSubBotones(bool mostrar)
    {
        if (mostrar)
        {
            SubBotonesPanel.IsVisible   = true;
            SubBotonesPanel.Opacity     = 0;
            SubBotonesPanel.Scale       = 0.88;
            SubBotonesPanel.TranslationY = 16;
            await Task.WhenAll(
                SubBotonesPanel.FadeToAsync(1, 200, Easing.CubicOut),
                SubBotonesPanel.ScaleToAsync(1.0, 200, Easing.CubicOut),
                SubBotonesPanel.TranslateToAsync(0, 0, 200, Easing.CubicOut)
            );
        }
        else
        {
            await Task.WhenAll(
                SubBotonesPanel.FadeToAsync(0, 150, Easing.CubicIn),
                SubBotonesPanel.ScaleToAsync(0.88, 150, Easing.CubicIn),
                SubBotonesPanel.TranslateToAsync(0, 16, 150, Easing.CubicIn)
            );
            SubBotonesPanel.IsVisible    = false;
            SubBotonesPanel.TranslationY = 0;
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel.FabExpandido = false;
        SubBotonesPanel.IsVisible = false;
        SubBotonesPanel.Opacity = 0;
        SubBotonesPanel.Scale = 1;
        SubBotonesPanel.TranslationY = 0;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        EjecutarBusquedaInicial();
    }

    public void OnTabActivated()
    {
        EjecutarBusquedaInicial();
    }

    private void EjecutarBusquedaInicial()
    {
        if (AppState.Instance.ModoOffline) return;
        if (_viewModel.ConsultaEjecutada)
        {
            _ = _viewModel.ActualizarSiViejoAsync();
            return;
        }

        PanelFiltros.RestaurarEstado();
        _viewModel.BuscarEquipoCommand.Execute(PanelFiltros.BusquedaActual);
    }
}
