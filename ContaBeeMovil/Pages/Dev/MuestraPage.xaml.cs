using ContaBeeMovil.Services;
using ContaBeeMovil.Services.Notifications;

namespace ContaBeeMovil.Pages.Dev;

/// <summary>Muestra de los estilos y componentes de la app. Solo en modo desarrollador.</summary>
public partial class MuestraPage : ContentPage
{
    private readonly IServicioAlerta _servicioAlerta;
    private readonly IServicioToast _servicioToast;

    public MuestraPage(IServicioAlerta servicioAlerta, IServicioToast servicioToast)
    {
        InitializeComponent();
        _servicioAlerta = servicioAlerta;
        _servicioToast = servicioToast;
        Selector.Elementos = new List<string> { "Primera opción", "Segunda opción", "Tercera opción" };
        ChipConValor.Elementos = ChipSinValor.Elementos = ChipOrden.Elementos = Selector.Elementos;
        ChipConValor.IndiceSeleccionado = 0;
    }

    private async void OnBotonCargaClicked(object? sender, EventArgs e)
        => await BotonCarga.EjecutarAsync(() => Task.Delay(2000));

    private async void OnVentanaClicked(object? sender, EventArgs e)
        => await _servicioAlerta.MostrarAsync("Título de la ventana", "Así se ve un mensaje con dos opciones.", confirmarText: "Aceptar");

    private async void OnAvisoClicked(object? sender, EventArgs e)
        => await _servicioToast.MostrarAsync("Este es un aviso breve", ToastIcono.Info, ToastPosicion.Bottom);
}
