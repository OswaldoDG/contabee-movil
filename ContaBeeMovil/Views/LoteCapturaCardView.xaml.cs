using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;
using Contabee.Api.abstractions;
using Contabee.Api.Transcript;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Pages.VisorPdf;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Notifications;
using System.Globalization;

namespace ContaBeeMovil.Views;

public partial class LoteCapturaCardView : ContentView
{
    private static bool _ocupado;

    // Scrim que atenúa toda la pantalla detrás del overlay de carga; no se puede
    // descartar tocando fuera (misma convención que el resto de popups del proyecto).
    private static readonly PopupOptions _overlayOpts = new()
    {
        PageOverlayColor = Color.FromArgb("#66000000"),
        CanBeDismissedByTappingOutsideOfPopup = false
    };

    private static readonly CultureInfo _mexico = new("es-MX");

    public LoteCapturaCardView() => InitializeComponent();

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (BindingContext is not ContaBeeMovil.Pages.FacturacionPage.ItemConConsecutivo { Datos: var factura })
            return;

        var estado = (int)factura.Estado; // hasta 2, sin empezar; 3 y 4, en proceso; 5, lista; 6, con error
        bool lista = estado == 5, fallo = estado == 6;

        var uso = (UsoCfdiProvider.GetUsoCfdi().FirstOrDefault(u => u.Codigo == factura.ClaveUsoCfdi)?.Descripcion
            ?? factura.ClaveUsoCfdi)?.TrimEnd('.');

        // Sin monto todavía, el dato principal es el uso; en qué va ya lo dice la etiqueta.
        LabelTitulo.Text = lista ? factura.Total?.ToString("C2", _mexico) ?? "Sin monto"
            : fallo ? MotivoDelFallo(factura)
            : string.IsNullOrWhiteSpace(uso) ? "Factura" : uso;
        UIHelpers.AsignarEstilo(LabelTitulo, lista ? "Title3" : "Body1Strong");

        LabelEstado.Text = lista ? "Facturada" : fallo ? "No se pudo" : estado <= 2 ? "Pendiente" : "En proceso";
        UIHelpers.AsignarEstilo(LabelEstado, lista ? "EtiquetaTextoOk" : fallo ? "EtiquetaTextoError" : "EtiquetaTexto");
        UIHelpers.AsignarEstilo(EtiquetaEstado, lista ? "EtiquetaOk" : fallo ? "EtiquetaError" : "Etiqueta");

        LabelEmisor.Text = factura.RfcEmisor;
        LabelEmisor.IsVisible = !string.IsNullOrWhiteSpace(factura.RfcEmisor);

        LabelUso.Text = uso;
        LabelUso.IsVisible = lista && !string.IsNullOrWhiteSpace(uso);

        LabelPago.Text = FormaPagoProvider.Resumen(factura.ClaveFormaPago, factura.TerminacionMedioPago);
        IconoPago.Text = IconoDePago(factura.ClaveFormaPago);
        IconoPago.IsVisible = IconoPago.Text is not null;
    }

    // Solo las formas de pago frecuentes; las demás llevan nada más su nombre.
    private static string? IconoDePago(string? clave) => clave switch
    {
        "1"                 => Fonts.FluentUI.money_16_regular,
        "3"                 => Fonts.FluentUI.building_bank_16_regular,
        "4" or "28" or "29" => Fonts.FluentUI.payment_16_regular,
        "5" or "6"          => Fonts.FluentUI.wallet_16_regular,
        _                   => null
    };

    private static string MotivoDelFallo(ElementoPaginaCapturaDespliegue factura) => factura.Motivo switch
    {
        MotivoEstado.ImagenDeficiente         => "La foto no se lee bien",
        MotivoEstado.ImagenErronea            => "La imagen no es un ticket",
        MotivoEstado.Abuso                    => "Abuso detectado",
        MotivoEstado.MaximoIntentosSuperado   => "Máximo de intentos superado",
        MotivoEstado.ReprogramacionFueraRango => "Fuera de intervalo",
        MotivoEstado.PortalPrivado            => "El portal requiere suscripción",
        MotivoEstado.Extemporaneo             => "Fuera de intervalo",
        MotivoEstado.ErrorPortal              => "El portal no permite facturarlo",
        MotivoEstado.OtroError when !string.IsNullOrWhiteSpace(factura.MensajeError) => factura.MensajeError,
        _                                     => "No pudo procesarse"
    };

    private async void OnDescargarPdf(object sender, TappedEventArgs e)
        => await DescargarYCompartir("pdf", BtnPdf, SpinnerPdf);

    private async void OnDescargarXml(object sender, TappedEventArgs e)
        => await DescargarYCompartir("xml", BtnXml, SpinnerXml);

    private async void OnDescargarImagen(object sender, TappedEventArgs e)
        => await DescargarYCompartir("imagen", BtnFoto, SpinnerFoto);

    private async Task DescargarYCompartir(string tipo, Border btn, ActivityIndicator spinner)
    {
        if (_ocupado) return;
        if (BindingContext is not ContaBeeMovil.Pages.FacturacionPage.ItemConConsecutivo item)
            return;

        var servicio = IPlatformApplication.Current.Services
            .GetRequiredService<IServicioTranscript>();
        var toast = IPlatformApplication.Current.Services
            .GetRequiredService<IServicioToast>();

        _ocupado = true;
        SetBusy(btn, spinner, true);

        // Overlay de carga a pantalla completa mientras se descarga: da una señal
        // clara de que algo está pasando (el mini spinner del botón se conserva).
        var overlay = new CargandoPopup();
        var pagina = Shell.Current as Page ?? Application.Current?.Windows[0].Page;
        bool overlayVisible = false;
        if (pagina is not null)
        {
            _ = pagina.ShowPopupAsync(overlay, _overlayOpts, CancellationToken.None);
            overlayVisible = true;
        }

        try
        {
            var archivo = await servicio.DescargarArchivoAsync(item.Datos.Id, tipo);
            if (archivo is null)
            {
                await toast.MostrarAsync("No se pudo descargar el archivo.", ToastIcono.Error, ToastPosicion.Bottom);
                return;
            }

            // El content-type del API no es confiable (backends sin soporte PDF
            // regresan octet-stream): los magic bytes del contenido son la verdad.
            string extension = EsPdf(archivo.Value.Contenido)
                ? "pdf"
                : ObtenerExtension(archivo.Value.TipoContenido);
            string fileName  = $"captura_{item.Datos.Id}.{extension}";
            string filePath  = Path.Combine(FileSystem.CacheDirectory, fileName);

            await File.WriteAllBytesAsync(filePath, archivo.Value.Contenido);

            // Cerrar el overlay antes de navegar/compartir: no debe quedar detrás
            // del visor ni de la hoja de compartir del sistema.
            if (overlayVisible)
            {
                await overlay.CloseAsync();
                overlayVisible = false;
            }

            // El ticket capturado puede ser un PDF: se abre en el visor propio
            // (zoom, rotar, descargar y compartir) en lugar de solo compartirse.
            if (tipo == "imagen" && extension == "pdf")
            {
                await Shell.Current.GoToAsync(nameof(PaginaVisorPdfPropio), new Dictionary<string, object>
                {
                    ["path"]   = filePath,
                    ["titulo"] = fileName
                });
                return;
            }

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Compartir captura",
                File  = new ShareFile(filePath)
            });
        }
        catch (Exception ex)
        {
            IPlatformApplication.Current.Services.GetRequiredService<IServicioLogs>()
                .Error($"[LoteCapturaCardView] No se pudo descargar {tipo}: {ex.GetType().Name}: {ex.Message}");
            await toast.MostrarAsync("No se pudo descargar el archivo.", ToastIcono.Error, ToastPosicion.Bottom);
        }
        finally
        {
            if (overlayVisible)
            {
                try { await overlay.CloseAsync(); } catch { /* cierre best-effort */ }
            }
            _ocupado = false;
            SetBusy(btn, spinner, false);
        }
    }

    private static void SetBusy(Border btn, ActivityIndicator spinner, bool busy)
    {
        btn.IsVisible      = !busy;
        spinner.IsVisible  = busy;
        spinner.IsRunning  = busy;
    }

    // Encabezado "%PDF"
    private static bool EsPdf(byte[]? contenido) =>
        contenido is { Length: >= 4 } &&
        contenido[0] == 0x25 && contenido[1] == 0x50 &&
        contenido[2] == 0x44 && contenido[3] == 0x46;

    private static string ObtenerExtension(string? contentType) => contentType switch
    {
        string ct when ct.Contains("pdf")  => "pdf",
        string ct when ct.Contains("png")  => "png",
        string ct when ct.Contains("jpeg") => "jpg",
        string ct when ct.Contains("jpg")  => "jpg",
        string ct when ct.Contains("webp") => "webp",
        string ct when ct.Contains("gif")  => "gif",
        string ct when ct.Contains("bmp")  => "bmp",
        string ct when ct.Contains("xml")  => "xml",
        _                                  => "bin"
    };
}
