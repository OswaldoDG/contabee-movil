namespace ContaBeeMovil.Helpers;

/// <summary>Requisitos de una contraseña nueva. Los usan la lista en pantalla y los botones que la guardan.</summary>
public static class RequisitosContrasena
{
    public static bool TieneLongitud(string texto) => texto.Length >= 6;
    public static bool TieneMayuscula(string texto) => texto.Any(char.IsUpper);
    public static bool TieneNumero(string texto) => texto.Any(char.IsDigit);
    public static bool TieneEspecial(string texto) => texto.IndexOfAny(['@', '#', '$', '%', '&', '.', '_']) >= 0;

    public static bool Cumple(string? texto) =>
        texto is not null && TieneLongitud(texto) && TieneMayuscula(texto) && TieneNumero(texto) && TieneEspecial(texto);
}
