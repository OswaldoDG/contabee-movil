using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Contabee.Api.abstractions;
using ContaBeeMovil.Pages.AcercaDe;
using ContaBeeMovil.Pages.Equipo;
using ContaBeeMovil.Pages.Perfil;
using ContaBeeMovil.Pages.RecuperarPass;
using ContaBeeMovil.Pages.Registro;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Device;
using ContaBeeMovil.Services.Notifications;

namespace ContaBeeMovil.Pages.Login;

public class LoginViewModel : INotifyPropertyChanged
{
    private readonly IServicioIdentidad _servicioIdentidad;
    private readonly IServicioSesion _servicioSesion;
    private readonly IServicioToast _toast;
    private readonly IServicioModoDeveloper _modoDeveloper;
    private readonly IServicioLogs _logs;
    private string _email = string.Empty;
    private string _password = string.Empty;
    private bool _recordarme;
    private bool _estaCargando;
    private bool _emailRequerido;
    private bool _passwordRequerido;
    private bool _cuentaNoActivada;
    private string _emailNoActivado = string.Empty;

    public LoginViewModel(
        IServicioIdentidad servicioIdentidad,
        IServicioSesion servicioSesion,
        IServicioToast toast,
        IServicioModoDeveloper modoDeveloper,
        IServicioLogs logs)
    {
        _servicioIdentidad = servicioIdentidad;
        _servicioSesion = servicioSesion;
        _toast = toast;
        _modoDeveloper = modoDeveloper;
        _logs = logs;
        IngresarCommand = new Command(async () => await Ingresar(), () => !EstaCargando);
        VincularmeCommand = new Command(async () => await Vincularme());
        IrARegistroCommand = new Command(async () => await IrARegistro());
        RecuperarContrasenaCommand = new Command(async () => await RecuperarContrasena());
        MostrarInfoAppCommand = new Command(async () => await MostrarInfoApp());
        MostrarInfoCommand = new Command(async () => await MostrarInfo());

        _ = CargarCredencialesAsync();
    }

    private async Task CargarCredencialesAsync()
    {
        if (PaginaLogin.LimpiarAlNavegar) return;

        _recordarme = AppState.Instance.Recordarme;
        OnPropertyChanged(nameof(Recordarme));

        var email = await _servicioSesion.LeeEmailAsync();
        if (!string.IsNullOrEmpty(email))
        {
            _email = email;
            OnPropertyChanged(nameof(Email));
        }
    }

    #region Properties

    public string Email
    {
        get => _email;
        set
        {
            _email = value;
            OnPropertyChanged();
            // Escribir solo quita el aviso; lo pone "Ingresar", para no recibir al usuario en rojo.
            if (!string.IsNullOrWhiteSpace(value)) EmailRequerido = false;
            ActualizarBannerCuentaNoActivada();
        }
    }

    public string Password
    {
        get => _password;
        set
        {
            _password = value;
            OnPropertyChanged();
            if (!string.IsNullOrWhiteSpace(value)) PasswordRequerido = false;
        }
    }

    public bool Recordarme
    {
        get => _recordarme;
        set
        {
            _recordarme = value;
            OnPropertyChanged();
        }
    }

    public bool EmailRequerido
    {
        get => _emailRequerido;
        set { _emailRequerido = value; OnPropertyChanged(); }
    }

    public bool PasswordRequerido
    {
        get => _passwordRequerido;
        set { _passwordRequerido = value; OnPropertyChanged(); }
    }

    public bool CuentaNoActivada
    {
        get => _cuentaNoActivada;
        set { _cuentaNoActivada = value; OnPropertyChanged(); }
    }

    public string MensajeCuentaNoActivada =>
        $"La cuenta {_emailNoActivado} aún no está activada. Revisa tu correo electrónico (incluyendo spam) y sigue el enlace de activación.";

    /// <summary>
    /// Muestra el banner solo cuando el email capturado coincide con el que falló por falta de activación.
    /// </summary>
    private void ActualizarBannerCuentaNoActivada()
    {
        CuentaNoActivada =
            !string.IsNullOrEmpty(_emailNoActivado) &&
            string.Equals(_email?.Trim(), _emailNoActivado, StringComparison.OrdinalIgnoreCase);
    }

    public void LimpiarCampos()
    {
        _email = string.Empty;
        _password = string.Empty;
        _emailRequerido = false;
        _passwordRequerido = false;
        OnPropertyChanged(nameof(Email));
        OnPropertyChanged(nameof(Password));
        OnPropertyChanged(nameof(EmailRequerido));
        OnPropertyChanged(nameof(PasswordRequerido));
        ActualizarBannerCuentaNoActivada();
    }

    public bool EstaCargando
    {
        get => _estaCargando;
        set
        {
            _estaCargando = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FormHabilitado));
            ((Command)IngresarCommand).ChangeCanExecute();
        }
    }

    public bool FormHabilitado => !EstaCargando;

    #endregion

    #region Commands

    public ICommand IngresarCommand { get; }
    public ICommand VincularmeCommand { get; }
    public ICommand IrARegistroCommand { get; }
    public ICommand RecuperarContrasenaCommand { get; }
    public ICommand MostrarInfoAppCommand { get; }
    public ICommand MostrarInfoCommand { get; }

    #endregion

    #region Command Handlers

    private async Task Ingresar()
    {
        EmailRequerido = string.IsNullOrWhiteSpace(Email);
        PasswordRequerido = string.IsNullOrWhiteSpace(Password);

        if (EmailRequerido || PasswordRequerido)
            return;

        try
        {
            EstaCargando = true;
            _logs.Info($"[Login] Intento: {LogSanitizer.EnmascararEmail(Email)}");

            var dispositivoId = await _servicioSesion.LeeIdDeDispositivo();
            var resultado = await _servicioIdentidad.IniciarSesion(Email, Password, dispositivoId, Recordarme);

            if (!resultado.Ok || resultado.Payload == null)
            {
                var mensaje = "Ha ocurrido un error al iniciar sesión.";

                if (resultado.Error?.Codigo == "invalid_grant")
                {
                    var detalle = (resultado.Error?.Mensaje ?? string.Empty).Trim();
                    var cuentaNoConfirmada =
                        detalle.Equals("Account not confirmed.", StringComparison.OrdinalIgnoreCase) ||
                        detalle.Equals("The account is not confirmed.", StringComparison.OrdinalIgnoreCase) ||
                        detalle.Equals("Cuenta no confirmada.", StringComparison.OrdinalIgnoreCase);

                    mensaje = cuentaNoConfirmada
                        ? "No has activado tu cuenta. Revisa tu correo, incluida la carpeta de spam."
                        : "El correo o la contraseña son incorrectos.";

                    if (cuentaNoConfirmada)
                    {
                        _emailNoActivado = Email.Trim();
                        OnPropertyChanged(nameof(MensajeCuentaNoActivada));
                        ActualizarBannerCuentaNoActivada();
                    }
                }

                await _toast.MostrarAsync(mensaje, ToastIcono.Warning, ToastPosicion.Bottom);
                return;
            }

            _logs.Info($"[Login] OK expires_in={resultado.Payload.ExpiresIn}s");

            // Login exitoso: la cuenta ya está activada, ocultamos el banner.
            _emailNoActivado = string.Empty;
            CuentaNoActivada = false;

            await _servicioSesion.GuardaTokenAsync(
                resultado.Payload.AccessToken,
                resultado.Payload.RefreshToken);

            await _servicioSesion.GuardaExpiracionAsync(
                DateTime.Now.AddSeconds(resultado.Payload.ExpiresIn));

            await _servicioSesion.GuardaEmailAsync(Email);

            // Si el dispositivo tenía un token loginless previo (fue secundario), queda
            // obsoleto al iniciar sesión con una cuenta completa. Lo borramos ANTES de
            // PosLogin para no marcar erróneamente la sesión como EsLoginLess.
            if (!string.IsNullOrEmpty(await _servicioSesion.LeeTokenLoginLessAsync()))
                await _servicioSesion.LimpiaTokenLoginLessAsync();

            await _servicioSesion.PosLoginAsync();

            await _modoDeveloper.ValidarVigenciaAsync();

            var page = Application.Current?.Windows[0].Page as ContentPage;
            var formContainer = page?.FindByName<VerticalStackLayout>("FormContainer");
            var logoImage = page?.FindByName<Image>("LogoImage");

            if (formContainer != null)
            {
                var logoTask = logoImage?.ScaleToAsync(0.8, 200, Easing.CubicIn) ?? Task.CompletedTask;
                var slideTask = formContainer.TranslateToAsync(-page!.Width, 0, 400, Easing.CubicIn);
                var fadeTask = formContainer.FadeToAsync(0, 350, Easing.CubicIn);
                await Task.WhenAll(logoTask, slideTask, fadeTask);
            }

            AppState.Instance.Recordarme = Recordarme;

            var cuentas = AppState.Instance.CuentasFiscales;

            // null significa que ocurrió un error y el CoordinadorSesion ya navegó al login
            if (cuentas == null)
                return;

            if (cuentas.Count > 0)
            {
                var shell = MauiProgram.Services.GetRequiredService<AppShell>();
                Application.Current!.Windows[0].Page = shell;
            }
            else
            {
                // Lista vacía = API devolvió 404, usuario sin cuentas fiscales registradas
                var registrarPage = MauiProgram.Services.GetRequiredService<RegistrarRFCsPage>();
                registrarPage.FromLogin = true;
                Application.Current!.Windows[0].Page = new NavigationPage(registrarPage);
            }
        }
        catch (Exception ex)
        {
            _logs.Error($"[Login] Excepción: {ex.GetType().Name} - {ex.Message}");
            _ = _toast.MostrarAsync("Error al iniciar sesión.", ToastIcono.Warning, ToastPosicion.Bottom);

            var page = Application.Current?.Windows[0].Page as ContentPage;
            var formContainer = page?.FindByName<VerticalStackLayout>("FormContainer");
            var logoImage = page?.FindByName<Image>("LogoImage");

            if (formContainer != null)
            {
                await Task.WhenAll(
                    formContainer.TranslateToAsync(0, 0, 300, Easing.CubicOut),
                    formContainer.FadeToAsync(1, 300, Easing.CubicOut),
                    logoImage?.ScaleToAsync(1, 300, Easing.CubicOut) ?? Task.CompletedTask
                );
            }
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private async Task Vincularme()
    {
        await AbrirAsync<SolicitudTokenPage>(pagina => pagina.EnSesion = false);
    }

    private async Task IrARegistro()
    {
        await AbrirAsync<PaginaRegistro>();
    }

    private async Task AbrirAsync<T>(Action<T>? preparar = null) where T : Page
    {
        if (EstaCargando) return;
        EstaCargando = true;
        try
        {
            // Construir la pantalla ocupa el hilo principal: sin esta pausa, el indicador no alcanza a pintarse.
            await Task.Delay(50);
            var pagina = App.Services.GetRequiredService<T>();
            preparar?.Invoke(pagina);
            await Application.Current!.Windows[0].Page!.Navigation.PushAsync(pagina);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private async Task RecuperarContrasena()
    {
        await AbrirAsync<RecuperarPassPage>();
    }

    private Task MostrarInfoApp()
    {
        var pagina = App.Services.GetRequiredService<AcercaDePage>();
        return Application.Current!.Windows[0].Page!.Navigation.PushAsync(pagina);
    }

    private Task MostrarInfo()
    {
        var pagina = App.Services.GetRequiredService<AcercaDePage>();
        return Application.Current!.Windows[0].Page!.Navigation.PushAsync(pagina);
    }

    #endregion

    #region INotifyPropertyChanged

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    #endregion
}
