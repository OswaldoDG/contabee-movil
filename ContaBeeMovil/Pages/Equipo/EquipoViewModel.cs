using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Contabee.Api.abstractions;
using Contabee.Api.Crm;
using Contabee.Api.Identidad;
using ContaBeeMovil.Config;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Device;
using ContaBeeMovil.Services.Notifications;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;
using ContaBeeMovil.Views;
using Busqueda = Contabee.Api.Identidad.Busqueda;
using Paginado = Contabee.Api.Identidad.Paginado;
using CuentaUsuario = Contabee.Api.Identidad.CuentaUsuario;
using TipoCuentaUsuario = Contabee.Api.Identidad.TipoCuentaUsuario;

namespace ContaBeeMovil.Pages.Equipo;

public class EquipoUsuarioItem : INotifyPropertyChanged
{
    private readonly CuentaUsuario _usuario;

    public Guid Id { get; }
    public string Nombre { get; }
    public string Email { get; }
    public string Iniciales { get; }
    public bool TieneEmail { get; }
    public string TipoCuentaTexto { get; }
    public ICommand? DeleteCommand { get; set; }
    public ICommand? ConfigurarCommand { get; set; }
    public bool MostrarConfigurar { get; set; }
    public double SwipeItemWidth { get; set; }
    public bool EsUsuarioPropio { get; set; }
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Se guarda en el dato original para que la actualización silenciosa, que lo compara con el
    /// del servidor, no encuentre diferencias y no repinte la lista.
    /// </summary>
    public bool AsociacionActiva
    {
        get => _usuario.AsociacionActiva;
        set
        {
            _usuario.AsociacionActiva = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EstaInactivo)));
        }
    }

    /// <summary>La tarjeta lleva la etiqueta "Inactivo" y el nombre en gris. La del usuario en sesión nunca: no puede desactivarse a sí mismo.</summary>
    public bool EstaInactivo => !AsociacionActiva && !EsUsuarioPropio;

    public EquipoUsuarioItem(CuentaUsuario u)
    {
        _usuario = u;
        Id = u.Id;
        Nombre = u.Nombre ?? u.UserName ?? u.Email ?? "Sin nombre";
        Email  = u.Email ?? "";

        var partes = Nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Iniciales = partes.Length >= 2
            ? $"{partes[0][0]}{partes[1][0]}".ToUpper()
            : Nombre.Length >= 2 ? Nombre[..2].ToUpper() : Nombre.ToUpper();

        TieneEmail = !string.IsNullOrWhiteSpace(Email);

        // Describe el rol dentro de ESTE equipo, no el tipo de cuenta en ContaBee:
        // solo se distingue al capturista y al colaborador sin contraseña.
        // La tarjeta del usuario en sesion no muestra esta etiqueta.
        TipoCuentaTexto = u.TipoCuenta switch
        {
            TipoCuentaUsuario.LoginLessCliente => "Colaborador sin contraseña",
            TipoCuentaUsuario.UsuarioCaptura   => "Captura",
            _                                  => "Colaborador"
        };
    }
}

public class EquipoViewModel : INotifyPropertyChanged
{
    private static bool _pendienteActualizar;

    /// <summary>El equipo cambió (alta, baja, permisos): recarga al volver y descarta la caché.</summary>
    internal static void MarcarListadoModificado()
    {
        _pendienteActualizar = true;
        CacheConsultas.Invalidar(CacheConsultas.Equipo);
    }

    // Página 1 de cada combinación de filtros se cachea para pintarla al instante.
    private sealed record PaginaCacheada(List<CuentaUsuario> Elementos, long Total);

    private readonly AppState _appState;
    private readonly IServicioSesion _servicioSesion;
    private readonly IServicioAlerta _servicioAlerta;
    private readonly IServicioIdentidad _servicioIdentidad;
    private readonly IServicioCrm _servicioCrm;
    private readonly IServicioToast _toast;
    private readonly IServicioLogs _logs;

    private Busqueda? _ultimaBusqueda;
    private int _tamanoPaginaEfectivo = AppSettings.Consulta.TamanoPagina;
    private string? _miEmail;

    // Una respuesta de un filtro/página/cuenta anterior se guarda en caché pero no se pinta.
    private int _versionBusqueda;
    private DateTime _ultimaConsulta; // UTC; MinValue si la última falló
    private Guid? _cfidConsultado;
    private List<CuentaUsuario>? _usuariosPintados;

    private ObservableCollection<EquipoUsuarioItem>? _elementos;
    private bool _estaCargando;
    private long _totalEncontrados;
    private int _paginaActual = 1;
    private int _totalPaginas = 1;
    private bool _consultaEjecutada;
    private bool _fabExpandido;

    public ICommand BuscarEquipoCommand { get; }
    public ICommand PaginaAnteriorCommand { get; }
    public ICommand PaginaSiguienteCommand { get; }
    public ICommand ToggleFabCommand { get; }
    public ICommand AgregarSinCuentaCommand { get; }
    public ICommand AgregarConCuentaCommand { get; }

    public EquipoViewModel(AppState appState, IServicioSesion servicioSesion, IServicioAlerta servicioAlerta, IServicioIdentidad servicioIdentidad, IServicioCrm servicioCrm, IServicioToast toast, IServicioLogs logs)
    {
        _appState           = appState;
        _servicioSesion     = servicioSesion;
        _servicioAlerta     = servicioAlerta;
        _servicioIdentidad  = servicioIdentidad;
        _servicioCrm        = servicioCrm;
        _toast              = toast;
        _logs               = logs;

        BuscarEquipoCommand      = new Command<Busqueda>(async b => await OnBuscarEquipo(b));
        PaginaAnteriorCommand    = new Command(async () => await EjecutarBusqueda(PaginaActual - 1));
        PaginaSiguienteCommand   = new Command(async () => await EjecutarBusqueda(PaginaActual + 1));
        ToggleFabCommand         = new Command(() => FabExpandido = !FabExpandido);
        AgregarSinCuentaCommand  = new Command(async () => await AgregarAsync(esConCuenta: false));
        AgregarConCuentaCommand  = new Command(async () => await AgregarAsync(esConCuenta: true));

        _appState.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AppState.CuentaFiscalActual))
            {
                if (_ultimaBusqueda is null) return;

                // Reanudar la app también avisa aquí, con la misma cuenta.
                _ = _appState.CuentaFiscalActual?.CuentaFiscalId == _cfidConsultado
                    ? ActualizarSiViejoAsync()
                    : EjecutarBusqueda(1);
            }
            else if (e.PropertyName == nameof(AppState.EsDev))
                OnPropertyChanged(nameof(EsDev));
        };
    }

    public ObservableCollection<EquipoUsuarioItem>? Elementos
    {
        get => _elementos;
        private set { _elementos = value; OnPropertyChanged(); }
    }

    public bool EstaCargando
    {
        get => _estaCargando;
        private set { _estaCargando = value; OnPropertyChanged(); }
    }

    public long TotalEncontrados
    {
        get => _totalEncontrados;
        private set { _totalEncontrados = value; OnPropertyChanged(); }
    }

    public int PaginaActual
    {
        get => _paginaActual;
        private set { _paginaActual = value; OnPropertyChanged(); }
    }

    public int TotalPaginas
    {
        get => _totalPaginas;
        private set { _totalPaginas = value; OnPropertyChanged(); }
    }

    public bool ConsultaEjecutada
    {
        get => _consultaEjecutada;
        private set { _consultaEjecutada = value; OnPropertyChanged(); }
    }

    public bool EsDev => _appState.EsDev;

    public bool FabExpandido
    {
        get => _fabExpandido;
        set { _fabExpandido = value; OnPropertyChanged(); OnPropertyChanged(nameof(FabColapsado)); }
    }

    public bool FabColapsado => !_fabExpandido;

    private async Task OnBuscarEquipo(Busqueda busqueda)
    {
        if (_appState.ModoOffline) return;

        if (_appState.CuentaFiscalActual is null)
        {
            await _toast.MostrarAsync("Selecciona una cuenta fiscal", ToastIcono.Warning);
            return;
        }

        if (_miEmail == null && !_appState.EsLoginLess)
            _miEmail = await _servicioSesion.LeeEmailAsync();

        _ultimaBusqueda = busqueda;
        _tamanoPaginaEfectivo = AppSettings.Consulta.TamanoPagina;
        await EjecutarBusqueda(1);
    }

    /// <summary>
    /// Refresca en silencio la página que se está viendo si el equipo cambió o sus datos ya no
    /// son recientes: sin esqueleto ni alertas, y sin repintar si no hubo cambios.
    /// </summary>
    public async Task ActualizarSiViejoAsync()
    {
        if (!ConsultaEjecutada || EstaCargando || _appState.ModoOffline) return;
        if (!_pendienteActualizar && DateTime.UtcNow - _ultimaConsulta < CacheConsultas.Vigencia) return;

        await EjecutarBusqueda(PaginaActual, silenciosa: true);
    }

    private async Task EjecutarBusqueda(int pagina, bool silenciosa = false)
    {
        if (_ultimaBusqueda is null) return;

        var cfid = _appState.CuentaFiscalActual?.CuentaFiscalId;
        if (cfid is null) return;

        if (cfid != _cfidConsultado)
        {
            // No dejar a la vista el equipo de la cuenta anterior.
            _cfidConsultado = cfid;
            Elementos = null;
            TotalEncontrados = 0;
            ConsultaEjecutada = false;
        }

        if (_appState.MisUsuarios is null || _appState.MisUsuarios.Count == 0)
            await _servicioSesion.GetMisUsuariosAsync();

        // El endpoint de identidad usa paginación 0-based; la UI es 1-based.
        _ultimaBusqueda.Paginado = new Paginado
        {
            Pagina = pagina - 1,
            TamanoPagina = AppSettings.Consulta.TamanoPagina
        };

        var filtrosTxt = _ultimaBusqueda.Filtros is null
            ? "(sin filtros)"
            : string.Join(" | ", _ultimaBusqueda.Filtros.Select(f =>
                $"{f.Propiedad}:{f.Operador}=[{string.Join(",", f.Valores ?? [])}]"));

        var version = ++_versionBusqueda;
        bool esVigente() => version == _versionBusqueda;

        var clave = pagina == 1 ? CacheConsultas.Clave(CacheConsultas.Equipo, cfid.Value, _ultimaBusqueda) : null;
        var cache = clave is null || silenciosa ? null : CacheConsultas.Leer<PaginaCacheada>(clave);
        var hayDatos = silenciosa || cache != null;

        EstaCargando = !silenciosa;
        _pendienteActualizar = false;
        _ultimaConsulta = DateTime.UtcNow;
        try
        {
            _logs.Log($"[Equipo] Ejecutando búsqueda. Pagina={pagina}, Orden={_ultimaBusqueda.OrdenarPropiedad}, Desc={_ultimaBusqueda.OrdernarDesc}, Payload={filtrosTxt}, caché={cache != null}");
            var consulta = _servicioIdentidad.BuscarUsuarios(cfid.Value, _ultimaBusqueda);
            if (cache != null)
            {
                await Task.Delay(CacheConsultas.PausaVisual);
                if (esVigente())
                {
                    AplicarResultado(cache.Datos.Elementos, cache.Datos.Total, pagina);
                    EstaCargando = false;
                }
            }

            var resp = await consulta;

            if (!resp.Ok || resp.Payload is null)
            {
                _logs.Warn($"[Equipo] Error en búsqueda — {resp.Error?.Codigo}: {resp.Error?.Mensaje} (datos en pantalla={hayDatos})");
                if (!esVigente()) return;
                _ultimaConsulta = DateTime.MinValue;

                // Con datos en pantalla no interrumpimos con una alerta.
                if (hayDatos) return;
                await _servicioAlerta.MostrarAsync(
                    "Error",
                    "No se pudieron cargar los usuarios. Intenta de nuevo.",
                    verBotonCancelar: false,
                    confirmarText: "OK");
                return;
            }

            var elementosPagina = resp.Payload.Elementos?.ToList() ?? [];
            if (clave != null)
                CacheConsultas.Guardar(clave, new PaginaCacheada(elementosPagina, resp.Payload.Total));

            if (!esVigente()) return;
            if (hayDatos && resp.Payload.Total == TotalEncontrados
                && CacheConsultas.SonIguales(elementosPagina, _usuariosPintados)) return;
            AplicarResultado(elementosPagina, resp.Payload.Total, pagina);
        }
        catch (Exception ex)
        {
            _logs.Error($"[Equipo] {ex.GetType().Name}: {ex.Message}");
            if (!esVigente()) return;
            _ultimaConsulta = DateTime.MinValue;
            if (hayDatos) return;
            await _servicioAlerta.MostrarAsync(
                "Error",
                "No se pudieron cargar los usuarios. Intenta de nuevo.",
                verBotonCancelar: false,
                confirmarText: "OK");
        }
        finally
        {
            // Si ya hay otra búsqueda en curso, esa maneja su propio indicador.
            if (esVigente())
                EstaCargando = false;
        }
    }

    private void AplicarResultado(List<CuentaUsuario> usuarios, long total, int pagina)
    {
        if (pagina == 1 && usuarios.Count > 0)
            _tamanoPaginaEfectivo = usuarios.Count;

        _usuariosPintados = usuarios;
        Elementos = new(MapearItems(usuarios));

        TotalEncontrados = total;
        PaginaActual = pagina;
        var divisorPaginas = Math.Max(1, _tamanoPaginaEfectivo);
        TotalPaginas = (int)Math.Ceiling((double)total / divisorPaginas);
        if (TotalPaginas < 1) TotalPaginas = 1;
        ConsultaEjecutada = true;
    }

    private List<EquipoUsuarioItem> MapearItems(IEnumerable<CuentaUsuario> usuarios)
    {
        var info       = DeviceDisplay.MainDisplayInfo;
        double density = info.Density > 0 ? info.Density : 1;
        double cardWidth   = (info.Width / density) - 16; // margen de la tarjeta: 8 de cada lado
        double swipeWidth  = cardWidth * 0.75;

        bool esPrimario = _appState.CuentaFiscalActual?.TipoCuenta == TipoCuenta.Primaria;

        return usuarios
            .Select(u =>
            {
                bool esPropio = _miEmail != null &&
                                string.Equals(u.Email, _miEmail, StringComparison.OrdinalIgnoreCase);
                var item = new EquipoUsuarioItem(u)
                {
                    SwipeItemWidth    = swipeWidth,
                    MostrarConfigurar = esPrimario,
                    EsUsuarioPropio   = esPropio
                };
                if (!esPropio)
                    item.DeleteCommand = new Command(async () => await ConfirmarEliminarAsync(item));
                if (esPrimario)
                    item.ConfigurarCommand = new Command(async () => await AbrirPropiedadesAsync(item));
                return item;
            })
            // Usuario propio siempre al inicio; OrderBy es estable, el resto conserva el orden del back.
            .OrderByDescending(i => i.EsUsuarioPropio)
            .ToList();
    }

    private async Task AgregarAsync(bool esConCuenta)
    {
        FabExpandido = false;
        await Shell.Current.GoToAsync($"{nameof(VincularPage)}?esConCuenta={esConCuenta}");
    }

    private async Task AbrirPropiedadesAsync(EquipoUsuarioItem item)
    {
        var cfid = _appState.CuentaFiscalActual?.CuentaFiscalId;
        if (cfid == null) return;
        var popup = new PropiedadesUsuarioPopup(_servicioCrm, _toast, _servicioAlerta, _appState, cfid.Value, item.Id, item.Nombre, item.AsociacionActiva, item.EsUsuarioPropio,
            onAsociacionCambiada: async activa =>
            {
                MarcarListadoModificado();
                _versionBusqueda++; // una consulta en curso trae el estado anterior: no debe pintarse
                if (BuscarEnPantalla(cfid.Value, item.Id) is { } visible)
                    visible.AsociacionActiva = activa;

                await _servicioSesion.GetMisUsuariosAsync();
                await EjecutarBusqueda(PaginaActual, silenciosa: true);
            });
        await Application.Current!.Windows[0].Page!.ShowPopupAsync(popup);
    }

    // Por Id: mientras respondía el servidor, la lista pudo repintarse o cambiar de cuenta fiscal.
    private EquipoUsuarioItem? BuscarEnPantalla(Guid cfid, Guid usuarioId)
        => cfid == _cfidConsultado ? Elementos?.FirstOrDefault(i => i.Id == usuarioId) : null;

    private async Task ConfirmarEliminarAsync(EquipoUsuarioItem item)
    {
        bool confirmar = await _servicioAlerta.MostrarAsync(
            "Eliminar usuario",
            $"¿Desea eliminar a {item.Nombre} del equipo?",
            confirmarText: "Eliminar", cancelarText: "Cancelar");

        if (!confirmar) return;

        var cfid = _appState.CuentaFiscalActual?.CuentaFiscalId;
        if (cfid == null) return;

        var resp = await _servicioIdentidad.EliminarVinculoUsuario(cfid.Value, item.Id);

        if (resp.Ok)
        {
            _logs.Info($"[Equipo] Usuario eliminado — Id={item.Id}");
            _ = _toast.MostrarAsync("Usuario eliminado del equipo", ToastIcono.Info);
            MarcarListadoModificado();
            _versionBusqueda++; // una consulta en curso todavía lo trae: no debe pintarse
            if (BuscarEnPantalla(cfid.Value, item.Id) is { } visible)
            {
                Elementos!.Remove(visible);
                _usuariosPintados?.RemoveAll(u => u.Id == item.Id);
                TotalEncontrados--;
            }

            // Si era el último de su página, se muestra la anterior.
            var pagina = Elementos is { Count: 0 } && PaginaActual > 1 ? PaginaActual - 1 : PaginaActual;
            await _servicioSesion.GetMisUsuariosAsync();
            await EjecutarBusqueda(pagina, silenciosa: pagina == PaginaActual);
        }
        else
        {
            _logs.Warn($"[Equipo] Error eliminando usuario — {resp.Error?.Codigo}: {resp.Error?.Mensaje}");
            await _toast.MostrarAsync(resp.Error?.Mensaje ?? "Error al eliminar el usuario", ToastIcono.Error);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
