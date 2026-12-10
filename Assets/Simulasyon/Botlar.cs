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
        public int Iyilestirme = 3;      // en iyi kaç planın sonu yeniden denenir (her biri 3 varyasyon)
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
        private readonly KomboModeli kombo;
        // Kombo öğrenimi: son iki turda oynanan kartlar ve son turun başındaki değer
        private List<CardData> ikiTurOnce = new List<CardData>(), sonTur = new List<CardData>(), rakipSonTur = new List<CardData>();
        private double? sonTurDegeri;
        private CardData.KarakterSinifi karakter;
        private readonly List<double[]> secilenUsluplar = new List<double[]>();
        private readonly BotAyarlari ayar;
        private readonly List<double[]> durumlar = new List<double[]>();
        private string anahtar;
        public string Ad { get; }
        public long Simulasyon { get; private set; }

        public OgrenenBot(string ad, DegerModeli deger, RakipModeli rakip, UslupModeli uslup, KomboModeli kombo, BotAyarlari ayar)
        {
            this.kombo = kombo;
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
            karakter = baz.Oyuncu(no).Karakter;

            // Geçen turun kazancı (değer artışı) o turda oynanan kartlara ve kombolarına yazılır
            double simdi = deger.Deger(baz, no);
            if (ayar.Ogren && sonTurDegeri.HasValue && sonTur.Count > 0)
                kombo.Ogren(karakter, ikiTurOnce, sonTur, simdi - sonTurDegeri.Value);
            var benimKombo = new KomboBaglami { Model = kombo, Karakter = karakter, OncekiTur = sonTur };
            var rakipKombo = new KomboBaglami { Model = kombo, Karakter = baz.Oyuncu(rno).Karakter, OncekiTur = rakipSonTur };

            // 1) Rakibin olası planları: elini bilmediği için destesinden rastgele el çeker,
            //    rakip modeline göre (bu rakip genelde ne yapıyor) ağırlıklı seçer
            var benimKonum = new List<Koordinat> { baz.Oyuncu(no).Konum };
            var havuz = new List<List<PlanAdimi>>();
            var agirlik = new List<double>();
            for (int i = 0; i < ayar.RakipTahmini * 3; i++)
            {
                List<CardData> el = RastgeleEl(b.RakipDestesi, r);
                List<PlanAdimi> p = PlanUretici.Uret(baz, rno, el, benimKonum, Uslup.Kur(uslup.Ornekle(rakipAnahtari, r)), r, b.HareketAp, 10, rakipKombo);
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
                adaylar.Add(PlanUretici.Uret(baz, no, b.El, odaklar, Uslup.Kur(u), r, b.HareketAp, 10, benimKombo));
            }

            var puan = new List<double>();
            for (int a = 0; a < adaylar.Count; a++) puan.Add(Puanla(adaylar[a]));

            // 3b) Yerel arama: en iyi planların başı korunup sonu farklı biçimde yeniden üretilir
            var sira = new List<int>();
            for (int i = 1; i < adaylar.Count; i++) if (adaylar[i].Count > 0) sira.Add(i);
            sira.Sort((x, y) => puan[y].CompareTo(puan[x]));
            for (int s = 0; s < Math.Min(ayar.Iyilestirme, sira.Count); s++)
            {
                List<PlanAdimi> iyi = adaylar[sira[s]];
                for (int v = 0; v < 3; v++)
                {
                    var onEk = iyi.GetRange(0, r.Next(iyi.Count));
                    double[] u = uslup.Ornekle(anahtar, r);
                    var yeni = PlanUretici.Uret(baz, no, b.El, odaklar, Uslup.Kur(u), r, b.HareketAp, 10, benimKombo, onEk);
                    adaylar.Add(yeni);
                    usluplar.Add(u);
                    puan.Add(Puanla(yeni));
                }
            }

            // 4) Softmax seçim: iyi planlar öne çıkar ama bot tamamen tahmin edilebilir olmaz
            int secilen = Softmax(puan.ToArray(), ayar.Sicaklik, r);
            if (usluplar[secilen] != null) secilenUsluplar.Add(usluplar[secilen]);
            ikiTurOnce = sonTur;
            sonTur = new List<CardData>();
            foreach (PlanAdimi a in adaylar[secilen]) if (a.Tip == HamleTipi.Kart) sonTur.Add(a.Kart);
            sonTurDegeri = simdi;
            return adaylar[secilen];

            double Puanla(List<PlanAdimi> aday)
            {
                double top = 0, enKotu = double.MaxValue;
                foreach (List<PlanAdimi> rp in rakipPlanlari)
                {
                    Mac m = no == 1 ? Planlar.Oynat(baz, aday, rp, b.HareketAp) : Planlar.Oynat(baz, rp, aday, b.HareketAp);
                    Simulasyon++;
                    if (!m.Bitti) m.HazirlikBaslat();
                    double v = deger.Deger(m, no);
                    top += v;
                    enKotu = Math.Min(enKotu, v);
                }
                double ort = top / Math.Max(1, rakipPlanlari.Count);
                return (1 - ayar.Temkin) * ort + ayar.Temkin * (rakipPlanlari.Count > 0 ? enKotu : ort);
            }
        }

        public void TurSonu(PlanlamaBilgisi b, List<PlanAdimi> rakipPlani)
        {
            if (!ayar.Ogren) return;
            Mac baz = b.Mac;
            int rno = 3 - b.No;
            string rakipAnahtari = DegerModeli.Anahtar(baz.Oyuncu(rno).Karakter, baz.Oyuncu(b.No).Karakter);
            rakipModeli.Gozlemle(rakipAnahtari, RakipModeli.Kova(baz, rno, rakipPlani, b.HareketAp));
            rakipSonTur = new List<CardData>();
            foreach (PlanAdimi a in rakipPlani) if (a.Tip == HamleTipi.Kart) rakipSonTur.Add(a.Kart);
        }

        public void MacSonu(int no, int kazanan)
        {
            if (ayar.Ogren && anahtar != null)
            {
                // Son turun kazancı: maç sonucuna göre
                if (sonTurDegeri.HasValue && sonTur.Count > 0)
                    kombo.Ogren(karakter, ikiTurOnce, sonTur, (kazanan == 0 ? 0 : kazanan == no ? 1 : -1) - sonTurDegeri.Value);
                deger.Ogren(anahtar, durumlar, kazanan == 0 ? 0 : kazanan == no ? 1 : -1);
                if (kazanan == no) uslup.Ogren(anahtar, secilenUsluplar);
            }
            durumlar.Clear();
            secilenUsluplar.Clear();
            ikiTurOnce = new List<CardData>(); sonTur = new List<CardData>(); rakipSonTur = new List<CardData>();
            sonTurDegeri = null;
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
