using Contabee.Api.abstractions;
using Contabee.Api.Crm;
using Contabee.Api.Ecommerce;
using ContaBeeMovil.Helpers;
using ContaBeeMovil.Services;
using ContaBeeMovil.Services.Dev;
using ContaBeeMovil.Services.Device;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace ContaBee.Pages.Cupones;

public class PaginaCuponesViewModel : INotifyPropertyChanged
{
    private readonly IServicioEcommerce _servicioEcommerce;
    private readonly IServicioSesion _servicioSesion;
    private readonly IServicioAlerta _servicioAlerta;
    private readonly IServicioLogs _logs;

    private bool _estaCargando;
    private string _codigoCupon = string.Empty;

    public bool EstaCargando
    {
        get => _estaCargando;
        set
        {
            if (_estaCargando == value) return;
            _estaCargando = value;
            OnPropertyChanged();
        }
    }

    public string CodigoCupon
    {
        get => _codigoCupon;
        set
        {
            if (_codigoCupon == value) return;
            _codigoCupon = value;
            OnPropertyChanged();
        }
    }

    public ObservableCollection<CuponUsuario> Cupones { get; } = [];

    private string _textoVacio = string.Empty;
    public string TextoVacio
    {
        get => _textoVacio;
        private set { _textoVacio = value; OnPropertyChanged(); }
    }

    private string _detalleVacio = string.Empty;
    public string DetalleVacio
    {
        get => _detalleVacio;
        private set { _detalleVacio = value; OnPropertyChanged(); }
    }

    // Una respuesta de otra cuenta, o anterior a aplicar un cupón, no se guarda ni se pinta.
    private int _versionCarga;

    public string TextoCuentaFiscalAplicacion
    {
        get
        {
            var cuenta = AppState.Instance.CuentaFiscalActual;
            if (cuenta is null) return "?";
            return string.IsNullOrWhiteSpace(cuenta.Rfc) ? "?" : cuenta.Rfc;
        }
    }

    public ICommand BuscarCuponCommand { get; }
    public ICommand AplicarCuponCommand { get; }

    public PaginaCuponesViewModel(
        IServicioEcommerce servicioEcommerce,
        IServicioSesion servicioSesion,
        IServicioAlerta servicioAlerta,
        IServicioLogs logs)
    {
        _servicioEcommerce = servicioEcommerce;
        _servicioSesion = servicioSesion;
        _servicioAlerta = servicioAlerta;
        _logs = logs;

        AppState.Instance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AppState.CuentaFiscalActual)
                or nameof(AppState.DireccionFiscalActual)
                or nameof(AppState.MostrarNombreFiscal))
            {
                OnPropertyChanged(nameof(TextoCuentaFiscalAplicacion));
            }

            if (e.PropertyName is nameof(AppState.CuentaFiscalActual))
            {
                _ = CargarCuponesAsync();
            }
        };

        BuscarCuponCommand = new Command(async () => await RegistrarCuponPorCodigoAsync());
        AplicarCuponCommand = new Command<CuponUsuario>(async item => await AplicarCuponAsync(item));
    }

    public async Task CargarCuponesAsync()
    {
        if (EstaCargando) return;

        var version = ++_versionCarga;
        var cfid = AppState.Instance.CuentaFiscalActual?.CuentaFiscalId;
        var clave = cfid is Guid id ? CacheConsultas.Clave(CacheConsultas.Cupones, id, "lista") : null;
        var guardados = clave is null ? null : CacheConsultas.Leer<List<CuponUsuario>>(clave)?.Datos;

        _logs.Info($"[Cupones] Cargando cupones (caché={guardados != null})");
        if (guardados != null)
            Pintar(guardados);

        // Con lo guardado en pantalla se actualiza en silencio.
        EstaCargando = guardados is null;
        var cambioDeCuenta = false;
        try
        {
            _ = await _servicioSesion.LeeIdDeDispositivo();
            var cupones = await _servicioEcommerce.CuponesUsuario(cfid);

            cambioDeCuenta = cfid != AppState.Instance.CuentaFiscalActual?.CuentaFiscalId;
            if (cambioDeCuenta || version != _versionCarga) return;

            if (cupones is null)
            {
                _logs.Warn($"[Cupones] No se pudieron consultar (caché={guardados != null})");
                if (guardados is null) PintarError();
                return;
            }

            if (clave != null)
                CacheConsultas.Guardar(clave, cupones);
            if (guardados is null || !CacheConsultas.SonIguales(cupones, guardados))
                Pintar(cupones);

            _logs.Info($"[Cupones] Cargados — count={Cupones.Count}");
        }
        catch (Exception ex)
        {
            _logs.Error($"[Cupones] Error al cargar: {ex.GetType().Name} - {ex.Message}");
            if (guardados is null && version == _versionCarga) PintarError();
        }
        finally
        {
            // Solo lo apaga quien lo encendió: puede haber un cupón aplicándose.
            if (guardados is null)
                EstaCargando = false;
        }

        // El cambio de cuenta se ignoró mientras el indicador estaba encendido.
        if (cambioDeCuenta && guardados is null)
            await CargarCuponesAsync();
    }

    private void PintarError()
    {
        TextoVacio = "No se pudieron cargar";
        DetalleVacio = "Intenta más tarde";
        Cupones.Clear();
    }

    private void Pintar(List<CuponUsuario> cupones)
    {
        TextoVacio = "Sin cupones";
        DetalleVacio = "Si tienes un código, búscalo arriba";
        Cupones.Clear();
        foreach (var item in cupones)
            Cupones.Add(item);
    }

    private async Task RegistrarCuponPorCodigoAsync()
    {
        if (EstaCargando) return;

        var codigo = CodigoCupon?.Trim();
        if (string.IsNullOrWhiteSpace(codigo))
        {
            await _servicioAlerta.MostrarAsync("Cupón", "Captura un código.", confirmarText: "OK", verBotonCancelar: false);
            return;
        }

        EstaCargando = true;
        try
        {            
            var registrado = await _servicioEcommerce.AplicarCupon(codigo, new ActivacionCuponDto
            {
                Codigo = codigo,
                Activar = false
            });

            if (registrado.Codigo is null || registrado.Aplicado)
            {
                _logs.Warn("[Cupones] Cupón no válido o ya aplicado");
                await _servicioAlerta.MostrarAsync("Cupón", "Cupón no válido", confirmarText: "OK", verBotonCancelar: false);
                return;
            }

            _logs.Info("[Cupones] Cupón registrado por código");
            CodigoCupon = string.Empty;
            CacheConsultas.Invalidar(CacheConsultas.Cupones);
            AppState.Instance.CuponesVersion++;   // el Dashboard recalcula su aviso de cupón
        }
        finally
        {
            EstaCargando = false;
        }

        await CargarCuponesAsync();
    }

    private async Task AplicarCuponAsync(CuponUsuario? item)
    {
        if (item is null || EstaCargando) return;

        var cuenta = AppState.Instance.CuentaFiscalActual;
        if (cuenta is null) return;

        EstaCargando = true;
        try
        {
            _ = await _servicioSesion.LeeIdDeDispositivo();

            var payload = new ActivacionCuponDto
            {
                Codigo = item.Codigo,
                UsuarioId = cuenta.UsuarioId.ToString(),
                Activar = true
            };

            if (item.TipoCuenta == TipoCuentaCupon.CuentaFiscal)
            {
                payload.CuentaFiscalId = cuenta.CuentaFiscalId.ToString();
            }

            var activacion = await _servicioEcommerce.AplicarCupon(item.Codigo, payload);

            if (activacion is null || !activacion.Aplicado)
            {
                _logs.Warn("[Cupones] No se pudo activar el cupón");
                await _servicioAlerta.MostrarAsync("Cupón", "No se pudo activar el cupón.", confirmarText: "OK", verBotonCancelar: false);
                return;
            }

            _logs.Info($"[Cupones] Cupón aplicado — tipo={item.TipoCuenta}");
            CacheConsultas.Invalidar(CacheConsultas.Cupones);
            AppState.Instance.CuponesVersion++;
        }
        finally
        {
            EstaCargando = false;
        }

        await Task.WhenAll(
            CargarCuponesAsync(),
            _servicioSesion.GetLicenciaAsync());
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}