namespace Forecasters.Kurallar
{
    public enum HamleTipi
    {
        Hareket,  // Kartsız temel hareket (1 kare)
        Kart      // Bir kartın oynanması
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

        // Kart hamlesiyse oynanan kart, değilse null
        public CardData Kart { get; }

        private Hamle(HamleTipi tip, int oyuncuNo, int apBedeli, Koordinat baslangic, Koordinat hedef, CardData kart)
        {
            Tip = tip;
            OyuncuNo = oyuncuNo;
            ApBedeli = apBedeli;
            Baslangic = baslangic;
            Hedef = hedef;
            Kart = kart;
        }

        public static Hamle Hareket(int oyuncuNo, int apBedeli, Koordinat baslangic, Koordinat hedef)
        {
            return new Hamle(HamleTipi.Hareket, oyuncuNo, apBedeli, baslangic, hedef, null);
        }

        public static Hamle KartOyna(int oyuncuNo, CardData kart, Koordinat baslangic, Koordinat hedef)
        {
            return new Hamle(HamleTipi.Kart, oyuncuNo, kart.apBedeli, baslangic, hedef, kart);
        }

        public override string ToString()
        {
            return Tip == HamleTipi.Kart
                ? $"Oyuncu {OyuncuNo}: {(Kart != null ? Kart.kartAdi : "Kart")} -> {Hedef}"
                : $"Oyuncu {OyuncuNo}: Hareket {Baslangic} -> {Hedef}";
        }
    }
}
