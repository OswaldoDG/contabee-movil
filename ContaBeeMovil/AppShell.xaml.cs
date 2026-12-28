using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using StatusBar = CommunityToolkit.Maui.Core.Platform.StatusBar;
using ContaBeeMovil.Pages.AcercaDe;
using ContaBeeMovil.Pages.Confirmar;
using ContaBeeMovil.Pages.Captura;
using ContaBeeMovil.Pages.Perfil;
using ContaBeeMovil.Pages.Registro;
using ContaBeeMovil.Pages.Devoluciones;
using ContaBeeMovil.Pages.Comprobaciones;
using ContaBeeMovil.Pages.Equipo;
using ContaBeeMovil.Pages.Sugerencias;
using ContaBeeMovil.Pages.Invitar;
using ContaBeeMovil.Pages.Tienda;
using ContaBeeMovil.Services;
using ContaBeeMovil.Services.Device;
using ContaBeeMovil.Views;
using Font = Microsoft.Maui.Font;
using ContaBee.Pages.Cupones;
using ContaBeeMovil.Pages.Dev;
using ContaBeeMovil.Pages.VisorPdf;

namespace ContaBeeMovil
{
    public partial class AppShell : Shell
    {
        private readonly IServicioSesion _servicioSesion;
        private readonly IServicioAlerta _servicioAlerta;

        public AppShell(IServicioSesion servicioSesion, IServicioAlerta servicioAlerta)
        {
            // ANTES de InitializeComponent para que DynamicResource
            // tenga el valor correcto desde el primer frame
            var isDarkInicial = Application.Current!.RequestedTheme == AppTheme.Dark;
            Application.Current.Resources["CurrentShellBarColor"] =
                isDarkInicial ? Color.FromArgb("#3a3a3a") : Color.FromArgb("#fefdfc");

            InitializeComponent();

            _servicioSesion = servicioSesion;
            _servicioAlerta = servicioAlerta;

            var currentTheme = Application.Current!.RequestedTheme;
            ThemeSwitch.IsToggled = currentTheme == AppTheme.Dark;
            RegisterRoutes();
            _ = CargarNombreUsuarioAsync();
            _ = servicioSesion.GetTarjetasAsync();
            _ = RestaurarEsLoginLessAsync();

            AppState.Instance.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(AppState.Perfil))
                    MainThread.BeginInvokeOnMainThread(ActualizarNombreLabel);
                else if (e.PropertyName == nameof(AppState.EsLoginLess) ||
                         e.PropertyName == nameof(AppState.CuentaFiscalActual))
                    MainThread.BeginInvokeOnMainThread(ActualizarVisibilidadLoginLess);
                else if (e.PropertyName == nameof(AppState.ModoOffline) ||
                         e.PropertyName == nameof(AppState.ServicioNoDisponible))
                    MainThread.BeginInvokeOnMainThread(ActualizarVisibilidadOffline);
            };

            ActualizarVisibilidadLoginLess();
            ActualizarVisibilidadOffline();

            Navigated += (_, _) => AplicarEstiloIconosConDelay();
            Loaded += (_, _) => AplicarEstiloIconosConDelay();

            this.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(FlyoutIsPresented))
                    AplicarEstiloIconosConDelay();
            };

            Application.Current.RequestedThemeChanged += (_, e) =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    var isDark = e.RequestedTheme == AppTheme.Dark;

                    // Actualizar DynamicResource → Shell detecta el cambio
                    // → llama SetAppearance automáticamente con el color nuevo
                    Application.Current!.Resources["CurrentShellBarColor"] =
                        isDark ? Color.FromArgb("#3a3a3a") : Color.FromArgb("#fefdfc");

                    ActualizarEstiloIconos();
                    ThemeSwitch.IsToggled = isDark;   // pudo cambiar desde los ajustes del sistema
                });
            };
        }

        private static void AplicarEstiloIconosConDelay()
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                ActualizarEstiloIconos();
                await Task.Delay(50);
                ActualizarEstiloIconos();
            });
        }

        internal static Color ObtenerColorStatusBar()
        {
            // AppBarPrimary (Colors.xaml): Light="#fefdfc"  Dark="#3a3a3a"
            return Application.Current!.RequestedTheme == AppTheme.Dark
                ? Color.FromArgb("#3a3a3a")
                : Color.FromArgb("#fefdfc");
        }

        private static void ActualizarEstiloIconos()
        {
#if ANDROID
            CustomToolbarAppearanceTracker.AplicarColorStatusBar(ObtenerColorStatusBar());
#elif IOS
            if (!OperatingSystem.IsIOSVersionAtLeast(13))
                return;
            var color = ObtenerColorStatusBar();
            var isDark = Application.Current!.RequestedTheme == AppTheme.Dark;
            StatusBar.SetColor(color);
            StatusBar.SetStyle(isDark ? StatusBarStyle.LightContent : StatusBarStyle.DarkContent);
#endif
        }

        // ── Snackbar / Toast helpers ──────────────────────────────────────

        public static async Task DisplaySnackbarAsync(string message)
        {
            CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();

            var snackbarOptions = new SnackbarOptions
            {
                BackgroundColor = Color.FromArgb("#FF3300"),
                TextColor = Colors.White,
                ActionButtonTextColor = Colors.Yellow,
                CornerRadius = new CornerRadius(0),
                Font = Font.SystemFontOfSize(18),
                ActionButtonFont = Font.SystemFontOfSize(14)
            };

            var snackbar = Snackbar.Make(message, visualOptions: snackbarOptions);
            await snackbar.Show(cancellationTokenSource.Token);
        }

        public static async Task DisplayToastAsync(string message)
        {
            if (OperatingSystem.IsWindows())
                return;

            var toast = Toast.Make(message, textSize: 18);
            var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await toast.Show(cts.Token);
        }

        // ── Header: nombre de usuario ─────────────────────────────────────

        private async Task RestaurarEsLoginLessAsync()
        {
            var token = await _servicioSesion.LeeTokenLoginLessAsync();
            AppState.Instance.EsLoginLess = !string.IsNullOrEmpty(token);
        }

        private async Task CargarNombreUsuarioAsync()
        {
            _emailUsuario = AppState.Instance.Perfil?.DisplayName;
            ActualizarNombreLabel();
        }

        private string? _emailUsuario;

        // Sin red o con el backend caído, estas acciones no pueden completarse: da lo mismo
        // por qué falta el servicio, el resultado para el usuario es el mismo.
        private static bool ServicioDegradado =>
            AppState.Instance.ModoOffline || AppState.Instance.ServicioNoDisponible;

        private void ActualizarVisibilidadLoginLess()
        {
            var esLoginLess = AppState.Instance.EsLoginLess;
            ActualizarVisibilidadTienda();
            BtnCerrarSesion.IsVisible = !esLoginLess;
        }

        private void ActualizarVisibilidadTienda() =>
            TiendaCard.IsVisible = !AppState.Instance.EsLoginLess && !ServicioDegradado &&
                                   AppState.Instance.PuedeComprarCreditos;

        private void ActualizarVisibilidadOffline()
        {
            var degradado = ServicioDegradado;
            ActualizarVisibilidadTienda();
            CuponesCard.IsVisible = !degradado;
            VincularmeCard.IsVisible = !degradado;
            BuzonItem.IsVisible = !degradado;
            InvitarItem.IsVisible = !degradado;
        }

        private void ActualizarNombreLabel()
        {
            var nombre = AppState.Instance.Perfil?.DisplayName;
            if (string.IsNullOrWhiteSpace(nombre))
                nombre = _emailUsuario;

            if (!string.IsNullOrEmpty(nombre) && nombre.Contains('@'))
                nombre = nombre[..nombre.IndexOf('@')];

            if (!string.IsNullOrEmpty(nombre))
                LabelNombreUsuario.Text = nombre;
        }

        // ── Toggle de tema ────────────────────────────────────────────────

        private async void OnThemeSwitchToggled(object? sender, ToggledEventArgs e)
        {
            // El interruptor también se mueve por código para reflejar el tema actual: eso no es
            // una elección del usuario y no debe guardarse.
            if (e.Value == (Application.Current!.RequestedTheme == AppTheme.Dark)) return;

            FlyoutIsPresented = false;
#if ANDROID
            // Repintar la app mientras el menú se cierra traba la animación.
            await Task.Delay(300);
            if (ThemeSwitch.IsToggled != e.Value) return;   // lo regresó antes de aplicarse
#else
            await Task.CompletedTask;
#endif
            var tema = e.Value ? AppTheme.Dark : AppTheme.Light;
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            Application.Current.UserAppTheme = tema;
            Preferences.Default.Set(App.ClaveTema, (int)tema);
            App.Services.GetRequiredService<Services.Dev.IServicioLogs>().Info($"[Tema] {tema} aplicado en {reloj.ElapsedMilliseconds} ms");
        }

        // ── Cerrar sesión ─────────────────────────────────────────────────

        private async void OnCerrarSesionClicked(object? sender, EventArgs e)
        {
            bool confirmar = await _servicioAlerta.MostrarAsync(
                titulo: "Cerrar sesión",
                mensaje: "¿Estás seguro que deseas cerrar sesión?",
                cancelarText: "No",
                confirmarText: "Sí");

            if (!confirmar) return;
            await _servicioSesion.CerrarSesionAsync();
        }

        // ── Navegación ────────────────────────────────────────────────────

        private async void OnVincularmeClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            var enSesion = !AppState.Instance.EsLoginLess;
            await Shell.Current.GoToAsync($"{nameof(SolicitudTokenPage)}?enSesion={enSesion}");
        }

        private async void OnTiendaClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await Shell.Current.GoToAsync(nameof(TiendaPage));
        }

        private async void OnTarjetasClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await Shell.Current.GoToAsync(nameof(TarjetasPage));
        }

        private async void OnRFCsClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await Shell.Current.GoToAsync(nameof(RFCsPage));
        }

        private async void OnContrasenaClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await Shell.Current.GoToAsync(nameof(CambiarContrasenaPage));
        }

        private async void OnCuponesClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await Shell.Current.GoToAsync(nameof(PaginaCupones));
        }

        private async void OnConfiguracionClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await Shell.Current.GoToAsync(nameof(MiCuentaPage));
        }

        private async void OnDiagnosticoClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await _servicioAlerta.MostrarAsync("Diagnostico", "Próximamente",
                verBotonCancelar: false, confirmarText: "OK");
        }

        private async void OnBuzonClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await Shell.Current.GoToAsync(nameof(SugerenciasPage));
        }

        private async void OnAcercaDeClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await Shell.Current.GoToAsync(nameof(AcercaDePage));
        }

        private async void OnInvitarClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            await Shell.Current.GoToAsync(nameof(InvitarPage));
        }

        private async void OnCompartirClicked(object? sender, EventArgs e)
        {
            FlyoutIsPresented = false;
            var url = DeviceInfo.Platform == DevicePlatform.iOS
                ? "https://apps.apple.com/mx/app/contabee/id6761437536"
                : "https://contabee.mx";
            await Share.Default.RequestAsync(new ShareTextRequest
            {
                Title = "Compartir ContaBee",
                Text = $"Descarga ContaBee: {url}"
            });
        }

        // ── Registro de rutas ─────────────────────────────────────────────

        void RegisterRoutes()
        {
            Routing.RegisterRoute("cuenta/confirmar", typeof(ConfirmarCuentaPage));
            Routing.RegisterRoute(nameof(PaginaRegistro), typeof(PaginaRegistro));
            Routing.RegisterRoute(nameof(VincularPage), typeof(VincularPage));
            Routing.RegisterRoute(nameof(SolicitudTokenPage), typeof(SolicitudTokenPage));
            Routing.RegisterRoute(nameof(TiendaPage), typeof(TiendaPage));
            Routing.RegisterRoute(nameof(VincularCuentaPage), typeof(VincularCuentaPage));
            Routing.RegisterRoute(nameof(TarjetasPage), typeof(TarjetasPage));
            Routing.RegisterRoute(nameof(RFCsPage), typeof(RFCsPage));
            Routing.RegisterRoute(nameof(RegistrarRFCsPage), typeof(RegistrarRFCsPage));
            Routing.RegisterRoute(nameof(ResumenLicenciaRFCPage), typeof(ResumenLicenciaRFCPage));
            Routing.RegisterRoute(nameof(CambiarContrasenaPage), typeof(CambiarContrasenaPage));
            Routing.RegisterRoute(nameof(MiCuentaPage), typeof(MiCuentaPage));
            Routing.RegisterRoute(nameof(EliminarCuentaPage), typeof(EliminarCuentaPage));
            Routing.RegisterRoute(nameof(SugerenciasPage), typeof(SugerenciasPage));
            Routing.RegisterRoute(nameof(PaginaCaptura), typeof(PaginaCaptura));
            Routing.RegisterRoute(nameof(DetalleDevolucionPage), typeof(DetalleDevolucionPage));
            Routing.RegisterRoute(nameof(DetalleComprobacionPage), typeof(DetalleComprobacionPage));
            Routing.RegisterRoute(nameof(VisorImagenPage), typeof(VisorImagenPage));
            Routing.RegisterRoute(nameof(PaginaVisorPdfPropio), typeof(PaginaVisorPdfPropio));
            Routing.RegisterRoute(nameof(LogsPage), typeof(LogsPage));
            Routing.RegisterRoute(nameof(PaginaCupones), typeof(PaginaCupones));
            Routing.RegisterRoute(nameof(AcercaDePage), typeof(AcercaDePage));
            Routing.RegisterRoute(nameof(InvitarPage), typeof(InvitarPage));
        }
    }
}
