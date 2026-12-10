using System;
using System.Collections.Generic;
using Forecasters.Kurallar;

namespace Forecasters.Simulasyon
{
    // Bir durumun 'no' oyuncusu için ne kadar iyi olduğunu ölçen özellikler (hepsi kabaca -1..1 aralığında)
    public static class Ozellikler
    {
        public static readonly string[] Adlar =
        {
            "sabit", "can farkı", "kendi can", "rakip can", "kalkan farkı", "mesafe", "bitişik", "görüş hattı",
            "kendi AP", "rakip AP", "kendi yetenek hazır", "rakip yetenek hazır", "kendi daralma güvenliği",
            "rakip daralma güvenliği", "kendi balta elde", "rakip balta elde", "kalıntı yakınlığı", "kendi siper",
            "kendi merkez uzaklığı", "rakip merkez uzaklığı", "daralma yakın × mesafe"
        };
        public static int Sayi => Adlar.Length;

        public static double[] Hesapla(Mac m, int no)
        {
            OyuncuDurumu ben = m.Oyuncu(no), rakip = m.Oyuncu(3 - no);
            Harita h = m.Harita;
            var f = new double[Sayi];
            int mesafe = Koordinat.Chebyshev(ben.Konum, rakip.Konum);
            f[0] = 1;
            f[1] = (ben.Hp - rakip.Hp) / 15.0;
            f[2] = ben.Hp / 15.0;
            f[3] = rakip.Hp / 15.0;
            f[4] = (ben.Kalkan - rakip.Kalkan) / 10.0;
            f[5] = mesafe / 10.0;
            f[6] = mesafe <= 1 ? 1 : 0;
            f[7] = HedefKurallari.AtisYoluHesapla(h, ben.Konum, rakip.Konum).Engellendi ? 0 : 1;
            f[8] = ben.Ap / 10.0;
            f[9] = rakip.Ap / 10.0;
            f[10] = ben.YetenekHazir ? 1 : 0;
            f[11] = rakip.YetenekHazir ? 1 : 0;
            f[12] = Guvenlik(h, ben.Konum) / 5.0;
            f[13] = Guvenlik(h, rakip.Konum) / 5.0;
            f[14] = ben.Karakter == CardData.KarakterSinifi.Muhafiz && ben.BaltaElde ? 1 : 0;
            f[15] = rakip.Karakter == CardData.KarakterSinifi.Muhafiz && rakip.BaltaElde ? 1 : 0;
            int kalinti = 0;
            foreach (Koordinat k in m.Kalintilar) if (Koordinat.Chebyshev(k, ben.Konum) <= 3) kalinti++;
            f[16] = Math.Min(kalinti, 5) / 5.0;
            int siper = 0;
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    var k = new Koordinat(ben.Konum.X + dx, ben.Konum.Z + dz);
                    if ((dx != 0 || dz != 0) && h.SinirIcinde(k) && h.KareTipiAl(k) == KareTipi.TamBlok) siper++;
                }
            f[17] = siper / 4.0;
            f[18] = Merkez(h, ben.Konum) / 5.0;
            f[19] = Merkez(h, rakip.Konum) / 5.0;
            int? kalan = m.KopmayaKalanTur;
            f[20] = kalan.HasValue && kalan.Value <= 1 ? mesafe / 10.0 : 0;
            return f;
        }

        // Oyun alanının kenarına (kopacak halkaya) uzaklık
        private static int Guvenlik(Harita h, Koordinat k)
        {
            int ic = h.KopanHalka;
            return Math.Min(Math.Min(k.X - ic, h.Genislik - 1 - ic - k.X), Math.Min(k.Z - ic, h.Uzunluk - 1 - ic - k.Z));
        }

        private static double Merkez(Harita h, Koordinat k) =>
            Math.Max(Math.Abs(k.X - (h.Genislik - 1) / 2.0), Math.Abs(k.Z - (h.Uzunluk - 1) / 2.0));
    }

    // Karakter eşleşmesine göre ayrı ağırlıklarla doğrusal değer modeli: V = tanh(w·f), -1 kayıp .. +1 galibiyet.
    // Self-play maçlarının sonucundan TD(λ) ile öğrenir.
    [Serializable]
    public class DegerModeli
    {
        [Serializable]
        public class Giris
        {
            public string anahtar;
            public double[] w;
            public int macSayisi;
        }

        public List<Giris> girisler = new List<Giris>();
        public double ogrenmeHizi = 0.02;
        public double lambda = 0.7;

        public static string Anahtar(CardData.KarakterSinifi ben, CardData.KarakterSinifi rakip) =>
            Karakterler.Ad(ben) + " > " + Karakterler.Ad(rakip);

        public Giris Agirliklar(string anahtar)
        {
            foreach (Giris g in girisler)
                if (g.anahtar == anahtar)
                {
                    if (g.w.Length != Ozellikler.Sayi) Array.Resize(ref g.w, Ozellikler.Sayi); // yeni özellik eklendiyse
                    return g;
                }
            var y = new Giris { anahtar = anahtar, w = new double[Ozellikler.Sayi] };
            y.w[1] = 2.5; // başlangıç bilgisi: can farkı iyidir
            y.w[4] = 0.4;
            girisler.Add(y);
            return y;
        }

        public double Deger(string anahtar, double[] f)
        {
            double[] w = Agirliklar(anahtar).w;
            double s = 0;
            for (int i = 0; i < f.Length; i++) s += w[i] * f[i];
            return Math.Tanh(s);
        }

        // Maçın 'no' tarafı için değer (bitmiş maçta kesin sonuç)
        public double Deger(Mac m, int no)
        {
            if (m.Bitti) return m.Kazanan == 0 ? 0 : m.Kazanan == no ? 1 : -1;
            return Deger(Anahtar(m.Oyuncu(no).Karakter, m.Oyuncu(3 - no).Karakter), Ozellikler.Hesapla(m, no));
        }

        // Bir maçta görülen durumlardan (tur başları) öğrenir; sonuc: +1 galibiyet, -1 kayıp, 0 berabere
        public void Ogren(string anahtar, List<double[]> durumlar, double sonuc)
        {
            if (durumlar.Count == 0) return;
            Giris g = Agirliklar(anahtar);
            g.macSayisi++;
            var v = new double[durumlar.Count];
            for (int t = 0; t < durumlar.Count; t++) v[t] = Deger(anahtar, durumlar[t]);
            double hedef = sonuc;
            for (int t = durumlar.Count - 1; t >= 0; t--)
            {
                if (t < durumlar.Count - 1) hedef = (1 - lambda) * v[t + 1] + lambda * hedef;
                double hata = (hedef - v[t]) * (1 - v[t] * v[t]);
                double[] f = durumlar[t];
                for (int i = 0; i < f.Length; i++) g.w[i] += ogrenmeHizi * hata * f[i];
            }
        }
    }

    // Rakibin planlarını üsluba göre sayar: yaklaştı mı, kaç kart oynadı, yeteneği kullandı mı.
    // Bot rakibin olası planlarını tahmin ederken bu sıklıklara göre seçer.
    [Serializable]
    public class RakipModeli
    {
        public const int KovaSayisi = 18;

        [Serializable]
        public class Giris
        {
            public string anahtar;
            public double[] sayac = new double[KovaSayisi];
        }

        public List<Giris> girisler = new List<Giris>();

        public double[] Sayac(string anahtar)
        {
            foreach (Giris g in girisler) if (g.anahtar == anahtar) return g.sayac;
            var y = new Giris { anahtar = anahtar };
            for (int i = 0; i < KovaSayisi; i++) y.sayac[i] = 1; // Laplace
            girisler.Add(y);
            return y.sayac;
        }

        // Planın kovası: hazırlıktaki maça uygulanmış plan ('no' planın sahibi)
        public static int Kova(Mac hazirlik, int no, IReadOnlyList<PlanAdimi> plan, int hareketAp)
        {
            Mac m = hazirlik.Kopya();
            Planlar.Uygula(m, no, plan, hareketAp);
            Koordinat rakip = m.Oyuncu(3 - no).Konum;
            int once = Koordinat.Chebyshev(m.Oyuncu(no).Konum, rakip);
            int sonra = Koordinat.Chebyshev(m.Kuyruk(no).SanalKonum, rakip);
            int yon = sonra < once ? 0 : sonra == once ? 1 : 2;
            int kart = 0;
            bool yetenek = false;
            foreach (PlanAdimi a in plan)
            {
                if (a.Tip == HamleTipi.Kart) kart++;
                if (a.Tip == HamleTipi.Yetenek) yetenek = true;
            }
            return (yon * 3 + Math.Min(kart, 2)) * 2 + (yetenek ? 1 : 0);
        }

        public double Olasilik(string anahtar, int kova)
        {
            double[] s = Sayac(anahtar);
            double top = 0;
            foreach (double x in s) top += x;
            return s[kova] / top;
        }

        public void Gozlemle(string anahtar, int kova) => Sayac(anahtar)[kova] += 1;
    }
}

namespace Forecasters.Simulasyon
{
    // Karakter eşleşmesine göre öğrenilen oyun üslubu: her üslup boyutu için ortalama ve yayılım (0-1 uzayında).
    // Bot aday planlarını bu dağılımdan üretir; kazandığı maçlarda seçtiği üsluplara doğru kayar (çapraz entropi yöntemi).
    [System.Serializable]
    public class UslupModeli
    {
        [System.Serializable]
        public class Giris
        {
            public string anahtar;
            public double[] ort;
            public double[] yayilim;
            public int guncelleme;
        }

        public System.Collections.Generic.List<Giris> girisler = new System.Collections.Generic.List<Giris>();
        public double ogrenmeHizi = 0.05;
        public double enAzYayilim = 0.12;

        public Giris Al(string anahtar)
        {
            foreach (Giris g in girisler) if (g.anahtar == anahtar) return g;
            var y = new Giris { anahtar = anahtar, ort = new double[Uslup.Boyut], yayilim = new double[Uslup.Boyut] };
            for (int i = 0; i < Uslup.Boyut; i++) { y.ort[i] = 0.5; y.yayilim[i] = 0.35; }
            girisler.Add(y);
            return y;
        }

        public double[] Ornekle(string anahtar, System.Random r)
        {
            Giris g = Al(anahtar);
            var u = new double[Uslup.Boyut];
            for (int i = 0; i < u.Length; i++)
            {
                // Box-Muller normal dağılım, 0-1'e kırpılır
                double n = System.Math.Sqrt(-2 * System.Math.Log(1 - r.NextDouble())) * System.Math.Cos(2 * System.Math.PI * r.NextDouble());
                u[i] = System.Math.Min(1, System.Math.Max(0, g.ort[i] + g.yayilim[i] * n));
            }
            return u;
        }

        // Kazanılan maçta seçilen üsluplar: ortalama onlara doğru kayar, yayılım onların dağınıklığına yaklaşır
        public void Ogren(string anahtar, System.Collections.Generic.List<double[]> secilenler)
        {
            if (secilenler.Count == 0) return;
            Giris g = Al(anahtar);
            g.guncelleme++;
            for (int i = 0; i < Uslup.Boyut; i++)
            {
                double o = 0;
                foreach (double[] u in secilenler) o += u[i];
                o /= secilenler.Count;
                double v = 0;
                foreach (double[] u in secilenler) v += (u[i] - o) * (u[i] - o);
                double s = System.Math.Sqrt(v / secilenler.Count);
                g.ort[i] += ogrenmeHizi * (o - g.ort[i]);
                g.yayilim[i] = System.Math.Max(enAzYayilim, g.yayilim[i] + ogrenmeHizi * (s - g.yayilim[i]));
            }
        }
    }
}
