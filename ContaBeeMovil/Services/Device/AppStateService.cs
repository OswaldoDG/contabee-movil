using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Contabee.Api.Crm;
using Contabee.Api.Identidad;
using ContaBeeMovil.Models;
using Newtonsoft.Json;

namespace ContaBeeMovil.Services.Device;

/// <summary>
/// Servicio singleton que emula el AppState de FlutterFlow.
/// Cada variable registrada aquí está disponible en toda la app,
/// detecta cambios (INotifyPropertyChanged) y persiste entre sesiones.
/// </summary>
public partial class AppState : ObservableObject
{
    // ── Singleton ──────────────────────────────────────────────────────────────
    private static readonly AppState _instance = new();
    public static AppState Instance => _instance;

    private AppState()
    {
        CargarDesdePreferencias();
    }

    // ── Helpers de persistencia ────────────────────────────────────────────────

    private static void GuardarObjeto<T>(string clave, T? valor)
    {
        var json = valor is not null ? JsonConvert.SerializeObject(valor) : string.Empty;
        Preferences.Default.Set(clave, json);
    }

    private static T? LeerObjeto<T>(string clave)
    {
        var json = Preferences.Default.Get(clave, string.Empty);
        return string.IsNullOrEmpty(json) ? default : JsonConvert.DeserializeObject<T>(json);
    }

    /// <summary>
    /// Recarga todas las variables persistentes desde Preferences/SecureStorage.
    /// Se llama automáticamente al iniciar la app y al reanudarla.
    /// </summary>
    public void CargarDesdePreferencias()
    {
        _perfil                  = LeerObjeto<PerfilUsuario>(PrefsKeys.Perfil);
        _cuentasFiscales         = LeerObjeto<List<AsociacionCuentaFiscalCompleta>>(PrefsKeys.CuentasFiscales);
        _cuentaFiscalActual      = LeerObjeto<AsociacionCuentaFiscalCompleta>(PrefsKeys.CuentaFiscalActual);
        _direccionFiscalActual   = LeerObjeto<DireccionFiscal>(PrefsKeys.DireccionFiscalActual);
        _mostrarNombreFiscal     = Preferences.Get(PrefsKeys.VerUserName, false);
        _recordarme              = Preferences.Get(PrefsKeys.Recordarme, false);
        _licenciamiento          = LeerObjeto<DtoLicenciamiento2>(PrefsKeys.Licenciamiento);
        _esDev                   = Preferences.Get(PrefsKeys.EsDev, false);
        _capturasLote            = LeerObjeto<List<CapturaLote>>(PrefsKeys.CapturasLote);
        _misUsuarios             = LeerObjeto<List<Contabee.Api.Identidad.CuentaUsuario>>(PrefsKeys.MisUsuarios);
        _modoSimple              = Preferences.Get(PrefsKeys.ModoSimple, false);
#if DEBUG
        System.Diagnostics.Debug.WriteLine($"[AppState] CargarDesdePreferencias — CapturasLote cargadas: {_capturasLote?.Count ?? 0}");
#endif

        // Notificar a todos los bindings activos que los valores se recargaron
        OnPropertyChanged(nameof(Perfil));
        OnPropertyChanged(nameof(CuentasFiscales));
        OnPropertyChanged(nameof(CuentaFiscalActual));
        OnPropertyChanged(nameof(DireccionFiscalActual));
        OnPropertyChanged(nameof(MostrarNombreFiscal));
        OnPropertyChanged(nameof(Recordarme));
        OnPropertyChanged(nameof(Licenciamiento));
        OnPropertyChanged(nameof(EsDev));
        OnPropertyChanged(nameof(CapturasLote));
        OnPropertyChanged(nameof(MisUsuarios));
        OnPropertyChanged(nameof(ModoSimple));
    }

    // ── Claves de Preferences ──────────────────────────────────────────────────
    private static class PrefsKeys
    {
        public const string Perfil                 = "AppState_Perfil";
        public const string CuentasFiscales        = "AppState_CuentasFiscales";
        public const string CuentaFiscalActual     = "AppState_CuentaFiscalActual";
        public const string DireccionFiscalActual  = "AppState_DireccionFiscalActual";
        public const string VerUserName            = "AppState_VerUserName";
        public const string Recordarme             = "AppState_Recordarme";
        public const string Licenciamiento         = "AppState_Licenciamiento";
        public const string EsDev                  = "AppState_EsDev";
        public const string CapturasLote           = "AppState_CapturasLote";
        public const string MisUsuarios            = "AppState_MisUsuarios";
        public const string ModoSimple             = "AppState_ModoSimple";
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  VARIABLES DE ESTADO
    //  Para agregar una nueva variable:
    //    1. Declarar el campo privado con su valor inicial.
    //    2. Exponer la propiedad pública con get/set que llame a SetProperty
    //       y persista el nuevo valor en Preferences.
    //    3. Agregar la clave en PrefsKeys.
    //    4. Cargar el valor en CargarDesdePreferencias().
    // ══════════════════════════════════════════════════════════════════════════

    // ── Perfil ─────────────────────────────────────────────────────────────────
    private PerfilUsuario? _perfil;

    /// <summary>
    /// Perfil del usuario autenticado. Notifica cambios y persiste automáticamente.
    /// </summary>
    public PerfilUsuario? Perfil
    {
        get => _perfil;
        set
        {
            if (SetProperty(ref _perfil, value))
                GuardarObjeto(PrefsKeys.Perfil, value);
        }
    }

    // ── Recordarme ────────────────────────────────────────────────────────────
    private bool _recordarme;

    /// <summary>
    /// Refleja el estado del checkbox "Recordarme" del login. Persiste entre sesiones.
    /// </summary>
    public bool Recordarme
    {
        get => _recordarme;
        set
        {
            if (SetProperty(ref _recordarme, value))
                Preferences.Set(PrefsKeys.Recordarme, value);
        }
    }

    // ── MostrarNombreFiscal (no persistida, sólo en sesión) ───────────────────
    private bool _mostrarNombreFiscal =false;

    /// <summary>
    /// Cuando es true el selector y la barra muestran el Nombre en lugar del RFC.
    /// </summary>
    public bool MostrarNombreFiscal
    {
        get => _mostrarNombreFiscal;
        set
        { 
            if (SetProperty(ref _mostrarNombreFiscal, value))
                Preferences.Set(PrefsKeys.VerUserName,value);
        }
    }

    // ── CuentaFiscalActual ─────────────────────────────────────────────────────
    private AsociacionCuentaFiscalCompleta? _cuentaFiscalActual;

    /// <summary>
    /// Cuenta fiscal actualmente seleccionada. Notifica cambios y persiste automáticamente.
    /// </summary>
    public AsociacionCuentaFiscalCompleta? CuentaFiscalActual
    {
        get => _cuentaFiscalActual;
        set
        {
            var idAnterior = _cuentaFiscalActual?.CuentaFiscalId;
            if (SetProperty(ref _cuentaFiscalActual, value))
            {
                GuardarObjeto(PrefsKeys.CuentaFiscalActual, value);
                DireccionFiscalActual = value?.DireccionesFiscales?.FirstOrDefault();

                // Los usuarios son de la cuenta anterior: se descartan para que nadie los
                // muestre mientras llegan los de la nueva (GetMisUsuariosAsync ya no borra
                // la lista cuando falla el API, así que aquí es donde se invalida).
                if (idAnterior != value?.CuentaFiscalId)
                    MisUsuarios = null;
            }
        }
    }

    /// <summary>
    /// El backend solo acepta compras del usuario primario del RFC. Sin RFC seleccionado no se restringe.
    /// </summary>
    public bool PuedeComprarCreditos =>
        CuentaFiscalActual is null || CuentaFiscalActual.TipoCuenta == TipoCuenta.Primaria;

    // ── EstaActualizandoCF ────────────────────────────────────────────────────
    private bool _estaActualizandoCF;

    /// <summary>
    /// Indica que se está cargando datos tras un cambio de cuenta fiscal activa.
    /// No persiste; solo vive mientras dura la actualización.
    /// </summary>
    public bool EstaActualizandoCF
    {
        get => _estaActualizandoCF;
        set => SetProperty(ref _estaActualizandoCF, value);
    }

    // ── MostrarCargaGlobal ────────────────────────────────────────────────────
    private bool _mostrarCargaGlobal;

    /// <summary>
    /// Muestra un overlay de carga a pantalla completa. Lo usa la reconciliación de sesión
    /// (recarga tras desactivación/eliminación de asociación o recuperación de acceso) para
    /// que el usuario perciba que la app está actualizándose. No persiste.
    /// </summary>
    public bool MostrarCargaGlobal
    {
        get => _mostrarCargaGlobal;
        set => SetProperty(ref _mostrarCargaGlobal, value);
    }

    // ── DireccionFiscalActual ──────────────────────────────────────────────────
    private DireccionFiscal? _direccionFiscalActual;

    /// <summary>
    /// Dirección fiscal actualmente seleccionada. Notifica cambios y persiste automáticamente.
    /// </summary>
    public DireccionFiscal? DireccionFiscalActual
    {
        get => _direccionFiscalActual;
        set
        {
            if (SetProperty(ref _direccionFiscalActual, value))
                GuardarObjeto(PrefsKeys.DireccionFiscalActual, value);
        }
    }

    // ── CuentasFiscales ────────────────────────────────────────────────────────
    private List<AsociacionCuentaFiscalCompleta>? _cuentasFiscales;

    /// <summary>
    /// Lista de cuentas fiscales asociadas al usuario. Notifica cambios y persiste automáticamente.
    /// </summary>
    public List<AsociacionCuentaFiscalCompleta>? CuentasFiscales
    {
        get => _cuentasFiscales;
        set
        {
            if (SetProperty(ref _cuentasFiscales, value))
                GuardarObjeto(PrefsKeys.CuentasFiscales, value);
        }
    }

    // ── Licenciamiento ─────────────────────────────────────────────────────────
    private DtoLicenciamiento2? _licenciamiento;

    /// <summary>
    /// Información de licenciamiento del usuario. Notifica cambios y persiste automáticamente.
    /// </summary>
    public DtoLicenciamiento2? Licenciamiento
    {
        get => _licenciamiento;
        set
        {
            if (SetProperty(ref _licenciamiento, value))
                GuardarObjeto(PrefsKeys.Licenciamiento, value);
        }
    }

    // ── Tarjetas ───────────────────────────────────────────────────────────────
    private List<TarjetaModel>? _tarjetas;

    /// <summary>
    /// Tarjetas del usuario cargadas desde SecureStorage. No persiste en Preferences.
    /// </summary>
    public List<TarjetaModel>? Tarjetas
    {
        get => _tarjetas;
        set => SetProperty(ref _tarjetas, value);
    }

    // ── MisUsuarios ────────────────────────────────────────────────────────────
    private List<Contabee.Api.Identidad.CuentaUsuario>? _misUsuarios;

    /// <summary>
    /// Usuarios vinculados a la cuenta fiscal actual. No persiste en Preferences.
    /// </summary>
    public List<Contabee.Api.Identidad.CuentaUsuario>? MisUsuarios
    {
        get => _misUsuarios;
        set
        {
            if (SetProperty(ref _misUsuarios, value))
                GuardarObjeto(PrefsKeys.MisUsuarios, value);
        }
    }

    // ── CapturasLote ───────────────────────────────────────────────────────────
    private List<CapturaLote>? _capturasLote;

    /// <summary>
    /// Lote de capturas (fotos de tickets) pendiente de envío. Persiste entre sesiones.
    /// </summary>
    public List<CapturaLote>? CapturasLote
    {
        get => _capturasLote;
        set
        {
            if (SetProperty(ref _capturasLote, value))
                GuardarObjeto(PrefsKeys.CapturasLote, value);
        }
    }
    
    // ── Logs ───────────────────────────────────────────────────────────────────
    private ObservableCollection<LogEntrada> _logs = [];

    /// <summary>
    /// Registros del modo desarrollador. No persiste entre sesiones.
    /// </summary>
    public ObservableCollection<LogEntrada> Logs
    {
        get => _logs;
        set => SetProperty(ref _logs, value);
    }

    // ── ModoSimple ─────────────────────────────────────────────────────────────
    private bool _modoSimple;

    /// <summary>
    /// Para quien solo toma y envía tickets: la barra muestra solo Inicio y Facturación
    /// (oculta Reembolsos, Comprobaciones y Equipo). Arranca en true al registrarse desde la
    /// app; MainTabbedPage lo apaga solo cuando aparece algo que lo requiere. Persiste.
    /// </summary>
    public bool ModoSimple
    {
        get => _modoSimple;
        set
        {
            if (SetProperty(ref _modoSimple, value))
                Preferences.Set(PrefsKeys.ModoSimple, value);
        }
    }

    // ── CuponesVersion ────────────────────────────────────────────────────────
    private int _cuponesVersion;

    /// <summary>
    /// Se incrementa cada vez que el usuario aplica un cupón. No persiste entre sesiones.
    /// Permite que el DashboardViewModel reaccione sin depender de OnAppearing.
    /// </summary>
    public int CuponesVersion
    {
        get => _cuponesVersion;
        set => SetProperty(ref _cuponesVersion, value);
    }

    // ── EsDev ──────────────────────────────────────────────────────────────────
    private bool _esDev;

    /// <summary>
    /// Indica si el modo desarrollador está activo.
    /// ServicioModoDeveloper valida su vigencia al arrancar, reanudar y completar el login.
    /// </summary>
    public bool EsDev
    {
        get => _esDev;
        set
        {
            if (SetProperty(ref _esDev, value))
                Preferences.Set(PrefsKeys.EsDev, value);
        }
    }

    // ── EsLoginLess ────────────────────────────────────────────────────────────
    private bool _esLoginLess;

    /// <summary>
    /// Indica que la sesión activa corresponde a una cuenta LoginLess.
    /// Se establece al completar el flujo de vinculación sin cuenta. No persiste entre sesiones.
    /// </summary>
    public bool EsLoginLess
    {
        get => _esLoginLess;
        set => SetProperty(ref _esLoginLess, value);
    }

    // ── ModoOffline ────────────────────────────────────────────────────────────
    private bool _modoOffline;

    /// <summary>
    /// Indica que la app opera sin conexión a internet.
    /// Se activa automáticamente al perder conectividad y se desactiva al recuperarla.
    /// No persiste entre sesiones.
    /// </summary>
    public bool ModoOffline
    {
        get => _modoOffline;
        set => SetProperty(ref _modoOffline, value);
    }

    // ── ServicioNoDisponible ───────────────────────────────────────────────────
    private bool _servicioNoDisponible;

    /// <summary>
    /// Indica que hay internet pero el backend de ContaBee no está respondiendo
    /// (5xx, timeout, gateway caído). Es un estado distinto de <see cref="ModoOffline"/>:
    /// ahí el problema es del dispositivo y solo cabe esperar; aquí el problema es del
    /// servidor y sí tiene sentido ofrecer "Reintentar".
    /// Lo maneja AuthHandler junto con InterruptorApi. No persiste entre sesiones.
    /// </summary>
    public bool ServicioNoDisponible
    {
        get => _servicioNoDisponible;
        set => SetProperty(ref _servicioNoDisponible, value);
    }
}
