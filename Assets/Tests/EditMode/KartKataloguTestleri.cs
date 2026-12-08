using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Forecasters.Kurallar;

public class KartKataloguTestleri
{
    private const string Baslik = "Kart Sınıfı;Kart Adı;Ait Olduğu Karakter;AP;Hasar/Etki;Açıklama;Görsel;Hedef Tipi;Menzil;Alan Şekli;Hareket Etkisi;Yön Seçilir;Kalkan;AP Siler;AP Çalar";
    private readonly List<Object> olusturulan = new List<Object>();

    [TearDown]
    public void Temizle()
    {
        foreach (var o in olusturulan) Object.DestroyImmediate(o);
        olusturulan.Clear();
    }

    private CardData Kart(string ad, CardData.KartKategorisi kategori, CardData.KarakterSinifi sinif)
    {
        var k = ScriptableObject.CreateInstance<CardData>();
        k.kartAdi = ad;
        k.kategori = kategori;
        k.sinifKisitlamasi = sinif;
        olusturulan.Add(k);
        return k;
    }

    [Test]
    public void TabloOkunur_TurkceDegerlerEslesir()
    {
        string csv = "﻿" + Baslik + "\n" +
                     "Special;Ateş Duvarı;Büyücü;2;4;\"İstenilen yönde 3x1; kurulur\";;Kare;4;Duvar 3x1;Yok;Evet;;;\n" +
                     "# yorum satırı\n" +
                     "Standard;Çapraz İlerleme;Tümü;1;X;Çapraz hareket;Fil;Çapraz;;Hareket;Hedefe Gider;;;;\n" +
                     "Standard;Katmanlı Kalkan;Tümü;2;5 kalkan;;;Kendine;;Yok;;;5;;\n";
        var hatalar = new List<string>();
        var satirlar = KartTablosu.Ayristir(csv, hatalar);
        CollectionAssert.IsEmpty(hatalar);
        Assert.AreEqual(3, satirlar.Count);

        var ates = satirlar[0];
        Assert.AreEqual("Ateş Duvarı", ates.Ad);
        Assert.AreEqual(CardData.KartKategorisi.SpecialCard, ates.Kategori);
        Assert.AreEqual(CardData.KarakterSinifi.Buyucu, ates.Karakter);
        Assert.AreEqual(2, ates.Ap);
        Assert.AreEqual(4, ates.Hasar);
        Assert.AreEqual(4, ates.Menzil);
        Assert.AreEqual(AlanSekli.Duvar3x1, ates.AlanSekli);
        Assert.IsTrue(ates.YonelimSecilir);
        Assert.AreEqual("İstenilen yönde 3x1; kurulur", ates.Aciklama);
        Assert.AreEqual("Ateş Duvarı", ates.GorselAdi);

        var capraz = satirlar[1];
        Assert.AreEqual(HedefTipi.Capraz, capraz.HedefTipi);
        Assert.AreEqual(HareketEtkisi.HedefeGider, capraz.HareketEtkisi);
        Assert.AreEqual(0, capraz.Hasar);
        Assert.AreEqual("Fil", capraz.GorselAdi);

        Assert.AreEqual(5, satirlar[2].Kalkan);
        Assert.AreEqual(0, satirlar[2].Hasar);
    }

    [Test]
    public void HataliSatirlarRaporlanir()
    {
        string csv = Baslik + "\n" +
                     "Specal;A;Büyücü;2;4;;;;;;;;;;\n" +
                     "Special;B;Büyücü;iki;4;;;;;;;;;;\n" +
                     "Special;C;Büyücü;2;4;;;Uçuş;;;;;;;\n" +
                     "Special;D;Büyücü;2;4;;;;;;;;;;\n" +
                     "Special;D;Büyücü;2;4;;;;;;;;;;\n";
        var hatalar = new List<string>();
        var satirlar = KartTablosu.Ayristir(csv, hatalar);
        Assert.AreEqual(1, satirlar.Count);
        Assert.AreEqual(4, hatalar.Count);
        StringAssert.Contains("Satır 2", hatalar[0]);
    }

    [Test]
    public void EksikZorunluSutunHataVerir()
    {
        var hatalar = new List<string>();
        KartTablosu.Ayristir("Kart Adı;AP\nA;1\n", hatalar);
        Assert.IsTrue(hatalar.Exists(h => h.Contains("Kart Sınıfı")));
    }

    [Test]
    public void SatirKartVerisineUygulanir()
    {
        var hatalar = new List<string>();
        var s = KartTablosu.Ayristir(Baslik + "\nCharacter;Alev Dalgası;Büyücü;2;4;Koni büyü;;Yön;;Koni;;;;;\n", hatalar)[0];
        var kart = Kart("eski", CardData.KartKategorisi.StandardCard, CardData.KarakterSinifi.Tumu);
        s.Uygula(kart);
        Assert.AreEqual("Alev Dalgası", kart.kartAdi);
        Assert.AreEqual(CardData.KartKategorisi.CharacterCard, kart.kategori);
        Assert.AreEqual(HedefTipi.Yon, kart.hedefTipi);
        Assert.AreEqual(AlanSekli.Koni, kart.alanSekli);
        Assert.AreEqual("4", kart.hasarEtkiYazisi);
        Assert.AreEqual(CardData.KartTipi.Saldiri, kart.kartTipi);
    }

    private List<KeyValuePair<CardData, int>> Girdiler(params (CardData, int)[] g)
    {
        var l = new List<KeyValuePair<CardData, int>>();
        foreach (var (k, a) in g) l.Add(new KeyValuePair<CardData, int>(k, a));
        return l;
    }

    [Test]
    public void GecerliDeste_24Kart()
    {
        var c1 = Kart("Alev", CardData.KartKategorisi.CharacterCard, CardData.KarakterSinifi.Buyucu);
        var c2 = Kart("Yıldırım", CardData.KartKategorisi.CharacterCard, CardData.KarakterSinifi.Buyucu);
        var sp = new CardData[6];
        for (int i = 0; i < 6; i++) sp[i] = Kart("S" + i, CardData.KartKategorisi.SpecialCard, CardData.KarakterSinifi.Buyucu);
        var st = new CardData[4];
        for (int i = 0; i < 4; i++) st[i] = Kart("T" + i, CardData.KartKategorisi.StandardCard, CardData.KarakterSinifi.Tumu);

        var g = Girdiler((c1, 1), (c2, 1), (sp[0], 1), (sp[1], 1), (sp[2], 1), (sp[3], 1), (sp[4], 1), (sp[5], 1),
            (st[0], 4), (st[1], 4), (st[2], 4), (st[3], 4));
        var katalog = new List<CardData> { c1, c2 };
        var ozet = DesteKurallari.Varsayilan.Denetle(CardData.KarakterSinifi.Buyucu, g, katalog);
        CollectionAssert.IsEmpty(ozet.Hatalar);
        Assert.AreEqual(24, ozet.Toplam);
        Assert.AreEqual(2, ozet.Character);
    }

    [Test]
    public void DesteKuralIhlalleriBulunur()
    {
        var c1 = Kart("Alev", CardData.KartKategorisi.CharacterCard, CardData.KarakterSinifi.Buyucu);
        var c2 = Kart("Yıldırım", CardData.KartKategorisi.CharacterCard, CardData.KarakterSinifi.Buyucu);
        var lazer = Kart("Lazer", CardData.KartKategorisi.CharacterCard, CardData.KarakterSinifi.KeskinNisanci);
        var sp = Kart("S", CardData.KartKategorisi.SpecialCard, CardData.KarakterSinifi.Buyucu);
        var st = Kart("T", CardData.KartKategorisi.StandardCard, CardData.KarakterSinifi.Tumu);

        var g = Girdiler((c1, 2), (lazer, 1), (sp, 3), (st, 5));
        var ozet = DesteKurallari.Varsayilan.Denetle(CardData.KarakterSinifi.Buyucu, g, new[] { c1, c2, lazer });
        Assert.IsFalse(ozet.Gecerli);
        Assert.IsTrue(ozet.Hatalar.Exists(h => h.Contains("Alev") && h.Contains("tam 1")));
        Assert.IsTrue(ozet.Hatalar.Exists(h => h.Contains("Lazer") && h.Contains("karakterin kartı değil")));
        Assert.IsTrue(ozet.Hatalar.Exists(h => h.Contains("Eksik Character kartı: Yıldırım")));
        Assert.IsTrue(ozet.Hatalar.Exists(h => h.Contains("en fazla 2")));
        Assert.IsTrue(ozet.Hatalar.Exists(h => h.Contains("en fazla 4")));
        Assert.IsTrue(ozet.Hatalar.Exists(h => h.Contains("Special kart tam 6")));
        Assert.IsTrue(ozet.Hatalar.Exists(h => h.Contains("Standard kart 16-24")));
    }

    [Test]
    public void DesteTanimi_AdetVeListe()
    {
        var deste = ScriptableObject.CreateInstance<DesteTanimi>();
        olusturulan.Add(deste);
        var k = Kart("A", CardData.KartKategorisi.StandardCard, CardData.KarakterSinifi.Tumu);
        deste.AdetAyarla(k, 3);
        Assert.AreEqual(3, deste.Adet(k));
        Assert.AreEqual(3, deste.KartListesi().Count);
        deste.AdetAyarla(k, 0);
        Assert.AreEqual(0, deste.Toplam);
    }

    [Test]
    public void GercekTablo_BuyuKartlariKalintiBirakir()
    {
        string yol = System.IO.Path.Combine(Application.dataPath, "Veri/Kartlar.csv");
        var hatalar = new List<string>();
        var satirlar = KartTablosu.Ayristir(System.IO.File.ReadAllText(yol), hatalar);
        CollectionAssert.IsEmpty(hatalar);
        var kalintili = satirlar.FindAll(s => s.KalintiBirakir).ConvertAll(s => s.Ad);
        CollectionAssert.AreEquivalent(new[] { "Alev Dalgası", "Gecikmeli Yıldırım", "Sarmaşık Koridoru",
            "Enerji Sifonu", "Ateş Duvarı", "Zehir Bulutu" }, kalintili);
    }
}
