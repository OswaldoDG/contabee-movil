using CommunityToolkit.Maui.Extensions;
using Contabee.Api.Transcript;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services.Comunes;
using Newtonsoft.Json;
using System.Windows.Input;

namespace ContaBeeMovil.Views;

public partial class FiltrosFacturasView : ContentView
{
    private static readonly List<string> _estados =
        ["Todos", "Pendientes", "En proceso", "Reprogramadas", "Facturadas", "Fallidas"];

    private static readonly Dictionary<string, string> _estadoEnum = new()
    {
        ["Pendientes"]    = nameof(EstadoFactura.CargaCompleta),
        ["En proceso"]    = nameof(EstadoFactura.EnProceso),
        ["Reprogramadas"] = nameof(EstadoFactura.Reprogramado),
        ["Facturadas"]    = nameof(EstadoFactura.Finalizado),
        ["Fallidas"]      = nameof(EstadoFactura.FinalizadoError),
    };

    private static readonly List<string> _envios =
        ["Todos", "Foto", "Email"];

    private static readonly Dictionary<string, string> _envioEnum = new()
    {
        ["Foto"]  = nameof(FuenteCaptura.Camara),
        ["Email"] = nameof(FuenteCaptura.Email),
    };

    private static readonly List<string> _tipos =
        ["Todos", "Captura individual", "Comprobación", "Devolución"];

    private static readonly Dictionary<string, string> _tipoEnum = new()
    {
        ["Captura individual"] = nameof(TipoProcesoCaptura.FacturaIndividual),
        ["Comprobación"]       = nameof(TipoProcesoCaptura.Comprobacion),
        ["Devolución"]         = nameof(TipoProcesoCaptura.Devolucion),
    };

    // Cada campo va seguido de sus dos sentidos: el índice es campo * 2 + (ascendente ? 1 : 0),
    // y los dos datos se guardan por separado, como antes de que fueran una sola lista.
    private static readonly List<string> _ordenes =
        ["Más recientes", "Más antiguas", "Monto mayor", "Monto menor"];

    private static readonly string[] _camposOrden = ["FechaCreacion", "Total"];

    // Los que se eligen en la ventana "Más filtros"
    private int _envio;
    private int _tipo;
    private string _rfc = string.Empty;

    private const string PrefsKeyFiltros = "FiltrosFacturas_UltimaConsulta";

    public static readonly BindableProperty BuscarCommandProperty =
        BindableProperty.Create(
            nameof(BuscarCommand),
            typeof(ICommand),
            typeof(FiltrosFacturasView));

    public ICommand? BuscarCommand
    {
        get => (ICommand?)GetValue(BuscarCommandProperty);
        set => SetValue(BuscarCommandProperty, value);
    }

    public FiltrosFacturasView()
    {
        InitializeComponent();
        InicializarSelectores();
    }

    private void InicializarSelectores()
    {
        SelectorEstado.Elementos = _estados;
        SelectorEstado.IndiceSeleccionado = 0;

        SelectorOrden.Elementos = _ordenes;
        SelectorOrden.IndiceSeleccionado = 0;

        // Solo avisan cuando elige el usuario, no cuando se restaura lo guardado
        SelectorMes.IndiceCambiado     += (_, _) => EjecutarBusqueda();
        SelectorEstado.IndiceCambiado  += (_, _) => EjecutarBusqueda();
        SelectorCreador.IndiceCambiado += (_, _) => EjecutarBusqueda();
        SelectorOrden.IndiceCambiado   += (_, _) => EjecutarBusqueda();
    }

    private void GuardarEstado()
    {
        var mes = SelectorMes.Mes;
        var estado = new FiltrosPersistidos(
            mes.Year.ToString(),
            mes.Month - 1,
            SelectorEstado.IndiceSeleccionado,
            SelectorCreador.IndiceSeleccionado,
            _envio,
            _tipo,
            _rfc,
            SelectorOrden.IndiceSeleccionado / 2,
            SelectorOrden.IndiceSeleccionado % 2 == 1
        );
        Preferences.Default.Set(PrefsKeyFiltros, JsonConvert.SerializeObject(estado));
    }

    public void RestaurarEstado()
    {
        var json = Preferences.Default.Get(PrefsKeyFiltros, string.Empty);
        if (string.IsNullOrEmpty(json) || JsonConvert.DeserializeObject<FiltrosPersistidos>(json) is not { } estado)
        {
            SelectorMes.Elegir(DateTime.Now);
            return;
        }

        SelectorMes.Elegir(MesesFiltro.LeerGuardado(estado.Anio, estado.MesIndex, DateTime.Now));
        SelectorEstado.IndiceSeleccionado = IndiceValido(estado.EstadoIndex, _estados.Count);
        SelectorCreador.Restaurar(estado.CreadorIndex);
        SelectorOrden.IndiceSeleccionado =
            IndiceValido(estado.OrdenIndex * 2 + (estado.OrdenAscendente ? 1 : 0), _ordenes.Count);
        _envio = IndiceValido(estado.EnvioIndex, _envios.Count);
        _tipo = IndiceValido(estado.TipoIndex, _tipos.Count);
        _rfc = estado.Rfc ?? string.Empty;
        ActualizarBotonFiltros();
    }

    private static int IndiceValido(int indice, int cantidad) => indice >= 0 && indice < cantidad ? indice : 0;

    public Busqueda BusquedaActual
    {
        get
        {
            var filtros = new List<Filtro>();

            var cuentaFiscalId = SelectorCreador.CuentaFiscalId;
            if (cuentaFiscalId.HasValue)
                filtros.Add(new Filtro { Propiedad = "CuentaFiscalId", Operador = Operador.Igual, Valores = [cuentaFiscalId.Value.ToString()] });

            var mes = SelectorMes.Mes;
            var (inicio, fin) = RangosFecha.RangoUtcDelMes(mes.Year, mes.Month);
            filtros.Add(new Filtro { Propiedad = "FechaCreacion", Operador = Operador.Entre, Valores = [inicio, fin] });

            if (_estadoEnum.TryGetValue(_estados[SelectorEstado.IndiceSeleccionado], out string? estadoVal))
                filtros.Add(new Filtro { Propiedad = "Estado", Operador = Operador.Igual, Valores = [estadoVal] });

            if (_envioEnum.TryGetValue(_envios[_envio], out string? envioVal))
                filtros.Add(new Filtro { Propiedad = "FuenteCaptura", Operador = Operador.Igual, Valores = [envioVal] });

            if (_tipoEnum.TryGetValue(_tipos[_tipo], out string? tipoVal))
                filtros.Add(new Filtro { Propiedad = "Tipo", Operador = Operador.Igual, Valores = [tipoVal] });

            if (_rfc.Length > 0)
                filtros.Add(new Filtro { Propiedad = "RfcEmisor", Operador = Operador.Contiene, Valores = [_rfc] });

            return new Busqueda
            {
                Filtros = filtros,
                OrdernarDesc = SelectorOrden.IndiceSeleccionado % 2 == 0,
                OrdenarPropiedad = _camposOrden[SelectorOrden.IndiceSeleccionado / 2],
                Paginado = new Paginado { Pagina = 1, TamanoPagina = 10 },
                Contar = true
            };
        }
    }

    /// <summary>Quita todos los filtros, vuelve al mes actual y busca. El orden elegido se conserva.</summary>
    public void IrARecientes()
    {
        SelectorMes.Elegir(DateTime.Now);
        SelectorEstado.IndiceSeleccionado  = 0;
        SelectorCreador.IndiceSeleccionado = 0;
        _envio = 0;
        _tipo = 0;
        _rfc = string.Empty;
        EjecutarBusqueda();
    }

    private void EjecutarBusqueda()
    {
        ActualizarBotonFiltros();
        GuardarEstado();
        var busqueda = BusquedaActual;
        if (BuscarCommand?.CanExecute(busqueda) == true)
            BuscarCommand.Execute(busqueda);
    }

    private async void OnAbrirFiltros(object sender, TappedEventArgs e)
    {
        var ventana = new FiltrosPopup(
            alBuscar: (envio, tipo, rfc) =>
            {
                (_envio, _tipo, _rfc) = (envio, tipo, rfc);
                EjecutarBusqueda();
            },
            alLimpiar: IrARecientes,
            uno: new("Envío", _envios, _envio),
            dos: new("Tipo", _tipos, _tipo),
            texto: new("RFC contiene", _rfc));
        await Shell.Current.ShowPopupAsync(ventana);
    }

    // Se ve como un chip con valor si algo de la ventana está filtrando
    private void ActualizarBotonFiltros() =>
        UIHelpers.EncenderFiltro(FondoFiltros, IconoFiltros, _envio > 0 || _tipo > 0 || _rfc.Length > 0);

    private record FiltrosPersistidos(
        string? Anio,
        int MesIndex,
        int EstadoIndex,
        int CreadorIndex,
        int EnvioIndex,
        int TipoIndex,
        string? Rfc,
        int OrdenIndex,
        bool OrdenAscendente
    );
}
