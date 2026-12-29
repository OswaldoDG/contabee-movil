using ContaBeeMovil.Helpers;
using Xunit;

namespace ContaBeeMovil.Tests;

public class RequisitosContrasenaTests
{
    [Theory]
    [InlineData("Abc12.", true)]
    [InlineData("Ab12.", false)]    // 5 caracteres
    [InlineData("abc12.", false)]   // sin mayúscula
    [InlineData("Abcde.", false)]   // sin número
    [InlineData("Abc123", false)]   // sin carácter especial
    [InlineData("Abc12!", false)]   // "!" no está entre los permitidos
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ExigeLosCuatroRequisitos(string? contrasena, bool esperado) =>
        Assert.Equal(esperado, RequisitosContrasena.Cumple(contrasena));
}
