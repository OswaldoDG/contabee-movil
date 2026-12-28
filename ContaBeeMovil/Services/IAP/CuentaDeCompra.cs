namespace ContaBeeMovil.Services.IAP;

/// <summary>Decide a qué RFC se acredita una compra recuperada.</summary>
public static class CuentaDeCompra
{
    /// <summary>
    /// Clave donde se guarda, antes de cobrar, el RFC que compra cada producto.
    /// shortcut: un RFC por producto, gana el último; si se necesita uno por compra, usar el identificador de cuenta de cada tienda.
    /// </summary>
    public static string Clave(string productId) => $"tienda.rfc_compra.{productId}";

    /// <param name="guardada">RFC con el que se hizo la compra; null si no se conoce.</param>
    /// <param name="actual">RFC seleccionado en la app.</param>
    /// <param name="propias">RFC donde el usuario es primario: los únicos que el backend acepta.</param>
    /// <param name="todas">Todos los RFC del usuario.</param>
    /// <returns>El RFC a acreditar, o null si no se puede saber sin riesgo de equivocarse.</returns>
    public static Guid? Resolver(Guid? guardada, Guid? actual, IReadOnlyCollection<Guid> propias, IReadOnlyCollection<Guid> todas)
    {
        if (guardada is { } compradora)
        {
            if (propias.Contains(compradora)) return compradora;
            if (!todas.Contains(compradora)) return null; // la hizo otro usuario en este celular
            // Vinculada pero no propia: el backend nunca la aceptará, se trata como desconocida.
        }

        if (actual is { } seleccionada && propias.Contains(seleccionada)) return seleccionada;
        return propias.Count == 1 ? propias.First() : null;
    }
}
