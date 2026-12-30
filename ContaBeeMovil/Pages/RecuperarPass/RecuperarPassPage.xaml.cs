using Contabee.Api.abstractions;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Notifications;

namespace ContaBeeMovil.Pages.RecuperarPass;

public partial class RecuperarPassPage : ContentPage
{
    private readonly IServicioIdentidad _servicioIdentidad;
    private readonly IServicioToast _servicioToast;
    private readonly IServicioLogs _logs;
    private VigilanteTeclado? _teclado;

    public RecuperarPassPage(IServicioIdentidad servicioIdentidad, IServicioToast servicioToast, IServicioLogs logs)
    {
        InitializeComponent();
        _servicioIdentidad = servicioIdentidad;
        _servicioToast = servicioToast;
        _logs = logs;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LogoImage.IsVisible = true;
        _teclado ??= new VigilanteTeclado(abierto => LogoImage.IsVisible = !abierto, EntryEmail);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _teclado?.Detener();
        _teclado = null;
    }

    private void OnEmailTextChanged(object? sender, TextChangedEventArgs e)
    {
        BtnRestablecer.IsEnabled = !string.IsNullOrWhiteSpace(e.NewTextValue);
    }

    private async void OnRestablecerClicked(object? sender, EventArgs e)
    {
        var email = EntryEmail.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email))
        {
            EmailLayout.HasError = true;
            return;
        }

        EmailLayout.HasError = false;
        Cargando.IsVisible = true;
        FormContainer.IsEnabled = false;

        try
        {
            var resultado = await _servicioIdentidad.RecuperarPassword(email);

            if (resultado.Ok)
            {
                await _servicioToast.MostrarAsync(
                    "Te enviamos un correo con un enlace para recuperar tu contraseña.",
                    ToastIcono.Info, ToastPosicion.Bottom);

                await Navigation.PopAsync();
            }
            else
            {
                await _servicioToast.MostrarAsync(
                    "No fue posible hacer la solicitud, intenta de nuevo más tarde",
                    ToastIcono.Error, ToastPosicion.Bottom);
            }
        }
        catch (Exception ex)
        {
            _logs.Error($"[RecuperarPass] {ex.GetType().Name}: {ex.Message}");
            await _servicioToast.MostrarAsync(
                "No fue posible hacer la solicitud, intenta de nuevo más tarde",
                ToastIcono.Error, ToastPosicion.Bottom);
        }
        finally
        {
            Cargando.IsVisible = false;
            FormContainer.IsEnabled = true;
        }
    }
}
