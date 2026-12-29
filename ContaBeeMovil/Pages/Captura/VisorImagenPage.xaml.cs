using ContaBeeMovil.Services.Dev;
using SkiaSharp;

namespace ContaBeeMovil.Pages.Captura;

/// <summary>
/// Visor de las fotos del lote: zoom con los dedos o con doble toque, deslizar a los lados para cambiar
/// de foto y hacia arriba o abajo para cerrar. Se abre como ventana, sin navegar: revisar varias fotos
/// tiene que ser rápido.
/// </summary>
public partial class VisorImagenPage : ContentPage
{
    private const double ZoomMinimo = 0.7, ZoomMaximo = 5, ZoomDobleToque = 2.5;
    private const double Separacion = 16;       // entre una foto y la siguiente
    private const double LadoMaximoPx = 4096;   // una imagen más grande puede no dibujarse en Android
    private const string Movimiento = "movimiento", Aparicion = "aparicion";

    private enum Eje { SinDefinir, Horizontal, Vertical }

    private readonly IReadOnlyList<string> _rutas;
    private readonly Action<int> _alCambiar;
    private readonly Size?[] _tamanosPx;
    private readonly TaskCompletionSource _cerrado = new();
    private int _indice;

    // Anterior, actual y siguiente. Al cambiar de foto rotan de lugar: la que entra ya está cargada.
    private Image[] _fotos = [new(), new(), new()];
    private Image? _nitida;
    private double _factorNitida;               // cuánto más grande que en pantalla se cargó

    private double _ancho, _alto;
    private double _zoom = 0.85, _x, _y;        // entra creciendo
    private double _opacidadFondo;
    private bool _cerrando;

    // Con margen: tras una animación el zoom puede quedar en 1.0000001.
    private bool Ampliada => _zoom > 1.01;

    /// <summary>Termina cuando el visor ya se cerró.</summary>
    public Task Cerrado => _cerrado.Task;

    /// <param name="alCambiar">Recibe el índice de la foto a la que se deslizó.</param>
    public VisorImagenPage(IReadOnlyList<string> rutas, int indice, Action<int> alCambiar)
    {
        InitializeComponent();
        _rutas     = rutas;
        _indice    = indice;
        _alCambiar = alCambiar;
        _tamanosPx = new Size?[rutas.Count];

        foreach (var foto in _fotos) Fotos.Add(foto);
        _fotos[1].PropertyChanged += OnPrimeraFotoCargada;

        Contador.IsVisible = rutas.Count > 1;
        ActualizarContador();
    }

    private void OnLienzoSizeChanged(object? sender, EventArgs e)
    {
        if (Lienzo.Width <= 0 || Lienzo.Height <= 0 || (Lienzo.Width == _ancho && Lienzo.Height == _alto)) return;

        var primeraVez = _ancho == 0;
        (_ancho, _alto) = (Lienzo.Width, Lienzo.Height);
        QuitarNitida();
        for (var lugar = 0; lugar < _fotos.Length; lugar++) Cargar(lugar);
        Aplicar();

        if (primeraVez)
            new Animation(v => { _opacidadFondo = v; PintarFondo(); }).Commit(this, Aparicion, 16, 150);
    }

    private void OnPrimeraFotoCargada(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(Image.IsLoading) || sender is not Image { IsLoading: false } foto) return;
        foto.PropertyChanged -= OnPrimeraFotoCargada;
        Dispatcher.Dispatch(() => { if (_zoom < 1) Animar(1, 0, 0); });
    }

    // ── Fotos ────────────────────────────────────────────────────────────────

    private void Cargar(int lugar)
    {
        var foto = _fotos[lugar];
        var indice = _indice + lugar - 1;
        foto.IsVisible = indice >= 0 && indice < _rutas.Count;
        if (!foto.IsVisible)
        {
            foto.Source = null;
            return;
        }

        AbsoluteLayout.SetLayoutBounds(foto, Centrado(TamanoEnPantalla(indice)));
        foto.Source = ImageSource.FromFile(_rutas[indice]);
    }

    private Rect Centrado(Size tamano) =>
        new((_ancho - tamano.Width) / 2, (_alto - tamano.Height) / 2, tamano.Width, tamano.Height);

    private Size TamanoEnPantalla(int indice)
    {
        var px = TamanoPx(indice);
        if (px.IsZero) return new Size(_ancho, _alto);
        var escala = Math.Min(_ancho / px.Width, _alto / px.Height);
        return new Size(px.Width * escala, px.Height * escala);
    }

    // Solo lee el encabezado del archivo. Zero si no lo entiende (p. ej. HEIC).
    private Size TamanoPx(int indice)
    {
        if (_tamanosPx[indice] is { } conocido) return conocido;

        using var codec = SKCodec.Create(_rutas[indice]);
        var tamano = codec is null ? Size.Zero : new Size(codec.Info.Width, codec.Info.Height);
        if (codec?.EncodedOrigin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
                                 or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom)
            tamano = new Size(tamano.Height, tamano.Width);

        _tamanosPx[indice] = tamano;
        return tamano;
    }

    // Android carga la foto al tamaño con que se muestra, así que ampliada sale borrosa. Al acercarla se
    // le pone encima otra copia más grande, solo a la foto actual para no llenar la memoria.
    private void PonerNitida()
    {
        if (!OperatingSystem.IsAndroid() || _nitida is not null) return;

        var tamano = TamanoEnPantalla(_indice);
        var px = TamanoPx(_indice);
        var ladoReal = px.IsZero ? LadoMaximoPx : Math.Min(Math.Max(px.Width, px.Height), LadoMaximoPx);
        var ladoPantalla = Math.Max(tamano.Width, tamano.Height) * DeviceDisplay.MainDisplayInfo.Density;
        var factor = Math.Min(ladoReal / ladoPantalla, ZoomMaximo);
        if (factor <= 1) return;

        _factorNitida = factor;
        _nitida = new Image();
        AbsoluteLayout.SetLayoutBounds(_nitida, Centrado(tamano * factor));
        Fotos.Add(_nitida);
        _nitida.Source = ImageSource.FromFile(_rutas[_indice]);
        Aplicar();
    }

    private void QuitarNitida()
    {
        if (_nitida is null) return;
        _nitida.Source = null;
        Fotos.Remove(_nitida);
        _nitida = null;
    }

    private void CambiarFoto(int paso)
    {
        QuitarNitida();
        _indice += paso;
        _fotos = paso > 0 ? [_fotos[1], _fotos[2], _fotos[0]] : [_fotos[2], _fotos[0], _fotos[1]];
        Cargar(paso > 0 ? 2 : 0);
        (_zoom, _x, _y) = (1, 0, 0);
        Aplicar();
        ActualizarContador();
        _alCambiar(_indice);
    }

    private void ActualizarContador() => LabelContador.Text = $"{_indice + 1} de {_rutas.Count}";

    // ── Posición ─────────────────────────────────────────────────────────────

    private void Aplicar()
    {
        Colocar(_fotos[1], _zoom, _x, _y);
        if (_nitida is not null)
            Colocar(_nitida, _zoom / _factorNitida, _x, _y);

        var arrastre = Ampliada ? 0 : _x;
        Colocar(_fotos[0], 1, arrastre - _ancho - Separacion, 0);
        Colocar(_fotos[2], 1, arrastre + _ancho + Separacion, 0);
        BtnRestaurar.IsVisible = Ampliada;
        PintarFondo();
    }

    private static void Colocar(Image foto, double escala, double x, double y) =>
        (foto.Scale, foto.TranslationX, foto.TranslationY) = (escala, x, y);

    private void PintarFondo()
    {
        var arrastre = Ampliada || _alto <= 0 ? 0 : Math.Min(Math.Abs(_y) / _alto, 0.6);
        BackgroundColor = Colors.Black.WithAlpha((float)(_opacidadFondo * (1 - arrastre)));
    }

    // Que al mover una foto ampliada no quede hueco entre su orilla y la de la pantalla.
    private (double X, double Y) Limitar(double zoom, double x, double y)
    {
        var tamano = TamanoEnPantalla(_indice);
        var maxX = Math.Max(0, (tamano.Width * zoom - _ancho) / 2);
        var maxY = Math.Max(0, (tamano.Height * zoom - _alto) / 2);
        return (Math.Clamp(x, -maxX, maxX), Math.Clamp(y, -maxY, maxY));
    }

    // Lo que está bajo el dedo se queda bajo el dedo. El foco se mide desde el centro.
    private (double X, double Y) AcercarHacia(double zoom, double focoX, double focoY)
    {
        var cambio = zoom / _zoom;
        return Limitar(zoom, focoX - cambio * (focoX - _x), focoY - cambio * (focoY - _y));
    }

    private void Animar(double zoom, double x, double y, Action? alTerminar = null)
    {
        var (zoom0, x0, y0) = (_zoom, _x, _y);
        new Animation(v =>
        {
            (_zoom, _x, _y) = (zoom0 + (zoom - zoom0) * v, x0 + (x - x0) * v, y0 + (y - y0) * v);
            Aplicar();
        }).Commit(this, Movimiento, 16, 200, Easing.CubicOut,
            (_, interrumpida) => { if (!interrumpida) alTerminar?.Invoke(); });
    }

    // ── Gestos ───────────────────────────────────────────────────────────────

    private bool _pellizcando;
    private double _zoomInicial, _escalaPellizco;

    private void OnPinch(object? sender, PinchGestureUpdatedEventArgs e)
    {
        if (_cerrando) return;
        switch (e.Status)
        {
            case GestureStatus.Started:
                this.AbortAnimation(Movimiento);
                _pellizcando = true;
                (_zoomInicial, _escalaPellizco) = (_zoom, 1);
                break;

            case GestureStatus.Running when _pellizcando:
                // MAUI entrega el cambio desde el evento anterior: en Android es una proporción y en iOS, una suma.
                if (OperatingSystem.IsAndroid()) _escalaPellizco *= e.Scale;
                else _escalaPellizco += e.Scale - 1;

                var zoom = Math.Clamp(_zoomInicial * _escalaPellizco, ZoomMinimo, ZoomMaximo);
                (_x, _y) = AcercarHacia(zoom, (e.ScaleOrigin.X - 0.5) * _ancho, (e.ScaleOrigin.Y - 0.5) * _alto);
                _zoom = zoom;
                Aplicar();
                break;

            case GestureStatus.Completed or GestureStatus.Canceled when _pellizcando:
                _pellizcando = false;
                _panSinBase = true;
                _eje = Eje.SinDefinir;
                if (Ampliada) PonerNitida();
                else Animar(1, 0, 0);
                break;
        }
    }

    private Eje _eje;
    private bool _arrastrando, _panSinBase;
    private double _panX, _panY;
    private long _inicioPan;

    private void OnPan(object? sender, PanUpdatedEventArgs e)
    {
        if (_cerrando) return;
        switch (e.StatusType)
        {
            case GestureStatus.Started:
                (_eje, _arrastrando, _panSinBase) = (Eje.SinDefinir, false, false);
                (_panX, _panY) = (0, 0);
                _inicioPan = Environment.TickCount64;
                break;

            case GestureStatus.Running:
                var (dx, dy) = (e.TotalX - _panX, e.TotalY - _panY);
                (_panX, _panY) = (e.TotalX, e.TotalY);
                // Al levantar un dedo del pellizco, el total trae lo que se movió mientras tanto: sería un salto.
                if (_pellizcando || _panSinBase)
                {
                    _panSinBase = false;
                    return;
                }
                Arrastrar(dx, dy);
                break;

            case GestureStatus.Completed or GestureStatus.Canceled when _arrastrando:
                _arrastrando = false;
                if (!_pellizcando) Soltar();
                break;
        }
    }

    private void Arrastrar(double dx, double dy)
    {
        this.AbortAnimation(Movimiento);
        _arrastrando = true;

        if (Ampliada)
        {
            (_x, _y) = Limitar(_zoom, _x + dx, _y + dy);
        }
        else
        {
            if (_eje == Eje.SinDefinir)
                _eje = Math.Abs(dx) >= Math.Abs(dy) ? Eje.Horizontal : Eje.Vertical;
            if (_eje == Eje.Horizontal) _x += dx;
            else _y += dy;
        }
        Aplicar();
    }

    private void Soltar()
    {
        if (Ampliada)
        {
            PonerNitida();
            return;
        }

        // Un toque rápido vale aunque el recorrido sea corto.
        var rapido = Environment.TickCount64 - _inicioPan < 250;

        if (_eje == Eje.Vertical && Math.Abs(_y) > (rapido ? 40 : _alto * 0.15))
        {
            _ = CerrarAsync();
            return;
        }

        var paso = _x < 0 ? 1 : -1;
        var hayFoto = _indice + paso >= 0 && _indice + paso < _rutas.Count;
        if (_eje == Eje.Horizontal && hayFoto && Math.Abs(_x) > (rapido ? 30 : _ancho * 0.25))
            Animar(1, -paso * (_ancho + Separacion), 0, () => CambiarFoto(paso));
        else
            Animar(1, 0, 0);
    }

    private void OnDobleTap(object? sender, TappedEventArgs e)
    {
        if (_cerrando) return;
        if (Ampliada)
        {
            Animar(1, 0, 0);
            return;
        }

        var punto = e.GetPosition(Lienzo) ?? new Point(_ancho / 2, _alto / 2);
        var (x, y) = AcercarHacia(ZoomDobleToque, punto.X - _ancho / 2, punto.Y - _alto / 2);
        Animar(ZoomDobleToque, x, y, PonerNitida);
    }

    private void OnRestaurarTapped(object? sender, TappedEventArgs e) => Animar(1, 0, 0);

    // ── Cerrar ───────────────────────────────────────────────────────────────

    private void OnCerrarTapped(object? sender, TappedEventArgs e) => _ = CerrarAsync();

    protected override bool OnBackButtonPressed()
    {
        _ = CerrarAsync();
        return true;
    }

    private async Task CerrarAsync()
    {
        if (_cerrando) return;
        _cerrando = true;
        this.AbortAnimation(Movimiento);
        try
        {
            var desvanecido = new TaskCompletionSource();
            new Animation(v => { _opacidadFondo = Raiz.Opacity = v; PintarFondo(); }, _opacidadFondo, 0)
                .Commit(this, Aparicion, 16, 120, finished: (_, _) => desvanecido.TrySetResult());
            await desvanecido.Task;
            await Navigation.PopModalAsync(false);
        }
        catch (Exception ex)
        {
            MauiProgram.Services.GetRequiredService<IServicioLogs>()
                .Error($"[VisorImagen] No se pudo cerrar: {ex.GetType().Name} - {ex.Message}");
        }
        finally
        {
            _cerrado.TrySetResult();
        }
    }
}
