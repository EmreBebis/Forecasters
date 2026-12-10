using System;
using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    // Muhafız'a özgü kurallar: balta (fırlatma, yerden alma, çağırma, dönüş), Döne Döne Vurma (son tick + çekme),
    // pasif Tehdit Alanı ve aktif Sıçrayış. Genel tick sırası MacEtkileri.cs'de.
    public partial class Mac
    {
        // Döne Döne Vurma: kuyruktan çıkarılıp aksiyonun son tick'ine konur
        private readonly Hamle[] sonHamle = new Hamle[OyuncuSayisi];

        // Döne Döne Vurma'nın tick'i stunla kaybedildi
        private readonly bool[] sonTickSersem = new bool[OyuncuSayisi];

        // Bu tick'te Döne Döne Vurma'sı isabet eden oyuncunun rakibi çekilecek (çeken oyuncu no, 0 = yok)
        private readonly int[] cekilecek = new int[OyuncuSayisi];

        // Aksiyonun son tick'inde çalışacak Döne Döne Vurma (yoksa null)
        public Hamle SonTickHamlesi(int oyuncuNo) => sonHamle[Indeks(oyuncuNo)];

        private bool MuhafizMi(int i) => oyuncular[i].Karakter == CardData.KarakterSinifi.Muhafiz;

        // ---------- Kuyruk ----------

        // AksiyonBaslat: Döne Döne Vurma zaman çizelgesinden çıkar, son tick'te işlenir
        private void SonHamleyiAyir(int i)
        {
            sonHamle[i] = null;
            sonTickSersem[i] = false;
            var z = zaman[i];
            if (z.Count > 0 && z[z.Count - 1].DoneDoneMi)
            {
                sonHamle[i] = z[z.Count - 1];
                z.RemoveAt(z.Count - 1);
            }
        }

        // TickOynat: son tick'te Döne Döne Vurma devreye girer
        private void SonHamleyiYerlestir(int tick, Hamle[] hamle, bool[] sersem)
        {
            if (tick != ToplamTick - 1) return;
            for (int i = 0; i < OyuncuSayisi; i++)
            {
                if (sonHamle[i] == null) continue;
                if (sonTickSersem[i]) sersem[i] = true;
                else hamle[i] = sonHamle[i];
            }
        }

        // StunUygula: stun son tick'e kayarsa Döne Döne Vurma iptal olur (AP'nin yarısı iade)
        private void SonHamleStunu(int tick, int i)
        {
            if (sonHamle[i] == null || sonTickSersem[i] || tick + 1 != ToplamTick - 1) return;
            sonTickSersem[i] = true;
            Hamle silinen = sonHamle[i];
            int iade = silinen.ApBedeli / 2;
            oyuncular[i].SonrakiTuraApEkle(iade);
            Olay(tick, OlayTipi.KuyruktanSilindi, i + 1, 0, iade, silinen.Hedef, silinen.Kart, hamle: silinen);
        }

        // ---------- Balta ----------

        // Muhafız yerdeki baltanın karesindeyse balta eline gelir
        private void BaltaAlmaKontrol(int tick)
        {
            foreach (OyuncuDurumu o in oyuncular)
            {
                if (o.BaltaElde || o.Konum != o.BaltaKaresi) continue;
                o.BaltaElde = true;
                o.BaltaKarti = null;
                Olay(tick, OlayTipi.BaltaAlindi, o.OyuncuNo, o.OyuncuNo, 0, o.Konum);
            }
        }

        // Balta Fırlatma isabet/ıska sonrası: balta yolun bittiği karede kalır
        private void BaltaDussun(int tick, int i, CardData kart, AtisYolu iz, Koordinat konum)
        {
            OyuncuDurumu ben = oyuncular[i];
            ben.BaltaElde = false;
            ben.BaltaKaresi = iz.Kareler.Count > 0 ? iz.Kareler[iz.Kareler.Count - 1] : konum;
            ben.BaltaKarti = kart;
            Olay(tick, OlayTipi.BaltaDustu, 0, i + 1, 0, ben.BaltaKaresi, kart);
        }

        // Yerdeki balta sahibine düz çizgide uçarak döner (her şeyin üstünden); yolundaki rakip hasar alır
        private void BaltaDondur(int tick, int i, List<Darbe> darbeler)
        {
            OyuncuDurumu ben = oyuncular[i];
            if (ben.BaltaElde) return;
            int r = 1 - i;
            OyuncuDurumu rakip = oyuncular[r];

            var kareler = new List<Koordinat> { ben.BaltaKaresi };
            AtisYolu yol = HedefKurallari.AtisYoluHesapla(Harita, ben.BaltaKaresi, ben.Konum, (a, b) => false);
            foreach (Koordinat k in yol.Kareler) if (!kareler.Contains(k)) kareler.Add(k);

            bool degdi = false;
            foreach (Koordinat k in kareler)
                if (k != ben.Konum && k == rakip.Konum) degdi = true;

            CardData kart = ben.BaltaKarti;
            Olay(tick, OlayTipi.BaltaDondu, degdi ? r + 1 : 0, i + 1, degdi ? 1 : 0, ben.Konum, kart, kareler);
            ben.BaltaElde = true;
            ben.BaltaKarti = null;
            if (degdi)
                darbeler.Add(new Darbe { Kaynak = i, Hedef = r, Miktar = Ayarlar.baltaDonusHasari, Kart = kart, Kare = rakip.Konum });
        }

        // Balta elde değilken balta vuruşu yumrukla yapılır
        private int BaltaHasari(int tick, int i, int miktar, CardData kart)
        {
            if (oyuncular[i].BaltaElde) return miktar;
            Olay(tick, OlayTipi.BaltaYok, i + 1, i + 1, 1, oyuncular[i].Konum, kart);
            return miktar * Ayarlar.baltaYokHasarYuzdesi / 100;
        }

        // ---------- Kartlar ----------

        // Tick içinde (buff'lardan sonra): Balta Çağır
        private void MuhafizKartlari(int tick, Hamle[] hamle, List<Darbe> darbeler)
        {
            for (int i = 0; i < OyuncuSayisi; i++)
            {
                Hamle h = hamle[i];
                if (h == null || h.Tip != HamleTipi.Kart || h.Kart == null) continue;
                if (h.Kart.ozelEtki != OzelEtki.BaltaCagir) continue;
                if (oyuncular[i].BaltaElde) Olay(tick, OlayTipi.BaltaYok, i + 1, i + 1, 0, oyuncular[i].Konum, h.Kart);
                else BaltaDondur(tick, i, darbeler);
            }
        }

        // Döne Döne Vurma: Muhafız'ın etrafındaki (Chebyshev menzil) her kare; isabet eden rakip çekilir
        private void DoneDoneTopla(int tick, int i, Hamle h, List<Darbe> darbeler)
        {
            CardData kart = h.Kart;
            OyuncuDurumu ben = oyuncular[i];
            int r = 1 - i;
            OyuncuDurumu rakip = oyuncular[r];
            List<Koordinat> alan = DoneDoneAlani(Harita, ben.Konum, Ayarlar);
            bool degdi = alan.Contains(rakip.Konum);
            int miktar = BaltaHasari(tick, i, kart.hasar, kart);

            Olay(tick, OlayTipi.AlanVurdu, degdi ? r + 1 : 0, i + 1, degdi ? 1 : 0, ben.Konum, kart, alan, hamle: h);
            if (!degdi)
            {
                Olay(tick, OlayTipi.Iskaladi, r + 1, i + 1, 0, ben.Konum, kart, alan, hamle: h);
                return;
            }
            darbeler.Add(new Darbe { Kaynak = i, Hedef = r, Miktar = miktar, Kart = kart, Stun = kart.stunVerir, Kare = rakip.Konum, Cekme = true });
        }

        public static List<Koordinat> DoneDoneAlani(Harita harita, Koordinat merkez, EtkiAyarlari a)
        {
            var alan = new List<Koordinat>();
            int m = a.doneDoneMenzili;
            for (int dz = -m; dz <= m; dz++)
                for (int dx = -m; dx <= m; dx++)
                {
                    var k = new Koordinat(merkez.X + dx, merkez.Z + dz);
                    if (harita.OyunAlaninda(k)) alan.Add(k);
                }
            return alan;
        }

        // ---------- Çekme ----------

        // Rakip Muhafız'a doğru (8 yön) bitişiğe kadar çekilir. Tam Blok ya da oyun alanı dışı yolu keserse çekilmez.
        // Çukurların üstünden atlar; varış karesi çukursa Muhafız'ın karesine iner. Yoldaki kenar duvarları ve
        // fiziksel duvarlar (Kalkan Duvarı) yıkılır, rakip bir kez ek hasar alır.
        private void Cek(int tick, int i, int[] stunlar)
        {
            OyuncuDurumu ben = oyuncular[i];
            int r = 1 - i;
            OyuncuDurumu rakip = oyuncular[r];
            Koordinat m = ben.Konum, eski = rakip.Konum;
            if (Koordinat.Chebyshev(m, eski) <= 1) return;

            var yol = new List<Koordinat>();
            Koordinat p = eski;
            while (Koordinat.Chebyshev(p, m) > 1)
            {
                p = new Koordinat(p.X + Math.Sign(m.X - p.X), p.Z + Math.Sign(m.Z - p.Z));
                if (!Harita.OyunAlaninda(p) || Harita.KareTipiAl(p) == KareTipi.TamBlok) return;
                yol.Add(p);
            }
            Koordinat varis = yol[yol.Count - 1];
            if (!Harita.YurunebilirMi(varis)) { varis = m; yol.Add(m); }

            var yikilan = new List<Koordinat>();
            Koordinat onceki = eski;
            foreach (Koordinat k in yol)
            {
                DuvarlariYik(onceki, k, yikilan);
                onceki = k;
            }
            for (int a = alanlar.Count - 1; a >= 0; a--)
            {
                AlanEtkisi alan = alanlar[a];
                if (!alan.Fiziksel) continue;
                bool carpti = false;
                foreach (Koordinat k in yol) if (alan.Kareler.Contains(k)) carpti = true;
                if (!carpti) continue;
                yikilan.AddRange(alan.Kareler);
                alanlar.RemoveAt(a);
            }

            rakip.Konum = varis;
            Olay(tick, OlayTipi.Cekildi, r + 1, i + 1, 0, varis, kareler: new List<Koordinat> { eski });
            if (yikilan.Count == 0) return;
            Olay(tick, OlayTipi.EngelYikildi, r + 1, i + 1, 0, varis, kareler: yikilan);
            DarbeUygula(tick, new Darbe { Kaynak = i, Hedef = r, Miktar = Ayarlar.cekmeEngelHasari, Kare = varis, Pasif = true }, stunlar);
        }

        // a'dan b'ye (yan ya da çapraz komşu) geçerken aradaki kenar duvarlarını yıkar
        private void DuvarlariYik(Koordinat a, Koordinat b, List<Koordinat> yikilan)
        {
            if (Koordinat.Manhattan(a, b) == 1)
            {
                if (Harita.ArasindakiDuvariYik(a, b)) { yikilan.Add(a); yikilan.Add(b); }
                return;
            }
            if (Koordinat.Manhattan(a, b) != 2 || a.X == b.X || a.Z == b.Z) return;
            // Çapraz: iki köşe yolundan biri açıksa duvar yok; ikisi de kapalıysa ilk açık köşeden geçip yıkar
            var c1 = new Koordinat(b.X, a.Z);
            var c2 = new Koordinat(a.X, b.Z);
            bool kapali1 = Harita.ArasindaDuvarVar(a, c1) || Harita.ArasindaDuvarVar(c1, b);
            bool kapali2 = Harita.ArasindaDuvarVar(a, c2) || Harita.ArasindaDuvarVar(c2, b);
            if (!kapali1 || !kapali2) return;
            Koordinat c = Harita.OyunAlaninda(c1) && Harita.KareTipiAl(c1) != KareTipi.TamBlok ? c1 : c2;
            bool y1 = Harita.ArasindakiDuvariYik(a, c);
            bool y2 = Harita.ArasindakiDuvariYik(c, b);
            if (y1 || y2) { yikilan.Add(a); yikilan.Add(c); yikilan.Add(b); }
        }

        // ---------- Pasif: Tehdit Alanı ----------

        // Aksiyon sonunda Muhafız'ın bitişiğinde (ya da karesinde) duran rakip hasar alır
        private void TehditAlani(int tick, List<Darbe> darbeler)
        {
            for (int i = 0; i < OyuncuSayisi; i++)
            {
                if (!MuhafizMi(i) || oyuncular[i].Oldu || Ayarlar.tehditHasari <= 0) continue; // 0 = pasif kapalı (simülasyon deneyleri)
                int r = 1 - i;
                OyuncuDurumu rakip = oyuncular[r];
                if (Koordinat.Chebyshev(oyuncular[i].Konum, rakip.Konum) > 1) continue;
                Olay(tick, OlayTipi.TehditAlani, r + 1, i + 1, Ayarlar.tehditHasari, rakip.Konum);
                darbeler.Add(new Darbe { Kaynak = i, Hedef = r, Miktar = Ayarlar.tehditHasari, Kare = rakip.Konum, Pasif = true });
            }
        }

        // ---------- Aktif: Sıçrayış ----------

        // İniş (hareket aşamasında yapıldı) sonrası vuruş: balta 3x3, kalkan 5x5; isabette stun
        private void SicrayisVur(int tick, int i, Hamle h, List<Darbe> darbeler)
        {
            OyuncuDurumu ben = oyuncular[i];
            bool balta = h.Secenek == 0 && ben.BaltaElde;
            if (h.Secenek == 0 && !ben.BaltaElde) Olay(tick, OlayTipi.BaltaYok, i + 1, i + 1, 0, ben.Konum);
            List<Koordinat> alan = Yetenekler.SicrayisAlani(Harita, ben.Konum, balta);
            int r = 1 - i;
            OyuncuDurumu rakip = oyuncular[r];
            bool degdi = alan.Contains(rakip.Konum);
            Olay(tick, OlayTipi.Sicradi, degdi ? r + 1 : 0, i + 1, balta ? 1 : 2, ben.Konum, kareler: alan, hamle: h);
            if (!degdi) return;
            int miktar = balta ? Ayarlar.sicrayisBaltaHasari : Ayarlar.sicrayisKalkanHasari;
            darbeler.Add(new Darbe { Kaynak = i, Hedef = r, Miktar = miktar, Stun = true, Kare = rakip.Konum });
        }

        // ---------- Aksiyon sonu ----------

        // Yerdeki baltalar döner (Girdap ve Gecikmeli Yıldırım'dan önce)
        private void AksiyonSonuBaltalar(int tick, int[] stunlar)
        {
            var darbeler = new List<Darbe>();
            for (int i = 0; i < OyuncuSayisi; i++) BaltaDondur(tick, i, darbeler);
            foreach (Darbe d in darbeler) DarbeUygula(tick, d, stunlar);
        }

        private void MuhafizSifirla()
        {
            foreach (OyuncuDurumu o in oyuncular)
            {
                o.BaltaElde = true;
                o.BaltaKarti = null;
                o.MisillemeHasari = 0;
                o.ZirhAzaltma = 0;
                o.Sarsilmaz = false;
            }
            for (int i = 0; i < OyuncuSayisi; i++)
            {
                sonHamle[i] = null;
                sonTickSersem[i] = false;
                cekilecek[i] = 0;
            }
        }
    }
}
