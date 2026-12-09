using System;

namespace Forecasters.Kurallar
{
    public enum KareTipi
    {
        Normal,   // Yürünebilir
        Cukur,    // Yürünemez, atışlar geçer
        TamBlok   // Yürünemez, atış geçirmez
    }

    // Bir karenin hangi kenarında duvar olduğu
    [Flags]
    public enum Kenar
    {
        Yok = 0,
        Kuzey = 1,  // +Z
        Guney = 2,  // -Z
        Dogu = 4,   // +X
        Bati = 8    // -X
    }

    // Oyun haritasının kural modeli (GDD 4.1). Unity'den bağımsız.
    public class Harita
    {
        public int Genislik { get; }
        public int Uzunluk { get; }

        private readonly KareTipi[,] tipler;
        private readonly Kenar[,] duvarlar;

        public Harita(int genislik, int uzunluk)
        {
            if (genislik < 1 || uzunluk < 1) throw new ArgumentOutOfRangeException();
            Genislik = genislik;
            Uzunluk = uzunluk;
            tipler = new KareTipi[genislik, uzunluk];
            duvarlar = new Kenar[genislik, uzunluk];
        }

        public Harita Kopya()
        {
            var h = new Harita(Genislik, Uzunluk) { KopanHalka = KopanHalka };
            System.Array.Copy(tipler, h.tipler, tipler.Length);
            System.Array.Copy(duvarlar, h.duvarlar, duvarlar.Length);
            return h;
        }

        // Harita daralmasında kopan halka sayısı: kopan kareler oyun alanının dışı sayılır
        public int KopanHalka { get; set; }

        // Kare dizisinin sınırı (kopan halkalar dahil; görseller ve kayıt için)
        public bool SinirIcinde(Koordinat k)
        {
            return k.X >= 0 && k.X < Genislik && k.Z >= 0 && k.Z < Uzunluk;
        }

        // Oyun alanı: kopan halkalar hariç. Hedefleme, menzil, alan ve atışlar bunu kullanır.
        public bool OyunAlaninda(Koordinat k)
        {
            int h = KopanHalka;
            return k.X >= h && k.X < Genislik - h && k.Z >= h && k.Z < Uzunluk - h;
        }

        public KareTipi KareTipiAl(Koordinat k)
        {
            if (!SinirIcinde(k)) throw new ArgumentOutOfRangeException(nameof(k), k.ToString());
            return tipler[k.X, k.Z];
        }

        public void KareTipiAyarla(Koordinat k, KareTipi tip)
        {
            if (!SinirIcinde(k)) throw new ArgumentOutOfRangeException(nameof(k), k.ToString());
            tipler[k.X, k.Z] = tip;
        }

        public Kenar DuvarlariAl(Koordinat k)
        {
            if (!SinirIcinde(k)) throw new ArgumentOutOfRangeException(nameof(k), k.ToString());
            return duvarlar[k.X, k.Z];
        }

        public void DuvarEkle(Koordinat k, Kenar kenar)
        {
            if (!SinirIcinde(k)) throw new ArgumentOutOfRangeException(nameof(k), k.ToString());
            duvarlar[k.X, k.Z] |= kenar;
        }

        public void DuvarlariTemizle(Koordinat k)
        {
            if (!SinirIcinde(k)) throw new ArgumentOutOfRangeException(nameof(k), k.ToString());
            duvarlar[k.X, k.Z] = Kenar.Yok;
        }

        public bool YurunebilirMi(Koordinat k)
        {
            return OyunAlaninda(k) && tipler[k.X, k.Z] == KareTipi.Normal;
        }

        // Yan yana iki kare arasında (bir tarafın kenarında) duvar var mı?
        public bool ArasindaDuvarVar(Koordinat a, Koordinat b)
        {
            if (Koordinat.Manhattan(a, b) != 1) return false;

            Kenar aTarafi, bTarafi;
            if (b.X > a.X) { aTarafi = Kenar.Dogu; bTarafi = Kenar.Bati; }
            else if (b.X < a.X) { aTarafi = Kenar.Bati; bTarafi = Kenar.Dogu; }
            else if (b.Z > a.Z) { aTarafi = Kenar.Kuzey; bTarafi = Kenar.Guney; }
            else { aTarafi = Kenar.Guney; bTarafi = Kenar.Kuzey; }

            bool aDuvar = SinirIcinde(a) && (duvarlar[a.X, a.Z] & aTarafi) != 0;
            bool bDuvar = SinirIcinde(b) && (duvarlar[b.X, b.Z] & bTarafi) != 0;
            return aDuvar || bDuvar;
        }

        // Yan yana iki kare arasındaki duvarı (iki tarafın kenarını da) kaldırır. Duvar varsa true.
        public bool ArasindakiDuvariYik(Koordinat a, Koordinat b)
        {
            if (!ArasindaDuvarVar(a, b)) return false;
            Kenar aTarafi, bTarafi;
            if (b.X > a.X) { aTarafi = Kenar.Dogu; bTarafi = Kenar.Bati; }
            else if (b.X < a.X) { aTarafi = Kenar.Bati; bTarafi = Kenar.Dogu; }
            else if (b.Z > a.Z) { aTarafi = Kenar.Kuzey; bTarafi = Kenar.Guney; }
            else { aTarafi = Kenar.Guney; bTarafi = Kenar.Kuzey; }
            if (SinirIcinde(a)) duvarlar[a.X, a.Z] &= ~aTarafi;
            if (SinirIcinde(b)) duvarlar[b.X, b.Z] &= ~bTarafi;
            return true;
        }

        // Temel hareket: sağ/sol/ileri/geri 1 kare (GDD 3.1). Hedef yürünebilir olmalı ve arada duvar olmamalı.
        public bool TemelAdimGecerliMi(Koordinat nereden, Koordinat nereye)
        {
            if (!SinirIcinde(nereden)) return false;
            if (Koordinat.Manhattan(nereden, nereye) != 1) return false;
            if (!YurunebilirMi(nereye)) return false;
            return !ArasindaDuvarVar(nereden, nereye);
        }
    }
}
