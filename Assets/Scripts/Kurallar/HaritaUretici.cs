using System;
using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    // Rastgele harita sayıları: testlere göre değişebilir, Oyun Ayarları'ndan düzenlenir
    [Serializable]
    public class HaritaUretimAyarlari
    {
        public int genislik = 10;
        public int uzunluk = 10;
        public int minBlok = 6, maxBlok = 10;
        public int minCukur = 3, maxCukur = 6;
        public int minDuvar = 4, maxDuvar = 8;
        public int dogmaBolgesi = 3;        // köşedeki doğma bölgesi (3 = 3x3)
        public int siperYaricapi = 3;       // doğmanın çevresinde siper sayılan alan (Chebyshev)
        public int acikAlanAdimi = 3;       // doğmadan bu kadar adımda ulaşılan kare sayısı = açık alan

        // Denge sınırları (iki oyuncu arasındaki en büyük fark)
        public int merkezMesafesiFarki = 1;
        public int siperFarki = 2;
        public int acikAlanFarki = 3;
        public int engelYarisiFarki = 2;    // her oyuncunun yarısındaki blok + çukur sayısı

        public int maxDeneme = 2000;
    }

    // Bir oyuncunun doğma noktasından ölçülen değerler
    public class DengeOlcumu
    {
        public int MerkezMesafesi;  // merkeze en kısa yürüme (adım)
        public int Siper;           // yakındaki blok + kenar duvarı
        public int AcikAlan;        // birkaç adımda ulaşılan kare sayısı
        public int EngelYarisi;     // kendi yarısındaki blok + çukur
        public override string ToString() => $"merkez {MerkezMesafesi}, siper {Siper}, açık {AcikAlan}, engel {EngelYarisi}";
    }

    public class DengeRaporu
    {
        public bool Bagli;                 // bütün yürünebilir kareler birbirine bağlı
        public DengeOlcumu Oyuncu1, Oyuncu2;
        public bool Dengeli;
        public int Puan;                   // farkların toplamı (küçük = daha dengeli)
        public override string ToString() => $"bağlı {Bagli}, dengeli {Dengeli}, puan {Puan} | O1 {Oyuncu1} | O2 {Oyuncu2}";
    }

    // Abartısız, iki oyuncu için dengeli rastgele harita (GDD 4.1).
    // Engeller serbestçe dağılır (asimetrik); harita ancak bağlıysa ve iki doğma noktası için ölçümler yakınsa kabul edilir.
    // Doğma: iki köşegenden biri rastgele, her oyuncu kendi köşesinin bölgesinde rastgele bir karede.
    public static class HaritaUretici
    {
        private static readonly Koordinat[] DortYon =
        {
            new Koordinat(1, 0), new Koordinat(-1, 0), new Koordinat(0, 1), new Koordinat(0, -1)
        };

        public static HaritaVerisi Uret(int tohum, HaritaUretimAyarlari a = null)
        {
            if (a == null) a = new HaritaUretimAyarlari();
            var rng = new Random(tohum);
            HaritaVerisi enIyi = null;
            int enIyiPuan = int.MaxValue;

            for (int deneme = 0; deneme < a.maxDeneme; deneme++)
            {
                HaritaVerisi aday = Aday(rng, a, tohum);
                DengeRaporu r = Olc(aday.HaritaKur(), aday.Dogma(1), aday.Dogma(2), a);
                if (!r.Bagli) continue;
                if (r.Dengeli) return aday;
                if (r.Puan < enIyiPuan)
                {
                    enIyiPuan = r.Puan;
                    enIyi = aday;
                }
            }
            // Çok nadir: sınırlar fazla sıkıysa bulunan en dengeli bağlı harita
            return enIyi ?? BosHarita(a, tohum);
        }

        private static HaritaVerisi Aday(Random rng, HaritaUretimAyarlari a, int tohum)
        {
            int w = a.genislik, u = a.uzunluk;
            var h = new Harita(w, u);

            // Köşegen ve hangi oyuncunun hangi köşede olacağı rastgele
            bool ikinciKosegen = rng.Next(2) == 1;
            Koordinat kose1 = ikinciKosegen ? new Koordinat(0, u - 1) : new Koordinat(0, 0);
            Koordinat kose2 = ikinciKosegen ? new Koordinat(w - 1, 0) : new Koordinat(w - 1, u - 1);
            if (rng.Next(2) == 1) { var t = kose1; kose1 = kose2; kose2 = t; }
            Koordinat d1 = BolgedeRastgele(rng, kose1, a.dogmaBolgesi, w, u);
            Koordinat d2 = BolgedeRastgele(rng, kose2, a.dogmaBolgesi, w, u);

            // Doğma kareleri ve bitişikleri boş kalır
            var korunan = new HashSet<Koordinat> { d1, d2 };
            foreach (Koordinat d in new[] { d1, d2 })
                foreach (Koordinat y in DortYon) korunan.Add(new Koordinat(d.X + y.X, d.Z + y.Z));

            Yerlestir(rng, h, korunan, KareTipi.TamBlok, Arasi(rng, a.minBlok, a.maxBlok));
            Yerlestir(rng, h, korunan, KareTipi.Cukur, Arasi(rng, a.minCukur, a.maxCukur));

            int duvar = Arasi(rng, a.minDuvar, a.maxDuvar);
            for (int i = 0, deneme = 0; i < duvar && deneme < 500; deneme++)
            {
                var k = new Koordinat(rng.Next(w), rng.Next(u));
                Koordinat yon = DortYon[rng.Next(4)];
                var komsu = new Koordinat(k.X + yon.X, k.Z + yon.Z);
                if (!h.SinirIcinde(komsu) || !h.YurunebilirMi(k) || !h.YurunebilirMi(komsu)) continue;
                if (k == d1 || k == d2 || komsu == d1 || komsu == d2) continue;
                if (h.ArasindaDuvarVar(k, komsu)) continue;
                h.DuvarEkle(k, KenarOf(yon));
                i++;
            }

            return HaritaVerisi.Kaydet(h, d1, d2, tohum);
        }

        private static void Yerlestir(Random rng, Harita h, HashSet<Koordinat> korunan, KareTipi tip, int adet)
        {
            for (int i = 0, deneme = 0; i < adet && deneme < 500; deneme++)
            {
                var k = new Koordinat(rng.Next(h.Genislik), rng.Next(h.Uzunluk));
                if (korunan.Contains(k) || h.KareTipiAl(k) != KareTipi.Normal) continue;
                h.KareTipiAyarla(k, tip);
                i++;
            }
        }

        private static int Arasi(Random rng, int min, int max) => rng.Next(Math.Min(min, max), Math.Max(min, max) + 1);

        private static Koordinat BolgedeRastgele(Random rng, Koordinat kose, int boyut, int w, int u)
        {
            int x = kose.X == 0 ? rng.Next(boyut) : w - 1 - rng.Next(boyut);
            int z = kose.Z == 0 ? rng.Next(boyut) : u - 1 - rng.Next(boyut);
            return new Koordinat(x, z);
        }

        private static Kenar KenarOf(Koordinat yon)
        {
            if (yon.X > 0) return Kenar.Dogu;
            if (yon.X < 0) return Kenar.Bati;
            return yon.Z > 0 ? Kenar.Kuzey : Kenar.Guney;
        }

        private static HaritaVerisi BosHarita(HaritaUretimAyarlari a, int tohum)
        {
            var h = new Harita(a.genislik, a.uzunluk);
            return HaritaVerisi.Kaydet(h, new Koordinat(0, 0), new Koordinat(a.genislik - 1, a.uzunluk - 1), tohum);
        }

        // ---------- Denge ölçümü ----------

        public static DengeRaporu Olc(Harita h, Koordinat d1, Koordinat d2, HaritaUretimAyarlari a = null)
        {
            if (a == null) a = new HaritaUretimAyarlari();
            var r = new DengeRaporu();
            int[,] m1 = Mesafeler(h, d1);
            int[,] m2 = Mesafeler(h, d2);

            // Bağlılık: her yürünebilir kareye d1'den ulaşılabilmeli (d2 dahil)
            r.Bagli = h.YurunebilirMi(d1) && h.YurunebilirMi(d2);
            for (int x = 0; x < h.Genislik && r.Bagli; x++)
                for (int z = 0; z < h.Uzunluk; z++)
                    if (h.YurunebilirMi(new Koordinat(x, z)) && m1[x, z] < 0) { r.Bagli = false; break; }

            r.Oyuncu1 = Olcum(h, d1, d2, m1, a);
            r.Oyuncu2 = Olcum(h, d2, d1, m2, a);

            int fMerkez = Math.Abs(r.Oyuncu1.MerkezMesafesi - r.Oyuncu2.MerkezMesafesi);
            int fSiper = Math.Abs(r.Oyuncu1.Siper - r.Oyuncu2.Siper);
            int fAcik = Math.Abs(r.Oyuncu1.AcikAlan - r.Oyuncu2.AcikAlan);
            int fEngel = Math.Abs(r.Oyuncu1.EngelYarisi - r.Oyuncu2.EngelYarisi);
            r.Puan = fMerkez * 3 + fSiper * 2 + fAcik + fEngel * 2;
            r.Dengeli = r.Bagli && fMerkez <= a.merkezMesafesiFarki && fSiper <= a.siperFarki &&
                        fAcik <= a.acikAlanFarki && fEngel <= a.engelYarisiFarki;
            return r;
        }

        private static DengeOlcumu Olcum(Harita h, Koordinat ben, Koordinat rakip, int[,] mesafe, HaritaUretimAyarlari a)
        {
            var o = new DengeOlcumu { MerkezMesafesi = int.MaxValue };

            // Merkez: ortadaki 4x4 bölgenin yürünebilir karelerinden en yakını
            int cx0 = h.Genislik / 2 - 2, cz0 = h.Uzunluk / 2 - 2;
            for (int x = cx0; x < cx0 + 4; x++)
                for (int z = cz0; z < cz0 + 4; z++)
                {
                    var k = new Koordinat(x, z);
                    if (!h.SinirIcinde(k) || mesafe[x, z] < 0) continue;
                    o.MerkezMesafesi = Math.Min(o.MerkezMesafesi, mesafe[x, z]);
                }
            if (o.MerkezMesafesi == int.MaxValue) o.MerkezMesafesi = 99;

            for (int x = 0; x < h.Genislik; x++)
                for (int z = 0; z < h.Uzunluk; z++)
                {
                    var k = new Koordinat(x, z);
                    KareTipi t = h.KareTipiAl(k);

                    if (Koordinat.Chebyshev(ben, k) <= a.siperYaricapi)
                    {
                        if (t == KareTipi.TamBlok) o.Siper++;
                        o.Siper += BitSayisi((int)h.DuvarlariAl(k));
                    }
                    if (mesafe[x, z] >= 0 && mesafe[x, z] <= a.acikAlanAdimi) o.AcikAlan++;

                    // Haritanın bana yakın yarısı (rakibe olandan daha yakın kareler)
                    if (t != KareTipi.Normal && Koordinat.Chebyshev(ben, k) < Koordinat.Chebyshev(rakip, k)) o.EngelYarisi++;
                }
            return o;
        }

        private static int BitSayisi(int v)
        {
            int n = 0;
            while (v != 0) { n += v & 1; v >>= 1; }
            return n;
        }

        // Temel adımlarla (4 yön, duvar ve engel kurallarıyla) her kareye en kısa yürüme; ulaşılamayan -1
        public static int[,] Mesafeler(Harita h, Koordinat bas)
        {
            var m = new int[h.Genislik, h.Uzunluk];
            for (int x = 0; x < h.Genislik; x++)
                for (int z = 0; z < h.Uzunluk; z++) m[x, z] = -1;
            if (!h.YurunebilirMi(bas)) return m;

            var kuyruk = new Queue<Koordinat>();
            m[bas.X, bas.Z] = 0;
            kuyruk.Enqueue(bas);
            while (kuyruk.Count > 0)
            {
                Koordinat k = kuyruk.Dequeue();
                foreach (Koordinat y in DortYon)
                {
                    var n = new Koordinat(k.X + y.X, k.Z + y.Z);
                    if (!h.TemelAdimGecerliMi(k, n) || m[n.X, n.Z] >= 0) continue;
                    m[n.X, n.Z] = m[k.X, k.Z] + 1;
                    kuyruk.Enqueue(n);
                }
            }
            return m;
        }
    }
}
