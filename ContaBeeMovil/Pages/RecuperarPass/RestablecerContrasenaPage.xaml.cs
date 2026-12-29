using Contabee.Api.abstractions;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Pages.Login;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Notifications;

namespace ContaBeeMovil.Pages.RecuperarPass;

public partial class RestablecerContrasenaPage : ContentPage
{
    private readonly IServicioToast _servicioToast;
    private readonly IServicioIdentidad _servicioIdentidad;
    private readonly IServicioLogs _logs;

    public string Token { get; set; } = string.Empty;

    public RestablecerContrasenaPage(IServicioToast servicioToast, IServicioIdentidad servicioIdentidad, IServicioLogs logs)
    {
        InitializeComponent();
        _servicioToast = servicioToast;
        _servicioIdentidad = servicioIdentidad;
        _logs = logs;
    }

    private void OnContrasenaTextChanged(object? sender, TextChangedEventArgs e) => ActualizarEstadoBoton();

    private void OnBackClicked(object? sender, EventArgs e)
    {
        var paginaLogin = MauiProgram.Services.GetRequiredService<PaginaLogin>();
        Application.Current!.Windows[0].Page = new NavigationPage(paginaLogin);
    }

    private async void OnRestablecerClicked(object? sender, EventArgs e)
    {
        var nueva = NuevaContrasenaEntry.Text ?? string.Empty;
        var confirmar = ConfirmarContrasenaEntry.Text ?? string.Empty;

        if (nueva != confirmar)
        {
            await _servicioToast.MostrarAsync("Las contraseñas no coinciden.", ToastIcono.Error, ToastPosicion.Bottom);
            return;
        }

        BtnRestablecer.IsEnabled = false;
        MostrarLoader(true);

        try
        {
            var resultado = await _servicioIdentidad.RestablecerContrasena(nueva, Token);

            if (resultado.Ok)
            {
                await _servicioToast.MostrarAsync("Contraseña restablecida correctamente.", ToastIcono.Info, ToastPosicion.Bottom);

                var paginaLogin = MauiProgram.Services.GetRequiredService<PaginaLogin>();
                Application.Current!.Windows[0].Page = new NavigationPage(paginaLogin);
            }
            else
            {
                _logs.Log($"[RestablecerContrasenaPage] Error API: {resultado.Error?.Codigo} - {resultado.Error?.Mensaje}");
                await _servicioToast.MostrarAsync("Error al restablecer la contraseña.", ToastIcono.Error, ToastPosicion.Bottom);
            }
        }
        catch (Exception ex)
        {
            _logs.Log($"[RestablecerContrasenaPage] {ex.GetType().Name}: {ex.Message}");
            await _servicioToast.MostrarAsync("Error al restablecer la contraseña.", ToastIcono.Error, ToastPosicion.Bottom);
        }
        finally
        {
            MostrarLoader(false);
            ActualizarEstadoBoton();
        }
    }

    private void ActualizarEstadoBoton()
    {
        var nueva = NuevaContrasenaEntry.Text ?? string.Empty;
        var confirmar = ConfirmarContrasenaEntry.Text ?? string.Empty;
        var coinciden = nueva == confirmar;

        Requisitos.Contrasena = nueva;
        ConfirmarLayout.HasError = confirmar.Length > 0 && !coinciden;
        BtnRestablecer.IsEnabled = coinciden && RequisitosContrasena.Cumple(nueva);
    }

    private void MostrarLoader(bool visible) => Loader.IsVisible = visible;
}
