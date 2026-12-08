using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    public enum EklemeSonucu
    {
        Eklendi,
        YetersizAp,
        GecersizAdim,     // Bitişik değil, engel, çukur, duvar ya da harita dışı
        HedefHaritaDisi,
        KartYok
    }

    // Bir oyuncunun hazırlık aşamasında kurduğu gizli hamle kuyruğu (GDD 2.2, 3.2).
    public class OyuncuKuyrugu
    {
        public OyuncuDurumu Oyuncu { get; }

        private readonly List<Hamle> hamleler = new List<Hamle>();
        public IReadOnlyList<Hamle> Hamleler => hamleler;
        public int Sayi => hamleler.Count;

        public OyuncuKuyrugu(OyuncuDurumu oyuncu)
        {
            Oyuncu = oyuncu;
        }

        // Rota kuyruktaki son hareketin hedefinden devam eder; hareket yoksa piyonun gerçek konumundan.
        public Koordinat SanalKonum
        {
            get
            {
                for (int i = hamleler.Count - 1; i >= 0; i--)
                {
                    if (hamleler[i].Tip == HamleTipi.Hareket) return hamleler[i].Hedef;
                }
                return Oyuncu.Konum;
            }
        }

        public EklemeSonucu HareketEkle(Harita harita, Koordinat hedef, int apBedeli)
        {
            Koordinat baslangic = SanalKonum;
            if (!harita.TemelAdimGecerliMi(baslangic, hedef)) return EklemeSonucu.GecersizAdim;
            if (!Oyuncu.ApHarca(apBedeli)) return EklemeSonucu.YetersizAp;

            hamleler.Add(Hamle.Hareket(Oyuncu.OyuncuNo, apBedeli, baslangic, hedef));
            return EklemeSonucu.Eklendi;
        }

        // Kartın menzil/şekil kuralları kart etkileri adımında eklenecek; şimdilik harita içindeki her kare hedeflenebilir.
        public EklemeSonucu KartEkle(Harita harita, CardData kart, Koordinat hedef)
        {
            if (kart == null) return EklemeSonucu.KartYok;
            if (!harita.SinirIcinde(hedef)) return EklemeSonucu.HedefHaritaDisi;
            if (!Oyuncu.ApHarca(kart.apBedeli)) return EklemeSonucu.YetersizAp;

            hamleler.Add(Hamle.KartOyna(Oyuncu.OyuncuNo, kart, SanalKonum, hedef));
            return EklemeSonucu.Eklendi;
        }

        // Son hamleyi siler ve AP'sini anında iade eder. Kuyruk boşsa null döner.
        public Hamle SonuncuyuGeriAl()
        {
            if (hamleler.Count == 0) return null;
            Hamle son = hamleler[hamleler.Count - 1];
            hamleler.RemoveAt(hamleler.Count - 1);
            Oyuncu.ApIadeEt(son.ApBedeli);
            return son;
        }

        public void Temizle()
        {
            hamleler.Clear();
        }
    }
}
