using System;
using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    // Harita daralması ayarları (GDD 4.2)
    [Serializable]
    public class DaralmaAyarlari
    {
        public bool acik = true;
        public int baslangicTuru = 10;     // ilk halkanın en geç koptuğu tur
        public int hasarsizTurSiniri = 3;  // üst üste bu kadar turda kimse hasar almazsa daha erken başlar
        public int aralik = 3;             // daralma başladıktan sonra kaç turda bir halka kopar
        public int enKucukBoyut = 4;       // merkezde en az bu kadar (4 = 4x4) kalır
    }

    // Harita daralması (GDD 4.2, Anti-Stalling):
    // - Başlangıç: baslangicTuru'na gelinince ya da üst üste hasarsizTurSiniri turda kimse hasar almayınca
    //   (kalkanın emdiği de hasar sayılır, AP kaybı sayılmaz), hangisi önce gelirse.
    // - Kopma turundan bir önceki turun hazırlığında uyarı başlar; kopma turunun aksiyonu boyunca sürer.
    // - Kopma, kopma turunun aksiyon aşamasının sonunda olur (Girdap ışınlaması ve Gecikmeli Yıldırım'dan
    //   sonra): en dış halka çukur olur (blok, duvar, kalıntı, tuzak kalkar), aksiyon bittiğinde üstünde kalan
    //   oyuncu düşüp ölür (ikisi birden = berabere). Aksiyon sırasında halkadan geçmek serbesttir.
    // - Sonra her aralik turda bir halka daha kopar; merkezde en az enKucukBoyut x enKucukBoyut kalır.
    public partial class Mac
    {
        public int KopanHalka { get; private set; }
        public int? SonrakiKopmaTuru { get; private set; }
        public int HasarsizTur { get; private set; }
        private bool turdaHasarVar;

        private DaralmaAyarlari Daralma => Ayarlar.daralma ?? (Ayarlar.daralma = new DaralmaAyarlari());

        // Bir halka daha koparsa kalan alan en küçük boyuttan küçük olmaz mı
        public bool DahaDaralabilir =>
            Harita.Genislik - 2 * (KopanHalka + 1) >= Daralma.enKucukBoyut &&
            Harita.Uzunluk - 2 * (KopanHalka + 1) >= Daralma.enKucukBoyut;

        // Kenardan "halka" uzaklıktaki kareler (0 = en dış halka)
        public List<Koordinat> HalkaKareleri(int halka)
        {
            var sonuc = new List<Koordinat>();
            for (int x = 0; x < Harita.Genislik; x++)
                for (int z = 0; z < Harita.Uzunluk; z++)
                {
                    int kenar = Math.Min(Math.Min(x, z), Math.Min(Harita.Genislik - 1 - x, Harita.Uzunluk - 1 - z));
                    if (kenar == halka) sonuc.Add(new Koordinat(x, z));
                }
            return sonuc;
        }

        // Uyarı: kopma bu tur ya da sonraki tur
        public bool DaralmaUyarisi => SonrakiKopmaTuru.HasValue && DahaDaralabilir && TurNo >= SonrakiKopmaTuru.Value - 1;

        // Bu turun aksiyonu sonunda halka kopacak
        public bool BuTurKopacak => SonrakiKopmaTuru.HasValue && DahaDaralabilir && TurNo == SonrakiKopmaTuru.Value;

        public List<Koordinat> KopacakKareler => DaralmaUyarisi ? HalkaKareleri(KopanHalka) : new List<Koordinat>();

        // Sonraki kopmaya kaç tur var (0 = bu turun aksiyonu sonunda); daralma planlanmadıysa null
        public int? KopmayaKalanTur => SonrakiKopmaTuru.HasValue && DahaDaralabilir ? SonrakiKopmaTuru.Value - TurNo : (int?)null;

        // HazirlikBaslat içinden: biten turun hasar sayacı, daralmanın planlanması
        private void DaralmaTurBasi(bool turBitti)
        {
            if (turBitti) HasarsizTur = turdaHasarVar ? 0 : HasarsizTur + 1;
            turdaHasarVar = false;

            DaralmaAyarlari a = Daralma;
            if (a.acik && KopanHalka == 0 && !SonrakiKopmaTuru.HasValue && DahaDaralabilir &&
                (TurNo + 1 >= a.baslangicTuru || HasarsizTur >= a.hasarsizTurSiniri))
                SonrakiKopmaTuru = TurNo + 1;
        }

        private void HasarAlindi(HasarSonucu s)
        {
            if (s.HpDustu > 0 || s.KalkanEmdi > 0) turdaHasarVar = true;
        }

        // AksiyonSonu içinden, Gecikmeli Yıldırım'dan sonra (maç bitmediyse)
        private void DaralmaAksiyonSonu(int tick)
        {
            if (Bitti || !BuTurKopacak) return;

            List<Koordinat> kareler = HalkaKareleri(KopanHalka);
            var kume = new HashSet<Koordinat>(kareler);
            foreach (Koordinat k in kareler)
            {
                Harita.KareTipiAyarla(k, KareTipi.Cukur);
                Harita.DuvarlariTemizle(k);
                kalintilar.Remove(k);
            }
            tuzaklar.RemoveAll(t => kume.Contains(t.Kare));
            Olay(tick, OlayTipi.HaritaDaraldi, 0, 0, KopanHalka + 1, default, kareler: kareler);
            KopanHalka++;
            Harita.KopanHalka = KopanHalka; // kopan halka artık oyun alanının dışı
            SonrakiKopmaTuru = DahaDaralabilir ? TurNo + Daralma.aralik : (int?)null;

            foreach (OyuncuDurumu o in oyuncular)
            {
                if (!kume.Contains(o.Konum)) continue;
                o.HpDus(o.Hp);
                Olay(tick, OlayTipi.Dustu, o.OyuncuNo, 0, 0, o.Konum);
            }
            OlumKontrol(tick);
        }
    }
}
