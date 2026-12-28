using Contabee.Api.abstractions;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Pages.Dev;
using ContaBeeMovil.Services;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Device;
using ContaBeeMovil.Services.Notifications;

namespace ContaBeeMovil.Pages.Login;

public partial class PaginaLogin : ContentPage
{
    private readonly LoginViewModel _viewModel;
    private readonly IServicioModoDeveloper _modoDeveloper;
    private readonly IServicioToast _servicioToast;
    private int _tapCount = 0;
    private bool _entradaMostrada;

    public static bool LimpiarAlNavegar { get; set; }

    public PaginaLogin(LoginViewModel viewModel, IServicioModoDeveloper modoDeveloper, IServicioToast servicioToast)
    {
        InitializeComponent();
        this._viewModel = viewModel;
        this._modoDeveloper = modoDeveloper;
        this._servicioToast = servicioToast;
        BindingContext = this._viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        FormContainer.Opacity = 1;
        FormContainer.TranslationX = 0;
        LogoImage.Opacity = 1;
        LogoImage.Scale = 1;
        HeaderContainer.IsVisible = true;
        Adornos.IsVisible = true;
        var logoEnSuLugar = AnimacionEntrada.TerminarAsync(LogoImage);
        if (!_entradaMostrada)
        {
            _entradaMostrada = true;
            _ = MostrarNombreYPanalAsync(logoEnSuLugar);
        }

        EntryEmail.Focused += OnEntryFocused;
        EntryPassword.Focused += OnEntryFocused;
        EntryEmail.Unfocused += OnEntryUnfocused;
        EntryPassword.Unfocused += OnEntryUnfocused;

        if (LimpiarAlNavegar)
        {
            LimpiarAlNavegar = false;
            _viewModel.LimpiarCampos();
        }

        _tapCount = 0;
        LogsButton.IsVisible = AppState.Instance.EsDev;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        EntryEmail.Focused -= OnEntryFocused;
        EntryPassword.Focused -= OnEntryFocused;
        EntryEmail.Unfocused -= OnEntryUnfocused;
        EntryPassword.Unfocused -= OnEntryUnfocused;
    }

    private void OnEntryFocused(object? sender, FocusEventArgs e)
    {
        HeaderContainer.IsVisible = false;
        Adornos.IsVisible = false;
    }

    private void OnEntryUnfocused(object? sender, FocusEventArgs e)
    {
        if (!EntryEmail.IsFocused && !EntryPassword.IsFocused)
        {
            HeaderContainer.IsVisible = true;
            Adornos.IsVisible = true;
        }
    }

    /// <summary>Cuando el logo cae en su lugar, sube el nombre y el panal crece hexágono por hexágono.</summary>
    private async Task MostrarNombreYPanalAsync(Task logoEnSuLugar)
    {
        // Retrasos desiguales a propósito: iguales se ven mecánicos.
        int[] retrasos = [0, 90, 150, 60, 140, 190];
        var hexagonos = PanalSuperior.Children.Concat(PanalInferior.Children).Cast<VisualElement>()
            .Select((vista, i) => (vista, opacidad: vista.Opacity, retraso: retrasos[i])).ToList();

        try
        {
            NombreImage.Opacity = BienvenidaLabel.Opacity = 0;
            NombreImage.TranslationY = 12;
            BienvenidaLabel.TranslationY = 6;
            foreach (var (vista, _, _) in hexagonos)
            {
                vista.Opacity = 0;
                vista.Scale = 0.6;
            }

            await logoEnSuLugar;

            await Task.WhenAll(hexagonos.Select(h => AparecerAsync(h.vista, h.opacidad, h.retraso, 450))
                .Append(AparecerAsync(NombreImage, 1, 0, 400))
                .Append(AparecerAsync(BienvenidaLabel, 1, 90, 350)));
        }
        catch (Exception ex)
        {
            App.Services.GetRequiredService<IServicioLogs>().Error($"[Login] Entrada: {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            NombreImage.Opacity = BienvenidaLabel.Opacity = 1;
            NombreImage.TranslationY = BienvenidaLabel.TranslationY = 0;
            foreach (var (vista, opacidad, _) in hexagonos)
            {
                vista.Opacity = opacidad;
                vista.Scale = 1;
            }
        }
    }

    private static async Task AparecerAsync(VisualElement vista, double opacidad, int retraso, uint duracion)
    {
        await Task.Delay(retraso);
        await Task.WhenAll(
            vista.FadeToAsync(opacidad, duracion, Easing.CubicOut),
            vista.TranslateToAsync(0, 0, duracion, Easing.CubicOut),
            vista.ScaleToAsync(1, duracion, Easing.CubicOut));
    }

    private async void OnLogoTapped(object? sender, TappedEventArgs e)
    {
        _tapCount++;

        if (_tapCount >= 10)
        {
            _modoDeveloper.Activar();
            LogsButton.IsVisible = true;
            await _servicioToast.MostrarAsync("Modo Desarrollador activado", ToastIcono.Info, ToastPosicion.Bottom);
            _tapCount = 0;
        }
    }

    private async void OnLogsClicked(object? sender, TappedEventArgs e)
    {
        var page = MauiProgram.Services.GetRequiredService<LogsPage>();
        await Application.Current!.Windows[0].Page!.Navigation.PushAsync(page);
    }
}
