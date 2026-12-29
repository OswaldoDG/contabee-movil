namespace ContaBeeMovil.Helpers;

/// <summary>
/// Señales de que quien usa la Vista básica ya necesita la completa. Los créditos de Colaboración y
/// el equipo son de cada RFC, y valen null mientras no llegan del servidor.
/// </summary>
public record SenalesModoCompleto(Guid? Rfc, bool? Colaboracion, bool? Equipo, bool Vinculado)
{
    /// <summary>
    /// Motivo para volver a la vista completa (o null) y las señales a comparar la próxima vez. Solo
    /// cuenta lo que cambió en el mismo RFC: lo que ya tenía otro al cambiarse a él no es nuevo.
    /// </summary>
    public (string? Motivo, SenalesModoCompleto Vigentes) Comparar(SenalesModoCompleto previas)
    {
        // Si antes no había RFC, este es el primero que registra y sus créditos sí son nuevos.
        if (previas.Rfc is not null && previas.Rfc != Rfc)
            previas = previas with { Colaboracion = null, Equipo = null };

        var motivo =
            Colaboracion == true && previas.Colaboracion == false ? "para que uses tus créditos de Colaboración"
            : Vinculado && !previas.Vinculado                     ? "porque te vinculaste a una cuenta"
            : Equipo == true && previas.Equipo == false           ? "porque tu cuenta ya tiene equipo"
            : null;

        return (motivo, this with
        {
            Colaboracion = Colaboracion ?? previas.Colaboracion,
            Equipo       = Equipo ?? previas.Equipo,
        });
    }
}
