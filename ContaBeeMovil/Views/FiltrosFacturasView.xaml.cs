using CommunityToolkit.Maui.Extensions;
using Contabee.Api.Transcript;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services;
using ContaBeeMovil.Services.Comunes;
using ContaBeeMovil.Services.Device;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using System.Windows.Input;

namespace ContaBeeMovil.Views;

public partial class FiltrosFacturasView : ContentView
{
    private static readonly List<string> _estados =
        ["Todos", "Nuevos", "En Proceso", "Reprogramados", "Finalizados", "Error"];

    private static readonly Dictionary<string, string> _estadoEnum = new()
    {
        ["Nuevos"]       = nameof(EstadoFactura.CargaCompleta),
        ["En Proceso"]   = nameof(EstadoFactura.EnProceso),
        ["Reprogramados"]= nameof(EstadoFactura.Reprogramado),
        ["Finalizados"]  = nameof(EstadoFactura.Finalizado),
        ["Error"]        = nameof(EstadoFactura.FinalizadoError),
    };

    internal static readonly List<string> Envios =
        ["Todos", "Foto", "Email"];

    private static readonly Dictionary<string, string> _envioEnum = new()
    {
        ["Foto"]  = nameof(FuenteCaptura.Camara),
        ["Email"] = nameof(FuenteCaptura.Email),
    };

    internal static readonly List<string> Tipos =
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

    private readonly List<string> _creadoresIds = [];
    private List<DateTime> _meses = [];
    private string? _emailSesion;

    // Los que se eligen en FiltrosFacturasPopup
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

        AppState.Instance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AppState.MisUsuarios) or nameof(AppState.CuentaFiscalActual))
                CargarCreadores();
        };

        Loaded += async (_, _) =>
        {
            if (_emailSesion == null && !AppState.Instance.EsLoginLess)
            {
                var sesion = IPlatformApplication.Current?.Services.GetService<IServicioSesion>();
                _emailSesion = await sesion!.LeeEmailAsync();
            }
            CargarCreadores();
        };
    }

    private void InicializarSelectores()
    {
        CargarMeses(DateTime.Now);

        SelectorEstado.Elementos = _estados;
        SelectorEstado.IndiceSeleccionado = 0;

        CargarCreadores();

        SelectorOrden.Elementos = _ordenes;
        SelectorOrden.IndiceSeleccionado = 0;

        // Solo avisan cuando elige el usuario, no cuando se restaura lo guardado
        SelectorMes.IndiceCambiado     += (_, _) => EjecutarBusqueda();
        SelectorEstado.IndiceCambiado  += (_, _) => EjecutarBusqueda();
        SelectorCreador.IndiceCambiado += (_, _) => EjecutarBusqueda();
        SelectorOrden.IndiceCambiado   += (_, _) => EjecutarBusqueda();
    }

    // La lista se rehace cada vez: la app puede seguir abierta cuando cambia el mes.
    private void CargarMeses(DateTime elegido)
    {
        _meses = MesesFiltro.Disponibles(DateTime.Now);
        SelectorMes.Elementos = _meses.Select(MesesFiltro.Texto).ToList();
        SelectorMes.IndiceSeleccionado =
            Math.Max(0, _meses.FindIndex(m => m.Year == elegido.Year && m.Month == elegido.Month));
    }

    private void GuardarEstado()
    {
        var mes = _meses[SelectorMes.IndiceSeleccionado];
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
        CargarCreadores();

        var json = Preferences.Default.Get(PrefsKeyFiltros, string.Empty);
        if (string.IsNullOrEmpty(json) || JsonConvert.DeserializeObject<FiltrosPersistidos>(json) is not { } estado)
        {
            CargarMeses(DateTime.Now);
            return;
        }

        CargarMeses(MesesFiltro.LeerGuardado(estado.Anio, estado.MesIndex, DateTime.Now));
        SelectorEstado.IndiceSeleccionado = IndiceValido(estado.EstadoIndex, _estados.Count);
        SelectorCreador.IndiceSeleccionado = IndiceValido(estado.CreadorIndex, _creadoresIds.Count);
        SelectorOrden.IndiceSeleccionado =
            IndiceValido(estado.OrdenIndex * 2 + (estado.OrdenAscendente ? 1 : 0), _ordenes.Count);
        _envio = IndiceValido(estado.EnvioIndex, Envios.Count);
        _tipo = IndiceValido(estado.TipoIndex, Tipos.Count);
        _rfc = estado.Rfc ?? string.Empty;
        ActualizarBotonFiltros();
    }

    private static int IndiceValido(int indice, int cantidad) => indice >= 0 && indice < cantidad ? indice : 0;

    public Busqueda BusquedaActual
    {
        get
        {
            var filtros = new List<Filtro>();

            Guid? cuentaFiscalIdSeleccionada = null;
            var indiceCreador = SelectorCreador.IndiceSeleccionado;
            if (indiceCreador > 0
                && indiceCreador < _creadoresIds.Count
                && Guid.TryParse(_creadoresIds[indiceCreador], out var cfidDestino))
            {
                cuentaFiscalIdSeleccionada = cfidDestino;
            }

            var cuentaFiscalId = cuentaFiscalIdSeleccionada ?? AppState.Instance.CuentaFiscalActual?.CuentaFiscalId;
            if (cuentaFiscalId.HasValue)
                filtros.Add(new Filtro { Propiedad = "CuentaFiscalId", Operador = Operador.Igual, Valores = [cuentaFiscalId.Value.ToString()] });

            var mes = _meses[SelectorMes.IndiceSeleccionado];
            var (inicio, fin) = RangosFecha.RangoUtcDelMes(mes.Year, mes.Month);
            filtros.Add(new Filtro { Propiedad = "FechaCreacion", Operador = Operador.Entre, Valores = [inicio, fin] });

            if (_estadoEnum.TryGetValue(_estados[SelectorEstado.IndiceSeleccionado], out string? estadoVal))
                filtros.Add(new Filtro { Propiedad = "Estado", Operador = Operador.Igual, Valores = [estadoVal] });

            if (_envioEnum.TryGetValue(Envios[_envio], out string? envioVal))
                filtros.Add(new Filtro { Propiedad = "FuenteCaptura", Operador = Operador.Igual, Valores = [envioVal] });

            if (_tipoEnum.TryGetValue(Tipos[_tipo], out string? tipoVal))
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
        CargarMeses(DateTime.Now);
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
        var ventana = new FiltrosFacturasPopup(_envio, _tipo, _rfc,
            alBuscar: (envio, tipo, rfc) =>
            {
                (_envio, _tipo, _rfc) = (envio, tipo, rfc);
                EjecutarBusqueda();
            },
            alLimpiar: IrARecientes);
        await Shell.Current.ShowPopupAsync(ventana);
    }

    // Se ve como un chip con valor si algo de la ventana está filtrando
    private void ActualizarBotonFiltros()
    {
        bool encendido = _envio > 0 || _tipo > 0 || _rfc.Length > 0;
        UIHelpers.AsignarColor(FondoFiltros, BackgroundColorProperty, encendido ? "PrimaryText" : "CardBackground");
        UIHelpers.AsignarColor(IconoFiltros, Label.TextColorProperty, encendido ? "Background" : "PrimaryText");
    }

    private void CargarCreadores()
    {
        var usuarios = AppState.Instance.MisUsuarios ?? [];
        var cuentaFiscalActual = AppState.Instance.CuentaFiscalActual;
        var cuentaFiscalActualId = cuentaFiscalActual?.CuentaFiscalId;
        var usuarioSesionId = _emailSesion != null
            ? usuarios.FirstOrDefault(u => string.Equals(u.Email, _emailSesion, StringComparison.OrdinalIgnoreCase))?.Id
            : null;

        // El chip está a la vista: si la lista se recarga, no debe perder a quien se eligió.
        var elegido = _creadoresIds.ElementAtOrDefault(SelectorCreador.IndiceSeleccionado);

        _creadoresIds.Clear();
        var elementosCreador = new List<string> { "Todos" };
        _creadoresIds.Add(string.Empty);

        bool esLoginLessSecundario = AppState.Instance.EsLoginLess
            && cuentaFiscalActual?.TipoCuenta == Contabee.Api.Crm.TipoCuenta.Secundaria;

        var usuariosFiltrados = esLoginLessSecundario
            ? usuarios.Where(u => u.Id == cuentaFiscalActual!.UsuarioId)
            : usuarios.Where(u => u.TipoCuenta != Contabee.Api.Identidad.TipoCuentaUsuario.UsuarioCaptura
                                  && u.AsociacionActiva);

        foreach (var u in usuariosFiltrados)
        {
            var nombre = u.Nombre ?? u.UserName ?? u.Email ?? u.Id.ToString();
            if (nombre.Contains('@'))
                nombre = nombre[..nombre.IndexOf('@')];

            var etiqueta = (u.Id == usuarioSesionId || esLoginLessSecundario)
                ? $"{nombre} (Yo)"
                : $"{nombre} ({ObtenerEtiquetaTipo(u.TipoCuenta)})";

            elementosCreador.Add(etiqueta);
            _creadoresIds.Add(u.CuentaFiscalId?.ToString() ?? cuentaFiscalActualId?.ToString() ?? string.Empty);
        }

        SelectorCreador.Elementos = elementosCreador;
        SelectorCreador.IndiceSeleccionado = Math.Max(0, _creadoresIds.IndexOf(elegido ?? string.Empty));
    }

    private static string ObtenerEtiquetaTipo(Contabee.Api.Identidad.TipoCuentaUsuario tipoCuenta) => tipoCuenta switch
    {
        Contabee.Api.Identidad.TipoCuentaUsuario.Empleado         => "Empleado",
        Contabee.Api.Identidad.TipoCuentaUsuario.EmpleadoCliente  => "Empleado / Cliente",
        Contabee.Api.Identidad.TipoCuentaUsuario.LoginLessCliente => "Sin contraseña",
        _                                                          => "Colaborador"
    };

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
