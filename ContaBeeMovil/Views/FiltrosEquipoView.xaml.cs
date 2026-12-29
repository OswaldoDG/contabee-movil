using System.Windows.Input;
using CommunityToolkit.Maui.Extensions;
using ContaBeeMovil.Helpers;
using Busqueda = Contabee.Api.Identidad.Busqueda;
using Filtro = Contabee.Api.Identidad.Filtro;
using Operador = Contabee.Api.Identidad.Operador;
using Paginado = Contabee.Api.Identidad.Paginado;

namespace ContaBeeMovil.Views;

public partial class FiltrosEquipoView : ContentView
{
    private static readonly List<string> _estados =
        ["Todos", "Activos", "Inactivos"];

    // Qué guarda cada opción: el campo y el sentido van por separado, como antes de que fueran una sola lista.
    private static readonly List<(string Texto, int Campo, bool Ascendente)> _ordenes =
    [
        ("Nombre, A a Z", 0, true),
        ("Nombre, Z a A", 0, false),
        ("Más recientes", 1, false),
        ("Más antiguos",  1, true)
    ];

    private static readonly string[] _camposOrden = ["Nombre", "FechaRegistro"];

    private bool _puedeCapturar;
    private string _texto = string.Empty; // se escribe en la ventana "Más filtros"

    public static readonly BindableProperty BuscarCommandProperty =
        BindableProperty.Create(
            nameof(BuscarCommand),
            typeof(ICommand),
            typeof(FiltrosEquipoView));

    public ICommand? BuscarCommand
    {
        get => (ICommand?)GetValue(BuscarCommandProperty);
        set => SetValue(BuscarCommandProperty, value);
    }

    public FiltrosEquipoView()
    {
        InitializeComponent();

        SelectorEstado.Elementos = _estados;
        SelectorOrden.Elementos = _ordenes.Select(o => o.Texto).ToList();
        RestaurarEstado();

        // Solo avisan cuando elige el usuario, no cuando se restaura lo guardado
        SelectorEstado.IndiceCambiado += (_, _) => EjecutarBusqueda();
        SelectorOrden.IndiceCambiado  += (_, _) => EjecutarBusqueda();
    }

    public Busqueda BusquedaActual
    {
        get
        {
            var filtros = new List<Filtro>();

            if (_texto.Length > 0)
                filtros.Add(new Filtro { Propiedad = "NombreEmail", Operador = Operador.Contiene, Valores = [_texto] });

            // Estado: Activos -> "1", Inactivos -> "0", Todos -> sin filtro
            if (SelectorEstado.IndiceSeleccionado > 0)
                filtros.Add(new Filtro { Propiedad = "AsociacionActiva", Operador = Operador.Igual, Valores = [SelectorEstado.IndiceSeleccionado == 1 ? "1" : "0"] });

            if (_puedeCapturar)
                filtros.Add(new Filtro { Propiedad = "PuedeCapturar", Operador = Operador.Igual, Valores = ["1"] });

            var orden = _ordenes[SelectorOrden.IndiceSeleccionado];
            return new Busqueda
            {
                Filtros = filtros,
                OrdernarDesc = !orden.Ascendente,
                OrdenarPropiedad = _camposOrden[orden.Campo],
                Paginado = new Paginado { Pagina = 0, TamanoPagina = Config.AppSettings.Consulta.TamanoPagina },
                Contar = true
            };
        }
    }

    private void EjecutarBusqueda()
    {
        PintarFiltros();
        FiltrosGuardados.Guardar(FiltrosGuardados.Equipo, new FiltrosPersistidos(
            _texto,
            SelectorEstado.IndiceSeleccionado,
            _puedeCapturar,
            _ordenes[SelectorOrden.IndiceSeleccionado].Campo,
            _ordenes[SelectorOrden.IndiceSeleccionado].Ascendente));

        var busqueda = BusquedaActual;
        if (BuscarCommand?.CanExecute(busqueda) == true)
            BuscarCommand.Execute(busqueda);
    }

    private void OnToggleCaptura(object sender, TappedEventArgs e)
    {
        _puedeCapturar = !_puedeCapturar;
        EjecutarBusqueda();
    }

    private async void OnAbrirFiltros(object sender, TappedEventArgs e)
    {
        var ventana = new FiltrosPopup(
            alBuscar: (_, _, texto) =>
            {
                _texto = texto;
                EjecutarBusqueda();
            },
            alLimpiar: () =>
            {
                _texto = string.Empty;
                _puedeCapturar = false;
                SelectorEstado.IndiceSeleccionado = 0;
                EjecutarBusqueda();
            },
            texto: new("Nombre o correo", _texto));
        await Shell.Current.ShowPopupAsync(ventana);
    }

    private void PintarFiltros()
    {
        UIHelpers.EncenderFiltro(FondoCaptura, TextoCaptura, _puedeCapturar);
        UIHelpers.EncenderFiltro(FondoFiltros, IconoFiltros, _texto.Length > 0);
    }

    /// <summary>Pone los filtros guardados de la cuenta fiscal actual, o ninguno si no hay.</summary>
    public void RestaurarEstado()
    {
        var estado = FiltrosGuardados.Leer<FiltrosPersistidos>(FiltrosGuardados.Equipo);

        _texto = estado?.Texto?.Trim() ?? string.Empty;
        _puedeCapturar = estado?.Captura ?? false;
        SelectorEstado.IndiceSeleccionado = estado?.EstadoIndex is int e && e >= 0 && e < _estados.Count ? e : 0;
        SelectorOrden.IndiceSeleccionado = estado is null
            ? 0
            : Math.Max(0, _ordenes.FindIndex(o => o.Campo == estado.OrdenIndex && o.Ascendente == estado.OrdenAscendente));
        PintarFiltros();
    }

    private record FiltrosPersistidos(
        string? Texto,
        int EstadoIndex,
        bool Captura,
        int OrdenIndex,
        bool OrdenAscendente
    );
}
