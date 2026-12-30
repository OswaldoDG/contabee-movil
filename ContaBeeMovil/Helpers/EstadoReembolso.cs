using Contabee.Api.Transcript;

namespace ContaBeeMovil.Helpers;

/// <summary>Texto de un estado: el servidor los nombra en femenino, por "devolución".</summary>
public static class EstadoReembolso
{
    public static string Texto(EstadoDevolucion estado) => estado switch
    {
        EstadoDevolucion.Creada    => "Creado",
        EstadoDevolucion.Admitida  => "Admitido",
        EstadoDevolucion.Aceptada  => "Aceptado",
        EstadoDevolucion.Declinada => "Declinado",
        _                          => estado.ToString()
    };
}
