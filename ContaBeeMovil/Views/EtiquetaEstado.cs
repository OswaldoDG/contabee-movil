using ContaBeeMovil.Helpers;

namespace ContaBeeMovil.Views;

/// <summary>Estado de una factura, devolución, comprobación o cupón: verde si terminó bien, rojo si no, y neutra si sigue abierta.</summary>
public class EtiquetaEstado : Border
{
    public static readonly BindableProperty EstadoProperty =
        BindableProperty.Create(nameof(Estado), typeof(string), typeof(EtiquetaEstado),
            propertyChanged: (b, _, _) => ((EtiquetaEstado)b).Pintar());

    public string? Estado
    {
        get => (string?)GetValue(EstadoProperty);
        set => SetValue(EstadoProperty, value);
    }

    private readonly Label _texto = new();

    public EtiquetaEstado()
    {
        Content = _texto;
        Pintar();
    }

    private void Pintar()
    {
        var (fondo, letra) = Estado switch
        {
            "Facturada" or "Aceptada" or "Cerrada" or "Aplicado" => ("EtiquetaOk", "EtiquetaTextoOk"),
            "No se pudo" or "Declinada" or "Cancelada"           => ("EtiquetaError", "EtiquetaTextoError"),
            _                                                    => ("Etiqueta", "EtiquetaTexto")
        };
        UIHelpers.AsignarEstilo(this, fondo);
        UIHelpers.AsignarEstilo(_texto, letra);
        _texto.Text = Estado;
    }
}
