using System;
using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    // Kartın nereye oynanabileceği
    public enum HedefTipi
    {
        Kare,          // Menzil içindeki herhangi bir kare (menzil 0 = sınırsız)
        Kendine,       // Hedef yok, oyuncunun kendi karesi
        Bitisik,       // 4 yöndeki bitişik kare (arada duvar yok, yürünebilir)
        Capraz,        // 4 çapraz bitişik kare (yürünebilir)
        Yon,           // 4 yöndeki bitişik kare sadece yön belirler (koni gibi)
        Kanca,         // 4 yönde düz hattaki ilk engelin dibindeki kare
        Sicrama,       // 4 yönde 2 kare ötedeki yürünebilir kare (arada engel olabilir)
        Kalinti,       // Haritadaki büyü kalıntısı kareleri
        IkiKare        // 4 yönde düz 2 kare öte: aradaki kare ve hedef yürünebilir, arada duvar yok (Hızlı Adım)
    }

    // Kart oynandığında etkilenen alanın şekli
    public enum AlanSekli
    {
        TekKare,
        Kare2x2,          // Hedef sol alt köşe
        Koni,             // Yön karesinden ileriye 3 kare, V şeklinde genişler
        Duvar3x1,         // Hedef ortada, yatay ya da dikey
        Hat,              // Hedefin bulunduğu tüm satır ya da sütun
        SarmasikHatlari,  // Arasında 3 kare boşluk olan 2 paralel hat
        MermiCizgisi,     // Oyuncudan hedefe düz atış, ilk engelde durur
        SekenLazer,       // Hedef yönünde düz gider, engel/sınırdan en fazla 4 seker
        KalintiPatlamasi, // Kalıntı kareleri ve bitişikleri
        Hareket,          // Kartın götürdüğü kare
        Yok
    }

    // Kart oynayan oyuncunun konumunu değiştiriyor mu
    public enum HareketEtkisi
    {
        Yok,
        HedefeGider,   // Çapraz İlerleme, Kanca, Havalanma, İllüzyon Sıçraması
        GeriTeper      // Geri Tepen Namlu: atış yönünün tersine 1 kare
    }

    // Duvar / hat gibi alanların yönü
    public enum Yonelim
    {
        Yatay,   // X ekseni boyunca
        Dikey    // Z ekseni boyunca
    }

    // Kare koordinatlarıyla aynı düzlemde ondalıklı nokta (kare merkezi = tam sayı)
    public struct Nokta
    {
        public double X, Z;
        public Nokta(double x, double z) { X = x; Z = z; }
        public override string ToString() => $"({X:0.##}, {Z:0.##})";
    }

    public class AtisYolu
    {
        public List<Koordinat> Kareler { get; } = new List<Koordinat>();
        public bool Engellendi { get; set; }

        // Görsel için merminin çizgisi: başlangıç, her sekme noktası, bitiş
        public List<Nokta> Noktalar { get; } = new List<Nokta>();
        // Her karenin çizginin hangi parçasında olduğu (Noktalar[i] -> Noktalar[i+1])
        public List<int> KareParcasi { get; } = new List<int>();

        // Mermi idx. karede durursa (rakibe çarptı): yol ve çizgi o karenin merkezinde biter
        public void KaredeBitir(int idx)
        {
            if (idx < 0 || idx >= Kareler.Count) return;
            Koordinat k = Kareler[idx];
            int parca = KareParcasi.Count > idx ? KareParcasi[idx] : Math.Max(0, Noktalar.Count - 2);
            Kareler.RemoveRange(idx + 1, Kareler.Count - idx - 1);
            if (KareParcasi.Count > idx + 1) KareParcasi.RemoveRange(idx + 1, KareParcasi.Count - idx - 1);
            if (Noktalar.Count >= 2 && parca + 1 < Noktalar.Count)
            {
                Nokta a = Noktalar[parca], b = Noktalar[parca + 1];
                // Kare merkezinin çizgi üzerindeki izdüşümü
                double dx = b.X - a.X, dz = b.Z - a.Z, u2 = dx * dx + dz * dz;
                double t = u2 < 1e-12 ? 0 : ((k.X - a.X) * dx + (k.Z - a.Z) * dz) / u2;
                t = Math.Max(0, Math.Min(1, t));
                Noktalar.RemoveRange(parca + 1, Noktalar.Count - parca - 1);
                Noktalar.Add(new Nokta(a.X + dx * t, a.Z + dz * t));
            }
            Engellendi = false;
        }
    }

    // Kartların hedefleme ve alan kuralları (GDD 3.10). Unity'den bağımsız.
    public static class HedefKurallari
    {
        public const int SekenLazerMaxSekme = 4;

        private static readonly Koordinat[] DortYon =
        {
            new Koordinat(1, 0), new Koordinat(-1, 0), new Koordinat(0, 1), new Koordinat(0, -1)
        };

        private static readonly Koordinat[] DortCapraz =
        {
            new Koordinat(1, 1), new Koordinat(1, -1), new Koordinat(-1, 1), new Koordinat(-1, -1)
        };

        private static Koordinat Topla(Koordinat a, Koordinat b) => new Koordinat(a.X + b.X, a.Z + b.Z);
        private static Koordinat Fark(Koordinat a, Koordinat b) => new Koordinat(a.X - b.X, a.Z - b.Z);

        public static bool HedefGerekir(CardData kart) => kart != null && kart.hedefTipi != HedefTipi.Kendine;

        // Kart sınıfı oyuncunun karakterine uyuyor mu
        public static bool SinifUygunMu(CardData kart, CardData.KarakterSinifi karakter)
        {
            if (kart == null) return false;
            if (kart.sinifKisitlamasi == CardData.KarakterSinifi.Tumu) return true;
            if (karakter == CardData.KarakterSinifi.Tumu) return true; // karakteri belirsiz oyuncu (testler)
            return kart.sinifKisitlamasi == karakter;
        }

        public static List<Koordinat> GecerliHedefler(Harita harita, CardData kart, Koordinat konum, ICollection<Koordinat> kalintilar = null, Yonelim yonelim = Yonelim.Yatay)
        {
            var sonuc = new List<Koordinat>();
            for (int x = 0; x < harita.Genislik; x++)
                for (int z = 0; z < harita.Uzunluk; z++)
                {
                    var k = new Koordinat(x, z);
                    if (HedefGecerliMi(harita, kart, konum, k, kalintilar, yonelim)) sonuc.Add(k);
                }
            return sonuc;
        }

        // Menzili olan kare hedefli kartlar (atışlar hariç): hedef menzil içine kıstırılır
        public static bool MenzilliKare(CardData kart) =>
            kart != null && kart.hedefTipi == HedefTipi.Kare && kart.menzil > 0 &&
            kart.alanSekli != AlanSekli.MermiCizgisi && kart.alanSekli != AlanSekli.SekenLazer;

        // Kartın menzili: haritadaki, karakterin karesi dahil menzil - 1 kare uzaklıktaki bütün kareler
        // (alanlı kartta alanın her karesi bunların içinde kalmalı)
        public static List<Koordinat> MenzilKareleri(Harita harita, CardData kart, Koordinat konum)
        {
            var sonuc = new List<Koordinat>();
            if (!MenzilliKare(kart)) return sonuc;
            for (int x = 0; x < harita.Genislik; x++)
                for (int z = 0; z < harita.Uzunluk; z++)
                {
                    var k = new Koordinat(x, z);
                    if (harita.OyunAlaninda(k) && Koordinat.Chebyshev(konum, k) <= kart.menzil - 1) sonuc.Add(k);
                }
            return sonuc;
        }

        // Fare hangi karede olursa olsun alan menzilin içinde kalır: fare karesi geçerliyse o, değilse
        // alanı fareye en yakın geçerli hedef (önce alanı fareyi içeren, sonra hedefi fareye en yakın olan).
        // Menzilli kare kartı değilse fare karesi geçerliyse o, değilse null.
        public static Koordinat? KistirilmisHedef(Harita harita, CardData kart, Koordinat konum, Koordinat fare,
            ICollection<Koordinat> kalintilar = null, Yonelim yonelim = Yonelim.Yatay)
        {
            if (HedefGecerliMi(harita, kart, konum, fare, kalintilar, yonelim)) return fare;
            if (!MenzilliKare(kart)) return null;

            Koordinat? enIyi = null;
            int enIyiAlan = int.MaxValue, enIyiCheb = int.MaxValue, enIyiMan = int.MaxValue;
            foreach (Koordinat h in GecerliHedefler(harita, kart, konum, kalintilar, yonelim))
            {
                int alanUzakligi = int.MaxValue;
                foreach (Koordinat k in SabitAlan(kart, h, yonelim))
                    alanUzakligi = Math.Min(alanUzakligi, Koordinat.Chebyshev(fare, k));
                int cheb = Koordinat.Chebyshev(fare, h), man = Koordinat.Manhattan(fare, h);
                bool daha = alanUzakligi < enIyiAlan ||
                            (alanUzakligi == enIyiAlan && (cheb < enIyiCheb || (cheb == enIyiCheb && man < enIyiMan)));
                if (!daha) continue;
                enIyi = h; enIyiAlan = alanUzakligi; enIyiCheb = cheb; enIyiMan = man;
            }
            return enIyi;
        }

        // Alanlı kartlarda (2x2, 3x1 duvar) alanın tamamı haritada ve menzil içinde olmalı: alan kırpılmaz,
        // menzil dışına taşan hedef seçilemez. Duvarın yönü bu yüzden hedefin geçerliliğini etkiler.
        public static bool HedefGecerliMi(Harita harita, CardData kart, Koordinat konum, Koordinat hedef, ICollection<Koordinat> kalintilar = null, Yonelim yonelim = Yonelim.Yatay)
        {
            if (kart == null || !harita.OyunAlaninda(hedef)) return false;
            int dx = hedef.X - konum.X;
            int dz = hedef.Z - konum.Z;

            switch (kart.hedefTipi)
            {
                case HedefTipi.Kendine:
                    return hedef == konum;

                case HedefTipi.Kare:
                    // Menzil karakterin kendi karesi dahil sayılır: menzil 3 = en fazla 2 kare uzak
                    if ((kart.alanSekli == AlanSekli.MermiCizgisi || kart.alanSekli == AlanSekli.SekenLazer) && hedef == konum) return false;
                    foreach (Koordinat k in SabitAlan(kart, hedef, yonelim))
                    {
                        if (!harita.OyunAlaninda(k)) return false;
                        if (kart.menzil > 0 && Koordinat.Chebyshev(konum, k) > kart.menzil - 1) return false;
                    }
                    return true;

                case HedefTipi.Bitisik:
                    return Koordinat.Manhattan(konum, hedef) == 1 && harita.YurunebilirMi(hedef) && !harita.ArasindaDuvarVar(konum, hedef);

                case HedefTipi.Capraz:
                    return Math.Abs(dx) == 1 && Math.Abs(dz) == 1 && harita.YurunebilirMi(hedef);

                case HedefTipi.Yon:
                    return Koordinat.Manhattan(konum, hedef) == 1;

                case HedefTipi.Kanca:
                    return KancaHedefleri(harita, konum).Contains(hedef);

                case HedefTipi.Sicrama:
                    return ((Math.Abs(dx) == 2 && dz == 0) || (dx == 0 && Math.Abs(dz) == 2)) && harita.YurunebilirMi(hedef);

                case HedefTipi.Kalinti:
                    return kalintilar != null && kalintilar.Contains(hedef);

                case HedefTipi.IkiKare:
                    {
                        if (!((Math.Abs(dx) == 2 && dz == 0) || (dx == 0 && Math.Abs(dz) == 2))) return false;
                        var orta = new Koordinat(konum.X + dx / 2, konum.Z + dz / 2);
                        return harita.TemelAdimGecerliMi(konum, orta) && harita.TemelAdimGecerliMi(orta, hedef);
                    }
            }
            return false;
        }

        // Hedefe göre sabit şekilli alanın kareleri (harita dışı dahil, kırpılmamış). Hat gibi haritayı boydan
        // boya kesen ya da yola bağlı (atış) alanlarda sadece hedef karesi: menzil hedefe uygulanır.
        public static List<Koordinat> SabitAlan(CardData kart, Koordinat hedef, Yonelim yonelim)
        {
            var alan = new List<Koordinat>();
            switch (kart.alanSekli)
            {
                case AlanSekli.Kare2x2:
                    alan.Add(hedef); alan.Add(new Koordinat(hedef.X + 1, hedef.Z));
                    alan.Add(new Koordinat(hedef.X, hedef.Z + 1)); alan.Add(new Koordinat(hedef.X + 1, hedef.Z + 1));
                    break;
                case AlanSekli.Duvar3x1:
                    for (int s = -1; s <= 1; s++)
                        alan.Add(yonelim == Yonelim.Yatay ? new Koordinat(hedef.X + s, hedef.Z) : new Koordinat(hedef.X, hedef.Z + s));
                    break;
                default:
                    alan.Add(hedef);
                    break;
            }
            return alan;
        }

        // Kanca: her yönde engele (Tam Blok ya da kenar duvarı) kadar git, engelin dibindeki kare hedeftir.
        // Harita sınırı engel sayılmaz.
        public static List<Koordinat> KancaHedefleri(Harita harita, Koordinat konum)
        {
            var sonuc = new List<Koordinat>();
            foreach (Koordinat yon in DortYon)
            {
                Koordinat simdiki = konum;
                while (true)
                {
                    Koordinat sonraki = Topla(simdiki, yon);
                    if (!harita.OyunAlaninda(sonraki)) break;
                    if (harita.ArasindaDuvarVar(simdiki, sonraki) || harita.KareTipiAl(sonraki) == KareTipi.TamBlok)
                    {
                        if (simdiki != konum && harita.YurunebilirMi(simdiki)) sonuc.Add(simdiki);
                        break;
                    }
                    simdiki = sonraki;
                }
            }
            return sonuc;
        }

        // Kart oynandıktan sonra oyuncunun bulunacağı kare
        public static Koordinat SonrakiKonum(Harita harita, CardData kart, Koordinat konum, Koordinat hedef)
        {
            if (kart == null) return konum;
            switch (kart.hareketEtkisi)
            {
                case HareketEtkisi.HedefeGider:
                    return hedef;
                case HareketEtkisi.GeriTeper:
                    {
                        Koordinat yon = SekizYon(konum, hedef);
                        if (yon.X == 0 && yon.Z == 0) return konum;
                        Koordinat geri = Fark(konum, yon);
                        if (!harita.YurunebilirMi(geri)) return konum;
                        if (Koordinat.Manhattan(konum, geri) == 1 && harita.ArasindaDuvarVar(konum, geri)) return konum;
                        return geri;
                    }
            }
            return konum;
        }

        // Büyünün kalıntı bırakacağı merkez kare: hedef kare; koni için koninin ortası (2 kare ileri).
        // Harita dışına düşerse null.
        public static Koordinat? KalintiMerkezi(Harita harita, CardData kart, Koordinat konum, Koordinat hedef)
        {
            if (kart == null || !kart.kalintiBirakir) return null;
            Koordinat merkez = hedef;
            if (kart.alanSekli == AlanSekli.Koni)
            {
                Koordinat yon = Fark(hedef, konum);
                merkez = new Koordinat(konum.X + yon.X * 2, konum.Z + yon.Z * 2);
            }
            return harita.OyunAlaninda(merkez) ? merkez : (Koordinat?)null;
        }

        // Hedefe doğru en yakın 8 yön (birim adım)
        public static Koordinat SekizYon(Koordinat a, Koordinat b)
        {
            int dx = b.X - a.X, dz = b.Z - a.Z;
            if (dx == 0 && dz == 0) return new Koordinat(0, 0);
            double aci = Math.Atan2(dz, dx);
            int dilim = (int)Math.Round(aci / (Math.PI / 4));
            double a2 = dilim * (Math.PI / 4);
            return new Koordinat((int)Math.Round(Math.Cos(a2)), (int)Math.Round(Math.Sin(a2)));
        }

        // Kartın etkileyeceği kareler (önizleme ve ileride çözümleme için)
        public static List<Koordinat> EtkiAlani(Harita harita, CardData kart, Koordinat konum, Koordinat hedef, Yonelim yonelim, ICollection<Koordinat> kalintilar = null)
        {
            var alan = new List<Koordinat>();
            if (kart == null) return alan;

            void Ekle(int x, int z)
            {
                var k = new Koordinat(x, z);
                if (harita.OyunAlaninda(k) && !alan.Contains(k)) alan.Add(k);
            }

            switch (kart.alanSekli)
            {
                case AlanSekli.TekKare:
                    Ekle(hedef.X, hedef.Z);
                    break;

                case AlanSekli.Kare2x2:
                    Ekle(hedef.X, hedef.Z); Ekle(hedef.X + 1, hedef.Z);
                    Ekle(hedef.X, hedef.Z + 1); Ekle(hedef.X + 1, hedef.Z + 1);
                    break;

                case AlanSekli.Koni:
                    {
                        Koordinat yon = Fark(hedef, konum);
                        if (Koordinat.Manhattan(hedef, konum) != 1) break;
                        Koordinat dik = new Koordinat(yon.Z, yon.X);
                        for (int d = 1; d <= 3; d++)
                            for (int s = -(d - 1); s <= d - 1; s++)
                                Ekle(konum.X + yon.X * d + dik.X * s, konum.Z + yon.Z * d + dik.Z * s);
                        break;
                    }

                case AlanSekli.Duvar3x1:
                    // Yön hedefli duvar (Kalkan Duvarı) bakılan yöne dik kurulur
                    if (kart.hedefTipi == HedefTipi.Yon) yonelim = hedef.X != konum.X ? Yonelim.Dikey : Yonelim.Yatay;
                    for (int s = -1; s <= 1; s++)
                    {
                        if (yonelim == Yonelim.Yatay) Ekle(hedef.X + s, hedef.Z);
                        else Ekle(hedef.X, hedef.Z + s);
                    }
                    break;

                case AlanSekli.Hat:
                    HatEkle(harita, hedef, yonelim, Ekle);
                    break;

                case AlanSekli.SarmasikHatlari:
                    {
                        HatEkle(harita, hedef, yonelim, Ekle);
                        Koordinat ikinci = SarmasikIkinciHat(harita, hedef, yonelim);
                        HatEkle(harita, ikinci, yonelim, Ekle);
                        break;
                    }

                case AlanSekli.MermiCizgisi:
                    alan.AddRange(AtisYoluHesapla(harita, konum, hedef).Kareler);
                    break;

                case AlanSekli.SekenLazer:
                    foreach (Koordinat k in SekenLazerYolu(harita, konum, hedef)) Ekle(k.X, k.Z);
                    break;

                case AlanSekli.KalintiPatlamasi:
                    if (kalintilar != null)
                        foreach (Koordinat k in kalintilar)
                            for (int x = -1; x <= 1; x++)
                                for (int z = -1; z <= 1; z++)
                                    Ekle(k.X + x, k.Z + z);
                    break;

                case AlanSekli.Hareket:
                    {
                        Koordinat son = SonrakiKonum(harita, kart, konum, hedef);
                        Ekle(son.X, son.Z);
                        break;
                    }
            }
            return alan;
        }

        private static void HatEkle(Harita harita, Koordinat merkez, Yonelim yonelim, Action<int, int> ekle)
        {
            if (yonelim == Yonelim.Yatay)
                for (int x = 0; x < harita.Genislik; x++) ekle(x, merkez.Z);
            else
                for (int z = 0; z < harita.Uzunluk; z++) ekle(merkez.X, z);
        }

        // İkinci hat birinciden 4 satır/sütun ötede (arada 3 boş kare); sığmazsa diğer tarafa
        public static Koordinat SarmasikIkinciHat(Harita harita, Koordinat ilk, Yonelim yonelim)
        {
            if (yonelim == Yonelim.Yatay)
            {
                int z = ilk.Z + 4 < harita.Uzunluk - harita.KopanHalka ? ilk.Z + 4 : ilk.Z - 4;
                return new Koordinat(ilk.X, z);
            }
            int x = ilk.X + 4 < harita.Genislik - harita.KopanHalka ? ilk.X + 4 : ilk.X - 4;
            return new Koordinat(x, ilk.Z);
        }

        // Kare merkezinden hedef kare merkezine düz atış. İlk Tam Blok'ta ya da kenar duvarında durur.
        // Köşeyi sadece sıyıran çizgi engellenmez. Çukur atışı engellemez. Başlangıç karesi dahil değil.
        public static AtisYolu AtisYoluHesapla(Harita harita, Koordinat baslangic, Koordinat hedef, Func<Koordinat, Koordinat, bool> engel = null)
        {
            var yol = new AtisYolu();
            if (engel == null) engel = (a, b) => Engelli(harita, a, b);
            if (baslangic == hedef) return yol;
            yol.Noktalar.Add(new Nokta(baslangic.X, baslangic.Z));

            double dx = hedef.X - baslangic.X, dz = hedef.Z - baslangic.Z;
            double uzunluk = Math.Sqrt(dx * dx + dz * dz);
            int adim = Math.Max(1, (int)Math.Ceiling(uzunluk * 50));
            Koordinat simdiki = baslangic;

            for (int i = 1; i <= adim; i++)
            {
                double t = (double)i / adim;
                double px = baslangic.X + dx * t, pz = baslangic.Z + dz * t;
                if (KoseyeCokYakin(px, pz)) continue;
                var k = new Koordinat((int)Math.Floor(px + 0.5), (int)Math.Floor(pz + 0.5));
                if (k == simdiki) continue;

                if (engel(simdiki, k) || KoseKapali(engel, simdiki, k))
                {
                    yol.Engellendi = true;
                    // Çizgi engelin yüzeyinde biter (bir önceki adım)
                    double t0 = (double)(i - 1) / adim;
                    yol.Noktalar.Add(new Nokta(baslangic.X + dx * t0, baslangic.Z + dz * t0));
                    return yol;
                }
                yol.Kareler.Add(k);
                yol.KareParcasi.Add(0);
                simdiki = k;
            }
            yol.Noktalar.Add(new Nokta(hedef.X, hedef.Z));
            return yol;
        }

        // Çapraz geçişte iki yan kare de kapalıysa (köşeleri birbirine değen iki engel) aradan geçilmez
        private static bool KoseKapali(Func<Koordinat, Koordinat, bool> engel, Koordinat a, Koordinat b) =>
            a.X != b.X && a.Z != b.Z && engel(a, new Koordinat(b.X, a.Z)) && engel(a, new Koordinat(a.X, b.Z));

        private static bool KoseyeCokYakin(double px, double pz)
        {
            const double eps = 0.02;
            double fx = Math.Abs(px + 0.5 - Math.Round(px + 0.5));
            double fz = Math.Abs(pz + 0.5 - Math.Round(pz + 0.5));
            return fx < eps && fz < eps;
        }

        // nereden -> nereye geçişte engel var mı (harita dışı, Tam Blok, kenar duvarı)
        public static bool Engelli(Harita harita, Koordinat nereden, Koordinat nereye)
        {
            if (!harita.OyunAlaninda(nereye)) return true;
            if (harita.KareTipiAl(nereye) == KareTipi.TamBlok) return true;
            if (Koordinat.Manhattan(nereden, nereye) == 1 && harita.ArasindaDuvarVar(nereden, nereye)) return true;
            return false;
        }

        // Seken Lazer: hedef yönünde düz gider; engel/sınıra çarpınca seker (en fazla 4),
        // 4. sekmeden sonra ilk engelde söner. Geçtiği kareleri sırayla döndürür.
        public static List<Koordinat> SekenLazerYolu(Harita harita, Koordinat baslangic, Koordinat hedef, int maxSekme = SekenLazerMaxSekme, Func<Koordinat, Koordinat, bool> engel = null)
            => SekenLazerIzi(harita, baslangic, hedef, maxSekme, engel).Kareler;

        // Seken Lazer'in kareleri ve çizgisi (sekme noktalarıyla)
        public static AtisYolu SekenLazerIzi(Harita harita, Koordinat baslangic, Koordinat hedef, int maxSekme = SekenLazerMaxSekme, Func<Koordinat, Koordinat, bool> engel = null)
        {
            var iz = new AtisYolu();
            var yol = iz.Kareler;
            if (engel == null) engel = (a, b) => Engelli(harita, a, b);
            double dx = hedef.X - baslangic.X, dz = hedef.Z - baslangic.Z;
            double u = Math.Sqrt(dx * dx + dz * dz);
            if (u < 1e-9) return iz;
            dx /= u; dz /= u;
            iz.Noktalar.Add(new Nokta(baslangic.X, baslangic.Z));

            const double adim = 0.02;
            double px = baslangic.X, pz = baslangic.Z;
            Koordinat simdiki = baslangic;
            int sekme = 0;

            for (int i = 0; i < 100000; i++)
            {
                double nx = px + dx * adim, nz = pz + dz * adim;
                if (KoseyeCokYakin(nx, nz)) { px = nx; pz = nz; continue; }
                var k = new Koordinat((int)Math.Floor(nx + 0.5), (int)Math.Floor(nz + 0.5));
                if (k == simdiki) { px = nx; pz = nz; continue; }

                if (engel(simdiki, k) || KoseKapali(engel, simdiki, k))
                {
                    iz.Noktalar.Add(new Nokta(px, pz)); // sekme ya da sönme noktası
                    if (sekme >= maxSekme) { iz.Engellendi = true; return iz; }
                    sekme++;
                    bool xDegisti = k.X != simdiki.X, zDegisti = k.Z != simdiki.Z;
                    if (xDegisti && zDegisti)
                    {
                        // Köşeden çarpma: hangi yandan engellendiğine bak
                        bool xYan = engel(simdiki, new Koordinat(k.X, simdiki.Z));
                        bool zYan = engel(simdiki, new Koordinat(simdiki.X, k.Z));
                        if (xYan || !zYan) dx = -dx;
                        if (zYan || !xYan) dz = -dz;
                    }
                    else if (xDegisti) dx = -dx;
                    else dz = -dz;
                    continue;
                }

                px = nx; pz = nz;
                simdiki = k;
                yol.Add(k);
                iz.KareParcasi.Add(sekme);
            }
            iz.Noktalar.Add(new Nokta(px, pz));
            return iz;
        }

        // Harita engelleri (Ateş Duvarı gibi aksiyon alanları hariç). Delici mermi Tam Blok ve
        // harita sınırı dışındaki her şeyden geçer.
        public static Func<Koordinat, Koordinat, bool> HaritaAtisEngeli(Harita harita, bool delici)
        {
            return (nereden, nereye) =>
            {
                if (!harita.OyunAlaninda(nereye)) return true;
                if (harita.KareTipiAl(nereye) == KareTipi.TamBlok) return true;
                if (delici) return false;
                return Koordinat.Manhattan(nereden, nereye) == 1 && harita.ArasindaDuvarVar(nereden, nereye);
            };
        }

        // Mermi / lazer kartının konumdan hedefe gerçek yolu (kareler + çizgi)
        public static AtisYolu AtisIzi(Harita harita, CardData kart, Koordinat konum, Koordinat hedef, Func<Koordinat, Koordinat, bool> engel = null)
        {
            if (kart != null && kart.alanSekli == AlanSekli.SekenLazer)
                return SekenLazerIzi(harita, konum, hedef, SekenLazerMaxSekme, engel);
            return AtisYoluHesapla(harita, konum, hedef, engel);
        }
    }
}
