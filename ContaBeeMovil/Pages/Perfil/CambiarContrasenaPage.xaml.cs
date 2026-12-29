using Contabee.Api.abstractions;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Notifications;

namespace ContaBeeMovil.Pages.Perfil;

public partial class CambiarContrasenaPage : ContentPage
{
    private readonly IServicioToast _servicioToast;
    private readonly IServicioIdentidad _servicioIdentidad;
    private readonly IServicioLogs _logs;

    public CambiarContrasenaPage(IServicioToast servicioToast, IServicioIdentidad servicioIdentidad, IServicioLogs logs)
    {
        InitializeComponent();
        _servicioToast = servicioToast;
        _servicioIdentidad = servicioIdentidad;
        _logs = logs;
    }

    private void OnCampoTextChanged(object? sender, TextChangedEventArgs e) => ActualizarEstadoBoton();

    private async void OnActualizarClicked(object? sender, EventArgs e)
    {
        var actual = ContrasenaActualEntry.Text ?? string.Empty;
        var nueva = NuevaContrasenaEntry.Text ?? string.Empty;
        var confirmar = ConfirmarContrasenaEntry.Text ?? string.Empty;

        if (nueva != confirmar)
        {
            await _servicioToast.MostrarAsync("Las contraseñas no coinciden.", ToastIcono.Error);
            return;
        }

        BtnActualizar.IsEnabled = false;

        Loader.IsVisible = true;
        var resultado = await _servicioIdentidad.CambiarContrasena(actual, nueva);
        Loader.IsVisible = false;

        if (resultado.Ok)
        {
            await _servicioToast.MostrarAsync("Contraseña actualizada correctamente.", ToastIcono.Info);
            await Shell.Current.GoToAsync("..");
        }
        else
        {
            var mensaje = resultado.Error?.Mensaje ?? "Error al cambiar la contraseña.";
            _logs.Error($"[CambiarContrasena] Error: Codigo={resultado.Error?.Codigo}, Mensaje={resultado.Error?.Mensaje}, HttpCode={resultado.Error?.HttpCode}");
            await _servicioToast.MostrarAsync(mensaje, ToastIcono.Error);
        }

        ActualizarEstadoBoton();
    }

    private void ActualizarEstadoBoton()
    {
        var actual = ContrasenaActualEntry.Text ?? string.Empty;
        var nueva = NuevaContrasenaEntry.Text ?? string.Empty;
        var confirmar = ConfirmarContrasenaEntry.Text ?? string.Empty;

        var coinciden = nueva == confirmar;

        Requisitos.Contrasena = nueva;
        ConfirmarLayout.HasError = confirmar.Length > 0 && !coinciden;
        BtnActualizar.IsEnabled = actual.Length > 0 && coinciden && RequisitosContrasena.Cumple(nueva);
    }
}
