using Contabee.Api.abstractions;
using ContaBeeMovil.Services;

namespace ContaBeeMovil.Pages.Perfil;

public partial class EliminarCuentaPage : ContentPage
{
    private readonly IServicioIdentidad _servicioIdentidad;
    private readonly IServicioSesion _servicioSesion;
    private readonly IServicioAlerta _servicioAlerta;

    public EliminarCuentaPage(
        IServicioIdentidad servicioIdentidad,
        IServicioSesion servicioSesion,
        IServicioAlerta servicioAlerta,
        IServicioSalud servicioSalud)
    {
        InitializeComponent();
        _servicioIdentidad = servicioIdentidad;
        _servicioSesion = servicioSesion;
        _servicioAlerta = servicioAlerta;

        servicioSalud.DespertarCorreos();
    }

    private void OnCampoTextChanged(object? sender, TextChangedEventArgs e)
    {
        var password = ContrasenaEntry.Text ?? string.Empty;
        var confirmar = ConfirmarContrasenaEntry.Text ?? string.Empty;

        ConfirmarLayout.HasError = confirmar.Length > 0 && password != confirmar;
        BtnEliminar.IsEnabled = password.Length > 0 && password == confirmar;
    }

    private async void OnEliminarClicked(object? sender, EventArgs e)
    {
        BtnEliminar.IsEnabled = false;

        var confirmado = await _servicioAlerta.MostrarAsync(
            titulo: "¿Eliminar cuenta?",
            mensaje: "Esta acción es permanente. Todos tus datos serán eliminados y no podrás recuperarlos.",
            cancelarText: "Cancelar",
            confirmarText: "Sí, eliminar");

        if (!confirmado)
        {
            BtnEliminar.IsEnabled = true;
            return;
        }

        LoadingOverlay.IsVisible = true;
        try
        {
            var respuesta = await _servicioIdentidad.EliminarCuenta(ContrasenaEntry.Text!);

            if (respuesta.Ok)
            {
                await _servicioSesion.PostEliminarCuentaAsync();
            }
            else
            {
                var mensaje = respuesta.Error?.Mensaje ?? "No se pudo eliminar la cuenta. Intenta de nuevo.";
                await _servicioAlerta.MostrarAsync(
                    titulo: "Error",
                    mensaje: mensaje,
                    verBotonCancelar: false,
                    confirmarText: "OK");

                BtnEliminar.IsEnabled = true;
            }
        }
        finally
        {
            LoadingOverlay.IsVisible = false;
        }
    }
}
