using System.Net;
using System.Text.RegularExpressions;

namespace Contabee.Api;

public static class Extensiones
{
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
