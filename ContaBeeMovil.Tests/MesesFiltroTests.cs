using ContaBeeMovil.Helpers;
using Xunit;

namespace ContaBeeMovil.Tests;

public class MesesFiltroTests
{
    private static readonly DateTime Hoy = new(2027, 2, 28);

    [Fact]
    public void VaDelMesActualHastaEneroDelAnioPasado()
    {
        var textos = MesesFiltro.Disponibles(Hoy).Select(MesesFiltro.Texto).ToList();

        Assert.Equal(14, textos.Count);
        Assert.Equal(["Feb 2027", "Ene 2027", "Dic 2026", "Nov 2026"], textos.Take(4));
        Assert.Equal("Ene 2026", textos[^1]);
    }

    [Fact]
    public void LeeUnFiltroGuardado() =>
        Assert.Equal(new DateTime(2026, 12, 1), MesesFiltro.LeerGuardado("2026", 11, Hoy));

    [Theory]
    [InlineData("2025", 11)] // ya salió de la lista
    [InlineData("2027", 5)]  // futuro: la lista anterior sí lo permitía
    [InlineData(null, 0)]
    [InlineData("2026", -1)]
    public void SiElMesGuardadoNoEstaDaElActual(string? anio, int mes) =>
        Assert.Equal(new DateTime(2027, 2, 1), MesesFiltro.LeerGuardado(anio, mes, Hoy));
}
