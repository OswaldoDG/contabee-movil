using CommunityToolkit.Maui.Views;
using ContaBeeMovil.Helpers;

namespace ContaBeeMovil.Views;

/// <summary>Filtros de Facturación que no caben en la fila de chips.</summary>
public partial class FiltrosFacturasPopup : Popup
{
    private readonly Action<int, int, string> _alBuscar;
    private readonly Action _alLimpiar;

    public FiltrosFacturasPopup(int envio, int tipo, string rfc, Action<int, int, string> alBuscar, Action alLimpiar)
    {
        InitializeComponent();
        _alBuscar = alBuscar;
        _alLimpiar = alLimpiar;

        UIHelpers.AjustarAnchoPopup(ContenedorPopup);

        SelectorEnvio.Elementos = FiltrosFacturasView.Envios;
        SelectorEnvio.IndiceSeleccionado = envio;
        SelectorTipo.Elementos = FiltrosFacturasView.Tipos;
        SelectorTipo.IndiceSeleccionado = tipo;
        EntryRfc.Text = rfc;
    }

    private async void OnCerrar(object sender, TappedEventArgs e) => await CloseAsync();

    // Primero se cierra: la búsqueda puede mostrar otra ventana (error, elegir cuenta).
    private async void OnBuscar(object? sender, EventArgs e)
    {
        await CloseAsync();
        _alBuscar(SelectorEnvio.IndiceSeleccionado, SelectorTipo.IndiceSeleccionado, EntryRfc.Text?.Trim() ?? string.Empty);
    }

    private async void OnLimpiar(object? sender, EventArgs e)
    {
        await CloseAsync();
        _alLimpiar();
    }
}
