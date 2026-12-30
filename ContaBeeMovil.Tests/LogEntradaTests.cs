using ContaBeeMovil.Models;
using Xunit;

namespace ContaBeeMovil.Tests;

public class LogEntradaTests
{
    [Theory]
    [InlineData("[Login] Token renovado", "Login", "Token renovado")]
    [InlineData("[Salud] error\nsegunda línea [x]", "Salud", "error\nsegunda línea [x]")]
    [InlineData("Sin corchetes [aquí]", "General", "Sin corchetes [aquí]")]
    [InlineData("", "General", "")]
    public void SeparaElOrigenDelMensaje(string mensaje, string origen, string detalle)
    {
        var entrada = new LogEntrada("INFO", "10:00:00", mensaje);

        Assert.Equal(origen, entrada.Origen);
        Assert.Equal(detalle, entrada.Detalle);
        Assert.Equal($"[10:00:00] [INFO] {mensaje}", entrada.TextoCompleto);
    }

    [Theory]
    [InlineData(null, "", true)]
    [InlineData("ERROR", "", true)]
    [InlineData("WARN", "", false)]
    [InlineData(null, " cámara ", true)]    // sin importar espacios alrededor
    [InlineData(null, "qrpage", true)]      // ni mayúsculas; también busca en el origen
    [InlineData("ERROR", "cupón", false)]
    public void FiltraPorNivelYTexto(string? nivel, string busqueda, bool esperado) =>
        Assert.Equal(esperado, new LogEntrada("ERROR", "10:00:00", "[QRPage] No abrió la cámara").Coincide(nivel, busqueda));
}
