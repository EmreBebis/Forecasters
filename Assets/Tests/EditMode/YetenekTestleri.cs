using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Forecasters.Kurallar;

// Aktif yetenekler: Taktiksel Pelerin, Kozmik Girdap, bekleme süresi (GDD 3.6)
public class YetenekTestleri
{
    private Harita harita;
    private OyuncuDurumu o1, o2;
    private Mac mac;
    private readonly List<CardData> olusturulan = new List<CardData>();

    private static Koordinat K(int x, int z) => new Koordinat(x, z);

    private CardData Kart(Action<CardData> ayar)
    {
        var k = ScriptableObject.CreateInstance<CardData>();
        k.kartAdi = "Test";
        k.apBedeli = 1;
        k.hedefTipi = HedefTipi.Kare;
        k.alanSekli = AlanSekli.TekKare;
        ayar(k);
        olusturulan.Add(k);
        return k;
    }

    // o1 = Büyücü (Kozmik Girdap), o2 = Keskin Nişancı (Taktiksel Pelerin)
    [SetUp]
    public void Kur()
    {
        harita = new Harita(10, 10);
        o1 = new OyuncuDurumu(1, 15, 10, 3, 10) { Konum = K(0, 0), Karakter = CardData.KarakterSinifi.Buyucu };
        o2 = new OyuncuDurumu(2, 15, 10, 3, 10) { Konum = K(3, 0), Karakter = CardData.KarakterSinifi.KeskinNisanci };
        mac = new Mac(harita, o1, o2);
        mac.HazirlikBaslat();
    }

    [TearDown]
    public void Temizle()
    {
        foreach (var k in olusturulan) UnityEngine.Object.DestroyImmediate(k);
        olusturulan.Clear();
    }

    private void Ekle(int no, CardData kart, Koordinat hedef) =>
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(no).KartEkle(harita, kart, hedef));

    private void Yuru(int no, Koordinat hedef) =>
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(no).HareketEkle(harita, hedef, 1));

    private void Yetenek(int no, Koordinat hedef = default) =>
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(no).YetenekEkle(harita, hedef));

    private void TumAksiyonuOyna()
    {
        int n = mac.AksiyonBaslat();
        for (int t = 0; t < n; t++) mac.TickOynat(t);
        mac.AksiyonSonu();
    }

    // ---------- Ortak ----------

    [Test]
    public void Yetenek_KaraktereGoreBelirlenir()
    {
        Assert.AreEqual(AktifYetenek.KozmikGirdap, o1.Yetenek);
        Assert.AreEqual(AktifYetenek.TaktikselPelerin, o2.Yetenek);
        var bos = new OyuncuDurumu(1, 15, 5, 3, 10);
        Assert.AreEqual(AktifYetenek.Yok, bos.Yetenek);
        Assert.IsFalse(bos.YetenekHazir);
    }

    [Test]
    public void Yetenek_ApHarcamaz_TurdaBirKez_GeriAlinabilir()
    {
        Yetenek(2);
        Assert.AreEqual(10, o2.Ap);
        Assert.AreEqual(EklemeSonucu.YetenekHazirDegil, mac.Kuyruk(2).YetenekEkle(harita, default));

        Hamle geri = mac.Kuyruk(2).SonuncuyuGeriAl();
        Assert.AreEqual(HamleTipi.Yetenek, geri.Tip);
        Assert.AreEqual(10, o2.Ap);
        Yetenek(2);
    }

    [Test]
    public void Bekleme_IkiTur_UcuncuTurSonraHazir()
    {
        Yetenek(2);
        TumAksiyonuOyna();

        for (int tur = 2; tur <= 3; tur++)
        {
            mac.HazirlikBaslat();
            Assert.IsFalse(o2.YetenekHazir, $"tur {tur}");
            Assert.AreEqual(EklemeSonucu.YetenekHazirDegil, mac.Kuyruk(2).YetenekEkle(harita, default));
            TumAksiyonuOyna();
        }

        mac.HazirlikBaslat();
        Assert.IsTrue(o2.YetenekHazir);
        Yetenek(2);
    }

    [Test]
    public void Bekleme_KuyruktanGeriAlinirsaBaslamaz()
    {
        Yetenek(2);
        mac.Kuyruk(2).SonuncuyuGeriAl();
        TumAksiyonuOyna();
        mac.HazirlikBaslat();
        Assert.IsTrue(o2.YetenekHazir);
    }

    // ---------- Taktiksel Pelerin ----------

    // o1 ikinci tick'te K(4,0)'a vurur; o2 pelerinle birinci tick'te o kareye yürür
    private CardData IkinciTicktenVurus()
    {
        var vurus = Kart(k => { k.hasar = 5; k.menzil = 9; });
        Yuru(1, K(0, 1));
        Ekle(1, vurus, K(4, 0));
        return vurus;
    }

    [Test]
    public void Pelerin_HareketTickindeHasarAlmaz()
    {
        IkinciTicktenVurus();
        Yetenek(2);
        Yuru(2, K(4, 0));
        TumAksiyonuOyna();
        Assert.AreEqual(15, o2.Hp);
    }

    [Test]
    public void Pelerin_DurdugundaVurulur()
    {
        IkinciTicktenVurus();
        o2.Konum = K(4, 0);
        Yetenek(2);
        TumAksiyonuOyna();
        Assert.AreEqual(10, o2.Hp);
    }

    [Test]
    public void Pelerin_YoksaHareketteVurulur()
    {
        IkinciTicktenVurus();
        var bekle = Kart(k => { k.hedefTipi = HedefTipi.Kendine; k.alanSekli = AlanSekli.Yok; });
        Ekle(2, bekle, K(3, 0));
        Yuru(2, K(4, 0));
        TumAksiyonuOyna();
        Assert.AreEqual(10, o2.Hp);
    }

    [Test]
    public void Pelerin_YansiticidanOnceIsler_KalkanHarcanmaz()
    {
        IkinciTicktenVurus();
        Yetenek(2);
        Yuru(2, K(4, 0));
        int n = mac.AksiyonBaslat();
        o2.YansiticiAktif = true;
        for (int t = 0; t < n; t++) mac.TickOynat(t);
        Assert.IsTrue(o2.YansiticiAktif);
        Assert.AreEqual(15, o1.Hp);
        Assert.AreEqual(15, o2.Hp);
    }

    [Test]
    public void Pelerin_AlanHasariniDaEngeller()
    {
        var zehir = Kart(k => { k.alanSekli = AlanSekli.TekKare; k.etkiZamani = EtkiZamani.AksiyonBoyu; k.tickHasari = 2; k.menzil = 9; });
        Ekle(1, zehir, K(4, 0));
        Yetenek(2);
        Yuru(2, K(4, 0));
        Yuru(2, K(5, 0));
        TumAksiyonuOyna();
        Assert.AreEqual(15, o2.Hp);
    }

    [Test]
    public void Pelerin_AksiyonSonundaKapanir()
    {
        Yetenek(2);
        TumAksiyonuOyna();
        Assert.IsFalse(o2.PelerinAktif);
    }

    // ---------- Kozmik Girdap ----------

    [Test]
    public void Girdap_HedefHaritayaSigmaliMerkezDurulabilirOlmali()
    {
        Assert.AreEqual(EklemeSonucu.GecersizHedef, mac.Kuyruk(1).YetenekEkle(harita, K(0, 5)));
        Assert.AreEqual(EklemeSonucu.GecersizHedef, mac.Kuyruk(1).YetenekEkle(harita, K(5, 9)));
        harita.KareTipiAyarla(K(5, 5), KareTipi.Cukur);
        Assert.AreEqual(EklemeSonucu.GecersizHedef, mac.Kuyruk(1).YetenekEkle(harita, K(5, 5)));
        harita.KareTipiAyarla(K(4, 5), KareTipi.TamBlok);
        Yetenek(1, K(4, 4)); // köşedeki engel sorun değil, merkez açık; mesafe sınırı yok
    }

    [Test]
    public void Girdap_GecenRakibiAksiyonSonundaMerkezeIsinlar_GecikmeliYildirimdanOnce()
    {
        var yildirim = Kart(k => { k.hasar = 10; k.menzil = 9; k.etkiZamani = EtkiZamani.AksiyonSonu; });
        Yetenek(1, K(5, 1));
        Ekle(1, yildirim, K(5, 1));
        Yuru(2, K(4, 0)); // girdaba girer
        Yuru(2, K(3, 0)); // çıkar
        Yuru(2, K(2, 0));
        TumAksiyonuOyna();
        Assert.AreEqual(K(5, 1), o2.Konum);
        Assert.AreEqual(5, o2.Hp);
        Assert.AreEqual(0, mac.Girdaplar.Count);
    }

    [Test]
    public void Girdap_DegmeyenRakibeEtkiEtmez()
    {
        Yetenek(1, K(7, 7));
        Yuru(2, K(4, 0));
        TumAksiyonuOyna();
        Assert.AreEqual(K(4, 0), o2.Konum);
    }

    [Test]
    public void Girdap_KurulmadanOnceGecmekSayilmaz()
    {
        Yuru(1, K(0, 1));
        Yetenek(1, K(5, 1)); // ikinci tick'te kurulur
        Yuru(2, K(4, 0));    // birinci tick: alan henüz yok
        Yuru(2, K(3, 0));    // ikinci tick: alandan çıkmış
        TumAksiyonuOyna();
        Assert.AreEqual(K(3, 0), o2.Konum);
    }

    [Test]
    public void Girdap_PelerinHareketTickindeYakalamaz()
    {
        Yetenek(1, K(5, 1));
        Yetenek(2);
        Yuru(2, K(4, 0)); // pelerinle içinden geçer
        Yuru(2, K(4, 1));
        Yuru(2, K(3, 1)); // çıkar
        TumAksiyonuOyna();
        Assert.AreEqual(K(3, 1), o2.Konum);
    }

    [Test]
    public void Girdap_PelerinliRakipAlandaDurursaYakalar()
    {
        Yetenek(1, K(5, 1));
        Yuru(1, K(0, 1));
        Yuru(1, K(0, 2));
        Yetenek(2);
        Yuru(2, K(4, 0)); // pelerinle girer, sonraki tick'te durur
        TumAksiyonuOyna();
        Assert.AreEqual(K(5, 1), o2.Konum);
    }
}
