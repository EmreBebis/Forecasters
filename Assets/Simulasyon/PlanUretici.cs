using System;
using System.Collections.Generic;
using Forecasters.Kurallar;

namespace Forecasters.Simulasyon
{
    // Plan üretirken eğilimler (bot her adayda farklı bir üslup dener; çeşitlilik için)
    public struct Uslup
    {
        public double Yaklasma;      // -1 kaç, +1 yaklaş
        public double Saldirganlik;  // kart ağırlığı
        public double Hareketlilik;  // yürüme ağırlığı
        public double Durma;         // her adımda planı bitirme ağırlığı
        public double Isabet;        // hedefi odağa yakın seçme olasılığı (0-1)

        // 0-1 aralığındaki 5 sayıdan üslup (öğrenilen dağılım bu uzayda tutulur)
        public const int Boyut = 5;
        public static Uslup Kur(double[] u) => new Uslup
        {
            Yaklasma = u[0] * 2 - 1,
            Saldirganlik = 0.5 + u[1] * 2,
            Hareketlilik = 0.3 + u[2] * 1.5,
            Durma = 0.1 + u[3] * 0.5,
            Isabet = 0.5 + u[4] * 0.5
        };

        public static Uslup Rastgele(Random r) => new Uslup
        {
            Yaklasma = r.NextDouble() * 2 - 1,
            Saldirganlik = 0.5 + r.NextDouble() * 2,
            Hareketlilik = 0.3 + r.NextDouble() * 1.5,
            Durma = 0.1 + r.NextDouble() * 0.5,
            Isabet = 0.5 + r.NextDouble() * 0.5
        };
    }

    public static class PlanUretici
    {
        private static readonly Koordinat[] Dort = { new Koordinat(1, 0), new Koordinat(-1, 0), new Koordinat(0, 1), new Koordinat(0, -1) };

        // Hazırlıktaki maçta 'no' için geçerli bir plan üretir. odaklar: rakibin bulunması beklenen kareler.
        public static List<PlanAdimi> Uret(Mac baz, int no, IReadOnlyList<CardData> el, IReadOnlyList<Koordinat> odaklar,
            Uslup u, Random r, int hareketAp, int adimSiniri = 10, KomboBaglami kombo = null, IReadOnlyList<PlanAdimi> onEk = null)
        {
            Mac m = baz.Kopya();
            OyuncuKuyrugu k = m.Kuyruk(no);
            OyuncuDurumu ben = m.Oyuncu(no);
            var kalanEl = new List<CardData>(el);
            var plan = new List<PlanAdimi>();
            // Kombo için bu turda ve önceki turda oynanan kartlar
            var oncekiler = new List<CardData>();
            if (kombo?.OncekiTur != null) oncekiler.AddRange(kombo.OncekiTur);
            // Ön ek: iyi bir planın başı korunur, gerisi yeniden üretilir (yerel arama)
            if (onEk != null)
            {
                int n = Planlar.Uygula(m, no, onEk, hareketAp);
                for (int i = 0; i < n; i++)
                {
                    plan.Add(onEk[i]);
                    if (onEk[i].Tip == HamleTipi.Kart) { kalanEl.Remove(onEk[i].Kart); oncekiler.Add(onEk[i].Kart); }
                }
            }
            var secenekler = new List<(double agirlik, int tur, int indeks)>();

            for (int adim = plan.Count; adim < adimSiniri; adim++)
            {
                if (k.SonHamleKilitli) break;
                Koordinat konum = k.SanalKonum;
                Koordinat odak = odaklar.Count > 0 ? odaklar[r.Next(odaklar.Count)] : konum;

                secenekler.Clear();
                if (adim > 0) secenekler.Add((u.Durma, 0, 0));
                if (ben.Ap >= hareketAp)
                    for (int d = 0; d < 4; d++)
                    {
                        Koordinat h = new Koordinat(konum.X + Dort[d].X, konum.Z + Dort[d].Z);
                        if (!m.Harita.TemelAdimGecerliMi(konum, h)) continue;
                        int fark = Koordinat.Chebyshev(konum, odak) - Koordinat.Chebyshev(h, odak); // + = yaklaşıyor
                        double w = u.Hareketlilik * Math.Exp(u.Yaklasma * fark * 1.2);
                        secenekler.Add((w, 1, d));
                    }
                for (int i = 0; i < kalanEl.Count; i++)
                    if (kalanEl[i].apBedeli <= ben.Ap && HedefKurallari.SinifUygunMu(kalanEl[i], ben.Karakter))
                        secenekler.Add((u.Saldirganlik / Math.Max(1, kalanEl.Count / 2) *
                            (kombo != null ? kombo.Model.Carpan(kombo.Karakter, oncekiler, kalanEl[i]) : 1), 2, i));
                if (ben.YetenekHazir && !k.YetenekKuyrukta) secenekler.Add((u.Saldirganlik * 0.6, 3, 0));
                if (secenekler.Count == 0) break;

                bool eklendi = false;
                while (secenekler.Count > 0 && !eklendi)
                {
                    int s = Sec(secenekler, r);
                    var (_, tur, indeks) = secenekler[s];
                    secenekler.RemoveAt(s);
                    if (tur == 0) return plan;
                    PlanAdimi? a = null;
                    if (tur == 1) a = PlanAdimi.Hareket(new Koordinat(konum.X + Dort[indeks].X, konum.Z + Dort[indeks].Z));
                    else if (tur == 2) a = KartAdimi(m, no, kalanEl[indeks], konum, odak, u, r);
                    else a = YetenekAdimi(m, ben, konum, odak, r);
                    if (a == null) continue;
                    var tek = new[] { a.Value };
                    if (Planlar.Uygula(m, no, tek, hareketAp) != 1) continue;
                    plan.Add(a.Value);
                    if (tur == 2) { oncekiler.Add(kalanEl[indeks]); kalanEl.RemoveAt(indeks); }
                    eklendi = true;
                }
                if (!eklendi) break;
            }
            return plan;
        }

        private static int Sec(List<(double agirlik, int tur, int indeks)> s, Random r)
        {
            double top = 0;
            foreach (var x in s) top += x.agirlik;
            double v = r.NextDouble() * top;
            for (int i = 0; i < s.Count; i++) { v -= s[i].agirlik; if (v <= 0) return i; }
            return s.Count - 1;
        }

        private static PlanAdimi? KartAdimi(Mac m, int no, CardData kart, Koordinat konum, Koordinat odak, Uslup u, Random r)
        {
            Yonelim y = kart.yonelimSecilir && r.Next(2) == 0 ? Yonelim.Dikey : Yonelim.Yatay;
            if (!HedefKurallari.HedefGerekir(kart)) return PlanAdimi.KartOyna(kart, konum, y);
            List<Koordinat> hedefler = HedefKurallari.GecerliHedefler(m.Harita, kart, konum, m.PlanlamaKalintilari(no), y);
            if (hedefler.Count == 0) return null;
            Koordinat hedef;
            if (r.NextDouble() < u.Isabet)
            {
                // Odağa en yakın hedeflerden biri
                int enIyi = int.MaxValue;
                var adaylar = new List<Koordinat>();
                foreach (Koordinat h in hedefler)
                {
                    int d = Koordinat.Chebyshev(h, odak);
                    if (d < enIyi) { enIyi = d; adaylar.Clear(); }
                    if (d == enIyi) adaylar.Add(h);
                }
                hedef = adaylar[r.Next(adaylar.Count)];
            }
            else hedef = hedefler[r.Next(hedefler.Count)];
            return PlanAdimi.KartOyna(kart, hedef, y);
        }

        private static PlanAdimi? YetenekAdimi(Mac m, OyuncuDurumu ben, Koordinat konum, Koordinat odak, Random r)
        {
            switch (ben.Yetenek)
            {
                case AktifYetenek.KozmikGirdap:
                case AktifYetenek.Sicrayis:
                    {
                        var adaylar = new List<Koordinat>();
                        int enIyi = int.MaxValue;
                        for (int dz = -4; dz <= 4; dz++)
                            for (int dx = -4; dx <= 4; dx++)
                            {
                                var h = new Koordinat(odak.X + dx, odak.Z + dz);
                                bool gecerli = ben.Yetenek == AktifYetenek.KozmikGirdap
                                    ? Yetenekler.GirdapHedefiGecerli(m.Harita, h)
                                    : Yetenekler.SicrayisHedefiGecerli(m.Harita, konum, h, m.Ayarlar);
                                if (!gecerli) continue;
                                int d = Koordinat.Chebyshev(h, odak);
                                if (d < enIyi) { enIyi = d; adaylar.Clear(); }
                                if (d == enIyi) adaylar.Add(h);
                            }
                        if (adaylar.Count == 0) return null;
                        int secenek = ben.BaltaElde && r.NextDouble() < 0.7 ? 0 : 1;
                        return PlanAdimi.Yetenek(adaylar[r.Next(adaylar.Count)], secenek);
                    }
                default:
                    return PlanAdimi.Yetenek(konum, 0);
            }
        }
    }
}
