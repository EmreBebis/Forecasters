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
    // - Kopma turundan bir önceki turun hazırlığında uyarı başlar (o aksiyonda halkadan kaçılabilir).
    // - Kopma turunun hazırlığında kopacak karelere yürüme planlanamaz.
    // - Kopma aksiyonun en başında, ilk tick'ten önce olur: en dış halka çukur olur (blok, duvar, kalıntı,
    //   tuzak kalkar), üstünde kalan oyuncu düşüp ölür (ikisi birden = berabere).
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

        // Bu turun aksiyonu başında halka kopacak
        public bool BuTurKopacak => SonrakiKopmaTuru.HasValue && DahaDaralabilir && TurNo == SonrakiKopmaTuru.Value;

        public List<Koordinat> KopacakKareler => DaralmaUyarisi ? HalkaKareleri(KopanHalka) : new List<Koordinat>();

        // Sonraki kopmaya kaç tur var (0 = bu turun aksiyonu başında); daralma planlanmadıysa null
        public int? KopmayaKalanTur => SonrakiKopmaTuru.HasValue && DahaDaralabilir ? SonrakiKopmaTuru.Value - TurNo : (int?)null;

        // HazirlikBaslat içinden: biten turun hasar sayacı, daralmanın planlanması, kuyruk yasakları
        private void DaralmaTurBasi(bool turBitti)
        {
            if (turBitti) HasarsizTur = turdaHasarVar ? 0 : HasarsizTur + 1;
            turdaHasarVar = false;

            DaralmaAyarlari a = Daralma;
            if (a.acik && KopanHalka == 0 && !SonrakiKopmaTuru.HasValue && DahaDaralabilir &&
                (TurNo + 1 >= a.baslangicTuru || HasarsizTur >= a.hasarsizTurSiniri))
                SonrakiKopmaTuru = TurNo + 1;

            HashSet<Koordinat> yasak = BuTurKopacak ? new HashSet<Koordinat>(HalkaKareleri(KopanHalka)) : null;
            foreach (OyuncuKuyrugu k in kuyruklar) k.YasakKareler = yasak;
        }

        private void HasarAlindi(HasarSonucu s)
        {
            if (s.HpDustu > 0 || s.KalkanEmdi > 0) turdaHasarVar = true;
        }

        // AksiyonBaslat içinden, ilk tick'ten önce
        private void DaralmaAksiyonBasi()
        {
            if (!BuTurKopacak) return;

            List<Koordinat> kareler = HalkaKareleri(KopanHalka);
            var kume = new HashSet<Koordinat>(kareler);
            foreach (Koordinat k in kareler)
            {
                Harita.KareTipiAyarla(k, KareTipi.Cukur);
                Harita.DuvarlariTemizle(k);
                kalintilar.Remove(k);
            }
            tuzaklar.RemoveAll(t => kume.Contains(t.Kare));
            Olay(0, OlayTipi.HaritaDaraldi, 0, 0, KopanHalka + 1, default, kareler: kareler);
            KopanHalka++;
            SonrakiKopmaTuru = DahaDaralabilir ? TurNo + Daralma.aralik : (int?)null;

            foreach (OyuncuDurumu o in oyuncular)
            {
                if (!kume.Contains(o.Konum)) continue;
                o.HpDus(o.Hp);
                Olay(0, OlayTipi.Dustu, o.OyuncuNo, 0, 0, o.Konum);
            }
            OlumKontrol(0);
        }
    }
}
