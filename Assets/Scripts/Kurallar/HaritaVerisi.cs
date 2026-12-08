using System;

namespace Forecasters.Kurallar
{
    // Bir haritanın kaydedilebilir tam hali: kareler, kenar duvarları ve iki doğma noktası.
    // JSON'a (Unity JsonUtility) yazılabilsin diye düz alanlar kullanılır.
    // Kareler satır satır, x hızlı: indeks = z * Genislik + x. '.' Normal, 'o' Çukur, '#' Tam Blok.
    [Serializable]
    public class HaritaVerisi
    {
        public int genislik = 10;
        public int uzunluk = 10;
        public string kareler = "";
        public int[] duvarlar = new int[0];   // her karenin Kenar bayrakları
        public int dogma1X, dogma1Z, dogma2X, dogma2Z;
        public int tohum;                      // üretildiği tohum (bilgi için; harita kendisi kaydedilir)

        public Koordinat Dogma(int oyuncuNo) =>
            oyuncuNo == 1 ? new Koordinat(dogma1X, dogma1Z) : new Koordinat(dogma2X, dogma2Z);

        public void DogmaAyarla(int oyuncuNo, Koordinat k)
        {
            if (oyuncuNo == 1) { dogma1X = k.X; dogma1Z = k.Z; }
            else { dogma2X = k.X; dogma2Z = k.Z; }
        }

        public bool GecerliMi =>
            genislik > 0 && uzunluk > 0 && kareler != null && kareler.Length == genislik * uzunluk &&
            duvarlar != null && duvarlar.Length == genislik * uzunluk;

        public Harita HaritaKur()
        {
            var h = new Harita(genislik, uzunluk);
            for (int z = 0; z < uzunluk; z++)
                for (int x = 0; x < genislik; x++)
                {
                    int i = z * genislik + x;
                    var k = new Koordinat(x, z);
                    h.KareTipiAyarla(k, TipOku(kareler[i]));
                    if (duvarlar[i] != 0) h.DuvarEkle(k, (Kenar)duvarlar[i]);
                }
            return h;
        }

        public static HaritaVerisi Kaydet(Harita h, Koordinat dogma1, Koordinat dogma2, int tohum = 0)
        {
            var v = new HaritaVerisi { genislik = h.Genislik, uzunluk = h.Uzunluk, tohum = tohum };
            var sb = new System.Text.StringBuilder(h.Genislik * h.Uzunluk);
            v.duvarlar = new int[h.Genislik * h.Uzunluk];
            for (int z = 0; z < h.Uzunluk; z++)
                for (int x = 0; x < h.Genislik; x++)
                {
                    var k = new Koordinat(x, z);
                    sb.Append(TipYaz(h.KareTipiAl(k)));
                    v.duvarlar[z * h.Genislik + x] = (int)h.DuvarlariAl(k);
                }
            v.kareler = sb.ToString();
            v.DogmaAyarla(1, dogma1);
            v.DogmaAyarla(2, dogma2);
            return v;
        }

        public HaritaVerisi Kopya()
        {
            var v = (HaritaVerisi)MemberwiseClone();
            v.duvarlar = (int[])duvarlar.Clone();
            return v;
        }

        // Aynı harita mı (kareler, duvarlar, doğma noktaları)
        public bool AyniMi(HaritaVerisi o)
        {
            if (o == null || o.genislik != genislik || o.uzunluk != uzunluk || o.kareler != kareler) return false;
            if (o.dogma1X != dogma1X || o.dogma1Z != dogma1Z || o.dogma2X != dogma2X || o.dogma2Z != dogma2Z) return false;
            for (int i = 0; i < duvarlar.Length; i++) if (duvarlar[i] != o.duvarlar[i]) return false;
            return true;
        }

        public static KareTipi TipOku(char c) => c == '#' ? KareTipi.TamBlok : c == 'o' ? KareTipi.Cukur : KareTipi.Normal;
        public static char TipYaz(KareTipi t) => t == KareTipi.TamBlok ? '#' : t == KareTipi.Cukur ? 'o' : '.';
    }
}
