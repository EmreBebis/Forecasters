using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Forecasters.Kurallar;

// Kart etkileri: hasar, kalkanlar, atışlar, alanlar, tuzak, stun, maç sonu (GDD 3.2, 3.6-3.12)
public class EtkiTestleri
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

    private CardData Mermi(int hasar) => Kart(k =>
    {
        k.alanSekli = AlanSekli.MermiCizgisi;
        k.hasar = hasar;
        k.sinifKisitlamasi = CardData.KarakterSinifi.KeskinNisanci;
    });

    private CardData Kendine(Action<CardData> ayar) => Kart(k =>
    {
        k.hedefTipi = HedefTipi.Kendine;
        k.alanSekli = AlanSekli.Yok;
        ayar(k);
    });

    [SetUp]
    public void Kur()
    {
        harita = new Harita(10, 10);
        o1 = new OyuncuDurumu(1, 15, 10, 3, 10) { Konum = K(0, 0) };
        o2 = new OyuncuDurumu(2, 15, 10, 3, 10) { Konum = K(3, 0) };
        mac = new Mac(harita, o1, o2);
        mac.HazirlikBaslat();
    }

    [TearDown]
    public void Temizle()
    {
        foreach (var k in olusturulan) UnityEngine.Object.DestroyImmediate(k);
        olusturulan.Clear();
    }

    private void Ekle(int no, CardData kart, Koordinat hedef, Yonelim yon = Yonelim.Yatay) =>
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(no).KartEkle(harita, kart, hedef, yon));

    private void Yuru(int no, Koordinat hedef) =>
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(no).HareketEkle(harita, hedef, 1));

    private void TumAksiyonuOyna()
    {
        int n = mac.AksiyonBaslat();
        for (int t = 0; t < n; t++) mac.TickOynat(t);
        mac.AksiyonSonu();
    }

    // ---------- Kalkanlar (GDD 3.8) ----------

    [Test]
    public void KatmanliKalkan_YuzdeElliEmer()
    {
        var a = new EtkiAyarlari();
        o1.KalkanEkle(10, a);
        var s = HasarKurallari.Uygula(o1, 4, a);
        Assert.AreEqual(2, s.HpDustu);
        Assert.AreEqual(8, o1.Kalkan);
        Assert.AreEqual(13, o1.Hp);
    }

    [Test]
    public void AgirKalkan_TamEmer_OnunAltindaKirilir()
    {
        var a = new EtkiAyarlari();
        o1.KalkanEkle(25, a);
        Assert.AreEqual(20, o1.Kalkan);
        Assert.IsTrue(o1.AgirKalkan);

        var s1 = HasarKurallari.Uygula(o1, 6, a);
        Assert.AreEqual(0, s1.HpDustu);
        Assert.AreEqual(14, o1.Kalkan);
        Assert.IsTrue(o1.AgirKalkan); // 20'nin altında da sürer

        var s2 = HasarKurallari.Uygula(o1, 5, a); // 9'a iner: kırılır
        Assert.IsTrue(s2.KalkanKirildi);
        Assert.AreEqual(0, o1.Kalkan);
        Assert.IsFalse(o1.AgirKalkan);
        Assert.AreEqual(15, o1.Hp);
    }

    [Test]
    public void ManaKalkani_OnceApDuser()
    {
        var a = new EtkiAyarlari();
        o1.ManaKalkaniAktif = true;
        o1.ApHarca(7); // 3 AP kaldı
        var s = HasarKurallari.Uygula(o1, 5, a);
        Assert.AreEqual(3, s.ApDustu);
        Assert.AreEqual(2, s.HpDustu);
        Assert.AreEqual(0, o1.Ap);
    }

    [Test]
    public void YansiticiKalkan_IlkHasariEngeller_AltiYansitir_KendiTickindeDevreyeGirer()
    {
        var yansitici = Kendine(k => k.ozelEtki = OzelEtki.YansiticiKalkan);
        var mermi = Mermi(2);
        Ekle(2, yansitici, K(3, 0));
        Ekle(1, mermi, K(3, 0));   // tick 0: aynı tick'te kalkan zaten devrede
        Ekle(1, mermi, K(3, 0));   // tick 1: kalkan tükendi
        TumAksiyonuOyna();
        Assert.AreEqual(15 - 6, o1.Hp);
        Assert.AreEqual(15 - 2, o2.Hp);
    }

    [Test]
    public void YansiticiKalkan_AlanHasariniDaEngeller()
    {
        var baski = Kart(k => { k.alanSekli = AlanSekli.Hat; k.hasar = 8; k.etkiZamani = EtkiZamani.AksiyonBoyu; });
        var yansitici = Kendine(k => k.ozelEtki = OzelEtki.YansiticiKalkan);
        Ekle(2, yansitici, K(3, 0));
        Ekle(1, baski, K(5, 0), Yonelim.Yatay); // z=0 satırı: rakip içinde
        mac.AksiyonBaslat();
        mac.TickOynat(0);
        Assert.AreEqual(15, o2.Hp);
        Assert.AreEqual(15 - 6, o1.Hp);
    }

    // ---------- Atışlar (GDD 3.10) ----------

    [Test]
    public void Mermi_YoldakiRakibeIsabet_EngeldeDurur()
    {
        Ekle(1, Mermi(2), K(6, 0)); // rakip (3,0) yol üstünde
        TumAksiyonuOyna();
        Assert.AreEqual(13, o2.Hp);

        harita.KareTipiAyarla(K(2, 0), KareTipi.TamBlok);
        mac.HazirlikBaslat();
        Ekle(1, Mermi(2), K(6, 0));
        TumAksiyonuOyna();
        Assert.AreEqual(13, o2.Hp);
    }

    [Test]
    public void HasarTickSonuKaresineGider()
    {
        // Rakip aynı tick'te hedef kareye yürür: vurulur
        Ekle(1, Kart(k => { k.hasar = 4; k.hedefTipi = HedefTipi.Kare; }), K(4, 0));
        Yuru(2, K(4, 0));
        TumAksiyonuOyna();
        Assert.AreEqual(11, o2.Hp);

        // Rakip hedeften kaçar: ıskalar
        mac.HazirlikBaslat();
        Ekle(1, Kart(k => { k.hasar = 4; }), K(4, 0));
        Yuru(2, K(5, 0));
        TumAksiyonuOyna();
        Assert.AreEqual(11, o2.Hp);
    }

    [Test]
    public void NisanciMesafeBonusu()
    {
        o2.Konum = K(5, 0); // 5 kare: +1
        Ekle(1, Mermi(2), K(5, 0));
        TumAksiyonuOyna();
        Assert.AreEqual(15 - 3, o2.Hp);
    }

    [Test]
    public void AtesDuvari_AtisiEngeller_DeliciGecer()
    {
        var duvar = Kart(k =>
        {
            k.alanSekli = AlanSekli.Duvar3x1; k.hasar = 4; k.etkiZamani = EtkiZamani.AksiyonBoyu; k.atislariEngeller = true;
        });
        o2.Konum = K(3, 3);
        Ekle(2, duvar, K(1, 0), Yonelim.Dikey); // (1,-1..1) dikey duvar -> (1,0),(1,1)
        Ekle(1, Kendine(k => { }), K(0, 0));   // tick 0: bekle (duvar kurulsun)
        Ekle(1, Mermi(2), K(3, 0));             // tick 1: duvara takılır
        o2.Konum = K(3, 0);
        TumAksiyonuOyna();
        Assert.AreEqual(15, o2.Hp);

        mac.HazirlikBaslat();
        o1.DeliciHak = 1;
        Ekle(2, duvar, K(1, 0), Yonelim.Dikey);
        Ekle(1, Kendine(k => { }), K(0, 0));
        Ekle(1, Mermi(2), K(3, 0));
        TumAksiyonuOyna();
        Assert.AreEqual(13, o2.Hp);
        Assert.AreEqual(0, o1.DeliciHak);
    }

    [Test]
    public void IzliMermi_SonrakiAtisaArti2_KuyrukAtisiSondaArti3()
    {
        var izli = Kart(k =>
        {
            k.alanSekli = AlanSekli.MermiCizgisi; k.hasar = 2; k.ozelEtki = OzelEtki.IzliMermi; k.bonusHasar = 2;
            k.sinifKisitlamasi = CardData.KarakterSinifi.KeskinNisanci;
        });
        var kuyruk = Kart(k =>
        {
            k.alanSekli = AlanSekli.MermiCizgisi; k.hasar = 2; k.ozelEtki = OzelEtki.KuyrukAtisi; k.bonusHasar = 3;
            k.sinifKisitlamasi = CardData.KarakterSinifi.KeskinNisanci;
        });
        Ekle(1, izli, K(3, 0));    // 2
        Ekle(1, kuyruk, K(3, 0));  // 2 + 2 (izli) + 3 (son hamle)
        TumAksiyonuOyna();
        Assert.AreEqual(15 - 2 - 7, o2.Hp);
    }

    // ---------- AP etkileri (GDD 3.11) ----------

    [Test]
    public void Emp_ApSiler_Sifon_SonrakiTurApCalar()
    {
        var emp = Kart(k => { k.alanSekli = AlanSekli.MermiCizgisi; k.hasar = 2; k.apSiler = 2; });
        var sifon = Kart(k => { k.hasar = 2; k.apCalar = 2; k.menzil = 4; });
        Ekle(1, emp, K(3, 0));
        Ekle(2, sifon, K(0, 0));
        Assert.AreEqual(9, o2.Ap);
        TumAksiyonuOyna();
        Assert.AreEqual(7, o2.Ap);
        Assert.AreEqual(9, o1.Ap);
        mac.HazirlikBaslat(); // o1: +3 - 2 = +1 ; o2: +3 + 2 = +5
        Assert.AreEqual(10, o1.Ap);
        Assert.AreEqual(10, o2.Ap);
        o1.ApHarca(10); o2.ApHarca(10);
        mac.HazirlikBaslat();
        Assert.AreEqual(3, o1.Ap); // çalma tek tur sürdü
    }

    // ---------- Alanlar ----------

    [Test]
    public void Alan_HerTickHasar_IcindenGecenDeAlir_SahibiEtkilenmez()
    {
        var zehir = Kart(k => { k.alanSekli = AlanSekli.Kare2x2; k.etkiZamani = EtkiZamani.AksiyonBoyu; k.tickHasari = 1; k.menzil = 5; });
        o2.Konum = K(3, 1);
        Ekle(1, zehir, K(3, 0)); // (3,0),(4,0),(3,1),(4,1) -> rakip içinde, tick 0: 1
        Yuru(2, K(3, 2));        // tick 0: içinden çıkar (kurulum tick'i: sadece bitiş karesi sayılır -> 0)
        Yuru(2, K(3, 1));        // tick 1: girer -> 1
        Yuru(2, K(3, 2));        // tick 2: çıkarken temas -> 1
        Yuru(1, K(0, 1));        // sahibi etkilenmez
        TumAksiyonuOyna();
        Assert.AreEqual(13, o2.Hp);
        Assert.AreEqual(15, o1.Hp);
        Assert.AreEqual(0, mac.Alanlar.Count); // aksiyon sonunda silinir
    }

    [Test]
    public void GecikmeliYildirim_AksiyonSonundaPatlar()
    {
        var yildirim = Kart(k => { k.hasar = 10; k.menzil = 4; k.etkiZamani = EtkiZamani.AksiyonSonu; });
        Ekle(1, yildirim, K(3, 1));
        Yuru(2, K(3, 1));
        int n = mac.AksiyonBaslat();
        for (int t = 0; t < n; t++) mac.TickOynat(t);
        Assert.AreEqual(15, o2.Hp);
        mac.AksiyonSonu();
        Assert.AreEqual(5, o2.Hp);
    }

    [Test]
    public void KalintiPatlamasi_IkiKalintiAlanindaBileBirKezVurur()
    {
        mac.KalintiEkle(K(2, 0));
        mac.KalintiEkle(K(4, 0));
        var patlama = Kendine(k => { k.alanSekli = AlanSekli.KalintiPatlamasi; k.hasar = 4; });
        Ekle(1, patlama, K(0, 0));
        TumAksiyonuOyna();
        Assert.AreEqual(11, o2.Hp);
        Assert.AreEqual(0, mac.Kalintilar.Count);
    }

    // ---------- Tuzak ve Stun (GDD 3.9) ----------

    [Test]
    public void Sarapnel_BasincaTetiklenir_StunKuyruguKaydirir_SonKartSilinir_YarisiIade()
    {
        var sarapnel = Kart(k =>
        {
            k.hedefTipi = HedefTipi.Bitisik; k.hasar = 4; k.stunVerir = true; k.etkiZamani = EtkiZamani.Tuzak; k.apBedeli = 2;
        });
        var pahali = Kendine(k => { k.apBedeli = 3; });
        o2.Konum = K(2, 0);
        Ekle(1, sarapnel, K(1, 0));
        Yuru(2, K(2, 1));   // tick 0: tuzak kurulur, rakip başka yerde
        Yuru(2, K(1, 1));   // tick 1
        Yuru(2, K(1, 0));   // tick 2: tuzağa basar -> 4 hasar + stun
        Yuru(2, K(1, 1));   // tick 3: sersem (kayar)
        Ekle(2, pahali, K(1, 1)); // tick 4: kuyruktan düşer, 3/2 = 1 AP iade
        int n = mac.AksiyonBaslat();
        Assert.AreEqual(5, n);
        for (int t = 0; t < n; t++) mac.TickOynat(t);
        mac.AksiyonSonu();

        Assert.AreEqual(11, o2.Hp);
        Assert.AreEqual(0, mac.Tuzaklar.Count);
        Assert.IsNull(mac.Zaman(2)[3]);        // sersem tick'i
        Assert.AreEqual(5, mac.Zaman(2).Count); // kuyruk uzamaz
        Assert.AreEqual(K(1, 1), o2.Konum);     // kayan hareket yapıldı
        int ap = o2.Ap;
        mac.HazirlikBaslat();
        Assert.AreEqual(Math.Min(10, ap + 3 + 1), o2.Ap);
    }

    [Test]
    public void Sarmasik_HerTickHasar_StunSadeceGiriste()
    {
        var sarmasik = Kart(k =>
        {
            k.alanSekli = AlanSekli.SarmasikHatlari; k.hasar = 6; k.stunVerir = true; k.etkiZamani = EtkiZamani.AksiyonBoyu;
        });
        o2.HpDus(0);
        Ekle(1, sarmasik, K(0, 5), Yonelim.Yatay); // z=5 ve z=9 hatları
        o2.Konum = K(3, 4);
        Yuru(2, K(3, 5)); // tick 0: girer -> 6 + stun
        Yuru(2, K(3, 6)); // tick 1 sersem, tick 2'ye kayar: hâlâ içinde -> 6 (stun yok)
        Yuru(2, K(3, 7));
        int n = mac.AksiyonBaslat();
        mac.TickOynat(0);
        Assert.AreEqual(9, o2.Hp);
        Assert.IsNull(mac.Zaman(2)[1]);
        mac.TickOynat(1);
        Assert.AreEqual(3, o2.Hp);
        Assert.AreEqual(3, mac.Zaman(2).Count);
    }

    [Test]
    public void AgirKalkanKirilinca_Stun()
    {
        o2.KalkanEkle(20, mac.Ayarlar);
        Ekle(1, Mermi(2), K(3, 0));  // 20 -> 18
        Ekle(1, Mermi(10), K(3, 0)); // 18 -> 8: kırılır, can hasarı engellenir, stun
        var bekle = Kendine(k => { });
        Ekle(2, bekle, K(3, 0));
        Ekle(2, bekle, K(3, 0));
        Ekle(2, bekle, K(3, 0));
        int n = mac.AksiyonBaslat();
        for (int t = 0; t < n; t++) mac.TickOynat(t);
        Assert.AreEqual(15, o2.Hp);
        Assert.AreEqual(0, o2.Kalkan);
        Assert.IsFalse(o2.AgirKalkan);
        Assert.IsNull(mac.Zaman(2)[2]);
    }

    // ---------- Görsel olaylar ----------

    [Test]
    public void AlanSaldirisi_TaranKareleriBildirir_VursaDaIskalasaDa()
    {
        var koni = Kart(k => { k.hedefTipi = HedefTipi.Yon; k.alanSekli = AlanSekli.Koni; k.hasar = 3; });
        Ekle(1, koni, K(1, 0));
        mac.AksiyonBaslat();
        mac.TickOynat(0);
        var alan = mac.SonEtkiler.Find(e => e.Tip == OlayTipi.AlanVurdu);
        Assert.IsNotNull(alan);
        Assert.AreEqual(1, alan.KaynakNo);
        Assert.AreEqual(1, alan.Miktar); // (3,0) koninin içinde
        CollectionAssert.AreEquivalent(HedefKurallari.EtkiAlani(harita, koni, K(0, 0), K(1, 0), Yonelim.Yatay), alan.Kareler);
        Assert.IsNotNull(mac.SonEtkiler.Find(e => e.Tip == OlayTipi.KartOynandi && e.OyuncuNo == 1));

        Kur();
        o2.Konum = K(9, 9);
        Ekle(1, Kart(k => { k.hedefTipi = HedefTipi.Yon; k.alanSekli = AlanSekli.Koni; k.hasar = 3; }), K(0, 1));
        mac.AksiyonBaslat();
        mac.TickOynat(0);
        alan = mac.SonEtkiler.Find(e => e.Tip == OlayTipi.AlanVurdu);
        Assert.IsNotNull(alan);
        Assert.AreEqual(0, alan.Miktar);
        Assert.Greater(alan.Kareler.Count, 0);
    }

    [Test]
    public void Atis_CizgisiRakipteBiter()
    {
        o2.Konum = K(3, 0);
        Ekle(1, Mermi(2), K(6, 0));
        mac.AksiyonBaslat();
        mac.TickOynat(0);
        var atis = mac.SonEtkiler.Find(e => e.Tip == OlayTipi.Atis);
        Assert.AreEqual(1, atis.Miktar);
        Assert.AreEqual(K(3, 0), atis.Kareler[atis.Kareler.Count - 1]);
        Assert.AreEqual(3.0, atis.Noktalar[atis.Noktalar.Count - 1].X, 0.01);
    }

    [Test]
    public void GecikmeliYildirim_AksiyonSonundaKaresiniBildirir()
    {
        var yildirim = Kart(k => { k.etkiZamani = EtkiZamani.AksiyonSonu; k.hasar = 10; k.menzil = 0; });
        Ekle(1, yildirim, K(5, 5));
        TumAksiyonuOyna();
        var alan = mac.SonEtkiler.Find(e => e.Tip == OlayTipi.AlanVurdu);
        Assert.IsNotNull(alan);
        CollectionAssert.AreEqual(new[] { K(5, 5) }, alan.Kareler);
        Assert.AreEqual(0, alan.Miktar);
    }

    // ---------- Maç sonu (GDD 3.12) ----------

    [Test]
    public void MacSonu_KazananVeBeraberlik()
    {
        o2.HpDus(13);
        Ekle(1, Mermi(2), K(3, 0));
        TumAksiyonuOyna();
        Assert.IsTrue(mac.Bitti);
        Assert.AreEqual(1, mac.Kazanan);

        Kur();
        o1.HpDus(13);
        o2.HpDus(13);
        Ekle(1, Mermi(2), K(3, 0));
        Ekle(2, Mermi(2), K(0, 0));
        TumAksiyonuOyna();
        Assert.IsTrue(mac.Bitti);
        Assert.AreEqual(0, mac.Kazanan);
    }
}
