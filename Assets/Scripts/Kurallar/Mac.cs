using System;
using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    public enum Faz
    {
        Hazirlik,
        Aksiyon
    }

    // Bir tick içinde bir oyuncunun hamlesinin sonucu (sunum tarafı bunu oynatır)
    public class TickOlayi
    {
        public int Tick { get; }
        public Hamle Hamle { get; }
        public Koordinat OncekiKonum { get; }
        public Koordinat SonrakiKonum { get; }

        public TickOlayi(int tick, Hamle hamle, Koordinat onceki, Koordinat sonraki)
        {
            Tick = tick;
            Hamle = hamle;
            OncekiKonum = onceki;
            SonrakiKonum = sonraki;
        }
    }

    // İki oyunculu maçın kural durumu: fazlar, turlar, kuyruklar ve tick çözümleme (GDD 2, 3.2).
    // Unity'den bağımsız; ileride ağda host bu sınıfı çalıştıracak.
    public class Mac
    {
        public const int OyuncuSayisi = 2;

        public Harita Harita { get; }
        public Faz Faz { get; private set; } = Faz.Hazirlik;
        public int TurNo { get; private set; }
        public int ToplamTick { get; private set; }

        private readonly OyuncuDurumu[] oyuncular;
        private readonly OyuncuKuyrugu[] kuyruklar;

        // Büyü Kalıntısı kareleri: oyun boyu kalır, Kalıntı Patlaması ya da İllüzyon Sıçraması tüketir.
        // Kendi başına hasar vermez.
        private readonly HashSet<Koordinat> kalintilar = new HashSet<Koordinat>();
        public IReadOnlyCollection<Koordinat> Kalintilar => kalintilar;

        public void KalintiEkle(Koordinat k)
        {
            if (Harita.SinirIcinde(k)) kalintilar.Add(k);
        }

        // Hazırlıkta oyuncunun planlarken hedefleyebileceği kalıntılar: kendi kuyruğundaki
        // İllüzyon Sıçraması'nın hedeflediği kalıntı ve Kalıntı Patlaması'ndan sonrası düşülür.
        // (Bu turun büyülerinin bırakacağı kalıntılar aksiyonda oluşur, planlamada sayılmaz.)
        public HashSet<Koordinat> PlanlamaKalintilari(int oyuncuNo)
        {
            var sonuc = new HashSet<Koordinat>(kalintilar);
            foreach (Hamle h in Kuyruk(oyuncuNo).Hamleler)
            {
                if (h.Tip != HamleTipi.Kart || h.Kart == null) continue;
                if (h.Kart.hedefTipi == HedefTipi.Kalinti) sonuc.Remove(h.Hedef);
                if (h.Kart.alanSekli == AlanSekli.KalintiPatlamasi) sonuc.Clear();
            }
            return sonuc;
        }

        public Mac(Harita harita, OyuncuDurumu oyuncu1, OyuncuDurumu oyuncu2)
        {
            Harita = harita ?? throw new ArgumentNullException(nameof(harita));
            oyuncular = new[] { oyuncu1, oyuncu2 };
            kuyruklar = new[] { new OyuncuKuyrugu(oyuncu1), new OyuncuKuyrugu(oyuncu2) };
        }

        public OyuncuDurumu Oyuncu(int oyuncuNo) => oyuncular[Indeks(oyuncuNo)];
        public OyuncuKuyrugu Kuyruk(int oyuncuNo) => kuyruklar[Indeks(oyuncuNo)];

        private static int Indeks(int oyuncuNo)
        {
            if (oyuncuNo < 1 || oyuncuNo > OyuncuSayisi) throw new ArgumentOutOfRangeException(nameof(oyuncuNo));
            return oyuncuNo - 1;
        }

        // Yeni hazırlık aşaması: ilk tur hariç tur başı AP eklenir, kuyruklar boşalır.
        public void HazirlikBaslat()
        {
            TurNo++;
            if (TurNo > 1)
            {
                foreach (var o in oyuncular) o.TurBasiYenile();
            }
            foreach (var k in kuyruklar) k.Temizle();
            ToplamTick = 0;
            Faz = Faz.Hazirlik;
        }

        // Aksiyon aşaması en uzun kuyruk kadar sürer (GDD 3.2).
        public int AksiyonBaslat()
        {
            Faz = Faz.Aksiyon;
            ToplamTick = 0;
            foreach (var k in kuyruklar) ToplamTick = Math.Max(ToplamTick, k.Sayi);
            return ToplamTick;
        }

        // İki oyuncunun N. hamlesi aynı anda işlenir. Tick içi sıra: önce hareketler, sonra diğer etkiler.
        // Kuyruğu biten oyuncu olduğu karede bekler (olay üretmez).
        public List<TickOlayi> TickOynat(int tick)
        {
            if (Faz != Faz.Aksiyon) throw new InvalidOperationException("Tick sadece aksiyon aşamasında oynatılır.");

            var olaylar = new List<TickOlayi>();

            // 1) Hareketler (temel hareket ve konum değiştiren kartlar)
            for (int i = 0; i < OyuncuSayisi; i++)
            {
                var kuyruk = kuyruklar[i];
                if (tick >= kuyruk.Sayi) continue;
                Hamle h = kuyruk.Hamleler[tick];
                bool hareketKarti = h.Tip == HamleTipi.Kart && h.KonumDegistirir;
                if (h.Tip != HamleTipi.Hareket && !hareketKarti) continue;

                OyuncuDurumu o = oyuncular[i];
                Koordinat onceki = o.Konum;
                if (h.Tip == HamleTipi.Hareket)
                {
                    if (Harita.TemelAdimGecerliMi(onceki, h.Hedef)) o.Konum = h.Hedef;
                }
                else if (h.Kart.hedefTipi == HedefTipi.Kalinti)
                {
                    // İllüzyon Sıçraması: kalıntı hâlâ duruyorsa oraya ışınlanır, kalıntı yok olur
                    if (kalintilar.Remove(h.Hedef) && Harita.YurunebilirMi(h.SonKonum)) o.Konum = h.SonKonum;
                }
                else if (Harita.YurunebilirMi(h.SonKonum))
                {
                    o.Konum = h.SonKonum;
                }
                olaylar.Add(new TickOlayi(tick, h, onceki, o.Konum));
            }

            // 2) Diğer kartlar (hasar vb. etkiler kart etkileri adımında eklenecek)
            // Önce patlamalar (o tick'te var olan kalıntıları tüketir), sonra yeni kalıntılar
            var yeniKalintilar = new List<Koordinat>();
            bool patlama = false;
            for (int i = 0; i < OyuncuSayisi; i++)
            {
                var kuyruk = kuyruklar[i];
                if (tick >= kuyruk.Sayi) continue;
                Hamle h = kuyruk.Hamleler[tick];
                if (h.Tip != HamleTipi.Kart || h.KonumDegistirir) continue;

                Koordinat konum = oyuncular[i].Konum;
                olaylar.Add(new TickOlayi(tick, h, konum, konum));

                if (h.Kart == null) continue;
                if (h.Kart.alanSekli == AlanSekli.KalintiPatlamasi) patlama = true;
                Koordinat? merkez = HedefKurallari.KalintiMerkezi(Harita, h.Kart, h.Baslangic, h.Hedef);
                if (merkez.HasValue) yeniKalintilar.Add(merkez.Value);
            }
            if (patlama) kalintilar.Clear();
            foreach (Koordinat k in yeniKalintilar) KalintiEkle(k);

            return olaylar;
        }
    }
}
