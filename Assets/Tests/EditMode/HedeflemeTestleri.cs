using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Forecasters.Kurallar;

public class HedeflemeTestleri
{
    private Harita harita;
    private readonly List<CardData> olusturulan = new List<CardData>();

    private static Koordinat K(int x, int z) => new Koordinat(x, z);

    private CardData Kart(HedefTipi tip, AlanSekli alan = AlanSekli.TekKare, int menzil = 0, int ap = 1,
        HareketEtkisi hareket = HareketEtkisi.Yok, CardData.KarakterSinifi sinif = CardData.KarakterSinifi.Tumu)
    {
        var k = ScriptableObject.CreateInstance<CardData>();
        k.kartAdi = "Test";
        k.hedefTipi = tip;
        k.alanSekli = alan;
        k.menzil = menzil;
        k.apBedeli = ap;
        k.hareketEtkisi = hareket;
        k.sinifKisitlamasi = sinif;
        olusturulan.Add(k);
        return k;
    }

    [SetUp]
    public void Kur()
    {
        harita = new Harita(10, 10);
    }

    [TearDown]
    public void Temizle()
    {
        foreach (var k in olusturulan) Object.DestroyImmediate(k);
        olusturulan.Clear();
    }

    [Test]
    public void Menzil_KendiKaresiDahilSayilir_CaprazDahil()
    {
        // Menzil 4 = karakterin karesi + 3 kare
        var yildirim = Kart(HedefTipi.Kare, menzil: 4);
        Assert.IsTrue(HedefKurallari.HedefGecerliMi(harita, yildirim, K(4, 4), K(7, 7)));  // çaprazda 3
        Assert.IsFalse(HedefKurallari.HedefGecerliMi(harita, yildirim, K(4, 4), K(8, 8))); // çaprazda 4
        Assert.IsFalse(HedefKurallari.HedefGecerliMi(harita, yildirim, K(4, 4), K(8, 4))); // 4 kare uzak
        Assert.AreEqual(49, HedefKurallari.GecerliHedefler(harita, yildirim, K(4, 4)).Count); // 7x7
    }

    [Test]
    public void NisanciAtisi_Sinirsiz_KendiKaresiHaric()
    {
        var atis = Kart(HedefTipi.Kare, AlanSekli.MermiCizgisi);
        Assert.IsTrue(HedefKurallari.HedefGecerliMi(harita, atis, K(0, 0), K(9, 9)));
        Assert.IsFalse(HedefKurallari.HedefGecerliMi(harita, atis, K(0, 0), K(0, 0)));
        Assert.AreEqual(99, HedefKurallari.GecerliHedefler(harita, atis, K(0, 0)).Count);
    }

    [Test]
    public void Kare2x2_HaritayaSigmali()
    {
        var fisek = Kart(HedefTipi.Kare, AlanSekli.Kare2x2);
        Assert.IsTrue(HedefKurallari.HedefGecerliMi(harita, fisek, K(0, 0), K(8, 8)));
        Assert.IsFalse(HedefKurallari.HedefGecerliMi(harita, fisek, K(0, 0), K(9, 3)));
        CollectionAssert.AreEquivalent(new[] { K(2, 3), K(3, 3), K(2, 4), K(3, 4) },
            HedefKurallari.EtkiAlani(harita, fisek, K(0, 0), K(2, 3), Yonelim.Yatay));
    }

    [Test]
    public void AlanliKart_AlaninTamamiMenzilIcindeOlmali()
    {
        // Zehir Bulutu: menzil 5 (4 kare uzak), hedef 2x2'nin sol altı
        var zehir = Kart(HedefTipi.Kare, AlanSekli.Kare2x2, menzil: 5);
        Assert.IsTrue(HedefKurallari.HedefGecerliMi(harita, zehir, K(4, 0), K(4, 3)));   // üst sıra z=4: 4 uzak
        Assert.IsFalse(HedefKurallari.HedefGecerliMi(harita, zehir, K(4, 0), K(4, 4)));  // üst sıra z=5 menzil dışı
        Assert.IsFalse(HedefKurallari.HedefGecerliMi(harita, zehir, K(0, 0), K(4, 0)));  // sağ sütun x=5 menzil dışı
        Assert.IsTrue(HedefKurallari.HedefGecerliMi(harita, zehir, K(4, 4), K(0, 0)));   // sol alt köşe uzakta ama alan içeride
        Assert.AreEqual(4, HedefKurallari.EtkiAlani(harita, zehir, K(4, 0), K(4, 3), Yonelim.Yatay).Count);
        foreach (var h in HedefKurallari.GecerliHedefler(harita, zehir, K(4, 4)))
            foreach (var k in HedefKurallari.EtkiAlani(harita, zehir, K(4, 4), h, Yonelim.Yatay))
                Assert.LessOrEqual(Koordinat.Chebyshev(K(4, 4), k), 4);

        // Ateş Duvarı: menzil 4 (3 kare uzak); yön geçerliliği değiştirir, harita kenarında kırpılmaz
        var duvar = Kart(HedefTipi.Kare, AlanSekli.Duvar3x1, menzil: 4);
        Assert.IsFalse(HedefKurallari.HedefGecerliMi(harita, duvar, K(4, 4), K(7, 4), null, Yonelim.Yatay)); // x=8 dışarıda
        Assert.IsTrue(HedefKurallari.HedefGecerliMi(harita, duvar, K(4, 4), K(7, 4), null, Yonelim.Dikey));
        Assert.IsFalse(HedefKurallari.HedefGecerliMi(harita, duvar, K(4, 4), K(4, 7), null, Yonelim.Dikey));
        Assert.IsFalse(HedefKurallari.HedefGecerliMi(harita, duvar, K(1, 1), K(0, 1), null, Yonelim.Yatay)); // harita kenarı
        Assert.IsTrue(HedefKurallari.HedefGecerliMi(harita, duvar, K(1, 1), K(0, 1), null, Yonelim.Dikey));
    }

    [Test]
    public void AlevDalgasi_DortYon_KoniUcSiraGenisler()
    {
        var alev = Kart(HedefTipi.Yon, AlanSekli.Koni);
        Assert.AreEqual(4, HedefKurallari.GecerliHedefler(harita, alev, K(4, 4)).Count);
        var alan = HedefKurallari.EtkiAlani(harita, alev, K(4, 4), K(4, 5), Yonelim.Yatay);
        Assert.AreEqual(1 + 3 + 5, alan.Count);
        CollectionAssert.Contains(alan, K(4, 5));
        CollectionAssert.Contains(alan, K(2, 7));
        CollectionAssert.Contains(alan, K(6, 7));
        CollectionAssert.DoesNotContain(alan, K(4, 4));
    }

    [Test]
    public void AtesDuvari_YatayDikey()
    {
        var duvar = Kart(HedefTipi.Kare, AlanSekli.Duvar3x1, menzil: 4);
        CollectionAssert.AreEquivalent(new[] { K(4, 6), K(5, 6), K(6, 6) },
            HedefKurallari.EtkiAlani(harita, duvar, K(4, 4), K(5, 6), Yonelim.Yatay));
        CollectionAssert.AreEquivalent(new[] { K(5, 5), K(5, 6), K(5, 7) },
            HedefKurallari.EtkiAlani(harita, duvar, K(4, 4), K(5, 6), Yonelim.Dikey));
    }

    [Test]
    public void Sarmasik_IkiHatArasi3Bosluk()
    {
        var sarmasik = Kart(HedefTipi.Kare, AlanSekli.SarmasikHatlari);
        var alan = HedefKurallari.EtkiAlani(harita, sarmasik, K(0, 0), K(3, 2), Yonelim.Yatay);
        Assert.AreEqual(20, alan.Count);
        CollectionAssert.Contains(alan, K(0, 2));
        CollectionAssert.Contains(alan, K(9, 6));
        // Sığmazsa diğer tarafa
        Assert.AreEqual(4, HedefKurallari.SarmasikIkinciHat(harita, K(0, 8), Yonelim.Yatay).Z);
    }

    [Test]
    public void Capraz_SadeceYurunebilirCaprazlar()
    {
        harita.KareTipiAyarla(K(5, 5), KareTipi.TamBlok);
        var capraz = Kart(HedefTipi.Capraz, AlanSekli.Hareket, hareket: HareketEtkisi.HedefeGider);
        var hedefler = HedefKurallari.GecerliHedefler(harita, capraz, K(4, 4));
        Assert.AreEqual(3, hedefler.Count);
        CollectionAssert.DoesNotContain(hedefler, K(5, 5));
    }

    [Test]
    public void Bitisik_DuvarArkasiOlmaz()
    {
        harita.DuvarEkle(K(4, 4), Kenar.Kuzey);
        var kapan = Kart(HedefTipi.Bitisik);
        var hedefler = HedefKurallari.GecerliHedefler(harita, kapan, K(4, 4));
        Assert.AreEqual(3, hedefler.Count);
        CollectionAssert.DoesNotContain(hedefler, K(4, 5));
    }

    [Test]
    public void Kanca_EngelinDibineCeker_SinirEngelDegil()
    {
        harita.KareTipiAyarla(K(4, 8), KareTipi.TamBlok);
        harita.DuvarEkle(K(7, 4), Kenar.Dogu);
        var hedefler = HedefKurallari.KancaHedefleri(harita, K(4, 4));
        CollectionAssert.AreEquivalent(new[] { K(4, 7), K(7, 4) }, hedefler);
    }

    [Test]
    public void Sicrama_IkiKareOte_EngelUstunden()
    {
        harita.KareTipiAyarla(K(4, 5), KareTipi.TamBlok);
        harita.KareTipiAyarla(K(6, 4), KareTipi.Cukur);
        var hava = Kart(HedefTipi.Sicrama, AlanSekli.Hareket, hareket: HareketEtkisi.HedefeGider);
        Assert.IsTrue(HedefKurallari.HedefGecerliMi(harita, hava, K(4, 4), K(4, 6)));
        Assert.IsFalse(HedefKurallari.HedefGecerliMi(harita, hava, K(4, 4), K(6, 4)));
        Assert.IsFalse(HedefKurallari.HedefGecerliMi(harita, hava, K(4, 4), K(5, 5)));
    }

    [Test]
    public void AtisYolu_IlkEngeldeDurur_CukurEngellemez()
    {
        harita.KareTipiAyarla(K(4, 2), KareTipi.Cukur);
        harita.KareTipiAyarla(K(4, 6), KareTipi.TamBlok);
        var yol = HedefKurallari.AtisYoluHesapla(harita, K(4, 0), K(4, 9));
        Assert.IsTrue(yol.Engellendi);
        CollectionAssert.AreEqual(new[] { K(4, 1), K(4, 2), K(4, 3), K(4, 4), K(4, 5) }, yol.Kareler);
    }

    [Test]
    public void AtisYolu_KoseyiSiyirmakEngellenmez()
    {
        // (0,0) -> (2,2) çizgisi (1,1) köşelerinden geçer; yandaki tek blok engellemez
        harita.KareTipiAyarla(K(1, 0), KareTipi.TamBlok);
        var yol = HedefKurallari.AtisYoluHesapla(harita, K(0, 0), K(2, 2));
        Assert.IsFalse(yol.Engellendi);
        CollectionAssert.AreEqual(new[] { K(1, 1), K(2, 2) }, yol.Kareler);
    }

    [Test]
    public void CaprazAtis_KoseleriDegenIkiEngelArasindanGecmez()
    {
        harita.KareTipiAyarla(K(3, 2), KareTipi.TamBlok);
        harita.KareTipiAyarla(K(2, 3), KareTipi.TamBlok);
        var yol = HedefKurallari.AtisYoluHesapla(harita, K(0, 0), K(5, 5));
        Assert.IsTrue(yol.Engellendi);
        CollectionAssert.DoesNotContain(yol.Kareler, K(3, 3));

        // Seken Lazer köşeden geri seker, karşı tarafa geçmez
        var lazer = HedefKurallari.SekenLazerYolu(harita, K(0, 0), K(5, 5), 1);
        CollectionAssert.AreEqual(new[] { K(1, 1), K(2, 2), K(1, 1), K(0, 0) }, lazer);

        // Tek engel köşesini sıyıran çizgi eskisi gibi geçer
        harita.KareTipiAyarla(K(2, 3), KareTipi.Normal);
        Assert.IsFalse(HedefKurallari.AtisYoluHesapla(harita, K(0, 0), K(5, 5)).Engellendi);
    }

    [Test]
    public void SekenLazer_SinirdanSeker_EnFazla4()
    {
        var yol = HedefKurallari.SekenLazerYolu(harita, K(0, 0), K(9, 0));
        // Sağa gider, sınırdan sekip geri döner (düz hatta gidip gelir)
        Assert.AreEqual(K(9, 0), yol[8]);
        Assert.AreEqual(K(8, 0), yol[9]);
        // 4 sekme: 9 + 9*4 kare
        Assert.AreEqual(9 * 5, yol.Count);
    }

[Test]
    public void AtisCizgisi_EngeldeBiter_SekmeNoktalariVar()
    {
        harita.KareTipiAyarla(K(4, 6), KareTipi.TamBlok);
        var yol = HedefKurallari.AtisYoluHesapla(harita, K(4, 0), K(4, 9));
        Assert.AreEqual(2, yol.Noktalar.Count);
        Assert.AreEqual(4.0, yol.Noktalar[1].X, 0.01);
        Assert.AreEqual(5.5, yol.Noktalar[1].Z, 0.05); // blokun yüzü

        var acik = HedefKurallari.AtisYoluHesapla(harita, K(0, 0), K(3, 2));
        Assert.IsFalse(acik.Engellendi);
        Assert.AreEqual(3.0, acik.Noktalar[1].X, 1e-9);
        Assert.AreEqual(2.0, acik.Noktalar[1].Z, 1e-9);

        // Seken lazer: başlangıç + 4 sekme + sönme = 6 nokta
        var lazer = HedefKurallari.SekenLazerIzi(harita, K(0, 0), K(9, 0));
        Assert.AreEqual(6, lazer.Noktalar.Count);
        Assert.AreEqual(9 * 5, lazer.Kareler.Count);
        Assert.AreEqual(lazer.Kareler.Count, lazer.KareParcasi.Count);
    }

    [Test]
    public void AtisYolu_KaredeBitir_CizgiKareMerkezindeBiter()
    {
        var lazer = HedefKurallari.SekenLazerIzi(harita, K(0, 0), K(9, 0));
        lazer.KaredeBitir(10); // sekmeden sonra (7,0)
        Assert.AreEqual(K(7, 0), lazer.Kareler[lazer.Kareler.Count - 1]);
        Assert.AreEqual(3, lazer.Noktalar.Count);
        Assert.AreEqual(7.0, lazer.Noktalar[2].X, 0.01);
    }

    [Test]
    public void GeriTepenNamlu_AtisinTersineBirKare()
    {
        var namlu = Kart(HedefTipi.Kare, AlanSekli.MermiCizgisi, hareket: HareketEtkisi.GeriTeper);
        Assert.AreEqual(K(3, 4), HedefKurallari.SonrakiKonum(harita, namlu, K(4, 4), K(9, 4)));
        Assert.AreEqual(K(3, 3), HedefKurallari.SonrakiKonum(harita, namlu, K(4, 4), K(8, 8)));
        // Arkada blok varsa yerinde kalır
        harita.KareTipiAyarla(K(5, 4), KareTipi.TamBlok);
        Assert.AreEqual(K(4, 4), HedefKurallari.SonrakiKonum(harita, namlu, K(4, 4), K(0, 4)));
    }

    [Test]
    public void KartlarSanalKonumdanHedeflenir_HareketKartiSanalKonumuDegistirir()
    {
        var oyuncu = new OyuncuDurumu(1, 15, 10, 3, 10) { Konum = K(0, 0) };
        var kuyruk = new OyuncuKuyrugu(oyuncu);
        var yildirim = Kart(HedefTipi.Kare, menzil: 4);
        var capraz = Kart(HedefTipi.Capraz, AlanSekli.Hareket, hareket: HareketEtkisi.HedefeGider);

        Assert.AreEqual(EklemeSonucu.GecersizHedef, kuyruk.KartEkle(harita, yildirim, K(5, 0)));
        kuyruk.HareketEkle(harita, K(1, 0), 1);
        kuyruk.HareketEkle(harita, K(2, 0), 1);
        Assert.AreEqual(EklemeSonucu.Eklendi, kuyruk.KartEkle(harita, yildirim, K(5, 0)));
        Assert.AreEqual(K(2, 0), kuyruk.SanalKonum);
        Assert.AreEqual(EklemeSonucu.Eklendi, kuyruk.KartEkle(harita, capraz, K(3, 1)));
        Assert.AreEqual(K(3, 1), kuyruk.SanalKonum);
        // Sonraki temel hareket çapraz karttan sonraki kareden devam eder
        Assert.AreEqual(EklemeSonucu.Eklendi, kuyruk.HareketEkle(harita, K(3, 2), 1));
    }

    [Test]
    public void KendineKart_HedefOtomatikSonKonum()
    {
        var oyuncu = new OyuncuDurumu(1, 15, 10, 3, 10) { Konum = K(2, 2) };
        var kuyruk = new OyuncuKuyrugu(oyuncu);
        var kalkan = Kart(HedefTipi.Kendine, AlanSekli.Yok);
        Assert.AreEqual(EklemeSonucu.Eklendi, kuyruk.KartEkle(harita, kalkan, K(9, 9)));
        Assert.AreEqual(K(2, 2), kuyruk.Hamleler[0].Hedef);
    }

    [Test]
    public void SinifKisiti_BaskaKarakterinKartiOynanamaz()
    {
        var oyuncu = new OyuncuDurumu(1, 15, 10, 3, 10) { Konum = K(2, 2), Karakter = CardData.KarakterSinifi.KeskinNisanci };
        var kuyruk = new OyuncuKuyrugu(oyuncu);
        var buyu = Kart(HedefTipi.Kare, menzil: 4, sinif: CardData.KarakterSinifi.Buyucu);
        var ortak = Kart(HedefTipi.Kendine, AlanSekli.Yok);
        Assert.AreEqual(EklemeSonucu.SinifUyumsuz, kuyruk.KartEkle(harita, buyu, K(3, 3)));
        Assert.AreEqual(10, oyuncu.Ap);
        Assert.AreEqual(EklemeSonucu.Eklendi, kuyruk.KartEkle(harita, ortak, K(2, 2)));
    }

    [Test]
    public void HareketKarti_AksiyondaPiyonuTasir()
    {
        var o1 = new OyuncuDurumu(1, 15, 10, 3, 10) { Konum = K(0, 0) };
        var o2 = new OyuncuDurumu(2, 15, 10, 3, 10) { Konum = K(9, 9) };
        var mac = new Mac(harita, o1, o2);
        mac.HazirlikBaslat();
        var hava = Kart(HedefTipi.Sicrama, AlanSekli.Hareket, hareket: HareketEtkisi.HedefeGider);
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).KartEkle(harita, hava, K(0, 2)));
        mac.AksiyonBaslat();
        var olaylar = mac.TickOynat(0);
        Assert.AreEqual(K(0, 2), o1.Konum);
        Assert.AreEqual(K(0, 0), olaylar[0].OncekiKonum);
        Assert.AreEqual(K(0, 2), olaylar[0].SonrakiKonum);
    }

    // ---------- Büyü Kalıntısı ----------

    private Mac YeniMac(out OyuncuDurumu o1, Koordinat k1)
    {
        o1 = new OyuncuDurumu(1, 15, 10, 3, 10) { Konum = k1 };
        var o2 = new OyuncuDurumu(2, 15, 10, 3, 10) { Konum = K(9, 9) };
        var mac = new Mac(harita, o1, o2);
        mac.HazirlikBaslat();
        return mac;
    }

    [Test]
    public void Buyu_HedefMerkezindeKalintiBirakir_KoniOrtasi()
    {
        var mac = YeniMac(out _, K(2, 2));
        var yildirim = Kart(HedefTipi.Kare, menzil: 4);
        yildirim.kalintiBirakir = true;
        var alev = Kart(HedefTipi.Yon, AlanSekli.Koni);
        alev.kalintiBirakir = true;
        var kalkan = Kart(HedefTipi.Kendine, AlanSekli.Yok);

        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).KartEkle(harita, yildirim, K(4, 3)));
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).KartEkle(harita, alev, K(2, 3)));
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).KartEkle(harita, kalkan, K(2, 2)));
        mac.AksiyonBaslat();
        mac.TickOynat(0);
        mac.TickOynat(1);
        mac.TickOynat(2);
        CollectionAssert.AreEquivalent(new[] { K(4, 3), K(2, 4) }, mac.Kalintilar);

        // Kalıntılar tur değişince silinmez
        mac.HazirlikBaslat();
        Assert.AreEqual(2, mac.Kalintilar.Count);
    }

    [Test]
    public void KalintiPatlamasi_TumKalintilariSiler()
    {
        var mac = YeniMac(out _, K(2, 2));
        mac.KalintiEkle(K(5, 5));
        mac.KalintiEkle(K(7, 1));
        var patlama = Kart(HedefTipi.Kendine, AlanSekli.KalintiPatlamasi);
        Assert.AreEqual(9 + 9, HedefKurallari.EtkiAlani(harita, patlama, K(2, 2), K(2, 2), Yonelim.Yatay, new HashSet<Koordinat>(mac.Kalintilar)).Count);

        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).KartEkle(harita, patlama, K(2, 2)));
        Assert.AreEqual(0, mac.PlanlamaKalintilari(1).Count); // patlamadan sonra planlanacak kalıntı yok
        mac.AksiyonBaslat();
        mac.TickOynat(0);
        Assert.AreEqual(0, mac.Kalintilar.Count);
    }

    [Test]
    public void IlluzyonSicramasi_KalintiyaIsinlanir_KalintiYokOlur()
    {
        var mac = YeniMac(out OyuncuDurumu o1, K(0, 0));
        mac.KalintiEkle(K(6, 6));
        mac.KalintiEkle(K(3, 8));
        var illuzyon = Kart(HedefTipi.Kalinti, AlanSekli.Hareket, hareket: HareketEtkisi.HedefeGider);

        Assert.AreEqual(EklemeSonucu.GecersizHedef, mac.Kuyruk(1).KartEkle(harita, illuzyon, K(5, 5), kalintilar: mac.PlanlamaKalintilari(1)));
        Assert.AreEqual(EklemeSonucu.Eklendi, mac.Kuyruk(1).KartEkle(harita, illuzyon, K(6, 6), kalintilar: mac.PlanlamaKalintilari(1)));
        // Aynı kalıntı ikinci kez hedeflenemez
        Assert.AreEqual(EklemeSonucu.GecersizHedef, mac.Kuyruk(1).KartEkle(harita, illuzyon, K(6, 6), kalintilar: mac.PlanlamaKalintilari(1)));

        mac.AksiyonBaslat();
        mac.TickOynat(0);
        Assert.AreEqual(K(6, 6), o1.Konum);
        CollectionAssert.AreEquivalent(new[] { K(3, 8) }, mac.Kalintilar);
    }

    // ---------- Menzil gösterimi ve kıstırma ----------

    [Test]
    public void MenzilKareleri_MenzilinTamami_AtisVeSinirsizHaric()
    {
        var zehir = Kart(HedefTipi.Kare, AlanSekli.Kare2x2, menzil: 5);
        Assert.AreEqual(81, HedefKurallari.MenzilKareleri(harita, zehir, K(4, 4)).Count); // 9x9
        Assert.AreEqual(25, HedefKurallari.MenzilKareleri(harita, zehir, K(0, 0)).Count); // köşede 5x5
        Assert.AreEqual(0, HedefKurallari.MenzilKareleri(harita, Kart(HedefTipi.Kare, AlanSekli.MermiCizgisi, menzil: 5), K(4, 4)).Count);
        Assert.AreEqual(0, HedefKurallari.MenzilKareleri(harita, Kart(HedefTipi.Kare, AlanSekli.Kare2x2), K(4, 4)).Count);
    }

    [Test]
    public void Kistirma_GecerliFareKaresiDegismez()
    {
        var zehir = Kart(HedefTipi.Kare, AlanSekli.Kare2x2, menzil: 5);
        Assert.AreEqual(K(5, 5), HedefKurallari.KistirilmisHedef(harita, zehir, K(4, 4), K(5, 5)));
    }

    [Test]
    public void Kistirma_MenzilKenarinda2x2IceriKayar()
    {
        // Menzil 5, konum (4,4): menzil x 0-8. Fare en sağ sütunda (8,5): alan (7,5)-(8,6) olur, fare içinde kalır
        var zehir = Kart(HedefTipi.Kare, AlanSekli.Kare2x2, menzil: 5);
        Assert.AreEqual(K(7, 5), HedefKurallari.KistirilmisHedef(harita, zehir, K(4, 4), K(8, 5)));
        // Sağ üst köşe: iki yönde de içeri kayar
        Assert.AreEqual(K(7, 7), HedefKurallari.KistirilmisHedef(harita, zehir, K(4, 4), K(8, 8)));
    }

    [Test]
    public void Kistirma_FareMenzilDisindaysaEnYakinGecerliAlan()
    {
        var zehir = Kart(HedefTipi.Kare, AlanSekli.Kare2x2, menzil: 3); // konum (2,2): menzil 0-4
        Koordinat? h = HedefKurallari.KistirilmisHedef(harita, zehir, K(2, 2), K(9, 3));
        Assert.AreEqual(K(3, 3), h);
        foreach (Koordinat k in HedefKurallari.SabitAlan(zehir, h.Value, Yonelim.Yatay))
            Assert.LessOrEqual(Koordinat.Chebyshev(K(2, 2), k), 2);
    }

    [Test]
    public void Kistirma_DuvarYonuneGoreKayar_MenzilsizKartlarKistirilmaz()
    {
        var duvar = Kart(HedefTipi.Kare, AlanSekli.Duvar3x1, menzil: 4); // konum (4,4): menzil 1-7
        Assert.AreEqual(K(6, 7), HedefKurallari.KistirilmisHedef(harita, duvar, K(4, 4), K(7, 7), null, Yonelim.Yatay));
        Assert.AreEqual(K(7, 6), HedefKurallari.KistirilmisHedef(harita, duvar, K(4, 4), K(7, 7), null, Yonelim.Dikey));

        var sinirsiz = Kart(HedefTipi.Kare, AlanSekli.Kare2x2);
        Assert.IsNull(HedefKurallari.KistirilmisHedef(harita, sinirsiz, K(4, 4), K(9, 9)));
        var kanca = Kart(HedefTipi.Bitisik);
        Assert.IsNull(HedefKurallari.KistirilmisHedef(harita, kanca, K(4, 4), K(9, 9)));
    }
}
