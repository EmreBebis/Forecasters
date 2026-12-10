using System;
using System.Collections.Generic;
using Forecasters.Kurallar;

namespace Forecasters.Simulasyon
{
    // Karşılaştırma için: rakibe doğru gelişigüzel bir plan yapar
    public class RastgeleBot : IBeyin
    {
        public string Ad => "Rastgele";

        public List<PlanAdimi> Planla(PlanlamaBilgisi b)
        {
            var odak = new List<Koordinat> { b.Mac.Oyuncu(3 - b.No).Konum };
            return PlanUretici.Uret(b.Mac, b.No, b.El, odak, Uslup.Rastgele(b.Rng), b.Rng, b.HareketAp);
        }

        public void TurSonu(PlanlamaBilgisi b, List<PlanAdimi> rakipPlani) { }
        public void MacSonu(int no, int kazanan) { }
    }

    // Öğrenen bot ayarları
    public class BotAyarlari
    {
        public int AdayPlan = 16;        // kendi denediği plan sayısı
        public int RakipTahmini = 6;     // her aday için düşünülen rakip planı
        public double Sicaklik = 0.04;   // karar rastgeleliği (insan gibi okunmazlık); 0 = hep en iyisi
        public double Temkin = 0.3;      // kötü senaryoya verilen ağırlık (0 ortalama, 1 en kötü durum)
        public bool Ogren = true;
    }

    // Her hazırlıkta aday planlarını, rakibin tahmini planlarına karşı maçın kopyasında oynatıp
    // öğrenilmiş değer modeliyle puanlar. Maç bitince değer modelini, her tur rakip modelini günceller.
    public class OgrenenBot : IBeyin
    {
        private readonly DegerModeli deger;
        private readonly RakipModeli rakipModeli;
        private readonly UslupModeli uslup;
        private readonly List<double[]> secilenUsluplar = new List<double[]>();
        private readonly BotAyarlari ayar;
        private readonly List<double[]> durumlar = new List<double[]>();
        private string anahtar;
        public string Ad { get; }
        public long Simulasyon { get; private set; }

        public OgrenenBot(string ad, DegerModeli deger, RakipModeli rakip, UslupModeli uslup, BotAyarlari ayar)
        {
            this.uslup = uslup;
            Ad = ad;
            this.deger = deger;
            rakipModeli = rakip;
            this.ayar = ayar;
        }

        public List<PlanAdimi> Planla(PlanlamaBilgisi b)
        {
            Mac baz = b.Mac;
            int no = b.No, rno = 3 - no;
            Random r = b.Rng;
            anahtar = DegerModeli.Anahtar(baz.Oyuncu(no).Karakter, baz.Oyuncu(rno).Karakter);
            string rakipAnahtari = DegerModeli.Anahtar(baz.Oyuncu(rno).Karakter, baz.Oyuncu(no).Karakter);
            durumlar.Add(Ozellikler.Hesapla(baz, no));

            // 1) Rakibin olası planları: elini bilmediği için destesinden rastgele el çeker,
            //    rakip modeline göre (bu rakip genelde ne yapıyor) ağırlıklı seçer
            var benimKonum = new List<Koordinat> { baz.Oyuncu(no).Konum };
            var havuz = new List<List<PlanAdimi>>();
            var agirlik = new List<double>();
            for (int i = 0; i < ayar.RakipTahmini * 3; i++)
            {
                List<CardData> el = RastgeleEl(b.RakipDestesi, r);
                List<PlanAdimi> p = PlanUretici.Uret(baz, rno, el, benimKonum, Uslup.Kur(uslup.Ornekle(rakipAnahtari, r)), r, b.HareketAp);
                havuz.Add(p);
                agirlik.Add(rakipModeli.Olasilik(rakipAnahtari, RakipModeli.Kova(baz, rno, p, b.HareketAp)));
            }
            var rakipPlanlari = new List<List<PlanAdimi>>();
            for (int i = 0; i < ayar.RakipTahmini && havuz.Count > 0; i++)
            {
                int s = AgirlikliSec(agirlik, r);
                rakipPlanlari.Add(havuz[s]);
                havuz.RemoveAt(s);
                agirlik.RemoveAt(s);
            }

            // 2) Rakibin tahmini bitiş kareleri kendi planlarının odağı olur
            var odaklar = new List<Koordinat> { baz.Oyuncu(rno).Konum };
            foreach (List<PlanAdimi> p in rakipPlanlari)
            {
                Mac m = baz.Kopya();
                Planlar.Uygula(m, rno, p, b.HareketAp);
                odaklar.Add(m.Kuyruk(rno).SanalKonum);
            }

            // 3) Aday planlar (boş plan dahil) her rakip tahminine karşı oynatılır
            // Üsluplar öğrenilen dağılımdan; boş planın üslubu "hiç kart oynamayan, durgun"
            var adaylar = new List<List<PlanAdimi>> { new List<PlanAdimi>() };
            var usluplar = new List<double[]> { null };
            for (int i = 0; i < ayar.AdayPlan; i++)
            {
                double[] u = uslup.Ornekle(anahtar, r);
                usluplar.Add(u);
                adaylar.Add(PlanUretici.Uret(baz, no, b.El, odaklar, Uslup.Kur(u), r, b.HareketAp));
            }

            var puan = new double[adaylar.Count];
            for (int a = 0; a < adaylar.Count; a++)
            {
                double top = 0, enKotu = double.MaxValue;
                foreach (List<PlanAdimi> rp in rakipPlanlari)
                {
                    Mac m = no == 1 ? Planlar.Oynat(baz, adaylar[a], rp, b.HareketAp) : Planlar.Oynat(baz, rp, adaylar[a], b.HareketAp);
                    Simulasyon++;
                    if (!m.Bitti) m.HazirlikBaslat();
                    double v = deger.Deger(m, no);
                    top += v;
                    enKotu = Math.Min(enKotu, v);
                }
                double ort = top / Math.Max(1, rakipPlanlari.Count);
                puan[a] = (1 - ayar.Temkin) * ort + ayar.Temkin * (rakipPlanlari.Count > 0 ? enKotu : ort);
            }

            // 4) Softmax seçim: iyi planlar öne çıkar ama bot tamamen tahmin edilebilir olmaz
            int secilen = Softmax(puan, ayar.Sicaklik, r);
            if (usluplar[secilen] != null) secilenUsluplar.Add(usluplar[secilen]);
            return adaylar[secilen];
        }

        public void TurSonu(PlanlamaBilgisi b, List<PlanAdimi> rakipPlani)
        {
            if (!ayar.Ogren) return;
            Mac baz = b.Mac;
            int rno = 3 - b.No;
            string rakipAnahtari = DegerModeli.Anahtar(baz.Oyuncu(rno).Karakter, baz.Oyuncu(b.No).Karakter);
            rakipModeli.Gozlemle(rakipAnahtari, RakipModeli.Kova(baz, rno, rakipPlani, b.HareketAp));
        }

        public void MacSonu(int no, int kazanan)
        {
            if (ayar.Ogren && anahtar != null)
            {
                deger.Ogren(anahtar, durumlar, kazanan == 0 ? 0 : kazanan == no ? 1 : -1);
                if (kazanan == no) uslup.Ogren(anahtar, secilenUsluplar);
            }
            durumlar.Clear();
            secilenUsluplar.Clear();
        }

        private static List<CardData> RastgeleEl(IReadOnlyList<CardData> deste, Random r)
        {
            var el = new List<CardData>();
            var havuz = new List<CardData>(deste);
            for (int i = 0; i < Deste<CardData>.VarsayilanElBoyutu && havuz.Count > 0; i++)
            {
                int s = r.Next(havuz.Count);
                el.Add(havuz[s]);
                havuz.RemoveAt(s);
            }
            return el;
        }

        private static int AgirlikliSec(List<double> w, Random r)
        {
            double top = 0;
            foreach (double x in w) top += x;
            double v = r.NextDouble() * top;
            for (int i = 0; i < w.Count; i++) { v -= w[i]; if (v <= 0) return i; }
            return w.Count - 1;
        }

        private static int Softmax(double[] puan, double sicaklik, Random r)
        {
            int enIyi = 0;
            for (int i = 1; i < puan.Length; i++) if (puan[i] > puan[enIyi]) enIyi = i;
            if (sicaklik <= 0) return enIyi;
            var w = new List<double>(puan.Length);
            foreach (double p in puan) w.Add(Math.Exp((p - puan[enIyi]) / sicaklik));
            return AgirlikliSec(w, r);
        }
    }
}
