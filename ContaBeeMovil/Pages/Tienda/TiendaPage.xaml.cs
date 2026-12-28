using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;
using Contabee.Api.abstractions;
using Contabee.Api.Ecommerce;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Device;
using ContaBeeMovil.Services.IAP;
using ContaBeeMovil.Services.Notifications;
using ContaBeeMovil.Views;
using Plugin.InAppBilling;

namespace ContaBeeMovil.Pages.Tienda;

public partial class TiendaPage : ContentPage
{
    private readonly IServicioEcommerce _servicioEcommerce;
    private readonly IServicioIAP _servicioIAP;
    private readonly IServicioSesion _servicioSesion;
    private readonly IServicioAlerta _servicioAlerta;
    private readonly IServicioToast _toast;
    private readonly IServicioLogs _logs;
    private readonly IServicioReconciliacionIAP _reconciliador;

    private static readonly PopupOptions _popupOpts = new()
    {
        PageOverlayColor = Color.FromArgb("#66000000"),
        CanBeDismissedByTappingOutsideOfPopup = false,
    };

    private bool _cargado;

    // La página es Transient: sin esto cada apertura de la Tienda volvía a pedir el catálogo,
    // que casi no cambia. Vigencia corta porque de aquí sale el precio que se registra en la
    // compra; los productos y precios que se muestran los da la tienda (IAP) en cada apertura.
    private static List<DtoCategoriasProducto>? _catalogoCache;
    private static DateTime _catalogoCacheHora = DateTime.MinValue;
    private static readonly TimeSpan _vigenciaCatalogo = TimeSpan.FromHours(1);
    private bool _comprando;   // guard de reentrada: evita que un doble-tap dispare dos compras

    // El catálogo publica un precio Público POR pasarela (Interbancario/MercadoPago/Apple/Google),
    // con importes distintos. Hay que tomar el de la pasarela con la que se cobra en esta plataforma:
    // tomar el primero devuelve el de Interbancario y registra un monto menor al que cobró la tienda.
#if IOS || MACCATALYST
    private const PasarelaPago PasarelaPlataforma = PasarelaPago.Apple;
#elif ANDROID
    private const PasarelaPago PasarelaPlataforma = PasarelaPago.Google;
#else
    private const PasarelaPago PasarelaPlataforma = PasarelaPago.Interbancario;
#endif

    private View? _loadingOverlay;
    private CollectionView? _listaProductos;
    private FlexLayout? _tabsCategorias;
    private VerticalStackLayout? _estadoVacio;
    private VerticalStackLayout? _debugCompraDirecta;
    private Label? _descripcionCategoria;

    private static readonly Dictionary<string, string> DescripcionesCategoria = new()
    {
        ["CREDITOS_CAPTURA"]      = "Captura tu ticket y ContaBee genera la factura automáticamente.",
        ["CREDITOS_COLABORACION"] = "Úsalos para crear comprobaciones y reembolsos.",
        ["CREDITOS_AUTOSERVICIO"] = "Captura tu ticket y genera tu factura tú mismo, desde nuestra app de escritorio.",
    };

    private List<DtoProducto> _todosLosProductos = [];
    private List<CategoriaTabModel> _categorias = [];
    private CategoriaTabModel? _categoriaActiva;

    private static readonly (string Clave, string Nombre)[] CategoriasConfig =
    [
        ("CREDITOS_CAPTURA",       "Captura"),
        ("CREDITOS_COLABORACION",  "Colaboración"),
        ("CREDITOS_AUTOSERVICIO",  "Autoservicio"),
        ("REGALOS",                "Regalos"),
    ];

    public TiendaPage(IServicioEcommerce servicioEcommerce, IServicioIAP servicioIAP, IServicioSesion servicioSesion, IServicioAlerta servicioAlerta, IServicioToast toast, IServicioLogs logs, IServicioReconciliacionIAP reconciliador)
    {
        InitializeComponent();
        _servicioEcommerce = servicioEcommerce;
        _servicioIAP       = servicioIAP;
        _servicioSesion    = servicioSesion;
        _servicioAlerta    = servicioAlerta;
        _toast             = toast;
        _logs              = logs;
        _reconciliador     = reconciliador;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        _loadingOverlay     = this.FindByName<View>("LoadingOverlay");
        _listaProductos     = this.FindByName<CollectionView>("ListaProductos");
        _tabsCategorias     = this.FindByName<FlexLayout>("TabsCategorias");
        _estadoVacio        = this.FindByName<VerticalStackLayout>("EstadoVacio");
        _debugCompraDirecta = this.FindByName<VerticalStackLayout>("DebugCompraDirecta");
        _descripcionCategoria = this.FindByName<Label>("DescripcionCategoria");

        if (_debugCompraDirecta is not null)
#if DEBUG
            _debugCompraDirecta.IsVisible = AppState.Instance.EsDev;
#else
            _debugCompraDirecta.IsVisible = false;   // el panel de compra directa nunca aparece en Release
#endif

        if (_cargado) return;
        _cargado = true;

        _logs.Log("Tienda: página abierta");
        await CargarProductosAsync();
        // La red de seguridad (cola local + restore de compras no consumidas) vive ahora en
        // IServicioReconciliacionIAP, que también corre en el arranque y al reanudar la app.
        await _reconciliador.ReconciliarAsync();
    }

    // ── Carga del catálogo ────────────────────────────────────────────────────

    private static string ClaveCatalogoGuardado => CacheConsultas.Clave(CacheConsultas.Tienda, Guid.Empty, "catalogo");

    // Consulta del catálogo al servidor en esta apertura. La compra la espera: el precio que se
    // registra sale de aquí, así que nunca se compra con el catálogo guardado en disco.
    private Task<bool>? _refrescoCatalogo;

    private async Task CargarProductosAsync()
    {
        _logs.Log("Tienda: iniciando carga de catálogo");

        bool fresco = _catalogoCache is not null && DateTime.UtcNow - _catalogoCacheHora <= _vigenciaCatalogo;
        var catalogo = _catalogoCache;
        if (fresco)
        {
            _logs.Log("Tienda: catálogo desde caché en memoria");
            _refrescoCatalogo = Task.FromResult(true);
        }
        else
        {
            // Arranque en frío: se muestra lo guardado en disco mientras ecommerce despierta.
            _refrescoCatalogo = RefrescarCatalogoAsync();
            catalogo = CacheConsultas.Leer<List<DtoCategoriasProducto>>(ClaveCatalogoGuardado)?.Datos;
            if (catalogo is not null)
                _logs.Log("Tienda: catálogo guardado mientras llega el del servidor");
        }

        SetCargando(true);
        try
        {
            if (catalogo is null)
            {
                // Nada guardado: se espera al servidor como siempre.
                if (!await _refrescoCatalogo)
                {
                    await _servicioAlerta.MostrarAsync("Error", "No se pudo obtener el catálogo.", verBotonCancelar: false, confirmarText: "Aceptar");
                    ActualizarUI();
                    return;
                }
                catalogo = _catalogoCache!;
            }

            // No se repinta cuando llega el del servidor: pintar consulta a la tienda (billing),
            // que no admite llamadas simultáneas, y podría cruzarse con una compra. Los precios
            // mostrados los da la tienda; la compra usa el catálogo fresco (AsegurarCatalogoFrescoAsync).
            await PintarCatalogoAsync(catalogo);
        }
        finally
        {
            SetCargando(false);
        }
    }

    private async Task<bool> RefrescarCatalogoAsync()
    {
        try
        {
            var resultado = await _servicioEcommerce.GetCatalogoProductos();
            if (!resultado.Ok || resultado.Payload is null)
            {
                _logs.Log($"Tienda: error al obtener catálogo — {resultado.Error?.Mensaje ?? "sin detalle"}");
                return false;
            }

            _catalogoCache = resultado.Payload;
            _catalogoCacheHora = DateTime.UtcNow;
            CacheConsultas.Guardar(ClaveCatalogoGuardado, resultado.Payload);
            return true;
        }
        catch (Exception ex)
        {
            _logs.Log($"Tienda: excepción al obtener catálogo — {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    private async Task PintarCatalogoAsync(List<DtoCategoriasProducto> catalogo)
    {
        // Inicializar las 4 categorías vacías
        _categorias = CategoriasConfig
            .Select((c, i) => new CategoriaTabModel
            {
                Clave          = c.Clave,
                Nombre         = c.Nombre,
                EsSeleccionada = i == 0,
            })
            .ToList();

        // ── Créditos por categoría (captura / colaboración / autoservicio) ──
        await CargarCategoriaCreditosAsync(catalogo, "CREDITOS",      "credcaptura", "CREDITOS_CAPTURA",      "Captura",      "captura");
        await CargarCategoriaCreditosAsync(catalogo, "CREDITOSCOLAB", "credcolab",   "CREDITOS_COLABORACION", "Colaboración", "colaboracion");
        await CargarCategoriaCreditosAsync(catalogo, "CREDITOSAUTO",  "credauto",    "CREDITOS_AUTOSERVICIO", "Autoservicio", "autoservicio");

        ActualizarUI();
    }

    /// <summary>
    /// Antes de cobrar: espera el catálogo del servidor (con el overlay) si aún no llega, y
    /// reintenta una vez si falló. Sin catálogo fresco no se compra.
    /// </summary>
    private async Task<bool> AsegurarCatalogoFrescoAsync()
    {
        if (_refrescoCatalogo is { IsCompletedSuccessfully: true, Result: true }) return true;

        SetCargando(true);
        try
        {
            if (_refrescoCatalogo is not null && await _refrescoCatalogo) return true;
            _refrescoCatalogo = RefrescarCatalogoAsync();
            if (await _refrescoCatalogo) return true;
        }
        finally
        {
            SetCargando(false);
        }

        await _servicioAlerta.MostrarAsync("Error", "No se pudo actualizar el catálogo. Intenta de nuevo.", verBotonCancelar: false, confirmarText: "Aceptar");
        return false;
    }

    /// <summary>Producto del catálogo del servidor (no del mostrado) por su id de tienda.</summary>
    private static DtoProducto? BuscarProductoEnCatalogoFresco(string iapId) =>
        _catalogoCache?
            .SelectMany(c => (c.Productos ?? []).Select(p => (Categoria: c, Producto: p)))
            .FirstOrDefault(x => string.Equals(iapId, $"contabee.{x.Categoria.Clave}.{x.Producto.Clave}", StringComparison.OrdinalIgnoreCase))
            .Producto;

    private async Task CargarCategoriaCreditosAsync(
        ICollection<DtoCategoriasProducto> catalogo,
        string backendClave, string propiedadFiltro, string tabClave, string nombreTipo, string imagenCategoria)
    {
        var categoria = catalogo.FirstOrDefault(c => c.Clave == backendClave);
        if (categoria?.Productos is null) return;

        var productos = categoria.Productos
            .Where(p => p.Propiedades.Any(x => x.Propiedad == propiedadFiltro && x.Valor == "true"))
            .Where(p => p.Precios.Any(pr => pr.Tipo == TipoPrecio.Publico && pr.Precio > 0))
            .OrderBy(p =>
            {
                var prop = p.Propiedades.FirstOrDefault(x => x.Propiedad == "unidadesproducto");
                return int.TryParse(prop?.Valor, out var u) ? u : 0;
            })
            .ToList();

        _todosLosProductos.AddRange(productos);
        _logs.Log($"Tienda: {productos.Count} productos {tabClave} encontrados");

        var iapIds = productos.Select(p => $"contabee.{backendClave.ToLower()}.{p.Clave.ToLower()}").ToArray();
        var productosStore = (await _servicioIAP.ObtenerProductosAsync(iapIds)).ToList();
        var disponibleEnTienda = productosStore.Count > 0;
        _logs.Log($"Tienda: store respondió {productosStore.Count} productos para {tabClave} — ids={string.Join(",", iapIds)} disponible={disponibleEnTienda}");

        List<ProductoIAPModel> modelos = disponibleEnTienda
            ? productosStore.Select(sp => new ProductoIAPModel
            {
                Clave              = sp.ProductId,
                Nombre             = sp.Name.Contains('(') ? sp.Name[..sp.Name.IndexOf('(')].Trim() : sp.Name,
                Unidades           = ObtenerUnidades(sp.ProductId),
                PrecioTexto        = sp.LocalizedPrice,
                PrecioValor        = sp.MicrosPrice / 1_000_000.0,
                DisponibleEnTienda = true,
                Imagen             = ImagenParaUnidades(ObtenerUnidades(sp.ProductId), imagenCategoria),
            })
            .OrderBy(m => m.PrecioValor)
            .ToList()
            : productos.Select(p =>
            {
                var precio   = p.Precios.FirstOrDefault(pr => pr.Tipo == TipoPrecio.Publico && pr.Pasarela == PasarelaPlataforma)
                            ?? p.Precios.First(pr => pr.Tipo == TipoPrecio.Publico);
                var unidades = p.Propiedades.FirstOrDefault(x => x.Propiedad == "unidadesproducto")?.Valor ?? "?";
                return new ProductoIAPModel
                {
                    Clave              = $"contabee.{backendClave.ToLower()}.{p.Clave.ToLower()}",
                    Nombre             = $"Paquete {unidades} Créditos {nombreTipo}",
                    Unidades           = unidades,
                    PrecioTexto        = $"${precio.Precio:N2} MXN",
                    PrecioValor        = precio.Precio,
                    DisponibleEnTienda = false,
                    Imagen             = ImagenParaUnidades(unidades, imagenCategoria),
                };
            })
            .OrderBy(m => m.PrecioValor)
            .ToList();

        _categorias.First(c => c.Clave == tabClave).Productos = modelos;
    }

    private void ActualizarUI()
    {
        _categoriaActiva = _categorias.FirstOrDefault(c => c.EsSeleccionada) ?? _categorias.FirstOrDefault();

        if (_tabsCategorias is not null)
            BindableLayout.SetItemsSource(_tabsCategorias, _categorias);

        if (_categoriaActiva is not null)
            MostrarCategoria(_categoriaActiva);
    }

    // ── Selección de tab ──────────────────────────────────────────────────────

    private void OnCategoriaSeleccionada(object sender, TappedEventArgs e)
    {
        if (e.Parameter is not CategoriaTabModel cat) return;

        foreach (var c in _categorias) c.EsSeleccionada = false;
        cat.EsSeleccionada = true;
        _categoriaActiva = cat;

        // INotifyPropertyChanged en CategoriaTabModel actualiza los triggers sin resetear el source

        MostrarCategoria(cat);
    }

    private void MostrarCategoria(CategoriaTabModel cat)
    {
        var tieneProductos = cat.Productos.Count > 0;

        if (_descripcionCategoria is not null)
        {
            DescripcionesCategoria.TryGetValue(cat.Clave, out var desc);
            _descripcionCategoria.Text      = desc ?? string.Empty;
            _descripcionCategoria.IsVisible = !string.IsNullOrEmpty(desc);
        }

        if (_listaProductos is not null)
        {
            _listaProductos.IsVisible   = tieneProductos;
            _listaProductos.ItemsSource = tieneProductos ? cat.Productos : null;
        }

        if (_estadoVacio is not null)
            _estadoVacio.IsVisible = !tieneProductos;
    }

    // ── Máquina de estados de compra ──────────────────────────────────────────

    private async Task<bool> ProcesarCompraAsync(InAppBillingPurchase compra, DtoProducto productoCatalogo, Guid cfid, double montoStore, bool silencioso = false)
    {
        _logs.Log($"Tienda: procesando compra" +
                  $" | Id={compra.Id}" +
                  $" | TransactionIdentifier={compra.TransactionIdentifier}" +
                  $" | OriginalTransactionIdentifier={compra.OriginalTransactionIdentifier}" +
                  $" | ProductId={compra.ProductId}" +
                  $" | State={compra.State}" +
                  $" | PurchaseToken={compra.PurchaseToken}" +
                  $" | IsAcknowledged={compra.IsAcknowledged}" +
                  $" | AutoRenewing={compra.AutoRenewing}" +
                  $" | TransactionDateUtc={compra.TransactionDateUtc}" +
                  $" | Payload={compra.Payload}" +
                  $" | Signature={compra.Signature}" +
                  $" | OriginalJson={compra.OriginalJson}");

        switch (compra.State)
        {
            case PurchaseState.Purchased:
                return await EnviarAlBackendYCompletarAsync(compra, productoCatalogo, cfid, montoStore, silencioso);

            case PurchaseState.Purchasing:
            case PurchaseState.Deferred:
                _logs.Log($"Tienda: compra pendiente — {compra.ProductId}");
                return false;

            case PurchaseState.Failed:
                _logs.Log($"Tienda: compra fallida — {compra.ProductId}");
                return false;

            default:
                _logs.Log($"Tienda: compra cancelada/desconocida — state={compra.State}");
                return false;
        }
    }

    private async Task<bool> EnviarAlBackendYCompletarAsync(InAppBillingPurchase compra, DtoProducto productoCatalogo, Guid cfid, double montoStore, bool silencioso)
    {
        var dispositivoId = await _servicioSesion.LeeIdDeDispositivo();

#if IOS || MACCATALYST
        // Lee el recibo de App Store; si falta (install limpia / sandbox) fuerza un refresh (C6).
        string? verificationData = await ReceiptApple.LeerBase64ConRefrescoAsync(_logs) ?? compra.OriginalJson;
        _logs.Log($"Tienda: receipt length={verificationData?.Length ?? 0}");
#elif ANDROID
        var verificationData = compra.PurchaseToken;
#else
        var verificationData = compra.TransactionIdentifier;
#endif

        var precioPublico = productoCatalogo.Precios.FirstOrDefault(p => p.Tipo == TipoPrecio.Publico && p.Pasarela == PasarelaPlataforma)
                         ?? productoCatalogo.Precios.FirstOrDefault(p => p.Tipo == TipoPrecio.Publico);
        var comprobante = new DtoComprobanteCompra
        {
            CuentaFiscalId   = cfid.ToString(),
            DispositivoId    = dispositivoId,
            PasarelaPago     = PasarelaPlataforma,
            PasarelaId       = verificationData,
            CompraId         = compra.TransactionIdentifier,
            ProductoTiendaId = compra.ProductId,
            MontoCompra      = montoStore, // cobro real reportado por la store (MicrosPrice); pendiente endurecer server-side (B7)
            Elementos        =
            [
                new DtoElementoCompra
                {
                    Id         = productoCatalogo.Id.ToString(),
                    ProductoId = productoCatalogo.Clave,
                    TipoPrecio = TipoPrecio.Publico,
                    Cantidad   = 1,
                    Periodo    = precioPublico?.PeriodoRenta ?? 1,
                }
            ],
        };

        _logs.Log($"Tienda: PAYLOAD verificar = {System.Text.Json.JsonSerializer.Serialize(comprobante)}");
        _logs.Log($"Tienda: verificando en backend — pasarela={PasarelaPlataforma} producto={compra.ProductId}");
        var verificado = await _servicioEcommerce.VerificarCompraIAP(cfid, comprobante);

        _logs.Log($"Tienda: verificación backend — verificado={verificado}");

        bool completado = false;
        if (verificado)
        {
            completado = await _servicioEcommerce.CompletarCompraIAP(cfid, comprobante);
            _logs.Log($"Tienda: completar backend — completado={completado}");
        }

        var creditosGanados = new List<CreditoGanado>();

        if (completado)
        {
            var consumido = await _servicioIAP.ConsumirCompraAsync(compra.ProductId, compra.PurchaseToken ?? compra.TransactionIdentifier);
            _logs.Log($"Tienda: compra consumida={consumido} — {compra.ProductId}");

            // Determinamos tipo y cantidad desde los metadatos del producto (sin llamar al servidor).
            // GetLicenciaAsync se llama después de la animación en MainTabbedPage para evitar el drop visual.
            var pid = compra.ProductId.ToLower();
            TipoCreditoResaltar? tipo = pid.Contains("creditoscolab") ? TipoCreditoResaltar.Colaboracion
                                      : pid.Contains("creditosauto")  ? TipoCreditoResaltar.Autoservicio
                                      : pid.Contains("creditos")      ? TipoCreditoResaltar.Captura
                                      : null;
            var unidadesStr = productoCatalogo.Propiedades
                .FirstOrDefault(x => x.Propiedad == "unidadesproducto")?.Valor ?? "0";
            if (tipo.HasValue && int.TryParse(unidadesStr, out var unidades) && unidades > 0)
                creditosGanados.Add(new CreditoGanado(tipo.Value, unidades));
        }
        else
        {
            _logs.Log($"Tienda: compra NO consumida — guardando localmente — verificado={verificado}");
            _reconciliador.GuardarPendiente(comprobante, compra.PurchaseToken ?? compra.TransactionIdentifier, productoCatalogo.Nombre);
        }

        if (!silencioso)
        {
            if (completado)
            {
                await _toast.MostrarAsync("¡Compra exitosa!", ToastIcono.Info, ToastPosicion.Bottom, 1000);
                DashboardPage.PendienteActualizar = true;   // recarga estadísticas del dashboard
                await Shell.Current.GoToAsync("..");        // vuelve de Tienda al MainTabbedPage
                if (creditosGanados.Count > 0)
                    MainTabbedPage.SolicitarResaltarCreditos(creditosGanados.ToArray());
            }
            else
            {
                await _servicioAlerta.MostrarAsync("Compra pendiente", "La compra se realizó pero no pudo verificarse de inmediato. Los créditos se acreditarán pronto.", verBotonCancelar: false, confirmarText: "Aceptar");
            }
        }

        return completado;
    }

    // ── Botón comprar ─────────────────────────────────────────────────────────

    private async void OnComprarClicked(object sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not ProductoIAPModel modelo)
            return;

        var cuenta = AppState.Instance.CuentaFiscalActual;
        if (cuenta is null)
        {
            _logs.Log("Tienda: intento de compra sin cuenta fiscal seleccionada");
            await _servicioAlerta.MostrarAsync("Sin cuenta fiscal", "Selecciona una cuenta fiscal antes de comprar.", verBotonCancelar: false, confirmarText: "Aceptar");
            return;
        }

        if (!AppState.Instance.PuedeComprarCreditos)
        {
            // El RFC puede cambiarse dentro de la Tienda: se valida antes de que la tienda cobre.
            await _servicioAlerta.MostrarAsync("No puedes comprar para este RFC", "Solo el titular del RFC puede comprar créditos. Pídele que los adquiera o selecciona un RFC tuyo.", verBotonCancelar: false, confirmarText: "Aceptar");
            return;
        }

        if (_comprando) return;
        if (!await AsegurarCatalogoFrescoAsync()) return;

        var productoCatalogo = BuscarProductoEnCatalogoFresco(modelo.Clave);
        if (productoCatalogo is null)
        {
            _logs.Log($"Tienda: producto no encontrado en catálogo — clave={modelo.Clave}");
            await _servicioAlerta.MostrarAsync("Error", "No se pudo identificar el producto. Intenta de nuevo.", verBotonCancelar: false, confirmarText: "Aceptar");
            return;
        }

        _logs.Log($"Tienda: iniciando compra — producto={modelo.Clave} cuenta={cuenta.CuentaFiscalId}");
        if (_comprando) return;
        _comprando = true;
        btn.IsEnabled = false;
        SetCargando(true);
        try
        {
            var resultado = await _servicioIAP.ComprarAsync(modelo.Clave, cuenta.CuentaFiscalId);
            switch (resultado.Estado)
            {
                case ResultadoCompra.Ok:
                    await ProcesarCompraAsync(resultado.Compra!, productoCatalogo, cuenta.CuentaFiscalId, modelo.PrecioValor, silencioso: false);
                    break;
                case ResultadoCompra.Pendiente:
                    _logs.Log($"Tienda: compra pendiente de aprobación — producto={modelo.Clave}");
                    await _toast.MostrarAsync("Tu compra quedó pendiente de aprobación.", ToastIcono.Info, ToastPosicion.Bottom, 1500);
                    break;
                case ResultadoCompra.SinConexion:
                    _logs.Log($"Tienda: sin conexión con la tienda — producto={modelo.Clave}");
                    await _toast.MostrarAsync("Sin conexión con la tienda. Intenta más tarde.", ToastIcono.Error, ToastPosicion.Bottom, 1500);
                    break;
                case ResultadoCompra.Cancelada:
                    _logs.Log($"Tienda: compra cancelada por el usuario — producto={modelo.Clave}");
                    await _toast.MostrarAsync("Compra cancelada", ToastIcono.Warning, ToastPosicion.Bottom, 1000);
                    break;
                default:
                    _logs.Log($"Tienda: error en compra — producto={modelo.Clave} detalle={resultado.Detalle}");
                    await _toast.MostrarAsync("La compra no se completó.", ToastIcono.Error, ToastPosicion.Bottom, 1000);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logs.Log($"Tienda: excepción en compra — {ex.GetType().Name}: {ex.Message}");
            await _toast.MostrarAsync("La compra no se completó.", ToastIcono.Error, ToastPosicion.Bottom, 1000);
        }
        finally
        {
            SetCargando(false);
            btn.IsEnabled = true;
            _comprando = false;
        }
    }

    // ── Compra directa (debug) ────────────────────────────────────────────────

    private async void OnCompraDirectaClicked(object sender, EventArgs e)
    {
        const string productoId = "contabee.creditos.captura15";

        var cuenta = AppState.Instance.CuentaFiscalActual;
        if (cuenta is null)
        {
            await _servicioAlerta.MostrarAsync("Sin cuenta fiscal", "Selecciona una cuenta fiscal antes de comprar.", verBotonCancelar: false, confirmarText: "Aceptar");
            return;
        }

        if (!AppState.Instance.PuedeComprarCreditos)
        {
            await _servicioAlerta.MostrarAsync("No puedes comprar para este RFC", "Solo el titular del RFC puede comprar créditos. Pídele que los adquiera o selecciona un RFC tuyo.", verBotonCancelar: false, confirmarText: "Aceptar");
            return;
        }

        _logs.Log($"Tienda: compra directa — iniciando IAP para {productoId}");
        if (_comprando) return;
        _comprando = true;
        var boton = sender as Button;
        if (boton is not null) boton.IsEnabled = false;
        SetCargando(true);
        try
        {
            var resultado = await _servicioIAP.ComprarAsync(productoId, cuenta.CuentaFiscalId);
            switch (resultado.Estado)
            {
                case ResultadoCompra.Ok:
                    await ProcesarCompraDirectaAsync(resultado.Compra!, cuenta.CuentaFiscalId);
                    break;
                case ResultadoCompra.Pendiente:
                    _logs.Log("Tienda: compra directa — pendiente de aprobación");
                    await _toast.MostrarAsync("Tu compra quedó pendiente de aprobación.", ToastIcono.Info, ToastPosicion.Bottom, 1500);
                    break;
                case ResultadoCompra.SinConexion:
                    _logs.Log("Tienda: compra directa — sin conexión con la tienda");
                    await _toast.MostrarAsync("Sin conexión con la tienda. Intenta más tarde.", ToastIcono.Error, ToastPosicion.Bottom, 1500);
                    break;
                case ResultadoCompra.Cancelada:
                    _logs.Log("Tienda: compra directa — cancelada por el usuario");
                    await _toast.MostrarAsync("Compra cancelada", ToastIcono.Warning, ToastPosicion.Bottom, 1000);
                    break;
                default:
                    _logs.Log($"Tienda: compra directa — error detalle={resultado.Detalle}");
                    await _toast.MostrarAsync("La compra no se completó.", ToastIcono.Error, ToastPosicion.Bottom, 1000);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logs.Log($"Tienda: compra directa — excepción {ex.GetType().Name}: {ex.Message}");
            await _toast.MostrarAsync("La compra no se completó.", ToastIcono.Error, ToastPosicion.Bottom, 1000);
        }
        finally
        {
            SetCargando(false);
            if (boton is not null) boton.IsEnabled = true;
            _comprando = false;
        }
    }

    private async Task ProcesarCompraDirectaAsync(InAppBillingPurchase compra, Guid cfid)
    {
        var dispositivoId = await _servicioSesion.LeeIdDeDispositivo();

#if IOS || MACCATALYST
        string? verificationData = null;
        try
        {
            var receiptUrl = Foundation.NSBundle.MainBundle.AppStoreReceiptUrl;
            var receiptData = receiptUrl != null ? Foundation.NSData.FromUrl(receiptUrl) : null;
            if (receiptData != null && receiptData.Length > 0)
                verificationData = receiptData.GetBase64EncodedString(Foundation.NSDataBase64EncodingOptions.None);
        }
        catch { }
        _logs.Log($"Tienda: receipt length={verificationData?.Length ?? 0}");
        if (string.IsNullOrEmpty(verificationData))
        {
            _logs.Log("Tienda: receipt no disponible — abortando verificación");
            await _servicioAlerta.MostrarAsync("Sin receipt", "No se pudo obtener el comprobante de Apple. Intenta desde TestFlight.", verBotonCancelar: false, confirmarText: "Aceptar");
            return;
        }
#elif ANDROID
        var verificationData = compra.PurchaseToken;
#else
        var verificationData = compra.TransactionIdentifier;
#endif

        var comprobante = new DtoComprobanteCompra
        {
            CuentaFiscalId   = cfid.ToString(),
            DispositivoId    = dispositivoId,
            PasarelaPago     = PasarelaPlataforma,
            PasarelaId       = verificationData,
            CompraId         = compra.TransactionIdentifier,
            ProductoTiendaId = compra.ProductId,
            MontoCompra      = 0,
            Elementos        =
            [
                new DtoElementoCompra
                {
                    Id         = "captura15",
                    ProductoId = "CAPTURA15",
                    TipoPrecio = TipoPrecio.Publico,
                    Cantidad   = 1,
                    Periodo    = 1,
                }
            ],
        };

        _logs.Log($"Tienda: compra directa — PAYLOAD verificar = {System.Text.Json.JsonSerializer.Serialize(comprobante)}");
        var verificado = await _servicioEcommerce.VerificarCompraIAP(cfid, comprobante);
        _logs.Log($"Tienda: compra directa — verificado={verificado}");

        bool completado = false;
        if (verificado)
        {
            completado = await _servicioEcommerce.CompletarCompraIAP(cfid, comprobante);
            _logs.Log($"Tienda: compra directa — completado={completado}");
        }

        if (completado)
        {
            var consumido = await _servicioIAP.ConsumirCompraAsync(compra.ProductId, compra.PurchaseToken ?? compra.TransactionIdentifier);
            _logs.Log($"Tienda: compra directa — consumida={consumido}");

            await _servicioSesion.GetLicenciaAsync();
            _logs.Log("Tienda: compra directa — licencia actualizada");
        }
        else
        {
            _logs.Log($"Tienda: compra directa NO consumida — guardando localmente — verificado={verificado}");
            _reconciliador.GuardarPendiente(comprobante, compra.PurchaseToken ?? compra.TransactionIdentifier, "captura15");
        }

        if (completado)
            await _servicioAlerta.MostrarAsync("¡Compra exitosa!", "Los créditos captura15 ya están disponibles.", verBotonCancelar: false, confirmarText: "Aceptar");
        else
            await _servicioAlerta.MostrarAsync("Compra pendiente", "La compra se realizó pero no pudo verificarse de inmediato. Los créditos se acreditarán pronto.", verBotonCancelar: false, confirmarText: "Aceptar");
    }

    private async void OnVerDetalleLicenciaClicked(object sender, EventArgs e)
    {
        await this.ShowPopupAsync(new ResumenLicenciaPopup(), _popupOpts, CancellationToken.None);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private DtoProducto? BuscarProductoEnCatalogo(string iapId) =>
        _todosLosProductos.FirstOrDefault(p =>
            iapId.EndsWith(p.Clave, StringComparison.OrdinalIgnoreCase));

    private static readonly Dictionary<string, HashSet<string>> _unidadesConImagen = new()
    {
        ["captura"]      = ["15", "30", "50", "100", "250", "500"],
        ["colaboracion"] = ["10", "50", "100", "250", "500"],
        ["autoservicio"] = ["15", "30", "50", "100", "250", "500"],
    };

    private static readonly Dictionary<string, string> _imagenFallback = new()
    {
        ["captura"]      = "captura15.jpeg",
        ["colaboracion"] = "colaboracion10.jpeg",
        ["autoservicio"] = "autoservicio15.jpeg",
    };

    private static string ImagenParaUnidades(string? unidades, string imagenCategoria)
    {
        if (!string.IsNullOrEmpty(unidades) &&
            _unidadesConImagen.TryGetValue(imagenCategoria, out var validos) &&
            validos.Contains(unidades))
            return $"{imagenCategoria}{unidades}.jpeg";
        return _imagenFallback.TryGetValue(imagenCategoria, out var fallback) ? fallback : "captura15.jpeg";
    }

    private string ObtenerUnidades(string iapId) =>
        BuscarProductoEnCatalogo(iapId)
            ?.Propiedades.FirstOrDefault(x => x.Propiedad == "unidadesproducto")?.Valor ?? "?";

    private void SetCargando(bool cargando)
    {
        if (_loadingOverlay is not null)
            _loadingOverlay.IsVisible = cargando;
    }
}
