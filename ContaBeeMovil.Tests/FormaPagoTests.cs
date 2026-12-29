using ContaBeeMovil.Helpers;
using Xunit;

namespace ContaBeeMovil.Tests;

public class FormaPagoTests
{
    [Theory]
    [InlineData("4", "4821", "Crédito •• 4821")]
    [InlineData("28", "0937", "Débito •• 0937")]
    [InlineData("4", "0000", "Crédito")] // la captura no eligió tarjeta
    [InlineData("4", "", "Crédito")]
    [InlineData("1", "", "Efectivo")]
    [InlineData("3", null, "Transferencia")]
    [InlineData("77", null, "")]
    public void Resumen(string clave, string? terminacion, string esperado) =>
        Assert.Equal(esperado, FormaPagoProvider.Resumen(clave, terminacion));
}
