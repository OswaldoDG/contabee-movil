using CommunityToolkit.Maui.Views;
using ContaBeeMovil.Helpers;

namespace ContaBeeMovil.Views;

/// <summary>
/// Filtros de una lista que no caben en su fila de chips: hasta dos listas de opciones (la primera
/// opción de cada una es "Todos") y un texto. Solo muestra los que recibe.
/// </summary>
public partial class FiltrosPopup : Popup
{
    public record Lista(string Titulo, List<string> Opciones, int Indice);
    public record Texto(string Titulo, string Valor);

    private readonly Action<int, int, string> _alBuscar;
    private readonly Action _alLimpiar;

    public FiltrosPopup(Action<int, int, string> alBuscar, Action alLimpiar,
        Lista? uno = null, Lista? dos = null, Texto? texto = null)
    {
        InitializeComponent();
        _alBuscar = alBuscar;
        _alLimpiar = alLimpiar;

        UIHelpers.AjustarAnchoPopup(ContenedorPopup);

        FilaListas.IsVisible = uno is not null;
        Preparar(SelectorUno, uno);
        Preparar(SelectorDos, dos);
        if (dos is null) Grid.SetColumnSpan(SelectorUno, 2);

        CajaTexto.IsVisible = texto is not null;
        EntryTexto.Placeholder = texto?.Titulo;
        EntryTexto.Text = texto?.Valor;
    }

    private static void Preparar(SelectorFlotante selector, Lista? lista)
    {
        if (lista is null) return;
        selector.IsVisible = true;
        selector.Titulo = lista.Titulo;
        selector.Elementos = lista.Opciones;
        selector.IndiceSeleccionado = lista.Indice;
    }

    private async void OnCerrar(object sender, TappedEventArgs e) => await CloseAsync();

    // Primero se cierra: la búsqueda puede mostrar otra ventana (error, elegir cuenta).
    private async void OnBuscar(object? sender, EventArgs e)
    {
        await CloseAsync();
        _alBuscar(SelectorUno.IndiceSeleccionado, SelectorDos.IndiceSeleccionado, EntryTexto.Text?.Trim() ?? string.Empty);
    }

    private async void OnLimpiar(object? sender, EventArgs e)
    {
        await CloseAsync();
        _alLimpiar();
    }
}
