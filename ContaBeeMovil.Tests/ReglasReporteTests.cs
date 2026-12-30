using ContaBeeMovil.Pages.Reportes;
using Xunit;

namespace ContaBeeMovil.Tests;

public class ReglasReporteTests
{
    // 1 de enero de 2027 a las 03:00 UTC: en México todavía es diciembre de 2026.
    private static readonly DateTime FinDeAno = new(2027, 1, 1, 3, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(2024, 12, false)]   // antes de lo que acepta el servidor
    [InlineData(2025, 1, true)]
    [InlineData(2026, 12, true)]    // mes en curso en México
    [InlineData(2027, 1, false)]    // ya empezó en UTC, no en México
    [InlineData(2026, 0, false)]
    [InlineData(2025, 13, false)]
    public void SoloAceptaDeEnero2025AlMesActualEnMexico(int ano, int mes, bool esperado) =>
        Assert.Equal(esperado, ReglasReporte.EsPeriodoValido(ano, mes, FinDeAno));

    [Theory]
    [InlineData("ana@x.com", true)]
    [InlineData("ana@x.com,luis@x.com", true)]
    [InlineData("ana@x.com,ANA@x.com", false)]   // repetido
    [InlineData("ana@x", false)]
    [InlineData("", false)]
    public void PideCorreosValidosYSinRepetir(string correos, bool sirven) =>
        Assert.Equal(sirven, ReglasReporte.ValidarCorreos(correos.Split(',', StringSplitOptions.RemoveEmptyEntries)) is null);
}
