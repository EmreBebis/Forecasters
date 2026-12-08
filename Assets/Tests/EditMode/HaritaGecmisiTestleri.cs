using NUnit.Framework;
using UnityEngine;
using Forecasters.Kurallar;

// Harita geçmişi: favori, silme, tekrar oynama, son 20 sınırı
public class HaritaGecmisiTestleri
{
    private static HaritaVerisi H(int tohum) => HaritaUretici.Uret(tohum);

    [Test]
    public void AyniHaritaTekrarOynaninca_YeniKayitAcilmaz_OneGelir()
    {
        var g = new HaritaGecmisi();
        var a = g.MacBasladi(H(1), "Büyücü", "Keskin Nişancı", 100);
        g.MacBasladi(H(2), "Büyücü", "Büyücü", 200);
        var tekrar = g.MacBasladi(H(1), "Keskin Nişancı", "Büyücü", 300);
        Assert.AreEqual(2, g.kayitlar.Count);
        Assert.AreEqual(a.id, tekrar.id);
        Assert.AreEqual(2, tekrar.oynanma);
        Assert.AreEqual(a.id, g.Sirali()[0].id);
        Assert.AreEqual(-1, tekrar.kazanan);
        g.MacBitti(a.id, 2);
        Assert.AreEqual(2, g.Bul(a.id).kazanan);
    }

    [Test]
    public void FavoriOlmayanlardanSon20Kalir_FavorilerSilinmez()
    {
        var g = new HaritaGecmisi();
        var ilk = g.MacBasladi(H(1), "", "", 1);
        g.FavoriYap(ilk.id, true);
        var ikinci = g.MacBasladi(H(2), "", "", 2);
        for (int i = 3; i <= 30; i++) g.MacBasladi(H(i), "", "", i);

        Assert.AreEqual(21, g.kayitlar.Count);           // 20 + 1 favori
        Assert.IsNotNull(g.Bul(ilk.id));                // favori en eski olsa da kalır
        Assert.IsNull(g.Bul(ikinci.id));                // en eski favori olmayan silindi
        Assert.AreEqual(20, g.kayitlar.FindAll(k => !k.favori).Count);
    }

    [Test]
    public void FavoriDegistir_Sil()
    {
        var g = new HaritaGecmisi();
        var k = g.MacBasladi(H(5), "", "", 1);
        Assert.IsTrue(g.FavoriDegistir(k.id));
        Assert.IsFalse(g.FavoriDegistir(k.id));
        Assert.IsTrue(g.Sil(k.id));
        Assert.AreEqual(0, g.kayitlar.Count);
        Assert.IsFalse(g.Sil("yok"));
    }

    [Test]
    public void SahneHaritasi_BirKezFavoriEklenir_SilinirseGeriGelmez()
    {
        var g = new HaritaGecmisi();
        var sahne = H(9);
        var k = g.SabitHaritaEkle(sahne, "Sahne haritası", 1);
        Assert.IsTrue(k.favori);
        Assert.AreEqual("Sahne haritası", k.ad);
        Assert.AreEqual(k.id, g.SabitHaritaEkle(sahne, "Sahne haritası", 2).id);
        g.Sil(k.id);
        Assert.IsNull(g.SabitHaritaEkle(sahne, "Sahne haritası", 3));
        Assert.AreEqual(0, g.kayitlar.Count);
        // Sahne değişince yenisi eklenir
        Assert.IsNotNull(g.SabitHaritaEkle(H(10), "Sahne haritası", 4));
    }

    [Test]
    public void Json_GeriDonusu()
    {
        var g = new HaritaGecmisi();
        var k = g.MacBasladi(H(3), "Büyücü", "Keskin Nişancı", 42);
        g.FavoriYap(k.id, true);
        var geri = JsonUtility.FromJson<HaritaGecmisi>(JsonUtility.ToJson(g));
        Assert.AreEqual(1, geri.kayitlar.Count);
        Assert.IsTrue(geri.kayitlar[0].favori);
        Assert.AreEqual(42, geri.kayitlar[0].zaman);
        Assert.IsTrue(geri.kayitlar[0].harita.AyniMi(H(3)));
    }
}
