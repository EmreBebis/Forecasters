using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Forecasters.Kurallar;

// Harita daralması (GDD 4.2)
public class DaralmaTestleri
{
    private Harita harita;
    private OyuncuDurumu o1, o2;
    private Mac mac;
    private EtkiAyarlari ayarlar;

    private static Koordinat K(int x, int z) => new Koordinat(x, z);

    private void Kur(int baslangicTuru = 3, int hasarsizSiniri = 99, int aralik = 3, Koordinat? k1 = null, Koordinat? k2 = null, bool acik = true)
    {
        harita = new Harita(10, 10);
        ayarlar = new EtkiAyarlari();
        ayarlar.daralma = new DaralmaAyarlari
        {
            baslangicTuru = baslangicTuru, hasarsizTurSiniri = hasarsizSiniri, aralik = aralik, enKucukBoyut = 4, acik = acik
        };
        o1 = new OyuncuDurumu(1, 15, 10, 3, 10) { Konum = k1 ?? K(3, 3) };
        o2 = new OyuncuDurumu(2, 15, 10, 3, 10) { Konum = k2 ?? K(6, 6) };
        mac = new Mac(harita, o1, o2, ayarlar);
        mac.HazirlikBaslat();
    }

    // Biten hazırlığın aksiyonunu oynatıp sonraki hazırlığa geçer
    private void TurBitir()
    {
        int n = mac.AksiyonBaslat();
        for (int t = 0; t < n; t++) mac.TickOynat(t);
        mac.AksiyonSonu();
        mac.HazirlikBaslat();
    }

    // Aksiyonu oynatıp aksiyon sonunu çalıştırır, sonraki hazırlığa geçmez
    private void AksiyonuOyna()
    {
        int n = mac.AksiyonBaslat();
        for (int t = 0; t < n; t++) mac.TickOynat(t);
        mac.AksiyonSonu();
    }

    private static CardData Kart(AlanSekli alan, int menzil = 0)
    {
        var k = ScriptableObject.CreateInstance<CardData>();
        k.hedefTipi = HedefTipi.Kare; k.alanSekli = alan; k.menzil = menzil; k.apBedeli = 1;
        return k;
    }

    [Test]
    public void KopanHalkaOyunAlaniDisi_AlanMenzilVeHedefTasmaz()
    {
        Kur(baslangicTuru: 2, k1: K(3, 3), k2: K(6, 6));
        TurBitir();
        AksiyonuOyna();                                  // tur 2 sonunda dış halka koptu
        Assert.AreEqual(1, harita.KopanHalka);
        Assert.IsFalse(harita.OyunAlaninda(K(0, 3)));
        Assert.IsTrue(harita.OyunAlaninda(K(1, 3)));
        Assert.IsTrue(harita.SinirIcinde(K(0, 3)));      // kare dizisi yerinde

        var hat = Kart(AlanSekli.Hat);
        var alan = HedefKurallari.EtkiAlani(harita, hat, K(3, 3), K(3, 3), Yonelim.Yatay);
        Assert.AreEqual(8, alan.Count);                  // 10 değil: x = 1..8
        Assert.IsFalse(alan.Contains(K(0, 3)));
        Assert.IsFalse(alan.Contains(K(9, 3)));

        var zehir = Kart(AlanSekli.Kare2x2, menzil: 5);
        Assert.IsFalse(HedefKurallari.HedefGecerliMi(harita, zehir, K(1, 1), K(0, 0)));
        Assert.IsTrue(HedefKurallari.HedefGecerliMi(harita, zehir, K(1, 1), K(1, 1)));
        foreach (Koordinat k in HedefKurallari.MenzilKareleri(harita, zehir, K(1, 1)))
            Assert.IsTrue(harita.OyunAlaninda(k), k.ToString());

        Assert.IsFalse(Yetenekler.GirdapHedefiGecerli(harita, K(1, 4))); // 3x3 kopan halkaya taşar
        Assert.IsTrue(Yetenekler.GirdapHedefiGecerli(harita, K(2, 4)));
        Object.DestroyImmediate(hat); Object.DestroyImmediate(zehir);
    }

    [Test]
    public void HalkaKareleri_DisHalka36_IcHalka28()
    {
        Kur();
        Assert.AreEqual(36, mac.HalkaKareleri(0).Count);
        Assert.AreEqual(28, mac.HalkaKareleri(1).Count);
        CollectionAssert.Contains(mac.HalkaKareleri(1), K(1, 5));
        CollectionAssert.DoesNotContain(mac.HalkaKareleri(1), K(2, 5));
    }

    [Test]
    public void SabitTurdaBaslar_UyariBirTurOnce_AksiyonSonundaKopar()
    {
        Kur(baslangicTuru: 3);
        Assert.IsFalse(mac.DaralmaUyarisi);              // tur 1
        TurBitir();                                      // tur 2
        Assert.IsTrue(mac.DaralmaUyarisi);
        Assert.IsFalse(mac.BuTurKopacak);
        Assert.AreEqual(1, mac.KopmayaKalanTur);
        Assert.AreEqual(36, mac.KopacakKareler.Count);

        TurBitir();                                      // tur 3: kopma turu
        Assert.IsTrue(mac.BuTurKopacak);
        Assert.AreEqual(0, mac.KopmayaKalanTur);

        int n = mac.AksiyonBaslat();
        for (int t = 0; t < n; t++) mac.TickOynat(t);
        Assert.AreEqual(KareTipi.Normal, harita.KareTipiAl(K(0, 0))); // aksiyon boyunca henüz kopmadı
        Assert.IsTrue(mac.DaralmaUyarisi);

        mac.AksiyonSonu();
        Assert.AreEqual(KareTipi.Cukur, harita.KareTipiAl(K(0, 0)));
        Assert.AreEqual(KareTipi.Cukur, harita.KareTipiAl(K(9, 4)));
        Assert.AreEqual(KareTipi.Normal, harita.KareTipiAl(K(1, 1)));
        Assert.AreEqual(1, mac.KopanHalka);
        Assert.AreEqual(6, mac.SonrakiKopmaTuru);
        Assert.IsFalse(mac.DaralmaUyarisi);
        Assert.IsNotNull(mac.SonEtkiler.Find(e => e.Tip == OlayTipi.HaritaDaraldi));
    }

    [Test]
    public void HasarsizTurlardaErkenBaslar_HasarSayaciSifirlar()
    {
        Kur(baslangicTuru: 50, hasarsizSiniri: 2);
        TurBitir();                                      // tur 2: 1 hasarsız tur
        Assert.IsNull(mac.SonrakiKopmaTuru);
        o1.HpDus(0);
        TurBitir();                                      // tur 3: 2 hasarsız tur → tur 4'te kopar
        Assert.AreEqual(2, mac.HasarsizTur);
        Assert.AreEqual(4, mac.SonrakiKopmaTuru);
        Assert.IsTrue(mac.DaralmaUyarisi);
    }

    [Test]
    public void Hasar_HasarsizSayaciniSifirlar()
    {
        Kur(baslangicTuru: 50, hasarsizSiniri: 2, k1: K(3, 3), k2: K(5, 3));
        TurBitir();                                      // tur 2: 1 hasarsız
        var kart = ScriptableObject.CreateInstance<CardData>();
        kart.hedefTipi = HedefTipi.Kare; kart.alanSekli = AlanSekli.TekKare; kart.hasar = 2; kart.apBedeli = 1;
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).KartEkle(harita, kart, K(5, 3)));
        TurBitir();                                      // tur 3: hasar vardı
        Assert.AreEqual(0, mac.HasarsizTur);
        Assert.IsNull(mac.SonrakiKopmaTuru);
        Object.DestroyImmediate(kart);
    }

    [Test]
    public void KopanKaredeKalanDuser_RakipKazanir()
    {
        Kur(baslangicTuru: 2, k1: K(0, 5), k2: K(5, 5));
        TurBitir();                                      // tur 2: kopma turu
        AksiyonuOyna();
        Assert.IsTrue(mac.Bitti);
        Assert.AreEqual(2, mac.Kazanan);
        Assert.AreEqual(0, o1.Hp);
        Assert.IsNotNull(mac.SonEtkiler.Find(e => e.Tip == OlayTipi.Dustu && e.OyuncuNo == 1));
    }

    [Test]
    public void IkisiBirdenDuserse_Berabere()
    {
        Kur(baslangicTuru: 2, k1: K(0, 5), k2: K(9, 5));
        TurBitir();
        AksiyonuOyna();
        Assert.IsTrue(mac.Bitti);
        Assert.AreEqual(0, mac.Kazanan);
    }

    [Test]
    public void KopmaTurununAksiyonundaHalkadanKacilabilir()
    {
        Kur(baslangicTuru: 2, k1: K(0, 5), k2: K(5, 5));
        TurBitir();                                      // tur 2: kopma turu
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).HareketEkle(harita, K(1, 5), 1));
        AksiyonuOyna();
        Assert.IsFalse(mac.Bitti);
        Assert.AreEqual(K(1, 5), o1.Konum);
    }

    [Test]
    public void HalkayaAksiyonSirasindaGirilebilir_SonundaOradaKalanDuser()
    {
        Kur(baslangicTuru: 2, k1: K(1, 5), k2: K(5, 5));
        TurBitir();                                      // tur 2: kopma turu, halkaya yürümek serbest
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).HareketEkle(harita, K(0, 5), 1));
        AksiyonuOyna();
        Assert.IsTrue(mac.Bitti);
        Assert.AreEqual(2, mac.Kazanan);
    }

    [Test]
    public void GecikmeliYildirimOnceOldururse_DaralmaOlmaz()
    {
        Kur(baslangicTuru: 2, k1: K(3, 3), k2: K(0, 5));
        var yildirim = ScriptableObject.CreateInstance<CardData>();
        yildirim.hedefTipi = HedefTipi.Kare; yildirim.alanSekli = AlanSekli.TekKare; yildirim.hasar = 20;
        yildirim.apBedeli = 1; yildirim.etkiZamani = EtkiZamani.AksiyonSonu;
        TurBitir();
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).KartEkle(harita, yildirim, K(0, 5)));
        AksiyonuOyna();
        Assert.IsTrue(mac.Bitti);
        Assert.AreEqual(1, mac.Kazanan);
        Assert.IsNull(mac.SonEtkiler.Find(e => e.Tip == OlayTipi.Dustu));
        Object.DestroyImmediate(yildirim);
    }

    [Test]
    public void KopanKaredeBlokDuvarKalintiTuzakKalkar()
    {
        Kur(baslangicTuru: 2);
        harita.KareTipiAyarla(K(0, 3), KareTipi.TamBlok);
        harita.DuvarEkle(K(0, 4), Kenar.Dogu);
        mac.KalintiEkle(K(0, 6));
        TurBitir();
        AksiyonuOyna();
        Assert.AreEqual(KareTipi.Cukur, harita.KareTipiAl(K(0, 3)));
        Assert.AreEqual(Kenar.Yok, harita.DuvarlariAl(K(0, 4)));
        CollectionAssert.DoesNotContain(mac.Kalintilar, K(0, 6));
    }

    [Test]
    public void HerAralikTurdaBirHalka_MerkezdeDortDortKalir()
    {
        Kur(baslangicTuru: 2, aralik: 2, k1: K(4, 4), k2: K(5, 5));
        for (int tur = 2; tur <= 12; tur++) TurBitir();
        Assert.AreEqual(3, mac.KopanHalka);              // 10 → 8 → 6 → 4
        Assert.IsFalse(mac.DahaDaralabilir);
        Assert.IsNull(mac.SonrakiKopmaTuru);
        Assert.IsFalse(mac.DaralmaUyarisi);
        Assert.AreEqual(KareTipi.Cukur, harita.KareTipiAl(K(2, 2)));
        Assert.AreEqual(KareTipi.Normal, harita.KareTipiAl(K(3, 3)));
        Assert.IsFalse(mac.Bitti);
    }

    [Test]
    public void KapaliysaHicDaralmaz()
    {
        Kur(baslangicTuru: 2, hasarsizSiniri: 1, acik: false);
        for (int tur = 2; tur <= 6; tur++) TurBitir();
        Assert.AreEqual(0, mac.KopanHalka);
        Assert.IsNull(mac.SonrakiKopmaTuru);
    }
}
