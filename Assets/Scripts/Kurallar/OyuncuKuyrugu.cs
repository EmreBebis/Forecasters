using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    public enum EklemeSonucu
    {
        Eklendi,
        YetersizAp,
        GecersizAdim,     // Bitişik değil, engel, çukur, duvar ya da harita dışı
        HedefHaritaDisi,
        KartYok,
        GecersizHedef,    // Kartın menzil/hedef kuralına uymuyor
        SinifUyumsuz      // Kart oyuncunun karakterine ait değil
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

        // Kuyruk bittiğinde oyuncunun bulunacağı kare (son hamlenin bitiş karesi; kuyruk boşsa gerçek konum)
        public Koordinat SanalKonum => hamleler.Count > 0 ? hamleler[hamleler.Count - 1].SonKonum : Oyuncu.Konum;

        public EklemeSonucu HareketEkle(Harita harita, Koordinat hedef, int apBedeli)
        {
            Koordinat baslangic = SanalKonum;
            if (!harita.TemelAdimGecerliMi(baslangic, hedef)) return EklemeSonucu.GecersizAdim;
            if (!Oyuncu.ApHarca(apBedeli)) return EklemeSonucu.YetersizAp;

            hamleler.Add(Hamle.Hareket(Oyuncu.OyuncuNo, apBedeli, baslangic, hedef));
            return EklemeSonucu.Eklendi;
        }

        // Kart, kuyruğun son konumundan hedefleme kurallarına göre oynanır (GDD 3.10).
        // Hedef gerektirmeyen (kendine) kartlarda hedef otomatik olarak son konumdur.
        public EklemeSonucu KartEkle(Harita harita, CardData kart, Koordinat hedef, Yonelim yonelim = Yonelim.Yatay, ICollection<Koordinat> kalintilar = null)
        {
            if (kart == null) return EklemeSonucu.KartYok;
            if (!HedefKurallari.SinifUygunMu(kart, Oyuncu.Karakter)) return EklemeSonucu.SinifUyumsuz;

            Koordinat baslangic = SanalKonum;
            if (!HedefKurallari.HedefGerekir(kart)) hedef = baslangic;
            if (!harita.SinirIcinde(hedef)) return EklemeSonucu.HedefHaritaDisi;
            if (!HedefKurallari.HedefGecerliMi(harita, kart, baslangic, hedef, kalintilar, yonelim)) return EklemeSonucu.GecersizHedef;
            if (!Oyuncu.ApHarca(kart.apBedeli)) return EklemeSonucu.YetersizAp;

            Koordinat son = HedefKurallari.SonrakiKonum(harita, kart, baslangic, hedef);
            hamleler.Add(Hamle.KartOyna(Oyuncu.OyuncuNo, kart, baslangic, hedef, son, yonelim));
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
