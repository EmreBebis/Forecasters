using NUnit.Framework;
using UnityEngine;
using Forecasters.Kurallar;

public class MacTestleri
{
    private Mac mac;
    private CardData kart;

    private static Koordinat K(int x, int z) => new Koordinat(x, z);

    [SetUp]
    public void Kur()
    {
        var harita = new Harita(10, 10);
        var o1 = new OyuncuDurumu(1, 15, 5, 3, 10) { Konum = K(0, 0) };
        var o2 = new OyuncuDurumu(2, 15, 5, 3, 10) { Konum = K(9, 9) };
        mac = new Mac(harita, o1, o2);
        mac.HazirlikBaslat();
        kart = ScriptableObject.CreateInstance<CardData>();
        kart.apBedeli = 2;
    }

    [TearDown]
    public void Temizle()
    {
        Object.DestroyImmediate(kart);
    }

    [Test]
    public void IlkTurBesApSonrakiTurlerUcEklenir()
    {
        Assert.AreEqual(1, mac.TurNo);
        Assert.AreEqual(5, mac.Oyuncu(1).Ap);
        mac.AksiyonBaslat();
        mac.HazirlikBaslat();
        Assert.AreEqual(2, mac.TurNo);
        Assert.AreEqual(8, mac.Oyuncu(1).Ap);
        Assert.AreEqual(8, mac.Oyuncu(2).Ap);
    }

    [Test]
    public void AksiyonEnUzunKuyrukKadarSurer()
    {
        mac.Kuyruk(1).HareketEkle(mac.Harita, K(1, 0), 1);
        mac.Kuyruk(1).HareketEkle(mac.Harita, K(2, 0), 1);
        mac.Kuyruk(1).HareketEkle(mac.Harita, K(3, 0), 1);
        mac.Kuyruk(2).HareketEkle(mac.Harita, K(8, 9), 1);
        Assert.AreEqual(3, mac.AksiyonBaslat());
    }

    [Test]
    public void IkiOyuncununAyniTickiAyniAndaIslenir()
    {
        mac.Kuyruk(1).HareketEkle(mac.Harita, K(1, 0), 1);
        mac.Kuyruk(2).HareketEkle(mac.Harita, K(8, 9), 1);
        mac.AksiyonBaslat();
        var olaylar = mac.TickOynat(0);
        Assert.AreEqual(2, olaylar.Count);
        Assert.AreEqual(K(1, 0), mac.Oyuncu(1).Konum);
        Assert.AreEqual(K(8, 9), mac.Oyuncu(2).Konum);
    }

    [Test]
    public void KuyruguBitenOyuncuBekler()
    {
        mac.Kuyruk(1).HareketEkle(mac.Harita, K(1, 0), 1);
        mac.Kuyruk(1).HareketEkle(mac.Harita, K(2, 0), 1);
        mac.Kuyruk(2).HareketEkle(mac.Harita, K(8, 9), 1);
        mac.AksiyonBaslat();
        mac.TickOynat(0);
        var olaylar = mac.TickOynat(1);
        Assert.AreEqual(1, olaylar.Count);
        Assert.AreEqual(1, olaylar[0].Hamle.OyuncuNo);
        Assert.AreEqual(K(2, 0), mac.Oyuncu(1).Konum);
        Assert.AreEqual(K(8, 9), mac.Oyuncu(2).Konum);
    }

    [Test]
    public void TickIcindeOnceHareketlerSonraKartlarGelir()
    {
        mac.Kuyruk(1).KartEkle(mac.Harita, kart, K(5, 5));
        mac.Kuyruk(2).HareketEkle(mac.Harita, K(8, 9), 1);
        mac.AksiyonBaslat();
        var olaylar = mac.TickOynat(0);
        Assert.AreEqual(HamleTipi.Hareket, olaylar[0].Hamle.Tip);
        Assert.AreEqual(HamleTipi.Kart, olaylar[1].Hamle.Tip);
    }

    [Test]
    public void KartHamlesiPiyonuHareketEttirmez()
    {
        mac.Kuyruk(1).KartEkle(mac.Harita, kart, K(5, 5));
        mac.AksiyonBaslat();
        mac.TickOynat(0);
        Assert.AreEqual(K(0, 0), mac.Oyuncu(1).Konum);
    }

    [Test]
    public void YeniHazirliktaKuyruklarBosalirVeRotaYeniKonumdanBaslar()
    {
        mac.Kuyruk(1).HareketEkle(mac.Harita, K(1, 0), 1);
        mac.AksiyonBaslat();
        mac.TickOynat(0);
        mac.HazirlikBaslat();
        Assert.AreEqual(0, mac.Kuyruk(1).Sayi);
        Assert.AreEqual(K(1, 0), mac.Kuyruk(1).SanalKonum);
    }

    [Test]
    public void OyuncularAyniKareyiPaylasabilir()
    {
        var harita = new Harita(10, 10);
        var o1 = new OyuncuDurumu(1, 15, 5, 3, 10) { Konum = K(4, 4) };
        var o2 = new OyuncuDurumu(2, 15, 5, 3, 10) { Konum = K(6, 4) };
        var m = new Mac(harita, o1, o2);
        m.HazirlikBaslat();
        m.Kuyruk(1).HareketEkle(harita, K(5, 4), 1);
        m.Kuyruk(2).HareketEkle(harita, K(5, 4), 1);
        m.AksiyonBaslat();
        m.TickOynat(0);
        Assert.AreEqual(K(5, 4), o1.Konum);
        Assert.AreEqual(K(5, 4), o2.Konum);
    }

    [Test]
    public void HazirliktaTickOynatilamaz()
    {
        Assert.Throws<System.InvalidOperationException>(() => mac.TickOynat(0));
    }
}
