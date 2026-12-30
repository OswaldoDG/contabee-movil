using System.Windows.Input;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using Contabee.Api.abstractions;
using Contabee.Api.Transcript;
using Contabee.Api;
using ContaBeeMovil.Config;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Pages.Devoluciones;
using ContaBeeMovil.Services;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Device;
using ContaBeeMovil.Views;

namespace ContaBeeMovil.Pages.Devoluciones;

public partial class PaginaDevoluciones : ContentPage
{
    internal static bool PendienteActualizarListado { get; set; }

    /// <summary>
    /// Un reembolso cambió (editado, eliminado, cambio de estado): recarga el listado al
    /// volver y descarta la caché para no mostrar primero el estado anterior.
    /// </summary>
    internal static void MarcarListadoModificado()
    {
        PendienteActualizarListado = true;
        CacheConsultas.Invalidar(CacheConsultas.Devoluciones);
    }

	private readonly IServicioTranscript _servicioTranscript;
	private readonly IServicioAlerta _servicioAlerta;
	private readonly IServicioSesion _servicioSesion;
	private readonly IServicioLogs _logs;
	private Busqueda? _ultimaBusqueda;
	private int _tamanoPaginaEfectivo = AppSettings.Consulta.TamanoPagina;
	private bool _abriendoPopup;

	// Página 1 de cada combinación de filtros se cachea para pintarla al instante.
	private sealed record PaginaCacheada(List<Devolucion> Elementos, long Total);

	// Una respuesta de un filtro/página/cuenta anterior se guarda en caché pero no se pinta.
	private int _versionBusqueda;

	private DateTime _ultimaConsulta; // UTC; MinValue si la última falló

	// La búsqueda por Id que se arma tras crear es de un solo uso: no se cachea.
	private bool _cachearBusqueda = true;

	private static readonly PopupOptions _popupOpts = new()
	{
		PageOverlayColor = Color.FromArgb("#66000000"),
		CanBeDismissedByTappingOutsideOfPopup = false,
	};

	private bool _estaCargando;
	public bool EstaCargando
	{
		get => _estaCargando;
		private set { _estaCargando = value; OnPropertyChanged(); }
	}

	private bool _mostrarOverlayCarga;
	public bool MostrarOverlayCarga
	{
		get => _mostrarOverlayCarga;
		private set { _mostrarOverlayCarga = value; OnPropertyChanged(); }
	}

	private string _textoOverlayCarga = "Cargando reembolsos...";
	public string TextoOverlayCarga
	{
		get => _textoOverlayCarga;
		private set { _textoOverlayCarga = value; OnPropertyChanged(); }
	}

	private IEnumerable<ItemConConsecutivo>? _elementos;
	public IEnumerable<ItemConConsecutivo>? Elementos
	{
		get => _elementos;
		private set { _elementos = value; OnPropertyChanged(); }
	}

    public record ItemConConsecutivo(int Consecutivo, Devolucion Datos, string CuentaFiscalRfc, string NombreCreador)
    {
        public string TextoCreador => !string.IsNullOrWhiteSpace(NombreCreador) ? NombreCreador : CuentaFiscalRfc;
        public string EstadoTexto => EstadoReembolso.Texto(Datos.Estado);
    }

	private long _totalEncontrados;
	public long TotalEncontrados
	{
		get => _totalEncontrados;
		private set { _totalEncontrados = value; OnPropertyChanged(); }
	}

	private int _paginaActual = 1;
	public int PaginaActual
	{
		get => _paginaActual;
		private set { _paginaActual = value; OnPropertyChanged(); }
	}

	private int _totalPaginas = 1;
	public int TotalPaginas
	{
		get => _totalPaginas;
		private set { _totalPaginas = value; OnPropertyChanged(); }
	}

	private bool _consultaEjecutada;
	public bool ConsultaEjecutada
	{
		get => _consultaEjecutada;
		private set { _consultaEjecutada = value; OnPropertyChanged(); }
	}

	public ICommand BuscarDevolucionesCommand { get; }
	public ICommand PaginaAnteriorCommand { get; }
	public ICommand PaginaSiguienteCommand { get; }
	public ICommand AbrirDetalleCommand { get; }

	public PaginaDevoluciones(
		IServicioTranscript servicioTranscript,
		IServicioAlerta servicioAlerta,
		IServicioSesion servicioSesion,
		IServicioLogs logs)
	{
		_servicioTranscript = servicioTranscript;
		_servicioAlerta = servicioAlerta;
		_servicioSesion = servicioSesion;
		_logs = logs;

		BuscarDevolucionesCommand = new Command<Busqueda>(async b => await OnBuscarDevoluciones(b));
		PaginaAnteriorCommand = new Command(async () => await EjecutarBusqueda(PaginaActual - 1));
		PaginaSiguienteCommand = new Command(async () => await EjecutarBusqueda(PaginaActual + 1));
		AbrirDetalleCommand = new Command<ItemConConsecutivo>(async item => await AbrirDetalleAsync(item));

      InitializeComponent();
		BindingContext = this;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();

		if (AppState.Instance.MisUsuarios is null || AppState.Instance.MisUsuarios.Count == 0)
			await _servicioSesion.GetMisUsuariosAsync();

		if (!ConsultaEjecutada)
		{
			_ = OnBuscarDevoluciones(PanelFiltros.BusquedaActual);
           return;
		}

		if (PendienteActualizarListado)
		{
			PendienteActualizarListado = false;
			_ = RecargarConUltimosFiltrosAsync();
		}
	}

	// Los usuarios van antes: sin su lista, el destinatario guardado se perdería.
	private async Task RestaurarFiltrosAsync()
	{
		if (AppState.Instance.MisUsuarios is null || AppState.Instance.MisUsuarios.Count == 0)
			await _servicioSesion.GetMisUsuariosAsync();
		PanelFiltros.RestaurarEstado();
	}

	private async Task RecargarConUltimosFiltrosAsync()
	{
		if (_ultimaBusqueda is null)
		{
			await RestaurarFiltrosAsync();
			await OnBuscarDevoluciones(PanelFiltros.BusquedaActual);
			return;
		}

		await EjecutarBusqueda(Math.Max(1, PaginaActual));
	}

	private async Task AbrirDetalleAsync(ItemConConsecutivo? item)
	{
		if (item is null) return;

		await Shell.Current.GoToAsync(nameof(DetalleDevolucionPage),
			new Dictionary<string, object>
			{
				["devolucionId"] = item.Datos.Id,
				["rfc"] = item.CuentaFiscalRfc,
				["devolucion"] = item.Datos   // el detalle se pinta al instante y luego se actualiza
			});
	}

	public void OnTabActivated()
	{
		if (!PendienteActualizarListado)
		{
			_ = ActualizarSiViejoAsync();
			return;
		}

		PendienteActualizarListado = false;
		_ = RecargarConUltimosFiltrosAsync();
	}

	/// <summary>
	/// Refresca en silencio la página que se está viendo si sus datos ya no son recientes: sin
	/// esqueleto ni alertas, y sin repintar si no hubo cambios. La llama <see cref="MainTabbedPage"/>
	/// al activar la pestaña y al reanudar la app.
	/// </summary>
	public async Task ActualizarSiViejoAsync()
	{
		if (!ConsultaEjecutada)
		{
			await PrecargarAsync();
			return;
		}

		if (EstaCargando || PendienteActualizarListado || AppState.Instance.ModoOffline) return;
		if (DateTime.UtcNow - _ultimaConsulta < CacheConsultas.Vigencia) return;

		await EjecutarBusqueda(PaginaActual, silenciosa: true);
	}

	/// <summary>
	/// Invalida los resultados cacheados (que pertenecen a la cuenta fiscal anterior)
	/// y deja la página marcada para recargar. La llama <see cref="MainTabbedPage"/>
	/// al detectar un cambio de cuenta fiscal activa.
	/// </summary>
	public void InvalidarConsulta()
	{
		_versionBusqueda++; // una respuesta en vuelo de la cuenta anterior ya no se pinta
		EstaCargando = false;
		_ultimaBusqueda = null;
		Elementos = null;
		TotalEncontrados = 0;
		PaginaActual = 1;
		TotalPaginas = 1;
		ConsultaEjecutada = false;
		PendienteActualizarListado = true;
	}

	private async Task OnBuscarDevoluciones(Busqueda busqueda)
	{
		if (AppState.Instance.ModoOffline) return;

		if (AppState.Instance.CuentaFiscalActual is null)
		{
			// Sin cuenta seleccionada: solo ofrecemos el selector si hay cuentas. En modo
			// limitado (0 cuentas) no hay nada que elegir → no abrimos un popup vacío.
			if (AppState.Instance.CuentasFiscales is { Count: > 0 })
				await this.ShowPopupAsync(new CuentaFiscalSelectorPopup());
			return;
		}

		_ultimaBusqueda = busqueda;
		_cachearBusqueda = true;
      _tamanoPaginaEfectivo = AppSettings.Consulta.TamanoPagina;
		await EjecutarBusqueda(1);
	}

	private async Task EjecutarBusqueda(int pagina, bool silenciosa = false)
	{
		if (_ultimaBusqueda is null) return;

		if (AppState.Instance.MisUsuarios is null || AppState.Instance.MisUsuarios.Count == 0)
			await _servicioSesion.GetMisUsuariosAsync();

		_ultimaBusqueda.Paginado = new Paginado
		{
			Pagina = pagina,
			TamanoPagina = AppSettings.Consulta.TamanoPagina
		};

		var filtrosTxt = _ultimaBusqueda.Filtros is null
			? "(sin filtros)"
			: string.Join(" | ", _ultimaBusqueda.Filtros.Select(f =>
				$"{f.Propiedad}:{f.Operador}=[{string.Join(",", f.Valores ?? [])}]"));

		var version = ++_versionBusqueda;
		bool esVigente() => version == _versionBusqueda;

		// Solo la página 1 de cada combinación de filtros: es la que se ve al entrar.
		var cfid = AppState.Instance.CuentaFiscalActual?.CuentaFiscalId;
		var clave = _cachearBusqueda && pagina == 1 && cfid is Guid id
			? CacheConsultas.Clave(CacheConsultas.Devoluciones, id, _ultimaBusqueda)
			: null;

		var cache = clave is null || silenciosa ? null : CacheConsultas.Leer<PaginaCacheada>(clave);
		_logs.Log($"[PaginaDevoluciones] Ejecutando búsqueda. Pagina={pagina}, Filtros={_ultimaBusqueda.Filtros?.Count ?? 0}, Orden={_ultimaBusqueda.OrdenarPropiedad}, Desc={_ultimaBusqueda.OrdernarDesc}, Payload={filtrosTxt}, caché={cache != null}");

		// El esqueleto sale siempre como respuesta al toque. Con caché solo dura PausaVisual
		// y el refresco sigue en silencio; sin caché dura lo que tarde el servidor.
		EstaCargando = !silenciosa;
		_ultimaConsulta = DateTime.UtcNow;
		var hayDatos = silenciosa || cache != null;
		var consulta = _servicioTranscript.BusquedaDevoluciones(_ultimaBusqueda);
		if (cache != null)
		{
			await Task.Delay(CacheConsultas.PausaVisual);
			if (esVigente())
			{
				AplicarResultado(cache.Datos.Elementos, cache.Datos.Total, pagina);
				EstaCargando = false;
			}
		}

		try
		{
			var resultado = await consulta;
			var elementosPagina = resultado.Elementos?.ToList() ?? [];

			if (clave != null)
				CacheConsultas.Guardar(clave, new PaginaCacheada(elementosPagina, resultado.Total));

			if (!esVigente()) return;
			if (hayDatos && resultado.Total == TotalEncontrados
				&& CacheConsultas.SonIguales(elementosPagina, Elementos?.Select(e => e.Datos))) return;
			AplicarResultado(elementosPagina, resultado.Total, pagina);
		}
		catch (ApiException ex)
		{
			_logs.Log($"[PaginaDevoluciones] ApiException Status={ex.StatusCode} Body={ex.Response} (datos en pantalla={hayDatos})");
			if (!esVigente()) return;
			_ultimaConsulta = DateTime.MinValue;

			// Asociación desactivada/eliminada (403): el CoordinadorSesion ya reconcilia la
			// sesión (recarga → modo limitado / cambia de cuenta) y avisa con toast. Aquí
			// solo dejamos el listado vacío; NO mostramos el error genérico.
			if (CodigosErrorApi.EsAsociacionInactiva((System.Net.HttpStatusCode)ex.StatusCode, ex.Response))
			{
				Elementos = [];
				TotalEncontrados = 0;
				ConsultaEjecutada = true;
				return;
			}

			// Con datos en pantalla no interrumpimos con una alerta: el usuario ya ve datos.
			if (hayDatos) return;
			await _servicioAlerta.MostrarAsync(
				"Error",
				!string.IsNullOrWhiteSpace(ex.Response)
					? ex.Response
					: "No se pudieron cargar los reembolsos. Intenta de nuevo.",
				verBotonCancelar: false,
				confirmarText: "OK");
		}
		catch (Exception ex)
		{
			_logs.Log($"[PaginaDevoluciones] {ex.GetType().Name}: {ex.Message} (datos en pantalla={hayDatos})");
			if (!esVigente()) return;
			_ultimaConsulta = DateTime.MinValue;
			if (hayDatos) return;
			await _servicioAlerta.MostrarAsync(
				"Error",
				"No se pudieron cargar los reembolsos. Intenta de nuevo.",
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

	private void AplicarResultado(List<Devolucion> elementosPagina, long total, int pagina)
	{
		if (pagina == 1 && elementosPagina.Count > 0)
			_tamanoPaginaEfectivo = elementosPagina.Count;

		var offset = (pagina - 1) * _tamanoPaginaEfectivo;
		Elementos = elementosPagina
			.Select((e, i) => new ItemConConsecutivo(offset + i + 1, e, ResolverRfcCuentaFiscal(e), ResolverNombreUsuario(e.UsuarioCreadorId)))
			.ToList();

		TotalEncontrados = total;
		PaginaActual = pagina;
		var divisorPaginas = Math.Max(1, _tamanoPaginaEfectivo);
		TotalPaginas = (int)Math.Ceiling((double)total / divisorPaginas);
		if (TotalPaginas < 1) TotalPaginas = 1;
		ConsultaEjecutada = true;
	}

	/// <summary>
	/// Carga en segundo plano la búsqueda con los filtros guardados, para que al abrir la
	/// pestaña ya haya datos (los pods de Azure tardan en despertar). La llama
	/// <see cref="MainTabbedPage"/>; no hace nada si ya hay consulta o una recarga pendiente.
	/// </summary>
	public async Task PrecargarAsync()
	{
		if (ConsultaEjecutada || EstaCargando || PendienteActualizarListado) return;
		if (AppState.Instance.ModoOffline || AppState.Instance.CuentaFiscalActual is null) return;

		_logs.Log("[PaginaDevoluciones] Precarga");
		await RestaurarFiltrosAsync();
		await OnBuscarDevoluciones(PanelFiltros.BusquedaActual);
	}

  private async void OnCrearDevolucionClicked(object sender, TappedEventArgs e)
	{
      if (_abriendoPopup) return;

		if (AppState.Instance.ModoOffline)
		{
			await _servicioAlerta.MostrarAsync("Sin conexión", "Esta función requiere internet.", verBotonCancelar: false, confirmarText: "Aceptar");
			return;
		}

		var puedeComprar = AppState.Instance.PuedeComprarCreditos;
		var comoAdquirir = puedeComprar ? "Adquiere más en la Tienda." : "Pide al titular del RFC que adquiera más.";
		var creditosColab = AppState.Instance.Licenciamiento?.CreditosColabDisponibles ?? 0;
		if (creditosColab <= 0)
		{
			var irATienda = await _servicioAlerta.MostrarAsync(
				"Sin créditos de colaboración",
				$"Necesitas créditos de colaboración para crear reembolsos. {comoAdquirir}",
				verBotonCancelar: puedeComprar,
				cancelarText: "Cerrar",
				confirmarText: puedeComprar ? "Ir a Tienda" : "Aceptar");
			if (irATienda && puedeComprar)
				await Shell.Current.GoToAsync("TiendaPage");
			return;
		}

		_abriendoPopup = true;

       try
		{
           var hostPage = ObtenerPaginaActivaParaPopup() ?? this;
			_logs.Log($"[PaginaDevoluciones-Crear] HostPage={hostPage.GetType().Name}");

			if (AppState.Instance.CuentaFiscalActual is null)
			{
                await hostPage.ShowPopupAsync(new CuentaFiscalSelectorPopup(), _popupOpts, CancellationToken.None);
				return;
			}

			string? descripcion = null;
          await hostPage.ShowPopupAsync(
            new CrearDevolucionPopup(result => descripcion = result),
				_popupOpts,
				CancellationToken.None);

            if (descripcion is null) return;

            var request = new CreaDevolucion
			{
				CuentaFiscalId = AppState.Instance.CuentaFiscalActual.CuentaFiscalId,
				Descripcion = descripcion
			};

            TextoOverlayCarga = "Creando reembolso...";
			MostrarOverlayCarga = true;
			var respuesta = await _servicioTranscript.CrearDevolucionAsync(request);
			if (!respuesta.Ok)
			{
                MostrarOverlayCarga = false;

				// Asociación desactivada/eliminada (403): el CoordinadorSesion reconcilia la
				// sesión y avisa con toast. Aquí solo salimos (NO mostramos "sin créditos").
				if (CodigosErrorApi.EsAsociacionInactiva(respuesta.Error?.HttpCode, respuesta.Error?.Mensaje))
					return;

				var sinCreditos = respuesta.Error?.HttpCode == System.Net.HttpStatusCode.PaymentRequired;
				var ofrecerTienda = sinCreditos && puedeComprar;
				var irATienda = await _servicioAlerta.MostrarAsync(
					sinCreditos ? "Sin créditos" : "Error",
					sinCreditos
						? $"No tienes créditos de colaboración suficientes. {comoAdquirir}"
						: respuesta.Error?.Mensaje ?? "No se pudo crear el reembolso.",
					verBotonCancelar: ofrecerTienda,
					cancelarText: "Cerrar",
					confirmarText: ofrecerTienda ? "Ir a Tienda" : "Aceptar");
				if (irATienda && ofrecerTienda)
					await Shell.Current.GoToAsync("TiendaPage");
				return;
			}

			await _servicioSesion.GetLicenciaAsync();
			CacheConsultas.Invalidar(CacheConsultas.Devoluciones);

            // Tras crear, mostrar únicamente la devolución recién creada
            // (no recargar el listado completo del periodo).
            if (respuesta.Payload is { } creada)
            {
                var busqueda = PanelFiltros.BusquedaActual;
                busqueda.Filtros = ConstruirFiltrosPorId(creada.Id);
                _ultimaBusqueda = busqueda;
                _cachearBusqueda = false; // búsqueda de un solo uso
            }
            else
            {
                PanelFiltros.SeleccionarPeriodoActual();
                _ultimaBusqueda = PanelFiltros.BusquedaActual;
                _cachearBusqueda = true;
            }

          MostrarOverlayCarga = false;
			await EjecutarBusqueda(1);
		}
        catch (Exception ex)
		{
			_logs.Log($"[PaginaDevoluciones-Crear] {ex.GetType().Name}: {ex.Message}");
			await _servicioAlerta.MostrarAsync(
				"Error",
				"No se pudo abrir o crear el reembolso.",
				verBotonCancelar: false,
				confirmarText: "OK");
		}
       finally
		{
         MostrarOverlayCarga = false;
			_abriendoPopup = false;
		}
	}

	private static List<Filtro> ConstruirFiltrosPorId(Guid id)
	{
		var filtros = new List<Filtro>();

		var cuentaFiscalId = AppState.Instance.CuentaFiscalActual?.CuentaFiscalId;
		if (cuentaFiscalId.HasValue)
		{
			filtros.Add(new Filtro
			{
				Propiedad = "CuentaFiscalId",
				Operador = Operador.Igual,
				Valores = [cuentaFiscalId.Value.ToString()]
			});
		}

		filtros.Add(new Filtro
		{
			Propiedad = "Id",
			Operador = Operador.Igual,
			Valores = [id.ToString()]
		});

		return filtros;
	}

	private static Page? ObtenerPaginaActivaParaPopup()
	{
		var page = Application.Current?.Windows.FirstOrDefault()?.Page;

		if (page is Shell shell)
			page = shell.CurrentPage;

		if (page is NavigationPage navigationPage)
			page = navigationPage.CurrentPage;

		if (page is TabbedPage tabbedPage)
			page = tabbedPage.CurrentPage;

		return page;
	}

	private static string ResolverNombreUsuario(Guid usuarioId)
	{
		if (usuarioId == Guid.Empty) return string.Empty;

		var usuario = AppState.Instance.MisUsuarios?
			.FirstOrDefault(u => u.Id == usuarioId);

		if (usuario is null) return string.Empty;

		var nombre = usuario.Nombre ?? usuario.UserName ?? usuario.Email;
		if (string.IsNullOrWhiteSpace(nombre)) return string.Empty;

		if (nombre.Contains('@'))
			nombre = nombre[..nombre.IndexOf('@')];

		return nombre;
	}

	private static string ResolverRfcCuentaFiscal(Devolucion devolucion)
	{
		var cuentaFiscalId = ObtenerCuentaFiscalIdComoTexto(devolucion);
		if (string.IsNullOrWhiteSpace(cuentaFiscalId))
			return "RFC no disponible";

		var cuenta = AppState.Instance.CuentasFiscales?
			.FirstOrDefault(c => c.CuentaFiscalId.ToString().Equals(cuentaFiscalId, StringComparison.OrdinalIgnoreCase));

		return string.IsNullOrWhiteSpace(cuenta?.Rfc) ? "RFC no disponible" : cuenta.Rfc;
	}

	private static string? ObtenerCuentaFiscalIdComoTexto(Devolucion devolucion)
	{
		var prop = devolucion.GetType().GetProperty("CuentaFiscalId");
		return prop?.GetValue(devolucion)?.ToString();
	}
}
