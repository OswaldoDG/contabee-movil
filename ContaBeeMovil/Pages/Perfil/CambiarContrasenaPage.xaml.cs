using Contabee.Api.abstractions;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Notifications;
using System.Text.RegularExpressions;

namespace ContaBeeMovil.Pages.Perfil;

public partial class CambiarContrasenaPage : ContentPage
{
    private readonly IServicioToast _servicioToast;
    private readonly IServicioIdentidad _servicioIdentidad;
    private readonly IServicioLogs _logs;

    private bool _mostrarContrasenas = false;

    public CambiarContrasenaPage(IServicioToast servicioToast, IServicioIdentidad servicioIdentidad, IServicioLogs logs)
    {
        InitializeComponent();
        _servicioToast = servicioToast;
        _servicioIdentidad = servicioIdentidad;
        _logs = logs;
    }

    private void OnToggleContrasenasClicked(object? sender, TappedEventArgs e)
    {
        _mostrarContrasenas = !_mostrarContrasenas;
        ContrasenaActualEntry.IsPassword = !_mostrarContrasenas;
        NuevaContrasenaEntry.IsPassword = !_mostrarContrasenas;
        ConfirmarContrasenaEntry.IsPassword = !_mostrarContrasenas;
        ToggleContrasenas.Text = _mostrarContrasenas ? FluentUI.eye_off_20_regular : FluentUI.eye_20_regular;
    }

    private void OnNuevaContrasenaTextChanged(object? sender, TextChangedEventArgs e)
    {
        ActualizarIconosValidacion(e.NewTextValue ?? string.Empty);
        ActualizarEstadoBoton();
    }

    private void OnCampoTextChanged(object? sender, TextChangedEventArgs e)
    {
        ActualizarEstadoBoton();
    }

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

        var resultado = await _servicioIdentidad.CambiarContrasena(actual, nueva);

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

    private void ActualizarIconosValidacion(string pwd)
    {
        var success = UIHelpers.GetColor("Primary");
        var disabled = UIHelpers.GetColor("Disabled");

        var esMin6 = pwd.Length >= 6;
        var tieneMayus = pwd.Any(char.IsUpper);
        var tieneNumero = pwd.Any(char.IsDigit);
        var tieneEspecial = Regex.IsMatch(pwd, @"[@#\$%&._]");

        IconMin6.TextColor = esMin6 ? success : disabled;
        IconMayus.TextColor = tieneMayus ? success : disabled;
        IconNumero.TextColor = tieneNumero ? success : disabled;
        IconEspecial.TextColor = tieneEspecial ? success : disabled;
    }

    private void ActualizarEstadoBoton()
    {
        var actual = ContrasenaActualEntry.Text ?? string.Empty;
        var nueva = NuevaContrasenaEntry.Text ?? string.Empty;
        var confirmar = ConfirmarContrasenaEntry.Text ?? string.Empty;

        var camposLlenos = !string.IsNullOrEmpty(actual)
                        && !string.IsNullOrEmpty(nueva)
                        && !string.IsNullOrEmpty(confirmar);

        var coinciden = nueva == confirmar;

        var validaciones = nueva.Length >= 6
                        && nueva.Any(char.IsUpper)
                        && nueva.Any(char.IsDigit)
                        && Regex.IsMatch(nueva, @"[@#\$%&._]");

        ErrorCoincidenciaLabel.IsVisible = !string.IsNullOrEmpty(confirmar) && !coinciden;

        BtnActualizar.IsEnabled = camposLlenos && coinciden && validaciones;
    }
}
