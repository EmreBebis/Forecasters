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
        SinifUyumsuz,     // Kart oyuncunun karakterine ait değil
        YetenekHazirDegil // Yetenek yok, bekleme süresinde ya da bu tur zaten kuyrukta
    }

    // Bir oyuncunun hazırlık aşamasında kurduğu gizli hamle kuyruğu (GDD 2.2, 3.2).
    public class OyuncuKuyrugu
    {
        public OyuncuDurumu Oyuncu { get; }

        private readonly List<Hamle> hamleler = new List<Hamle>();
        public IReadOnlyList<Hamle> Hamleler => hamleler;
        public int Sayi => hamleler.Count;

        // Harita daralması: bu turun aksiyonu başında kopacak kareler; oraya yürüme / ışınlanma planlanamaz
        public ICollection<Koordinat> YasakKareler { get; set; }
        public bool YasakMi(Koordinat k) => YasakKareler != null && YasakKareler.Contains(k);

        public OyuncuKuyrugu(OyuncuDurumu oyuncu)
        {
            Oyuncu = oyuncu;
        }

        // Kuyruk bittiğinde oyuncunun bulunacağı kare (son hamlenin bitiş karesi; kuyruk boşsa gerçek konum)
        public Koordinat SanalKonum => hamleler.Count > 0 ? hamleler[hamleler.Count - 1].SonKonum : Oyuncu.Konum;

        public EklemeSonucu HareketEkle(Harita harita, Koordinat hedef, int apBedeli)
        {
            Koordinat baslangic = SanalKonum;
            if (!harita.TemelAdimGecerliMi(baslangic, hedef) || YasakMi(hedef)) return EklemeSonucu.GecersizAdim;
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
            Koordinat son = HedefKurallari.SonrakiKonum(harita, kart, baslangic, hedef);
            if (son != baslangic && YasakMi(son)) return EklemeSonucu.GecersizHedef;
            if (!Oyuncu.ApHarca(kart.apBedeli)) return EklemeSonucu.YetersizAp;

            hamleler.Add(Hamle.KartOyna(Oyuncu.OyuncuNo, kart, baslangic, hedef, son, yonelim));
            return EklemeSonucu.Eklendi;
        }

        public bool YetenekKuyrukta
        {
            get
            {
                foreach (Hamle h in hamleler) if (h.Tip == HamleTipi.Yetenek) return true;
                return false;
            }
        }

        // Aktif yetenek: AP'siz, turda bir kez. Pelerin'de hedef yok (son konum), Girdap'ta 3x3 merkezi.
        public EklemeSonucu YetenekEkle(Harita harita, Koordinat hedef)
        {
            if (!Oyuncu.YetenekHazir || YetenekKuyrukta) return EklemeSonucu.YetenekHazirDegil;
            AktifYetenek y = Oyuncu.Yetenek;
            Koordinat baslangic = SanalKonum;
            if (!Yetenekler.HedefGerekir(y)) hedef = baslangic;
            if (!harita.SinirIcinde(hedef)) return EklemeSonucu.HedefHaritaDisi;
            if (y == AktifYetenek.KozmikGirdap && (!Yetenekler.GirdapHedefiGecerli(harita, hedef) || YasakMi(hedef))) return EklemeSonucu.GecersizHedef;

            hamleler.Add(Hamle.YetenekKullan(Oyuncu.OyuncuNo, y, baslangic, hedef));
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
