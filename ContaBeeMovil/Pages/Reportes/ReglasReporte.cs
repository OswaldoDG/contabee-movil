using System.Globalization;
using ContaBeeMovil.Helpers;

namespace ContaBeeMovil.Pages.Reportes;

/// <summary>
/// Reglas puras de los reportes de capturas: periodo permitido, correos y textos.
/// Sin dependencias de UI para poder probarlas sin pantalla.
/// </summary>
public static class ReglasReporte
{
    /// <summary>Primer año que el back acepta.</summary>
    public const int AnoInicial = 2025;

    private static readonly string[] Meses =
    [
        "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
        "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"
    ];

    private static readonly CultureInfo CulturaMx = new("es-MX");

    /// <summary>Hoy en hora de México (UTC-6 fijo, igual que el back).</summary>
    public static DateTime HoyMexico(DateTime utcAhora) => utcAhora.AddHours(-6);

    /// <summary>Enero de 2025 al mes actual en hora de México.</summary>
    public static bool EsPeriodoValido(int ano, int mes, DateTime utcAhora)
    {
        var hoy = HoyMexico(utcAhora);
        if (ano < AnoInicial || ano > hoy.Year || mes < 1 || mes > 12) return false;
        return ano < hoy.Year || mes <= hoy.Month;
    }

    /// <summary>Null si los correos sirven; si no, el mensaje para el usuario.</summary>
    public static string? ValidarCorreos(IReadOnlyList<string> correos)
    {
        if (correos.Count == 0) return "Agrega al menos un correo.";

        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var original in correos)
        {
            var correo = original.Trim();
            if (!CorreosInvitacion.EsValido(correo)) return $"El correo '{correo}' no es válido.";
            if (!vistos.Add(correo)) return $"El correo '{correo}' está repetido.";
        }
        return null;
    }

    /// <summary>"Enero" … "Diciembre".</summary>
    public static string NombreMes(int mes) => Meses[mes - 1];

    public static string NombreArchivo(int ano, int mes) => $"Reporte-facturacion-{ano:D4}-{mes:D2}.xlsx";

    /// <summary>"hoy 10:42", "ayer 09:15" o "20 nov".</summary>
    public static string FechaPedido(DateTimeOffset fecha, DateTime ahoraLocal)
    {
        var local = fecha.ToLocalTime().DateTime;
        if (local.Date == ahoraLocal.Date) return $"hoy {local:HH:mm}";
        if (local.Date == ahoraLocal.Date.AddDays(-1)) return $"ayer {local:HH:mm}";
        return local.ToString("d MMM", CulturaMx).TrimEnd('.');
    }
}
