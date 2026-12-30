using System.Collections.ObjectModel;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using ContaBeeMovil.Models;
using ContaBeeMovil.Services;
using ContaBeeMovil.Services.Device;
using ContaBeeMovil.Services.Notifications;
using ContaBeeMovil.Views;

namespace ContaBeeMovil.Pages.Perfil;

public partial class TarjetasPage : ContentPage
{
    private readonly IServicioSesion _sesion;
    private readonly IServicioAlerta _servicioAlerta;
    private readonly ObservableCollection<TarjetaModel> _tarjetas = new();

    // Evita re-entradas mientras hay un popup activo
    private bool _enCRUD = false;

    private static readonly PopupOptions _popupOpts = new()
    {
        PageOverlayColor = Color.FromArgb("#66000000"),
        CanBeDismissedByTappingOutsideOfPopup = false,
    };

    private readonly IServicioToast _toast;

    public TarjetasPage(IServicioSesion sesion, IServicioAlerta servicioAlerta, IServicioToast toast)
    {
        InitializeComponent();
        _sesion = sesion;
        _servicioAlerta = servicioAlerta;
        _toast = toast;
        ListaTarjetas.ItemsSource = _tarjetas;
    }

    // ── Ciclo de vida ─────────────────────────────────────────────────────────

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (_enCRUD) return;
        CargarTarjetas();

        if (_sesion.TarjetasSinSincronizar)
            _ = _toast.MostrarAsync("No se pudieron sincronizar tus tarjetas", ToastIcono.Warning, ToastPosicion.Bottom);
    }

    // ── Carga desde AppState ──────────────────────────────────────────────────

    private void CargarTarjetas()
    {
        var info      = DeviceDisplay.MainDisplayInfo;
        double density    = info.Density > 0 ? info.Density : 1;
        double cardWidth  = (info.Width / density) - 32;
        double swipeWidth = cardWidth * 0.75;

        _tarjetas.Clear();
        foreach (var t in AppState.Instance.Tarjetas ?? Enumerable.Empty<TarjetaModel>())
        {
            t.SwipeItemWidth = swipeWidth;
            t.DeleteCommand  = new Command(async () => await EliminarTarjetaAsync(t));
            _tarjetas.Add(t);
        }

        ActualizarVisibilidad();
    }

    // ── Muestra lista o placeholder según haya tarjetas ───────────────────────

    private void ActualizarVisibilidad()
    {
        var hayTarjetas = _tarjetas.Count > 0;

        ListaTarjetas.IsVisible = hayTarjetas;
        EmptyLayout.IsVisible   = !hayTarjetas;
    }

    // ── Guarda en SecureStorage y AppState ───────────────────────────────────

    private async Task SincronizarAsync()
        => await _sesion.GuardarTarjetasAsync(_tarjetas.ToList());

    // ── Eliminar ─────────────────────────────────────────────────────────────

    private async Task EliminarTarjetaAsync(TarjetaModel tarjeta)
    {
        bool confirmar = await _servicioAlerta.MostrarAsync(
            "Eliminar tarjeta",
            $"¿Deseas eliminar la tarjeta \"{tarjeta.Alias}\"?",
            confirmarText: "Eliminar", cancelarText: "Cancelar");

        if (confirmar)
        {
            _tarjetas.Remove(tarjeta);
            ActualizarVisibilidad();
            LoadingOverlay.IsVisible = true;
            try   { await SincronizarAsync(); }
            finally { LoadingOverlay.IsVisible = false; }
        }
    }

    // ── Agregar ───────────────────────────────────────────────────────────────

    private async void OnAgregarTarjeta(object sender, EventArgs e)
    {
        if (_enCRUD) return;
        _enCRUD = true;
        try
        {
            TarjetaModel? nueva = null;
            await this.ShowPopupAsync(
                new TarjetaFormPopup(result => nueva = result),
                _popupOpts,
                CancellationToken.None);

            if (nueva is not null)
            {
                // Antes de agregar: iOS mide mal una tarjeta que entra a la lista oculta.
                ListaTarjetas.IsVisible = true;
                _tarjetas.Add(nueva);
                ActualizarVisibilidad();
                await SincronizarAsync();
                CargarTarjetas(); // sin esto, la tarjeta nueva no se puede deslizar para borrar
            }
        }
        finally
        {
            _enCRUD = false;
        }
    }

    // ── Editar ────────────────────────────────────────────────────────────────

    private async void OnEditarTarjeta(object sender, TappedEventArgs e)
    {
        if (e.Parameter is not TarjetaModel tarjeta) return;
        if (_enCRUD) return;
        _enCRUD = true;
        try
        {
            TarjetaModel? actualizada = null;
            await this.ShowPopupAsync(
                new TarjetaFormPopup(result => actualizada = result, tarjeta),
                _popupOpts,
                CancellationToken.None);

            if (actualizada is not null)
            {
                var existente = _tarjetas.FirstOrDefault(t => t.Id == actualizada.Id);
                if (existente != null)
                {
                    var index = _tarjetas.IndexOf(existente);
                    _tarjetas.RemoveAt(index);
                    _tarjetas.Insert(index, actualizada);
                }
                await SincronizarAsync();
                CargarTarjetas();
            }
        }
        finally
        {
            _enCRUD = false;
        }
    }
}
