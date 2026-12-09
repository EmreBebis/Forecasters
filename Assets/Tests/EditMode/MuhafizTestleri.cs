using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Forecasters.Kurallar;

// Muhafız: balta, Döne Döne Vurma, kalkan kartları, Tehdit Alanı, Sıçrayış
public class MuhafizTestleri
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

    private CardData DoneDone => Kart(k => { k.hedefTipi = HedefTipi.Kendine; k.alanSekli = AlanSekli.Yok; k.hasar = 5; k.apBedeli = 3; k.ozelEtki = OzelEtki.DoneDoneVurma; });
    private CardData BaltaFirlat => Kart(k => { k.menzil = 4; k.alanSekli = AlanSekli.MermiCizgisi; k.hasar = 4; k.ozelEtki = OzelEtki.BaltaFirlatma; });
    private CardData BaltaCagir => Kart(k => { k.hedefTipi = HedefTipi.Kendine; k.alanSekli = AlanSekli.Yok; k.ozelEtki = OzelEtki.BaltaCagir; });
    private CardData Bitisik(int hasar, bool stun = false, OzelEtki ozel = OzelEtki.Yok) =>
        Kart(k => { k.hedefTipi = HedefTipi.Bitisik; k.hasar = hasar; k.stunVerir = stun; k.ozelEtki = ozel; });
    private CardData Kendine(OzelEtki ozel, int bonus = 0) =>
        Kart(k => { k.hedefTipi = HedefTipi.Kendine; k.alanSekli = AlanSekli.Yok; k.ozelEtki = ozel; k.bonusHasar = bonus; });
    private CardData Mermi(int hasar) => Kart(k => { k.alanSekli = AlanSekli.MermiCizgisi; k.hasar = hasar; });

    // o1 = Muhafız, o2 = karakteri yok (Tumu)
    private void Kur(Koordinat k1, Koordinat k2)
    {
        harita = new Harita(10, 10);
        o1 = new OyuncuDurumu(1, 15, 10, 3, 10) { Konum = k1, Karakter = CardData.KarakterSinifi.Muhafiz };
        o2 = new OyuncuDurumu(2, 15, 10, 3, 10) { Konum = k2 };
        mac = new Mac(harita, o1, o2);
        mac.HazirlikBaslat();
    }

    [TearDown]
    public void Temizle()
    {
        foreach (var k in olusturulan) UnityEngine.Object.DestroyImmediate(k);
        olusturulan.Clear();
    }

    private void Ekle(int no, CardData kart, Koordinat hedef = default, Yonelim y = Yonelim.Yatay) =>
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(no).KartEkle(harita, kart, hedef, y));

    private void Yuru(int no, Koordinat hedef) =>
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(no).HareketEkle(harita, hedef, 1));

    private List<EtkiOlayi> TumAksiyonuOyna()
    {
        var olaylar = new List<EtkiOlayi>();
        int n = mac.AksiyonBaslat();
        for (int t = 0; t < n; t++) { mac.TickOynat(t); olaylar.AddRange(mac.SonEtkiler); }
        olaylar.AddRange(mac.AksiyonSonu());
        return olaylar;
    }

    // ---------- Döne Döne Vurma ----------

    [Test]
    public void DoneDone_SonTicktePatlar_RakibiBitisigeCeker()
    {
        Kur(K(4, 4), K(8, 4));
        Ekle(1, DoneDone);
        Yuru(2, K(7, 4)); Yuru(2, K(6, 4)); Yuru(2, K(6, 5));
        int n = mac.AksiyonBaslat();
        Assert.AreEqual(3, n);
        mac.TickOynat(0); mac.TickOynat(1);
        Assert.AreEqual(15, o2.Hp);                      // ilk iki tick'te vurmadı
        mac.TickOynat(2);
        Assert.AreEqual(10, o2.Hp);
        Assert.AreEqual(K(5, 4), o2.Konum);              // (6,5) -> Muhafız'a doğru çapraz 1 adım
        Assert.IsNotNull(mac.SonEtkiler.Find(e => e.Tip == OlayTipi.Cekildi));
    }

    [Test]
    public void DoneDone_HepSonHamle_ArkasinaEklenemez()
    {
        Kur(K(4, 4), K(8, 8));
        Ekle(1, DoneDone);
        Assert.AreEqual(EklemeSonucu.SonHamleVar, mac.Kuyruk(1).HareketEkle(harita, K(4, 5), 1));
        Assert.AreEqual(EklemeSonucu.SonHamleVar, mac.Kuyruk(1).KartEkle(harita, Mermi(1), K(8, 8)));
        mac.Kuyruk(1).SonuncuyuGeriAl();
        Yuru(1, K(4, 5));
    }

    [Test]
    public void DoneDone_CukurunUstundenAtlatir_MuhafizinKaresineIner()
    {
        Kur(K(4, 4), K(6, 4));
        harita.KareTipiAyarla(K(5, 4), KareTipi.Cukur);
        Ekle(1, DoneDone);
        TumAksiyonuOyna();
        Assert.AreEqual(K(4, 4), o2.Konum);
        Assert.AreEqual(9, o2.Hp);                       // 5 + tur sonu Tehdit 1
    }

    [Test]
    public void DoneDone_DuvariYikar_EkHasar()
    {
        Kur(K(4, 4), K(6, 4));
        harita.DuvarEkle(K(5, 4), Kenar.Dogu);
        Ekle(1, DoneDone);
        var olaylar = TumAksiyonuOyna();
        Assert.AreEqual(K(5, 4), o2.Konum);
        Assert.IsFalse(harita.ArasindaDuvarVar(K(5, 4), K(6, 4)));
        Assert.AreEqual(8, o2.Hp);                       // 5 + 1 yıkma + tur sonu Tehdit 1
        Assert.IsNotNull(olaylar.Find(e => e.Tip == OlayTipi.EngelYikildi));
    }

    [Test]
    public void DoneDone_TamBlokVarsaCekemez()
    {
        Kur(K(4, 4), K(6, 4));
        harita.KareTipiAyarla(K(5, 4), KareTipi.TamBlok);
        Ekle(1, DoneDone);
        TumAksiyonuOyna();
        Assert.AreEqual(K(6, 4), o2.Konum);
        Assert.AreEqual(10, o2.Hp);
    }

    [Test]
    public void DoneDone_StunSonTickeKayarsaIptal()
    {
        Kur(K(4, 4), K(5, 4));
        Ekle(1, DoneDone);
        Ekle(2, Bitisik(1, stun: true), K(4, 4));
        Yuru(2, K(6, 4));
        var olaylar = TumAksiyonuOyna();
        Assert.IsNotNull(olaylar.Find(e => e.Tip == OlayTipi.KuyruktanSilindi && e.OyuncuNo == 1));
        Assert.AreEqual(15, o2.Hp);                      // aksiyon sonunda uzakta: Tehdit yok
        Assert.AreEqual(K(6, 4), o2.Konum);
    }

    // ---------- Balta ----------

    [Test]
    public void BaltaYokken_DoneDoneYumrukla_YariHasar()
    {
        Kur(K(4, 4), K(6, 4));
        Ekle(1, BaltaFirlat, K(4, 7));
        Ekle(1, DoneDone);
        var olaylar = TumAksiyonuOyna();
        Assert.AreEqual(12, o2.Hp);                      // 5 * %50 = 2, + tur sonu Tehdit 1
        Assert.IsNotNull(olaylar.Find(e => e.Tip == OlayTipi.BaltaYok && e.Miktar == 1));
        Assert.IsTrue(o1.BaltaElde);                     // aksiyon sonunda döndü
    }

    [Test]
    public void BaltaFirlatma_Isabet_DonuskteDeVurur()
    {
        Kur(K(0, 0), K(3, 0));
        Ekle(1, BaltaFirlat, K(3, 0));
        var olaylar = TumAksiyonuOyna();
        Assert.AreEqual(9, o2.Hp);                       // 4 + dönüşte 2
        Assert.IsNotNull(olaylar.Find(e => e.Tip == OlayTipi.BaltaDondu && e.Miktar == 1));
    }

    [Test]
    public void BaltaFirlatma_MenzilDisiHedefGecersiz()
    {
        Kur(K(0, 0), K(9, 9));
        Assert.AreEqual(EklemeSonucu.GecersizHedef, mac.Kuyruk(1).KartEkle(harita, BaltaFirlat, K(0, 4)));
    }

    [Test]
    public void BaltaYerdenAlinir()
    {
        Kur(K(0, 0), K(9, 9));
        Ekle(1, BaltaFirlat, K(0, 3));
        Yuru(1, K(0, 1)); Yuru(1, K(0, 2)); Yuru(1, K(0, 3));
        int n = mac.AksiyonBaslat();
        mac.TickOynat(0);
        Assert.IsFalse(o1.BaltaElde);
        Assert.AreEqual(K(0, 3), o1.BaltaKaresi);
        for (int t = 1; t < n; t++) mac.TickOynat(t);
        Assert.IsTrue(o1.BaltaElde);
        Assert.IsNotNull(mac.SonEtkiler.Find(e => e.Tip == OlayTipi.BaltaAlindi));
        Assert.IsNull(mac.AksiyonSonu().Find(e => e.Tip == OlayTipi.BaltaDondu));
    }

    [Test]
    public void BaltaCagir_HemenDoner_YoldakiRakibeVurur()
    {
        Kur(K(0, 0), K(2, 2));
        Ekle(1, BaltaFirlat, K(0, 3));
        Ekle(1, BaltaCagir);
        Yuru(2, K(1, 2)); Yuru(2, K(0, 2));
        int n = mac.AksiyonBaslat();
        mac.TickOynat(0);
        Assert.AreEqual(15, o2.Hp);
        mac.TickOynat(1);
        Assert.IsTrue(o1.BaltaElde);
        Assert.AreEqual(13, o2.Hp);
    }

    [Test]
    public void BaltaYokkenFirlatmaBosaGider()
    {
        Kur(K(0, 0), K(0, 6));
        Ekle(1, BaltaFirlat, K(0, 2));
        Ekle(1, BaltaFirlat, K(0, 3));
        var olaylar = TumAksiyonuOyna();
        Assert.IsNotNull(olaylar.Find(e => e.Tip == OlayTipi.BaltaYok && e.Miktar == 0));
        Assert.AreEqual(15, o2.Hp);
    }

    // ---------- Pasif ve kalkan kartları ----------

    [Test]
    public void TehditAlani_AksiyonSonundaBitisikseTekHasar()
    {
        Kur(K(4, 4), K(6, 6));
        Yuru(2, K(5, 6)); Yuru(2, K(5, 5)); Yuru(2, K(5, 4));
        TumAksiyonuOyna();
        Assert.AreEqual(14, o2.Hp);                      // tick sayısından bağımsız, tur sonunda 1
    }

    [Test]
    public void TehditAlani_BosTurdaDaVurur()
    {
        Kur(K(4, 4), K(5, 5));
        Assert.AreEqual(0, mac.AksiyonBaslat());
        var olaylar = mac.AksiyonSonu();
        Assert.IsNotNull(olaylar.Find(e => e.Tip == OlayTipi.TehditAlani));
        Assert.AreEqual(14, o2.Hp);
    }

    [Test]
    public void TehditAlani_UzaklasanRakipHasarAlmaz()
    {
        Kur(K(4, 4), K(5, 4));
        Yuru(2, K(6, 4));
        TumAksiyonuOyna();
        Assert.AreEqual(15, o2.Hp);
    }

    [Test]
    public void Misilleme_BitisiktenVurulunca_SaldiranaDoner()
    {
        Kur(K(4, 4), K(5, 4));
        Ekle(1, Kendine(OzelEtki.Misilleme, 5));
        Ekle(2, Bitisik(3), K(4, 4));
        TumAksiyonuOyna();
        Assert.AreEqual(12, o1.Hp);
        Assert.AreEqual(9, o2.Hp);                       // 5 Misilleme + 1 Tehdit
    }

    [Test]
    public void ZincirZirh_UzaktanGelenHasarAzalir()
    {
        Kur(K(0, 0), K(4, 0));
        Ekle(1, Kendine(OzelEtki.ZincirZirh, 2));
        Ekle(2, Mermi(4), K(0, 0));
        TumAksiyonuOyna();
        Assert.AreEqual(13, o1.Hp);
    }

    [Test]
    public void Sarsilmaz_StunIslemez()
    {
        Kur(K(4, 4), K(5, 4));
        Ekle(1, Kendine(OzelEtki.Sarsilmaz));
        Yuru(1, K(4, 5));
        Ekle(2, Bitisik(1, stun: true), K(4, 4));
        mac.AksiyonBaslat();
        mac.TickOynat(0);
        Assert.IsNull(mac.SonEtkiler.Find(e => e.Tip == OlayTipi.Stun));
        Assert.IsNotNull(mac.Zaman(1)[1]);
    }

    [Test]
    public void KalkanKiran_KalkanlariOnceKirar()
    {
        Kur(K(4, 4), K(5, 4));
        o2.KalkanEkle(10, mac.Ayarlar);
        o2.YansiticiAktif = true;
        Ekle(1, Bitisik(3, ozel: OzelEtki.KalkanKiran), K(5, 4));
        TumAksiyonuOyna();
        Assert.AreEqual(0, o2.Kalkan);
        Assert.IsFalse(o2.YansiticiAktif);
        Assert.AreEqual(11, o2.Hp);                      // 3 tam + 1 Tehdit
    }

    [Test]
    public void KalkanDuvari_AtisiEngeller()
    {
        Kur(K(4, 4), K(8, 4));
        var duvar = Kart(k =>
        {
            k.hedefTipi = HedefTipi.Yon; k.alanSekli = AlanSekli.Duvar3x1; k.etkiZamani = EtkiZamani.AksiyonBoyu;
            k.atislariEngeller = true; k.ozelEtki = OzelEtki.KalkanDuvari;
        });
        Ekle(1, duvar, K(5, 4));
        Ekle(2, Mermi(4), K(4, 4));
        TumAksiyonuOyna();
        Assert.AreEqual(15, o1.Hp);
        Assert.AreEqual(15, o2.Hp);                      // duvar hasar vermez
    }

    [Test]
    public void HizliAdim_TekTicktaIkiKare()
    {
        Kur(K(0, 0), K(9, 9));
        var adim = Kart(k => { k.hedefTipi = HedefTipi.IkiKare; k.alanSekli = AlanSekli.Hareket; k.hareketEtkisi = HareketEtkisi.HedefeGider; });
        Assert.AreEqual(EklemeSonucu.GecersizHedef, mac.Kuyruk(1).KartEkle(harita, adim, K(1, 1)));
        harita.DuvarEkle(K(0, 1), Kenar.Kuzey);
        Assert.AreEqual(EklemeSonucu.GecersizHedef, mac.Kuyruk(1).KartEkle(harita, adim, K(0, 2)));
        Ekle(1, adim, K(2, 0));
        Assert.AreEqual(1, mac.AksiyonBaslat());
        mac.TickOynat(0);
        Assert.AreEqual(K(2, 0), o1.Konum);
    }

    // ---------- Standard: Soluklan ----------

    [Test]
    public void Soluklan_Iyilestirir_CanSiniriniAsmaz()
    {
        Kur(K(0, 0), K(9, 9));
        o1.HpDus(5);
        Ekle(1, Kendine(OzelEtki.Soluklan, 3));
        var olaylar = TumAksiyonuOyna();
        Assert.AreEqual(13, o1.Hp);
        Assert.IsNotNull(olaylar.Find(e => e.Tip == OlayTipi.Iyilesti && e.Miktar == 3));

        Assert.AreEqual(2, o1.Iyiles(3));                // 13 + 3, 15 üst sınır
        Assert.AreEqual(15, o1.Hp);
        Assert.AreEqual(0, o1.Iyiles(3));                // dolu canda kazanç yok
    }

    // ---------- Sıçrayış ----------

    [Test]
    public void Sicrayis_Balta3x3_StunVeHasar()
    {
        Kur(K(0, 0), K(4, 4));
        Assert.AreEqual(EklemeSonucu.GecersizHedef, mac.Kuyruk(1).YetenekEkle(harita, K(4, 0), 0));
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).YetenekEkle(harita, K(3, 3), 0));
        var olaylar = TumAksiyonuOyna();
        Assert.AreEqual(K(3, 3), o1.Konum);
        Assert.AreEqual(9, o2.Hp);                       // 5 + Tehdit 1
        Assert.IsNotNull(olaylar.Find(e => e.Tip == OlayTipi.Stun && e.OyuncuNo == 2));
    }

    [Test]
    public void Sicrayis_Kalkan5x5_AzHasar()
    {
        Kur(K(0, 0), K(5, 5));
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).YetenekEkle(harita, K(3, 3), 1));
        TumAksiyonuOyna();
        Assert.AreEqual(13, o2.Hp);
    }

    [Test]
    public void Sicrayis_RakibinKaresineInebilir()
    {
        Kur(K(0, 0), K(2, 2));
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).YetenekEkle(harita, K(2, 2), 0));
        TumAksiyonuOyna();
        Assert.AreEqual(K(2, 2), o1.Konum);
        Assert.AreEqual(K(2, 2), o2.Konum);
    }

    [Test]
    public void Sicrayis_BaltaYoksaKalkanlaVurur()
    {
        Kur(K(0, 0), K(5, 5));
        Ekle(1, BaltaFirlat, K(0, 3));
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).YetenekEkle(harita, K(3, 3), 0));
        TumAksiyonuOyna();
        Assert.AreEqual(13, o2.Hp);                      // kalkan 5x5: 2
    }
}
