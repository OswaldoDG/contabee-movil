using ContaBeeMovil.Helpers;
using Xunit;

namespace ContaBeeMovil.Tests;

public class SenalesModoCompletoTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();

    // Pasa los vistazos en orden, como los ve MainTabbedPage, y devuelve los motivos que salieron.
    private static List<string> Motivos(SenalesModoCompleto inicial, params SenalesModoCompleto[] vistazos)
    {
        var motivos = new List<string>();
        foreach (var vistazo in vistazos)
        {
            (var motivo, inicial) = vistazo.Comparar(inicial);
            if (motivo is not null) motivos.Add(motivo);
        }
        return motivos;
    }

    [Fact]
    public void CambiarDeRfcNoQuitaLaVistaBasica() =>
        Assert.Empty(Motivos(
            new(A, false, false, false),
            new(B, null, null, false),    // la lista se vacía y la licencia aún es del otro RFC
            new(B, null, true, false),
            new(B, true, true, false),
            new(A, null, null, false),
            new(A, false, false, false),
            new(B, true, true, false)));  // sin pasar por el vistazo intermedio

    [Fact]
    public void CargarPorPrimeraVezNoEsNovedad() =>
        Assert.Empty(Motivos(new(A, null, null, true), [new(A, true, true, true)]));

    [Fact]
    public void UnaSenalNuevaEnElMismoRfcSiLaQuita()
    {
        Assert.Contains("Colaboración", Assert.Single(Motivos(new(A, false, false, false), [new(A, true, false, false)])));
        Assert.Contains("equipo", Assert.Single(Motivos(new(A, false, false, false), new(A, false, null, false), new(A, false, true, false))));
        Assert.Contains("vinculaste", Assert.Single(Motivos(new(A, false, false, false), [new(A, false, false, true)])));
    }

    [Fact]
    public void LosCreditosDelPrimerRfcSiLaQuitan() =>
        Assert.Contains("Colaboración", Assert.Single(Motivos(
            new(null, false, null, false), new(A, null, false, false), new(A, true, false, false))));
}
