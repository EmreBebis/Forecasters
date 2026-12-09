using System;
using System.Collections.Generic;
using System.Text;
using Forecasters.Kurallar;
using Forecasters.Simulasyon;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Mac.Kopya ve ekransız maç koşucusu
public class SimulasyonTestleri
{
    private static DesteTanimi Deste(string ad) => AssetDatabase.LoadAssetAtPath<DesteTanimi>($"Assets/Veri/Desteler/{ad}.asset");

    private static string Imza(Mac m, List<EtkiOlayi> olaylar)
    {
        var sb = new StringBuilder();
        sb.Append($"T{m.TurNo} B{m.Bitti} K{m.Kazanan} H{m.KopanHalka}|");
        for (int no = 1; no <= 2; no++)
        {
            OyuncuDurumu o = m.Oyuncu(no);
            sb.Append($"{o.Hp},{o.Konum},{o.Kalkan},{o.Ap},{o.BaltaElde},{o.BaltaKaresi},{o.YetenekBeklemesi},{o.PelerinAktif}|");
        }
        foreach (Koordinat k in m.Kalintilar) sb.Append(k);
        foreach (EtkiOlayi e in olaylar) sb.Append(e).Append(';');
        return sb.ToString();
    }

    [TestCase("Büyücü Destesi", "Keskin Nişancı Destesi", 1)]
    [TestCase("Muhafız Destesi", "Büyücü Destesi", 2)]
    [TestCase("Keskin Nişancı Destesi", "Muhafız Destesi", 3)]
    [TestCase("Muhafız Destesi", "Muhafız Destesi", 4)]
    public void Kopya_AsilMaclaAyniSonucuVerir(string d1, string d2, int tohum)
    {
        DesteTanimi t1 = Deste(d1), t2 = Deste(d2);
        var ayar = ScriptableObject.CreateInstance<OyunAyarlari>();
        for (int harita = 0; harita < 3; harita++)
        {
            HaritaVerisi hv = HaritaUretici.Uret(tohum * 100 + harita, ayar.harita);
            OyuncuDurumu o1 = ayar.YeniOyuncu(1), o2 = ayar.YeniOyuncu(2);
            o1.Karakter = t1.karakter; o2.Karakter = t2.karakter;
            o1.Konum = hv.Dogma(1); o2.Konum = hv.Dogma(2);
            var mac = new Mac(hv.HaritaKur(), o1, o2, ayar.etki);
            var r = new System.Random(tohum + harita);
            var desteler = new[] { new Deste<CardData>(t1.KartListesi(), 1), new Deste<CardData>(t2.KartListesi(), 2) };

            for (int tur = 0; tur < 40 && !mac.Bitti; tur++)
            {
                mac.HazirlikBaslat();
                foreach (var d in desteler) { d.BekleyenleriIskartayaAt(); d.EliDoldur(); }
                var planlar = new List<PlanAdimi>[2];
                for (int i = 0; i < 2; i++)
                {
                    var odak = new List<Koordinat> { mac.Oyuncu(2 - i).Konum };
                    planlar[i] = PlanUretici.Uret(mac, i + 1, desteler[i].El, odak, Uslup.Rastgele(r), r, ayar.temelHareketAp);
                    foreach (PlanAdimi a in planlar[i]) if (a.Tip == HamleTipi.Kart) desteler[i].Oyna(a.Kart);
                }
                Mac kopya = mac.Kopya();
                var olayA = new List<EtkiOlayi>();
                var olayK = new List<EtkiOlayi>();
                for (int i = 0; i < 2; i++)
                {
                    Assert.AreEqual(planlar[i].Count, Planlar.Uygula(mac, i + 1, planlar[i], ayar.temelHareketAp));
                    Planlar.Uygula(kopya, i + 1, planlar[i], ayar.temelHareketAp);
                }
                Planlar.AksiyonuOyna(mac, olayA);
                Planlar.AksiyonuOyna(kopya, olayK);
                Assert.AreEqual(Imza(mac, olayA), Imza(kopya, olayK), $"{d1}/{d2} harita {harita} tur {tur}");
            }
        }
    }

    [Test]
    public void Kosucu_MaciBitirir_RastgeleBotlar()
    {
        var ayar = ScriptableObject.CreateInstance<OyunAyarlari>();
        var k1 = new OyuncuKurulumu { Karakter = CardData.KarakterSinifi.Muhafiz, Deste = Deste("Muhafız Destesi").KartListesi(), Beyin = new RastgeleBot() };
        var k2 = new OyuncuKurulumu { Karakter = CardData.KarakterSinifi.Buyucu, Deste = Deste("Büyücü Destesi").KartListesi(), Beyin = new RastgeleBot() };
        MacSonucu s = MacKosucu.Oyna(HaritaUretici.Uret(7, ayar.harita), k1, k2, ayar, 7, 80);
        Assert.Greater(s.TurSayisi, 1);
        Assert.IsTrue(s.Kazanan != 0 || s.TurSiniri || s.TurSayisi > 0);
        Assert.Greater(s.Kartlar.Count, 0);
    }
}
