namespace Forecasters.Kurallar
{
    public enum HamleTipi
    {
        Hareket,  // Kartsız temel hareket (1 kare)
        Kart,     // Bir kartın oynanması
        Yetenek   // Karakterin aktif yeteneği (AP'siz, 1 tick)
    }

    // Hazırlık aşamasında kuyruğa eklenen tek bir hamle. Her hamle aksiyonda 1 tick sürer (GDD 3.2).
    public class Hamle
    {
        public HamleTipi Tip { get; }
        public int OyuncuNo { get; }
        public int ApBedeli { get; }

        // Hamleden önceki (planlanan) konum ve hamlenin hedef karesi
        public Koordinat Baslangic { get; }
        public Koordinat Hedef { get; }

        // Hamle bitince oyuncunun bulunacağı kare (hareket kartları konumu değiştirir)
        public Koordinat SonKonum { get; }

        // Kart hamlesiyse oynanan kart, değilse null
        public CardData Kart { get; }

        // Duvar / hat gibi alanların yönü
        public Yonelim Yonelim { get; }

        // Yetenek hamlesiyse kullanılan yetenek
        public AktifYetenek Yetenek { get; }

        // Yetenek seçeneği (Sıçrayış: 0 = balta, 1 = kalkan)
        public int Secenek { get; private set; }

        private Hamle(HamleTipi tip, int oyuncuNo, int apBedeli, Koordinat baslangic, Koordinat hedef, Koordinat sonKonum, CardData kart, Yonelim yonelim,
            AktifYetenek yetenek = AktifYetenek.Yok)
        {
            Yetenek = yetenek;
            SonKonum = sonKonum;
            Yonelim = yonelim;
            Tip = tip;
            OyuncuNo = oyuncuNo;
            ApBedeli = apBedeli;
            Baslangic = baslangic;
            Hedef = hedef;
            Kart = kart;
        }

        public static Hamle Hareket(int oyuncuNo, int apBedeli, Koordinat baslangic, Koordinat hedef)
        {
            return new Hamle(HamleTipi.Hareket, oyuncuNo, apBedeli, baslangic, hedef, hedef, null, Yonelim.Yatay);
        }

        public static Hamle KartOyna(int oyuncuNo, CardData kart, Koordinat baslangic, Koordinat hedef, Koordinat sonKonum, Yonelim yonelim = Yonelim.Yatay)
        {
            return new Hamle(HamleTipi.Kart, oyuncuNo, kart.apBedeli, baslangic, hedef, sonKonum, kart, yonelim);
        }

        // Hedef Girdap merkezi / Sıçrayış iniş karesi (Pelerin'de kendi karesi). Sadece Sıçrayış konum değiştirir.
        public static Hamle YetenekKullan(int oyuncuNo, AktifYetenek yetenek, Koordinat baslangic, Koordinat hedef, int secenek = 0)
        {
            Koordinat son = yetenek == AktifYetenek.Sicrayis ? hedef : baslangic;
            return new Hamle(HamleTipi.Yetenek, oyuncuNo, 0, baslangic, hedef, son, null, Yonelim.Yatay, yetenek) { Secenek = secenek };
        }

        public bool DoneDoneMi => Tip == HamleTipi.Kart && Kart != null && Kart.ozelEtki == OzelEtki.DoneDoneVurma;

        public bool KonumDegistirir => SonKonum != Baslangic;

        public override string ToString()
        {
            if (Tip == HamleTipi.Yetenek) return $"Oyuncu {OyuncuNo}: {Yetenekler.Ad(Yetenek)} -> {Hedef}";
            return Tip == HamleTipi.Kart
                ? $"Oyuncu {OyuncuNo}: {(Kart != null ? Kart.kartAdi : "Kart")} -> {Hedef}"
                : $"Oyuncu {OyuncuNo}: Hareket {Baslangic} -> {Hedef}";
        }
    }
}
