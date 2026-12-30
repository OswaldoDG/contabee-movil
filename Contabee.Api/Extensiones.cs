using System.Net;
using System.Text.RegularExpressions;

namespace Contabee.Api;

public static class Extensiones
{
    /// <summary>
    /// Error de una respuesta del back con cuerpo de texto plano "CODIGO: mensaje".
    /// El mensaje se muestra tal cual al usuario.
    /// </summary>
    public static ErrorProceso ErrorDeApi(this ApiException ex, string origen)
    {
        var cuerpo = ex.Response?.Trim() ?? string.Empty;

        // Si el back lo manda como string JSON llega entre comillas y con escapes Unicode (p. ej. \u00e9).
        if (cuerpo.StartsWith('"'))
        {
            try { cuerpo = Newtonsoft.Json.JsonConvert.DeserializeObject<string>(cuerpo)?.Trim() ?? string.Empty; }
            catch (Newtonsoft.Json.JsonException) { cuerpo = cuerpo.Trim('"'); }
        }
        // ProblemDetails real (p. ej. 401 del framework): se usa su texto, no el JSON crudo.
        else if (cuerpo.StartsWith('{'))
        {
            try
            {
                var json = Newtonsoft.Json.Linq.JObject.Parse(cuerpo);
                cuerpo = (json.Value<string>("detail") ?? json.Value<string>("title") ?? string.Empty).Trim();
            }
            catch (Newtonsoft.Json.JsonException) { cuerpo = string.Empty; }
        }

        var separador = cuerpo.IndexOf(": ", StringComparison.Ordinal);

        string codigo = separador >= 0 ? cuerpo[..separador].Trim() : string.Empty;
        string mensaje = separador >= 0 ? cuerpo[(separador + 2)..].Trim() : cuerpo;

        if (string.IsNullOrEmpty(mensaje))
        {
            mensaje = ex.StatusCode == (int)HttpStatusCode.ServiceUnavailable
                ? "El servicio no está disponible. Intenta más tarde."
                : "No pudimos completar la operación. Intenta más tarde.";
        }

        return new ErrorProceso
        {
            HttpCode = (HttpStatusCode)ex.StatusCode,
            Codigo = codigo,
            Mensaje = mensaje,
            Origen = origen
        };
    }

    /// <summary>
    /// Error genérico.
    /// </summary>
    /// <param name="exception"></param>
    /// <returns></returns>
    public static ErrorProceso ErrorGenerico(this Exception exception, string origen)
    {
        //return new ErrorProceso() { HttpCode = HttpStatusCode.InternalServerError, Mensaje = exception.Message, Origen = origen};
        string rawError = exception.Message;

        // 1. Intentamos extraer el código y el mensaje real del string sucio
        var statusMatch = Regex.Match(rawError, @"Status:\s*(\d+)");
        var messageMatch = Regex.Match(rawError, @":\s*([^""]+)""?$");

        // 2. Si encontramos un código numérico, lo convertimos a HttpStatusCode
        // Si no, por defecto usamos InternalServerError (500)
        HttpStatusCode code = statusMatch.Success
            ? (HttpStatusCode)int.Parse(statusMatch.Groups[1].Value)
            : HttpStatusCode.InternalServerError;

        // 3. Si encontramos el mensaje limpio (ej: "Email no encontrado"), lo usamos.
        // Sin código, el servidor no contestó: el texto de la excepción es técnico y en inglés ("Canceled").
        string mensajeLimpio = !statusMatch.Success ? "El servidor no respondió. Intenta de nuevo."
            : messageMatch.Success ? messageMatch.Groups[1].Value.Trim()
            : rawError;

        return new ErrorProceso()
        {
            HttpCode = code,
            Mensaje = mensajeLimpio,
            Origen = statusMatch.Success ? origen : $"{origen} ({exception.GetType().Name}: {rawError})"
        };
    }

    public static TDestino MapearA<TDestino>(object origen) where TDestino : new()
    {
        var destino = new TDestino();
        var propsOrigen = origen.GetType().GetProperties();
        var propsDestino = typeof(TDestino).GetProperties();

        foreach (var po in propsOrigen)
        {
            var pd = propsDestino.FirstOrDefault(p => p.Name == po.Name && p.PropertyType == po.PropertyType);
            if (pd != null && pd.CanWrite)
                pd.SetValue(destino, po.GetValue(origen));
        }
        return destino;
    }
}
