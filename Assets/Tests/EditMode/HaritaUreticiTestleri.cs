using NUnit.Framework;
using UnityEngine;
using Forecasters.Kurallar;

// Rastgele dengeli harita (GDD 4.1) ve harita kaydı
public class HaritaUreticiTestleri
{
    private static Koordinat K(int x, int z) => new Koordinat(x, z);

    [Test]
    public void AyniTohum_AyniHarita_FarkliTohum_FarkliHarita()
    {
        var a = HaritaUretici.Uret(42);
        var b = HaritaUretici.Uret(42);
        var c = HaritaUretici.Uret(43);
        Assert.IsTrue(a.AyniMi(b));
        Assert.IsFalse(a.AyniMi(c));
    }

    [Test]
    public void YuzlerceHarita_BagliDengeliSinirlarIcinde_DogmaKarsiKoselerde()
    {
        var ay = new HaritaUretimAyarlari();
        int ikinciKosegen = 0;
        for (int tohum = 1; tohum <= 300; tohum++)
        {
            HaritaVerisi v = HaritaUretici.Uret(tohum, ay);
            Harita h = v.HaritaKur();
            Koordinat d1 = v.Dogma(1), d2 = v.Dogma(2);
            DengeRaporu r = HaritaUretici.Olc(h, d1, d2, ay);
            Assert.IsTrue(r.Bagli, $"tohum {tohum}: {r}");
            Assert.IsTrue(r.Dengeli, $"tohum {tohum}: {r}");

            // Doğma: karşı köşelerin 3x3 bölgesinde, iki köşegenden biri
            Assert.IsTrue(KoseBolgesinde(d1, ay) && KoseBolgesinde(d2, ay), $"tohum {tohum}: {d1} {d2}");
            Assert.IsTrue((d1.X < 5) != (d2.X < 5) && (d1.Z < 5) != (d2.Z < 5), $"tohum {tohum}: çapraz değil {d1} {d2}");
            if ((d1.X < 5) != (d1.Z < 5)) ikinciKosegen++;

            // Abartısız: sayılar sınırlar içinde
            int blok = 0, cukur = 0, duvar = 0;
            foreach (char c in v.kareler) { if (c == '#') blok++; else if (c == 'o') cukur++; }
            foreach (int d in v.duvarlar) duvar += BitSayisi(d);
            Assert.That(blok, Is.InRange(ay.minBlok, ay.maxBlok), $"tohum {tohum}");
            Assert.That(cukur, Is.InRange(ay.minCukur, ay.maxCukur), $"tohum {tohum}");
            Assert.That(duvar, Is.InRange(ay.minDuvar, ay.maxDuvar), $"tohum {tohum}");

            // Doğma kareleri ve bitişikleri boş
            foreach (Koordinat d in new[] { d1, d2 })
            {
                Assert.AreEqual(KareTipi.Normal, h.KareTipiAl(d));
                Assert.AreEqual(Kenar.Yok, h.DuvarlariAl(d));
            }
        }
        // İki köşegen de kullanılıyor
        Assert.That(ikinciKosegen, Is.InRange(60, 240));
    }

    [Test]
    public void DengeOlcumu_TekTarafaYigilmisHaritayiReddeder()
    {
        var h = new Harita(10, 10);
        // Oyuncu 1'in çevresi bloklarla dolu, oyuncu 2'ninki boş
        foreach (var k in new[] { K(1, 1), K(2, 2), K(0, 3), K(3, 0), K(2, 4), K(4, 2), K(3, 3) })
            h.KareTipiAyarla(k, KareTipi.TamBlok);
        DengeRaporu r = HaritaUretici.Olc(h, K(0, 0), K(9, 9));
        Assert.IsTrue(r.Bagli);
        Assert.IsFalse(r.Dengeli, r.ToString());
    }

    [Test]
    public void Baglilik_KapaliCepVarsaBagliDegil()
    {
        var h = new Harita(10, 10);
        // (5,5) dört yandan kapalı
        h.KareTipiAyarla(K(4, 5), KareTipi.TamBlok);
        h.KareTipiAyarla(K(6, 5), KareTipi.TamBlok);
        h.KareTipiAyarla(K(5, 4), KareTipi.Cukur);
        h.DuvarEkle(K(5, 5), Kenar.Kuzey);
        Assert.IsFalse(HaritaUretici.Olc(h, K(0, 0), K(9, 9)).Bagli);
    }

    [Test]
    public void HaritaVerisi_KayitVeJsonGeriDonusu()
    {
        var h = new Harita(10, 10);
        h.KareTipiAyarla(K(3, 4), KareTipi.TamBlok);
        h.KareTipiAyarla(K(7, 1), KareTipi.Cukur);
        h.DuvarEkle(K(2, 2), Kenar.Kuzey | Kenar.Dogu);
        var v = HaritaVerisi.Kaydet(h, K(1, 0), K(8, 9), 7);

        var json = JsonUtility.ToJson(v);
        var geri = JsonUtility.FromJson<HaritaVerisi>(json);
        Assert.IsTrue(v.AyniMi(geri));
        Harita h2 = geri.HaritaKur();
        Assert.AreEqual(KareTipi.TamBlok, h2.KareTipiAl(K(3, 4)));
        Assert.AreEqual(KareTipi.Cukur, h2.KareTipiAl(K(7, 1)));
        Assert.IsTrue(h2.ArasindaDuvarVar(K(2, 2), K(2, 3)));
        Assert.IsTrue(h2.ArasindaDuvarVar(K(2, 2), K(3, 2)));
        Assert.AreEqual(K(8, 9), geri.Dogma(2));
        Assert.AreEqual(7, geri.tohum);
    }

    private static bool KoseBolgesinde(Koordinat d, HaritaUretimAyarlari a)
    {
        bool x = d.X < a.dogmaBolgesi || d.X >= a.genislik - a.dogmaBolgesi;
        bool z = d.Z < a.dogmaBolgesi || d.Z >= a.uzunluk - a.dogmaBolgesi;
        return x && z;
    }

    private static int BitSayisi(int v)
    {
        int n = 0;
        while (v != 0) { n += v & 1; v >>= 1; }
        return n;
    }
}
