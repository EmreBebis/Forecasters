using NUnit.Framework;
using Forecasters.Kurallar;

public class HaritaTestleri
{
    private static Koordinat K(int x, int z) => new Koordinat(x, z);

    [Test]
    public void BosHaritadaBitisikAdimGecerli()
    {
        var h = new Harita(10, 10);
        Assert.IsTrue(h.TemelAdimGecerliMi(K(4, 4), K(5, 4)));
        Assert.IsTrue(h.TemelAdimGecerliMi(K(4, 4), K(4, 3)));
    }

    [Test]
    public void CaprazVeUzakAdimGecersiz()
    {
        var h = new Harita(10, 10);
        Assert.IsFalse(h.TemelAdimGecerliMi(K(4, 4), K(5, 5)));
        Assert.IsFalse(h.TemelAdimGecerliMi(K(4, 4), K(6, 4)));
        Assert.IsFalse(h.TemelAdimGecerliMi(K(4, 4), K(4, 4)));
    }

    [Test]
    public void HaritaDisinaCikilamaz()
    {
        var h = new Harita(10, 10);
        Assert.IsFalse(h.TemelAdimGecerliMi(K(0, 0), K(-1, 0)));
        Assert.IsFalse(h.TemelAdimGecerliMi(K(9, 9), K(9, 10)));
    }

    [Test]
    public void CukurVeTamBlokUzerineYurunemez()
    {
        var h = new Harita(10, 10);
        h.KareTipiAyarla(K(5, 4), KareTipi.TamBlok);
        h.KareTipiAyarla(K(3, 4), KareTipi.Cukur);
        Assert.IsFalse(h.TemelAdimGecerliMi(K(4, 4), K(5, 4)));
        Assert.IsFalse(h.TemelAdimGecerliMi(K(4, 4), K(3, 4)));
    }

    [Test]
    public void KenarDuvariHerIkiYondenEngeller()
    {
        var h = new Harita(10, 10);
        h.DuvarEkle(K(2, 2), Kenar.Bati);
        Assert.IsFalse(h.TemelAdimGecerliMi(K(2, 2), K(1, 2)));
        Assert.IsFalse(h.TemelAdimGecerliMi(K(1, 2), K(2, 2)));
        Assert.IsTrue(h.TemelAdimGecerliMi(K(2, 2), K(2, 3)));
    }

    [Test]
    public void KomsuKareninKarsiKenarindakiDuvarDaEngeller()
    {
        var h = new Harita(10, 10);
        h.DuvarEkle(K(2, 1), Kenar.Kuzey);
        Assert.IsFalse(h.TemelAdimGecerliMi(K(2, 2), K(2, 1)));
    }

    [Test]
    public void ChebyshevCaprazAdimiBirSayar()
    {
        Assert.AreEqual(1, Koordinat.Chebyshev(K(0, 0), K(1, 1)));
        Assert.AreEqual(7, Koordinat.Chebyshev(K(0, 0), K(7, 3)));
    }
}
