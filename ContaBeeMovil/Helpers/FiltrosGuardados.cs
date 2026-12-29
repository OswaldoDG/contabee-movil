using ContaBeeMovil.Services.Device;
using Newtonsoft.Json;

namespace ContaBeeMovil.Helpers;

/// <summary>Filtros de una lista, guardados en el celular por cada cuenta fiscal.</summary>
internal static class FiltrosGuardados
{
    public const string Devoluciones   = "FiltrosDevoluciones_UltimaConsulta";
    public const string Comprobaciones = "FiltrosComprobaciones_UltimaConsulta";
    public const string Equipo         = "FiltrosEquipo_UltimaConsulta";

    public static T? Leer<T>(string lista) where T : class
    {
        if (AppState.Instance.CuentaFiscalActual?.CuentaFiscalId is not Guid cuenta) return null;
        var json = Preferences.Default.Get($"{lista}_{cuenta}", string.Empty);
        return string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<T>(json);
    }

    public static void Guardar(string lista, object filtros)
    {
        if (AppState.Instance.CuentaFiscalActual?.CuentaFiscalId is Guid cuenta)
            Preferences.Default.Set($"{lista}_{cuenta}", JsonConvert.SerializeObject(filtros));
    }

    /// <summary>Al entrar o salir de la sesión, Devoluciones y Comprobaciones empiezan sin filtros.</summary>
    public static void LimpiarAlCambiarSesion()
    {
        var cuentas = (AppState.Instance.CuentasFiscales ?? []).Select(c => c.CuentaFiscalId).ToHashSet();
        if (AppState.Instance.CuentaFiscalActual is { } actual)
            cuentas.Add(actual.CuentaFiscalId);

        foreach (var cuenta in cuentas)
        {
            Preferences.Default.Remove($"{Devoluciones}_{cuenta}");
            Preferences.Default.Remove($"{Comprobaciones}_{cuenta}");
        }
    }
}
