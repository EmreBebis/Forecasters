using System;
using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    public enum Faz
    {
        Hazirlik,
        Aksiyon
    }

    // Bir tick içinde bir oyuncunun hamlesinin sonucu (sunum tarafı bunu oynatır).
    // Hamle null ise oyuncu o tick sersemdir (Stun).
    public class TickOlayi
    {
        public int Tick { get; }
        public int OyuncuNo { get; }
        public Hamle Hamle { get; }
        public Koordinat OncekiKonum { get; }
        public Koordinat SonrakiKonum { get; }
        public bool Sersem => Hamle == null;

        public TickOlayi(int tick, Hamle hamle, Koordinat onceki, Koordinat sonraki)
        {
            Tick = tick;
            Hamle = hamle;
            OyuncuNo = hamle.OyuncuNo;
            OncekiKonum = onceki;
            SonrakiKonum = sonraki;
        }

        private TickOlayi(int tick, int oyuncuNo, Koordinat konum)
        {
            Tick = tick;
            OyuncuNo = oyuncuNo;
            OncekiKonum = SonrakiKonum = konum;
        }

        public static TickOlayi SersemOlayi(int tick, int oyuncuNo, Koordinat konum) => new TickOlayi(tick, oyuncuNo, konum);
    }

    // İki oyunculu maçın kural durumu: fazlar, turlar, kuyruklar ve tick çözümleme (GDD 2, 3.2).
    // Kart etkileri MacEtkileri.cs'de. Unity'den bağımsız; ileride ağda host bu sınıfı çalıştıracak.
    public partial class Mac
    {
        public const int OyuncuSayisi = 2;

        public Harita Harita { get; }
        public EtkiAyarlari Ayarlar { get; }
        public Faz Faz { get; private set; } = Faz.Hazirlik;
        public int TurNo { get; private set; }
        public int ToplamTick { get; private set; }

        // Maç sonu (GDD 3.12): canı 0'a inen kaybeder, aynı anda ikisi de inerse berabere (Kazanan = 0)
        public bool Bitti { get; private set; }
        public int Kazanan { get; private set; }

        private readonly OyuncuDurumu[] oyuncular;
        private readonly OyuncuKuyrugu[] kuyruklar;

        // Aksiyondaki zaman çizelgesi: kuyruğun kopyası; null = Stun tick'i (GDD 3.9)
        private readonly List<Hamle>[] zaman = { new List<Hamle>(), new List<Hamle>() };
        private readonly int[] planSayisi = new int[OyuncuSayisi];

        // Büyü Kalıntısı kareleri: oyun boyu kalır, Kalıntı Patlaması ya da İllüzyon Sıçraması tüketir.
        // Kendi başına hasar vermez.
        private readonly HashSet<Koordinat> kalintilar = new HashSet<Koordinat>();
        public IReadOnlyCollection<Koordinat> Kalintilar => kalintilar;

        public Mac(Harita harita, OyuncuDurumu oyuncu1, OyuncuDurumu oyuncu2, EtkiAyarlari ayarlar = null)
        {
            Harita = harita ?? throw new ArgumentNullException(nameof(harita));
            Ayarlar = ayarlar ?? new EtkiAyarlari();
            oyuncular = new[] { oyuncu1, oyuncu2 };
            kuyruklar = new[] { new OyuncuKuyrugu(oyuncu1), new OyuncuKuyrugu(oyuncu2) };
        }

        public OyuncuDurumu Oyuncu(int oyuncuNo) => oyuncular[Indeks(oyuncuNo)];
        public OyuncuKuyrugu Kuyruk(int oyuncuNo) => kuyruklar[Indeks(oyuncuNo)];

        // Aksiyondaki güncel zaman çizelgesi (Stun kaydırmaları dahil; null = sersem tick)
        public IReadOnlyList<Hamle> Zaman(int oyuncuNo) => zaman[Indeks(oyuncuNo)];

        private static int Indeks(int oyuncuNo)
        {
            if (oyuncuNo < 1 || oyuncuNo > OyuncuSayisi) throw new ArgumentOutOfRangeException(nameof(oyuncuNo));
            return oyuncuNo - 1;
        }

        public void KalintiEkle(Koordinat k)
        {
            if (Harita.OyunAlaninda(k)) kalintilar.Add(k);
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

        // Yeni hazırlık aşaması: ilk tur hariç tur başı AP eklenir, kuyruklar boşalır.
        public void HazirlikBaslat()
        {
            bool turBitti = TurNo > 0;
            TurNo++;
            if (TurNo > 1)
            {
                foreach (var o in oyuncular)
                {
                    o.TurBasiYenile();
                    if (o.YetenekBeklemesi > 0) o.YetenekBeklemesi--;
                }
            }
            foreach (var k in kuyruklar) k.Temizle();
            foreach (var z in zaman) z.Clear();
            ToplamTick = 0;
            Faz = Faz.Hazirlik;
            DaralmaTurBasi(turBitti);
        }

        // Aksiyon aşaması en uzun kuyruk kadar sürer (GDD 3.2).
        public int AksiyonBaslat()
        {
            Faz = Faz.Aksiyon;
            ToplamTick = 0;
            for (int i = 0; i < OyuncuSayisi; i++)
            {
                zaman[i].Clear();
                zaman[i].AddRange(kuyruklar[i].Hamleler);
                SonHamleyiAyir(i); // Döne Döne Vurma son tick'e
                planSayisi[i] = zaman[i].Count;
                ToplamTick = Math.Max(ToplamTick, kuyruklar[i].Hamleler.Count);

                // Kör / Fişek işaretleri biten hazırlık aşaması içindi
                oyuncular[i].KorEdildi = false;
                oyuncular[i].FisekIsaretli = false;
            }
            return ToplamTick;
        }

        // Kanca, İllüzyon Sıçraması ve Havalanma atlar: yol üstündeki alanlar sayılmaz, sadece varılan kare
        private static bool Atlar(CardData kart) =>
            kart != null && (kart.hedefTipi == HedefTipi.Kanca || kart.hedefTipi == HedefTipi.Kalinti || kart.hedefTipi == HedefTipi.Sicrama);

        // İki oyuncunun N. hamlesi aynı anda işlenir. Tick içi sıra: önce hareketler, sonra kart etkileri ve hasar.
        // Kuyruğu biten oyuncu olduğu karede bekler (olay üretmez).
        public List<TickOlayi> TickOynat(int tick)
        {
            if (Faz != Faz.Aksiyon) throw new InvalidOperationException("Tick sadece aksiyon aşamasında oynatılır.");

            var olaylar = new List<TickOlayi>();
            SonEtkiler = new List<EtkiOlayi>();
            if (Bitti) return olaylar;

            var hamle = new Hamle[OyuncuSayisi];
            var sersem = new bool[OyuncuSayisi];
            var onceki = new Koordinat[OyuncuSayisi];
            var yurudu = new bool[OyuncuSayisi];
            for (int i = 0; i < OyuncuSayisi; i++)
            {
                onceki[i] = oyuncular[i].Konum;
                if (tick < zaman[i].Count)
                {
                    hamle[i] = zaman[i][tick];
                    sersem[i] = hamle[i] == null;
                }
            }
            SonHamleyiYerlestir(tick, hamle, sersem);

            // 1) Hareketler (temel hareket ve konum değiştiren kartlar)
            for (int i = 0; i < OyuncuSayisi; i++)
            {
                if (sersem[i])
                {
                    olaylar.Add(TickOlayi.SersemOlayi(tick, i + 1, oyuncular[i].Konum));
                    continue;
                }
                Hamle h = hamle[i];
                if (h == null) continue;
                bool hareketKarti = h.Tip == HamleTipi.Kart && h.KonumDegistirir;
                bool sicrayis = h.Tip == HamleTipi.Yetenek && h.KonumDegistirir;
                if (h.Tip != HamleTipi.Hareket && !hareketKarti && !sicrayis) continue;

                OyuncuDurumu o = oyuncular[i];
                if (h.Tip == HamleTipi.Hareket)
                {
                    if (Harita.TemelAdimGecerliMi(onceki[i], h.Hedef)) o.Konum = h.Hedef;
                }
                else if (sicrayis)
                {
                    // Sıçrayış: her şeyin üstünden atlar, iniş karesi hâlâ durulabilir olmalı
                    if (Harita.YurunebilirMi(h.SonKonum)) o.Konum = h.SonKonum;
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
                yurudu[i] = o.Konum != onceki[i] && (h.Tip == HamleTipi.Hareket || (!sicrayis && !Atlar(h.Kart)));
                olaylar.Add(new TickOlayi(tick, h, onceki[i], o.Konum));
            }

            // 2) Diğer kartlar
            for (int i = 0; i < OyuncuSayisi; i++)
            {
                Hamle h = hamle[i];
                if (h == null || h.Tip == HamleTipi.Hareket || h.KonumDegistirir) continue;
                Koordinat konum = oyuncular[i].Konum;
                olaylar.Add(new TickOlayi(tick, h, konum, konum));
            }

            // 3) Kart etkileri, alanlar, tuzaklar, hasar, stun
            EtkileriCoz(tick, hamle, onceki, yurudu);

            return olaylar;
        }
    }
}
