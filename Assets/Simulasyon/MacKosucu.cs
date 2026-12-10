using System;
using System.Collections.Generic;
using Forecasters.Kurallar;

namespace Forecasters.Simulasyon
{
    // Botun hazırlıkta gördüğü bilgi. Rakibin eli ve kuyruğu görünmez; rakibin deste listesi açık kabul edilir.
    public class PlanlamaBilgisi
    {
        public Mac Mac;                              // hazırlık başı durumunun kopyası (bot bozabilir)
        public int No;
        public IReadOnlyList<CardData> El;
        public IReadOnlyList<CardData> RakipDestesi;
        public int HareketAp;
        public Random Rng;
    }

    public interface IBeyin
    {
        string Ad { get; }
        List<PlanAdimi> Planla(PlanlamaBilgisi b);
        // Aksiyon bitti: rakibin planı açığa çıktı (gerçek oyunda da aksiyonda görülür)
        void TurSonu(PlanlamaBilgisi b, List<PlanAdimi> rakipPlani);
        // Maç bitti: kazanan oyuncu no (0 berabere)
        void MacSonu(int no, int kazanan);
    }

    public class OyuncuKurulumu
    {
        public CardData.KarakterSinifi Karakter;
        public List<CardData> Deste;
        public IBeyin Beyin;
        // Rakibin bu oyuncunun destesi hakkındaki tahmini (gerçek deste gizli); null = gerçek deste
        public List<CardData> Bilinen;
    }

    // Bir maçın sonucu ve istatistikleri
    public class MacSonucu
    {
        public int Kazanan;          // 0 = berabere
        public int TurSayisi;
        public bool TurSiniri;       // tur sınırına takıldı (berabere sayılır)
        public int KopanHalka;
        public readonly int[] VerilenHasar = new int[2];
        public readonly Dictionary<string, KartIstatistigi> Kartlar = new Dictionary<string, KartIstatistigi>();
    }

    public class KartIstatistigi
    {
        public string Ad;
        public CardData.KarakterSinifi Sahip;
        public int Oynanma;
        public int Hasar;
        public int ApToplam;
    }

    public static class MacKosucu
    {
        public const string YetenekPasifAdi = "(yetenek/pasif)";

        // GameManager + DeckManager tur akışının ekransız karşılığı
        public static MacSonucu Oyna(HaritaVerisi harita, OyuncuKurulumu k1, OyuncuKurulumu k2, OyunAyarlari ayarlar,
            int tohum, int turSiniri = 60)
        {
            var rng = new Random(tohum);
            OyuncuDurumu o1 = ayarlar.YeniOyuncu(1), o2 = ayarlar.YeniOyuncu(2);
            o1.Karakter = k1.Karakter;
            o2.Karakter = k2.Karakter;
            o1.Konum = harita.Dogma(1);
            o2.Konum = harita.Dogma(2);
            var mac = new Mac(harita.HaritaKur(), o1, o2, ayarlar.etki);
            var desteler = new[] { new Deste<CardData>(k1.Deste, rng.Next()), new Deste<CardData>(k2.Deste, rng.Next()) };
            var kurulum = new[] { k1, k2 };
            var sonuc = new MacSonucu();
            int hareketAp = ayarlar.temelHareketAp;

            while (!mac.Bitti)
            {
                if (mac.TurNo >= turSiniri) { sonuc.TurSiniri = true; break; }
                mac.HazirlikBaslat();
                foreach (var d in desteler) { d.BekleyenleriIskartayaAt(); d.EliDoldur(); }

                // İki oyuncu aynı durumdan, birbirini görmeden planlar
                Mac hazirlik = mac.Kopya();
                var bilgiler = new PlanlamaBilgisi[2];
                var planlar = new List<PlanAdimi>[2];
                for (int i = 0; i < 2; i++)
                {
                    bilgiler[i] = new PlanlamaBilgisi
                    {
                        Mac = hazirlik.Kopya(), No = i + 1, El = new List<CardData>(desteler[i].El),
                        RakipDestesi = kurulum[1 - i].Bilinen ?? kurulum[1 - i].Deste, HareketAp = hareketAp, Rng = new Random(rng.Next())
                    };
                    planlar[i] = kurulum[i].Beyin.Planla(bilgiler[i]) ?? new List<PlanAdimi>();
                }
                for (int i = 0; i < 2; i++)
                {
                    int n = Planlar.Uygula(mac, i + 1, planlar[i], hareketAp);
                    if (n < planlar[i].Count) planlar[i].RemoveRange(n, planlar[i].Count - n);
                    foreach (PlanAdimi a in planlar[i]) if (a.Tip == HamleTipi.Kart) desteler[i].Oyna(a.Kart);
                }

                var olaylar = new List<EtkiOlayi>();
                Planlar.AksiyonuOyna(mac, olaylar);
                Kaydet(sonuc, olaylar, mac);

                for (int i = 0; i < 2; i++)
                {
                    bilgiler[i].Mac = hazirlik.Kopya();
                    kurulum[i].Beyin.TurSonu(bilgiler[i], planlar[1 - i]);
                }
            }

            sonuc.Kazanan = mac.Bitti ? mac.Kazanan : 0;
            sonuc.TurSayisi = mac.TurNo;
            sonuc.KopanHalka = mac.KopanHalka;
            k1.Beyin.MacSonu(1, sonuc.Kazanan);
            k2.Beyin.MacSonu(2, sonuc.Kazanan);
            return sonuc;
        }

        private static void Kaydet(MacSonucu s, List<EtkiOlayi> olaylar, Mac mac)
        {
            foreach (EtkiOlayi e in olaylar)
            {
                if (e.KaynakNo < 1 || e.KaynakNo > 2) continue;
                if (e.Tip == OlayTipi.KartOynandi && e.Kart != null)
                {
                    KartIstatistigi k = Istatistik(s, e.Kart.kartAdi, e.Kart.sinifKisitlamasi);
                    k.Oynanma++;
                    k.ApToplam += e.Kart.apBedeli;
                }
                else if (e.Tip == OlayTipi.Hasar && e.OyuncuNo != e.KaynakNo)
                {
                    int miktar = e.Miktar + (e.Sonuc != null ? e.Sonuc.KalkanEmdi : 0);
                    s.VerilenHasar[e.KaynakNo - 1] += e.Miktar;
                    string ad = e.Kart != null ? e.Kart.kartAdi : YetenekPasifAdi + " " + Karakterler.Ad(mac.Oyuncu(e.KaynakNo).Karakter);
                    Istatistik(s, ad, e.Kart != null ? e.Kart.sinifKisitlamasi : mac.Oyuncu(e.KaynakNo).Karakter).Hasar += miktar;
                }
            }
        }

        private static KartIstatistigi Istatistik(MacSonucu s, string ad, CardData.KarakterSinifi sahip)
        {
            if (!s.Kartlar.TryGetValue(ad, out KartIstatistigi k))
                s.Kartlar[ad] = k = new KartIstatistigi { Ad = ad, Sahip = sahip };
            return k;
        }
    }
}
