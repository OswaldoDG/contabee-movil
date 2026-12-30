using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using ContaBeeMovil.Models;
using ContaBeeMovil.Services;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Device;
using ContaBeeMovil.Services.Notifications;

namespace ContaBeeMovil.Pages.Dev;

/// <summary>Opción de tipo en la barra de filtros. Nivel null = todos.</summary>
public partial class FiltroLogs(string nombre, string? nivel, int columna) : ObservableObject
{
    public string? Nivel { get; } = nivel;
    public int Columna { get; } = columna;
    public string Texto => $"{nombre} {Cuenta}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Texto))]
    private int _cuenta;

    [ObservableProperty] private bool _seleccionado;
}

public partial class LogsPage : ContentPage
{
    private readonly IServicioLogs _servicioLogs;
    private readonly IServicioToast _servicioToast;
    private readonly IServicioAlerta _servicioAlerta;

    private FiltroLogs _filtro;
    private string _busqueda = string.Empty;
    private bool _alInicio = true;

    public List<FiltroLogs> Filtros { get; } =
    [
        new("Todos", null, 0) { Seleccionado = true },
        new("Errores", "ERROR", 1),
        new("Avisos", "WARN", 2),
        new("Info", "INFO", 3)
    ];

    public ObservableCollection<LogEntrada> Visibles { get; private set; } = [];

    public LogsPage(IServicioLogs servicioLogs, IServicioToast servicioToast, IServicioAlerta servicioAlerta)
    {
        InitializeComponent();
        _servicioLogs = servicioLogs;
        _servicioToast = servicioToast;
        _servicioAlerta = servicioAlerta;
        _filtro = Filtros[0];
        BindingContext = this;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        AppState.Instance.Logs.CollectionChanged += OnLogsCambiaron;
        Filtrar();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        AppState.Instance.Logs.CollectionChanged -= OnLogsCambiaron;
    }

    private void Filtrar()
    {
        Visibles = [.. AppState.Instance.Logs.Where(l => l.Coincide(_filtro.Nivel, _busqueda))];
        OnPropertyChanged(nameof(Visibles));
        _alInicio = true;
        ActualizarCuentas();
    }

    // Los registros llegan mientras se lee: se agregan uno por uno para no perder el lugar en la lista.
    private void OnLogsCambiaron(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
            Visibles.Clear();

        foreach (var vieja in e.OldItems?.OfType<LogEntrada>() ?? [])
            Visibles.Remove(vieja);

        bool seguirInicio = _alInicio;
        foreach (var nueva in e.NewItems?.OfType<LogEntrada>() ?? [])
            if (nueva.Coincide(_filtro.Nivel, _busqueda))
                Visibles.Insert(0, nueva);

        // Quien está viendo lo más reciente ve también lo que va llegando.
        if (seguirInicio && Visibles.Count > 0)
            Lista.ScrollTo(0, position: ScrollToPosition.Start, animate: false);

        ActualizarCuentas();
    }

    private void OnListaScrolled(object? sender, ItemsViewScrolledEventArgs e) => _alInicio = e.FirstVisibleItemIndex <= 0;

    private void ActualizarCuentas()
    {
        var logs = AppState.Instance.Logs;
        foreach (var filtro in Filtros)
            filtro.Cuenta = logs.Count(l => l.Coincide(filtro.Nivel, _busqueda));

        Vacio.Texto = logs.Count == 0 ? "Sin registros" : "Sin resultados";
    }

    private void OnFiltroTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not BindableObject { BindingContext: FiltroLogs elegido }) return;

        _filtro = elegido;
        foreach (var filtro in Filtros)
            filtro.Seleccionado = filtro == elegido;
        Filtrar();
    }

    private void OnBusquedaCambio(object? sender, TextChangedEventArgs e)
    {
        _busqueda = e.NewTextValue ?? string.Empty;
        Filtrar();
    }

    private void OnRegistroTapped(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: LogEntrada entrada })
            entrada.Abierta = !entrada.Abierta;
    }

    private async void OnCopiarTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not BindableObject { BindingContext: LogEntrada entrada }) return;

        await Clipboard.Default.SetTextAsync(entrada.TextoCompleto);
        await _servicioToast.MostrarAsync("Copiado al portapapeles");
    }

    private async void OnCompartirClicked(object? sender, EventArgs e)
    {
        var archivo = _servicioLogs.ArchivoDelDia;
        if (!File.Exists(archivo))
        {
            await _servicioToast.MostrarAsync("Todavía no hay registros de hoy.", ToastIcono.Warning);
            return;
        }

        try
        {
            await Share.Default.RequestAsync(new ShareFileRequest("Logs de ContaBee", new ShareFile(archivo, "text/plain")));
        }
        catch (Exception ex)
        {
            _servicioLogs.Error($"[Logs] Compartir: {ex.GetType().Name}: {ex.Message}");
            await _servicioToast.MostrarAsync("No pudimos compartir el archivo.", ToastIcono.Error);
        }
    }

    private async void OnBorrarClicked(object? sender, EventArgs e)
    {
        if (AppState.Instance.Logs.Count == 0) return;

        bool confirmar = await _servicioAlerta.MostrarAsync(
            "Borrar registros",
            "Se quitarán de esta pantalla. El archivo del día se conserva y lo puedes compartir.",
            confirmarText: "Borrar");

        if (confirmar) _servicioLogs.Limpiar();
    }
}
