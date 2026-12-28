using System.Diagnostics;
using ContaBee.Services;
using ContaBeeMovil.Services.Dev;

namespace ContaBeeMovil.Services;

public interface IServicioSalud
{
    Task<bool> VerificarServiciosAsync();

    /// <summary>
    /// Mantiene prendidos los pods del API mientras la app está al frente (App.OnStart/OnResume).
    /// </summary>
    void IniciarCalentamiento();

    /// <summary>Detiene el calentamiento al pasar a segundo plano (App.OnSleep).</summary>
    void DetenerCalentamiento();

    /// <summary>
    /// Despierta el pod de correos. Se llama al entrar a las pantallas cuya respuesta depende
    /// de él; no va en el ciclo general para no pagarlo encendido sin necesidad.
    /// </summary>
    void DespertarCorreos();
}

public class ServicioSalud(IHttpClientFactory factory, IServicioLogs logs) : IServicioSalud
{
    // Azure apaga un pod tras ~5 min sin tráfico y tarda ~30 s en prenderlo; como los pods
    // se llaman entre sí, una llamada del usuario encadena varios arranques en frío en serie.
    // Pegarle a todos en paralelo al abrir la app, y cada 4 min mientras siga al frente,
    // hace que el usuario los encuentre ya prendidos.
    private static readonly TimeSpan _intervaloCalentamiento = TimeSpan.FromMinutes(4);

    private const int MaxReintentos = 3;
    private static readonly TimeSpan _esperaReintento = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan _esperaSinRed = TimeSpan.FromSeconds(5);

    // Holgado a propósito: un pod dormido tarda ~30 s en contestar y eso no es estar caído.
    private static readonly TimeSpan _limiteArranque = TimeSpan.FromSeconds(60);

    private readonly Lock _lock = new();
    private CancellationTokenSource? _ciclo;
    private DateTime _siguientePing = DateTime.MinValue;

    private static string[] Endpoints()
    {
        var config = ServicioConfiguracion.Actual;
        return
        [
            $"{config.UrlIdentity}health",
            $"{config.UrlCrm}health",
            $"{config.UrlTranscript}health",
            $"{config.UrlEcommerce}health",
        ];
    }

    public Task<bool> VerificarServiciosAsync() => PingAsync(Endpoints(), CancellationToken.None);

    public void IniciarCalentamiento()
    {
        CancellationToken token;
        lock (_lock)
        {
            _ciclo?.Cancel();
            _ciclo = new CancellationTokenSource();
            token = _ciclo.Token;
        }
        _ = CicloCalentamientoAsync(token);
    }

    public void DetenerCalentamiento()
    {
        lock (_lock)
        {
            _ciclo?.Cancel();
            _ciclo = null;
        }
    }

    public void DespertarCorreos() =>
        _ = PingAsync([$"{ServicioConfiguracion.Actual.UrlComunicaciones}health"], CancellationToken.None);

    private async Task CicloCalentamientoAsync(CancellationToken token)
    {
        int fallos = 0;
        try
        {
            while (true)
            {
                // Cámara, selector de fotos y share disparan OnSleep/OnResume seguidos: si el
                // último ping es reciente, se espera a que toque en vez de mandar una ráfaga.
                var espera = _siguientePing - DateTime.UtcNow;
                if (espera > TimeSpan.Zero)
                    await Task.Delay(espera, token);

                // Sin red no se pierde el turno: el ping sale en cuanto vuelva la conexión.
                var access = Connectivity.Current.NetworkAccess;
                if (access is not NetworkAccess.Internet and not NetworkAccess.ConstrainedInternet)
                {
                    await Task.Delay(_esperaSinRed, token);
                    continue;
                }

                // Se agenda antes de llamar: aunque OnSleep cancele el ping, Azure ya recibió
                // la petición y el pod despierta igual (medido en producción).
                _siguientePing = DateTime.UtcNow + _intervaloCalentamiento;

                fallos = await PingAsync(Endpoints(), token) ? 0 : fallos + 1;
                if (fallos is > 0 and <= MaxReintentos)
                    _siguientePing = DateTime.UtcNow + _esperaReintento;
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            logs.Warn($"[Salud] Calentamiento detenido: {ex.Message}");
        }
    }

    /// <summary>true si todos respondieron bien.</summary>
    private async Task<bool> PingAsync(string[] endpoints, CancellationToken token)
    {
        // Sin AuthHandler: no toca tokens ni el InterruptorApi.
        var client = factory.CreateClient();
        client.Timeout = _limiteArranque;

        // Todos en paralelo y directo a cada pod. No se usa {transcript}/diagnostico: recorre
        // los hosts de Consul uno tras otro, así que su respuesta tarda la suma de los arranques.
        var resultados = await Task.WhenAll(endpoints.Select(async url =>
        {
            var reloj = Stopwatch.StartNew();
            var ruta = new Uri(url).AbsolutePath;
            try
            {
                using var res = await client.GetAsync(url, token);
                return (Ok: res.IsSuccessStatusCode, Detalle: $"{ruta} {(int)res.StatusCode} {reloj.ElapsedMilliseconds}ms");
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                return (Ok: false, Detalle: $"{ruta} {ex.GetType().Name} {reloj.ElapsedMilliseconds}ms");
            }
        }));

        logs.Info($"[Salud] Ping: {string.Join(", ", resultados.Select(r => r.Detalle))}");
        return resultados.All(r => r.Ok);
    }
}
