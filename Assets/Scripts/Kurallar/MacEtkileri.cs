using System;
using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    // Kart etkilerinin çözümlenmesi (GDD 3.2, 3.6-3.12).
    // Bir tick içindeki sıra:
    //   hareketler (Mac.cs) → buff/kalkan kartları → alan/tuzak/gecikmeli kurulumu → anlık saldırılar →
    //   kalıntı patlaması/yeni kalıntılar → alan hasarları → tuzaklar → hasarların uygulanması → stun → maç sonu kontrolü
    // Oyuncu kendi kurduğu alanlardan ve etkilerden hasar almaz.
    public partial class Mac
    {
        // Son oynatılan tick'in (ya da aksiyon sonunun) etki olayları
        public List<EtkiOlayi> SonEtkiler { get; private set; } = new List<EtkiOlayi>();

        private readonly List<AlanEtkisi> alanlar = new List<AlanEtkisi>();
        public IReadOnlyList<AlanEtkisi> Alanlar => alanlar;

        private readonly List<Tuzak> tuzaklar = new List<Tuzak>();
        public IReadOnlyList<Tuzak> Tuzaklar => tuzaklar;

        private readonly List<Girdap> girdaplar = new List<Girdap>();
        public IReadOnlyList<Girdap> Girdaplar => girdaplar;

        // Bu tick'te konumu değişen oyuncular (Taktiksel Pelerin). Aksiyon sonunda hepsi false.
        private readonly bool[] konumDegisti = new bool[OyuncuSayisi];

        private readonly List<Hamle> gecikmeliler = new List<Hamle>();
        public IReadOnlyList<Hamle> BekleyenGecikmeliler => gecikmeliler;

        // Uygulanmayı bekleyen tek bir hasar
        private class Darbe
        {
            public int Kaynak;          // oyuncu indeksi (0/1)
            public int Hedef;           // oyuncu indeksi
            public int Miktar;
            public CardData Kart;
            public bool Stun;
            public bool Atis;           // Nişancı silah atışı (İzli bonusu buna eklenir)
            public bool Yansima;        // Yansıtıcı'dan dönen hasar: tekrar yansıtılmaz
            public Koordinat Kare;
            public bool Pasif;          // Tehdit Alanı / çekme ek hasarı: yansıtılmaz, Misilleme'yi tetiklemez
            public bool Cekme;          // Döne Döne Vurma: işlerse rakip çekilir
        }

        private void Olay(int tick, OlayTipi tip, int etkilenen, int kaynak, int miktar, Koordinat kare, CardData kart = null,
            List<Koordinat> kareler = null, HasarSonucu sonuc = null, Hamle hamle = null, List<Nokta> noktalar = null)
        {
            SonEtkiler.Add(new EtkiOlayi
            {
                Tick = tick, Tip = tip, OyuncuNo = etkilenen, KaynakNo = kaynak, Miktar = miktar, Kare = kare,
                Kart = kart, Kareler = kareler, Sonuc = sonuc, Hamle = hamle, Noktalar = noktalar
            });
        }

        private void EtkileriCoz(int tick, Hamle[] hamle, Koordinat[] onceki, bool[] yurudu)
        {
            var darbeler = new List<Darbe>();
            for (int i = 0; i < OyuncuSayisi; i++) konumDegisti[i] = oyuncular[i].Konum != onceki[i];
            for (int i = 0; i < OyuncuSayisi; i++) cekilecek[i] = 0;
            BaltaAlmaKontrol(tick);

            // Aktif yetenekler kendi tick'inde devreye girer
            for (int i = 0; i < OyuncuSayisi; i++)
                if (hamle[i] != null && hamle[i].Tip == HamleTipi.Yetenek)
                {
                    YetenekUygula(tick, i, hamle[i]);
                    if (hamle[i].Yetenek == AktifYetenek.Sicrayis) SicrayisVur(tick, i, hamle[i], darbeler);
                }

            // Görsel: bu tick'te hangi kart oynandı
            for (int i = 0; i < OyuncuSayisi; i++)
                if (hamle[i] != null && hamle[i].Tip == HamleTipi.Kart && hamle[i].Kart != null)
                    Olay(tick, OlayTipi.KartOynandi, i + 1, i + 1, 0, hamle[i].Hedef, hamle[i].Kart, hamle: hamle[i]);

            // a) Buff ve kalkanlar kendi tick'inde devreye girer (aynı tick'in hasarına da sayılır)
            for (int i = 0; i < OyuncuSayisi; i++)
                if (hamle[i] != null && hamle[i].Tip == HamleTipi.Kart) BuffUygula(tick, i, hamle[i]);

            // b) Alan, tuzak ve gecikmeli büyü kurulumu
            for (int i = 0; i < OyuncuSayisi; i++)
            {
                Hamle h = hamle[i];
                if (h == null || h.Tip != HamleTipi.Kart || h.Kart == null) continue;
                Kur(tick, i, h);
            }

            // b2) Muhafız: Balta Çağır
            MuhafizKartlari(tick, hamle, darbeler);

            // c) Anlık saldırılar (kalıntılar bu tick'in patlamasından önceki haliyle)
            bool patlama = false;
            var yeniKalintilar = new List<Koordinat>();
            for (int i = 0; i < OyuncuSayisi; i++)
            {
                Hamle h = hamle[i];
                if (h == null || h.Tip != HamleTipi.Kart || h.Kart == null) continue;
                SaldiriTopla(tick, i, h, darbeler);
                if (h.Kart.alanSekli == AlanSekli.KalintiPatlamasi) patlama = true;
                Koordinat? merkez = HedefKurallari.KalintiMerkezi(Harita, h.Kart, h.Baslangic, h.Hedef);
                if (merkez.HasValue) yeniKalintilar.Add(merkez.Value);
            }
            if (patlama && kalintilar.Count > 0)
            {
                Olay(tick, OlayTipi.KalintiPatladi, 0, 0, kalintilar.Count, default, kareler: new List<Koordinat>(kalintilar));
                kalintilar.Clear();
            }
            foreach (Koordinat k in yeniKalintilar) KalintiEkle(k);

            // d) Alan hasarları: tick içinde alanda bulunan ya da içinden geçen rakip
            foreach (AlanEtkisi alan in alanlar)
            {
                int r = alan.SahipNo == 1 ? 1 : 0;
                OyuncuDurumu rakip = oyuncular[r];
                bool temas = alan.Kareler.Contains(rakip.Konum) ||
                             (yurudu[r] && alan.KurulduguTick < tick && alan.Kareler.Contains(onceki[r]));
                if (temas && (alan.TickHasari > 0 || alan.Stun))
                {
                    bool stun = alan.Stun && (!Ayarlar.alanStunuHerGiriste || !alan.OncekiTemas[r]);
                    darbeler.Add(new Darbe
                    {
                        Kaynak = alan.SahipNo - 1, Hedef = r, Miktar = alan.TickHasari, Kart = alan.Kart,
                        Stun = stun, Kare = rakip.Konum
                    });
                }
                alan.OncekiTemas[r] = temas;
            }

            // e) Tuzaklar: rakip tuzağın karesinde tick bitirirse tetiklenir ve silinir
            for (int t = tuzaklar.Count - 1; t >= 0; t--)
            {
                Tuzak tuzak = tuzaklar[t];
                int r = tuzak.SahipNo == 1 ? 1 : 0;
                if (oyuncular[r].Konum != tuzak.Kare) continue;
                Olay(tick, OlayTipi.TuzakTetiklendi, r + 1, tuzak.SahipNo, tuzak.Kart.hasar, tuzak.Kare, tuzak.Kart);
                darbeler.Add(new Darbe
                {
                    Kaynak = tuzak.SahipNo - 1, Hedef = r, Miktar = tuzak.Kart.hasar, Kart = tuzak.Kart,
                    Stun = tuzak.Kart.stunVerir, Kare = tuzak.Kare
                });
                tuzaklar.RemoveAt(t);
            }

            // e2) Kozmik Girdap: tick sonunda alanda olan ya da içinden geçen rakip işaretlenir.
            //     Pelerin'li rakip konum değiştirdiği tick'te yakalanmaz.
            foreach (Girdap g in girdaplar)
            {
                if (g.Isaretli) continue;
                int r = g.SahipNo == 1 ? 1 : 0;
                OyuncuDurumu rakip = oyuncular[r];
                bool temas = g.Kareler.Contains(rakip.Konum) ||
                             (yurudu[r] && g.KurulduguTick < tick && g.Kareler.Contains(onceki[r]));
                if (!temas) continue;
                if (PelerinKoruyor(r))
                {
                    Olay(tick, OlayTipi.PelerinEngelledi, r + 1, g.SahipNo, 0, rakip.Konum);
                    continue;
                }
                g.Isaretli = true;
                Olay(tick, OlayTipi.GirdapIsaretledi, r + 1, g.SahipNo, 0, rakip.Konum, kareler: new List<Koordinat>(g.Kareler));
            }

            // f) Hasarlar
            var stunlar = new int[OyuncuSayisi];
            foreach (Darbe d in darbeler) DarbeUygula(tick, d, stunlar);

            // f2) Döne Döne Vurma isabet ettiyse rakip çekilir
            for (int r = 0; r < OyuncuSayisi; r++)
                if (cekilecek[r] > 0 && !Bitti && !oyuncular[r].Oldu) Cek(tick, cekilecek[r] - 1, stunlar);

            // g) Stun: zaman çizelgesi kayar
            for (int i = 0; i < OyuncuSayisi; i++)
                for (int s = 0; s < stunlar[i]; s++) StunUygula(tick, i);

            OlumKontrol(tick);
        }

        // ---------- Aktif yetenek ----------

        private void YetenekUygula(int tick, int i, Hamle h)
        {
            OyuncuDurumu o = oyuncular[i];
            o.YetenekBeklemesi = Ayarlar.yetenekBeklemesi + 1; // sonraki tur başlarında azalır
            List<Koordinat> kareler = null;
            switch (h.Yetenek)
            {
                case AktifYetenek.TaktikselPelerin:
                    o.PelerinAktif = true;
                    break;
                case AktifYetenek.Sicrayis:
                    break; // vuruş, olay kaydından sonra SicrayisVur ile
                case AktifYetenek.KozmikGirdap:
                    kareler = Yetenekler.GirdapAlani(h.Hedef);
                    girdaplar.Add(new Girdap
                    {
                        SahipNo = i + 1, Merkez = h.Hedef, Kareler = new HashSet<Koordinat>(kareler), KurulduguTick = tick
                    });
                    break;
            }
            Olay(tick, OlayTipi.YetenekKullanildi, i + 1, i + 1, 0, h.Hedef, kareler: kareler, hamle: h);
        }

        // Pelerin açık ve oyuncu bu tick'te konum değiştirdi
        private bool PelerinKoruyor(int i) => oyuncular[i].PelerinAktif && konumDegisti[i];

        // ---------- a) Buff ----------

        private void BuffUygula(int tick, int i, Hamle h)
        {
            CardData kart = h.Kart;
            if (kart == null) return;
            OyuncuDurumu o = oyuncular[i];
            bool oldu = true;
            switch (kart.ozelEtki)
            {
                case OzelEtki.YansiticiKalkan: o.YansiticiAktif = true; break;
                case OzelEtki.ManaKalkani: o.ManaKalkaniAktif = true; break;
                case OzelEtki.DeliciMuhimmat: o.DeliciHak += Ayarlar.deliciAtisSayisi; break;
                case OzelEtki.Misilleme: o.MisillemeHasari = kart.bonusHasar; break;
                case OzelEtki.ZincirZirh: o.ZirhAzaltma = kart.bonusHasar; break;
                case OzelEtki.Sarsilmaz: o.Sarsilmaz = true; break;
                case OzelEtki.Soluklan:
                    Olay(tick, OlayTipi.Iyilesti, i + 1, i + 1, o.Iyiles(kart.bonusHasar), o.Konum, kart, hamle: h);
                    return;
                default: oldu = false; break;
            }
            if (kart.kalkan > 0)
            {
                o.KalkanEkle(kart.kalkan, Ayarlar);
                oldu = true;
            }
            if (oldu) Olay(tick, OlayTipi.Buff, i + 1, i + 1, kart.kalkan, o.Konum, kart, hamle: h);
        }

        // ---------- b) Kurulum ----------

        // Koni gibi yön kartlarında hedef, oyuncunun o anki konumuna göre yeniden kurulur
        private Koordinat GercekHedef(Hamle h, Koordinat konum)
        {
            if (h.Kart.hedefTipi == HedefTipi.Yon)
                return new Koordinat(konum.X + (h.Hedef.X - h.Baslangic.X), konum.Z + (h.Hedef.Z - h.Baslangic.Z));
            return h.Hedef;
        }

        private void Kur(int tick, int i, Hamle h)
        {
            CardData kart = h.Kart;
            Koordinat konum = oyuncular[i].Konum;
            switch (kart.etkiZamani)
            {
                case EtkiZamani.AksiyonBoyu:
                    {
                        var kareler = HedefKurallari.EtkiAlani(Harita, kart, konum, GercekHedef(h, konum), h.Yonelim);
                        alanlar.Add(new AlanEtkisi
                        {
                            SahipNo = i + 1, Kart = kart, Kareler = new HashSet<Koordinat>(kareler), KurulduguTick = tick,
                            TickHasari = kart.tickHasari > 0 ? kart.tickHasari : kart.hasar,
                            Stun = kart.stunVerir, AtislariEngeller = kart.atislariEngeller,
                            Fiziksel = kart.ozelEtki == OzelEtki.KalkanDuvari
                        });
                        Olay(tick, OlayTipi.AlanKuruldu, 0, i + 1, 0, h.Hedef, kart, kareler, hamle: h);
                        break;
                    }
                case EtkiZamani.Tuzak:
                    tuzaklar.Add(new Tuzak { SahipNo = i + 1, Kart = kart, Kare = h.Hedef });
                    Olay(tick, OlayTipi.TuzakKuruldu, 0, i + 1, 0, h.Hedef, kart, hamle: h);
                    break;
                case EtkiZamani.AksiyonSonu:
                    gecikmeliler.Add(h);
                    Olay(tick, OlayTipi.Isaretlendi, 0, i + 1, 0, h.Hedef, kart, hamle: h);
                    break;
            }
        }

        // ---------- c) Anlık saldırılar ----------

        private static bool AtisMi(CardData kart) =>
            kart != null && (kart.alanSekli == AlanSekli.MermiCizgisi || kart.alanSekli == AlanSekli.SekenLazer);

        // Mermi/lazer için engel: harita dışı, Tam Blok, kenar duvarı ve atışları engelleyen alanlar (Ateş Duvarı).
        // Delici mermi Tam Blok ve harita sınırı dışındaki her şeyden geçer.
        private Func<Koordinat, Koordinat, bool> AtisEngeli(bool delici)
        {
            var harita = HedefKurallari.HaritaAtisEngeli(Harita, delici);
            return (nereden, nereye) =>
            {
                if (harita(nereden, nereye)) return true;
                if (delici) return false;
                foreach (AlanEtkisi a in alanlar)
                    if (a.AtislariEngeller && a.Kareler.Contains(nereye)) return true;
                return false;
            };
        }

        private void SaldiriTopla(int tick, int i, Hamle h, List<Darbe> darbeler)
        {
            CardData kart = h.Kart;
            if (kart.etkiZamani != EtkiZamani.Anlik) return;
            OyuncuDurumu ben = oyuncular[i];
            int r = 1 - i;
            OyuncuDurumu rakip = oyuncular[r];
            Koordinat konum = ben.Konum;

            if (kart.ozelEtki == OzelEtki.DoneDoneVurma)
            {
                DoneDoneTopla(tick, i, h, darbeler);
                return;
            }

            bool baltaAtisi = kart.ozelEtki == OzelEtki.BaltaFirlatma;
            if (baltaAtisi && !ben.BaltaElde)
            {
                Olay(tick, OlayTipi.BaltaYok, i + 1, i + 1, 0, konum, kart, hamle: h);
                return;
            }

            if (AtisMi(kart))
            {
                bool delici = ben.DeliciHak > 0;
                if (delici) ben.DeliciHak--;
                var engel = AtisEngeli(delici);

                AtisYolu iz = HedefKurallari.AtisIzi(Harita, kart, konum, h.Hedef, engel);

                // Mermi çarptığı ilk rakipte durur (delici mermi delip geçer, ama vuracak başka rakip yok)
                int vurus = iz.Kareler.IndexOf(rakip.Konum);
                if (vurus >= 0 && !delici) iz.KaredeBitir(vurus);
                if (baltaAtisi) BaltaDussun(tick, i, kart, iz, konum);
                Olay(tick, OlayTipi.Atis, r + 1, i + 1, vurus >= 0 ? 1 : 0, h.Hedef, kart, new List<Koordinat>(iz.Kareler), hamle: h,
                    noktalar: new List<Nokta>(iz.Noktalar));
                if (vurus < 0)
                {
                    Olay(tick, OlayTipi.Iskaladi, r + 1, i + 1, 0, h.Hedef, kart, hamle: h);
                    return;
                }

                int miktar = kart.hasar;
                if (kart.sinifKisitlamasi == CardData.KarakterSinifi.KeskinNisanci)
                    miktar += Ayarlar.MesafeBonusu(Koordinat.Chebyshev(konum, rakip.Konum));
                if (kart.ozelEtki == OzelEtki.KuyrukAtisi && KuyrugunSonuMu(i, h)) miktar += kart.bonusHasar;
                darbeler.Add(new Darbe { Kaynak = i, Hedef = r, Miktar = miktar, Kart = kart, Atis = true, Stun = kart.stunVerir, Kare = rakip.Konum });
                return;
            }

            if (kart.alanSekli == AlanSekli.Hareket || kart.alanSekli == AlanSekli.Yok) return;

            List<Koordinat> alan = HedefKurallari.EtkiAlani(Harita, kart, konum, GercekHedef(h, konum), h.Yonelim, kalintilar);
            bool degdi = alan.Contains(rakip.Konum);
            if (alan.Count > 0 && (kart.hasar > 0 || kart.apSiler > 0 || kart.apCalar > 0 || kart.ozelEtki == OzelEtki.IsaretFisegi))
                Olay(tick, OlayTipi.AlanVurdu, degdi ? r + 1 : 0, i + 1, degdi ? 1 : 0, GercekHedef(h, konum), kart, alan, hamle: h);
            if (!degdi)
            {
                if (kart.hasar > 0 || kart.ozelEtki == OzelEtki.IsaretFisegi)
                    Olay(tick, OlayTipi.Iskaladi, r + 1, i + 1, 0, h.Hedef, kart, alan, hamle: h);
                return;
            }

            if (kart.ozelEtki == OzelEtki.IsaretFisegi)
            {
                rakip.FisekIsaretli = true;
                Olay(tick, OlayTipi.FisekIsaretledi, r + 1, i + 1, 0, rakip.Konum, kart, hamle: h);
            }
            if (kart.hasar > 0 || kart.apSiler > 0 || kart.apCalar > 0)
                darbeler.Add(new Darbe { Kaynak = i, Hedef = r, Miktar = kart.hasar, Kart = kart, Stun = kart.stunVerir, Kare = rakip.Konum });
        }

        // Kuyruk Atışı: hazırlıkta kuyruğun en son hamlesi olarak planlandı mı
        private bool KuyrugunSonuMu(int i, Hamle h)
        {
            var plan = kuyruklar[i].Hamleler;
            return plan.Count > 0 && plan[plan.Count - 1] == h;
        }

        // ---------- f) Hasar ----------

        private void DarbeUygula(int tick, Darbe d, int[] stunlar)
        {
            OyuncuDurumu hedef = oyuncular[d.Hedef];
            OyuncuDurumu kaynak = oyuncular[d.Kaynak];
            if (PelerinKoruyor(d.Hedef))
            {
                // Saldırı hiç değmemiş sayılır: kalkan/yansıtıcı harcanmaz, ek etkiler işlemez
                Olay(tick, OlayTipi.PelerinEngelledi, d.Hedef + 1, d.Kaynak + 1, d.Miktar, d.Kare, d.Kart);
                return;
            }
            bool bitisik = Koordinat.Chebyshev(kaynak.Konum, hedef.Konum) <= 1;

            // Kalkan Kıran: hasardan önce rakibin bütün kalkanları kırılır
            if (d.Kart != null && d.Kart.ozelEtki == OzelEtki.KalkanKiran && !d.Yansima &&
                (hedef.Kalkan > 0 || hedef.YansiticiAktif || hedef.ManaKalkaniAktif))
            {
                hedef.KalkanKir();
                hedef.YansiticiAktif = false;
                hedef.ManaKalkaniAktif = false;
                Olay(tick, OlayTipi.KalkanlarKirildi, d.Hedef + 1, d.Kaynak + 1, 0, d.Kare, d.Kart);
            }

            int miktar = d.Miktar;
            // Zincir Zırh: bitişikten gelmeyen hasar azalır
            if (hedef.ZirhAzaltma > 0 && !bitisik) miktar = Math.Max(0, miktar - hedef.ZirhAzaltma);
            if (d.Atis && hedef.IzliBonus > 0)
            {
                miktar += hedef.IzliBonus;
                hedef.IzliBonus = 0;
            }

            HasarSonucu s = HasarKurallari.Uygula(hedef, miktar, Ayarlar, yansitilabilir: !d.Yansima && !d.Pasif);
            HasarAlindi(s);
            if (s.Yansitildi)
            {
                Olay(tick, OlayTipi.Yansitildi, d.Hedef + 1, d.Kaynak + 1, miktar, d.Kare, d.Kart, sonuc: s);
                DarbeUygula(tick, new Darbe
                {
                    Kaynak = d.Hedef, Hedef = d.Kaynak, Miktar = Ayarlar.yansitmaHasari, Kart = d.Kart,
                    Yansima = true, Kare = kaynak.Konum
                }, stunlar);
                return; // Engellenen saldırının ek etkileri (stun, AP, işaret) işlemez
            }

            Olay(tick, OlayTipi.Hasar, d.Hedef + 1, d.Kaynak + 1, s.HpDustu, d.Kare, d.Kart, sonuc: s);

            // Misilleme: bitişikten vurulan Muhafız saldırana bir kez hasar döndürür
            if (hedef.MisillemeHasari > 0 && bitisik && !d.Yansima && !d.Pasif && d.Kaynak != d.Hedef && s.Gelen > 0)
            {
                int geri = hedef.MisillemeHasari;
                hedef.MisillemeHasari = 0;
                Olay(tick, OlayTipi.MisillemeVurdu, d.Kaynak + 1, d.Hedef + 1, geri, kaynak.Konum);
                DarbeUygula(tick, new Darbe { Kaynak = d.Hedef, Hedef = d.Kaynak, Miktar = geri, Yansima = true, Kare = kaynak.Konum }, stunlar);
            }

            if (d.Yansima) return;
            if (d.Cekme) cekilecek[d.Hedef] = d.Kaynak + 1;

            if (d.Stun) stunlar[d.Hedef]++;
            if (s.KalkanKirildi) stunlar[d.Hedef]++;

            CardData kart = d.Kart;
            if (kart == null) return;
            if (kart.apSiler > 0)
            {
                int silinen = hedef.ApSil(kart.apSiler);
                Olay(tick, OlayTipi.ApSilindi, d.Hedef + 1, d.Kaynak + 1, silinen, d.Kare, kart);
            }
            if (kart.apCalar > 0)
            {
                int calinan = hedef.SonrakiTurApCal(kart.apCalar);
                kaynak.SonrakiTuraApEkle(calinan);
                Olay(tick, OlayTipi.ApCalindi, d.Hedef + 1, d.Kaynak + 1, calinan, d.Kare, kart);
            }
            if (kart.ozelEtki == OzelEtki.IzliMermi)
            {
                hedef.IzliBonus = kart.bonusHasar;
                Olay(tick, OlayTipi.IzliIsaret, d.Hedef + 1, d.Kaynak + 1, kart.bonusHasar, d.Kare, kart);
            }
            if (kart.ozelEtki == OzelEtki.KorEdiciAtis)
            {
                hedef.KorEdildi = true;
                Olay(tick, OlayTipi.KorEdildi, d.Hedef + 1, d.Kaynak + 1, 0, d.Kare, kart);
            }
        }

        // ---------- g) Stun (GDD 3.9) ----------

        // Sonraki tick'e sersemleme girer, kalan hamleler 1 kayar; oyuncunun planladığı tick sayısını aşan
        // son hamle silinir. Silinen kartsa AP'sinin yarısı (aşağı yuvarlanır) sonraki tur başında iade edilir.
        // (Kart zaten oynanmış sayılır ve aksiyon sonunda ıskartaya gider.)
        private void StunUygula(int tick, int i)
        {
            OyuncuDurumu o = oyuncular[i];
            if (o.Sarsilmaz) return; // Sarsılmaz: stun işlemez
            Olay(tick, OlayTipi.Stun, i + 1, 0, 1, o.Konum);
            SonHamleStunu(tick, i);
            var z = zaman[i];
            int yer = tick + 1;
            if (yer >= planSayisi[i]) return; // kuyruğu bitmiş: kayacak hamle yok
            z.Insert(yer, null);
            while (z.Count > planSayisi[i])
            {
                Hamle silinen = z[z.Count - 1];
                z.RemoveAt(z.Count - 1);
                if (silinen == null) continue;
                int iade = silinen.Tip == HamleTipi.Kart ? silinen.ApBedeli / 2 : 0;
                o.SonrakiTuraApEkle(iade);
                Olay(tick, OlayTipi.KuyruktanSilindi, i + 1, 0, iade, silinen.Hedef, silinen.Kart, hamle: silinen);
            }
        }

        // ---------- Maç sonu ----------

        private void OlumKontrol(int tick)
        {
            if (Bitti) return;
            bool o1 = oyuncular[0].Oldu, o2 = oyuncular[1].Oldu;
            if (!o1 && !o2) return;
            Bitti = true;
            Kazanan = o1 && o2 ? 0 : (o1 ? 2 : 1);
            Olay(tick, OlayTipi.MacBitti, Kazanan, 0, 0, default);
        }

        // ---------- Aksiyon sonu ----------

        // Son tick'ten sonra çağrılır: Gecikmeli Yıldırım patlar, aksiyon boyu etkiler silinir.
        public List<EtkiOlayi> AksiyonSonu()
        {
            SonEtkiler = new List<EtkiOlayi>();
            int tick = ToplamTick;

            for (int i = 0; i < OyuncuSayisi; i++) konumDegisti[i] = false;

            if (!Bitti)
            {
                // Muhafız: yerdeki baltalar döner (yolundaki rakip hasar alır)
                AksiyonSonuBaltalar(tick, new int[OyuncuSayisi]);
                OlumKontrol(tick);
            }

            if (!Bitti)
            {
                // Muhafız pasifi: aksiyon bittiğinde yanındaki rakip hasar alır (tick sayısından bağımsız, boş turda da)
                var tehdit = new List<Darbe>();
                TehditAlani(tick, tehdit);
                var stunlar = new int[OyuncuSayisi];
                foreach (Darbe d in tehdit) DarbeUygula(tick, d, stunlar);
                OlumKontrol(tick);
            }

            if (!Bitti)
            {
                // Kozmik Girdap: işaretli rakip merkeze ışınlanır (Gecikmeli Yıldırım'dan önce)
                foreach (Girdap g in girdaplar)
                {
                    if (!g.Isaretli) continue;
                    OyuncuDurumu rakip = oyuncular[g.SahipNo == 1 ? 1 : 0];
                    if (!Harita.YurunebilirMi(g.Merkez)) continue;
                    Koordinat eski = rakip.Konum;
                    rakip.Konum = g.Merkez;
                    Olay(tick, OlayTipi.GirdapIsinladi, rakip.OyuncuNo, g.SahipNo, 0, g.Merkez, kareler: new List<Koordinat> { eski });
                }

                var stunlar = new int[OyuncuSayisi]; // aksiyon bitti: stun kaydıracak hamle yok
                foreach (Hamle g in gecikmeliler)
                {
                    int i = g.OyuncuNo - 1, r = 1 - i;
                    Koordinat rakipKonum = oyuncular[r].Konum;
                    bool degdi = rakipKonum == g.Hedef;
                    Olay(tick, OlayTipi.AlanVurdu, degdi ? r + 1 : 0, i + 1, degdi ? 1 : 0, g.Hedef, g.Kart,
                        new List<Koordinat> { g.Hedef }, hamle: g);
                    if (degdi)
                        DarbeUygula(tick, new Darbe { Kaynak = i, Hedef = r, Miktar = g.Kart.hasar, Kart = g.Kart, Stun = g.Kart.stunVerir, Kare = g.Hedef }, stunlar);
                    else
                        Olay(tick, OlayTipi.Iskaladi, r + 1, i + 1, 0, g.Hedef, g.Kart, hamle: g);
                }
                OlumKontrol(tick);
            }

            // Harita daralması: aksiyonun en sonunda halka kopar, üstünde kalan düşer
            DaralmaAksiyonSonu(tick);

            gecikmeliler.Clear();
            alanlar.Clear();
            girdaplar.Clear();
            MuhafizSifirla();
            foreach (OyuncuDurumu o in oyuncular)
            {
                o.PelerinAktif = false;
                o.YansiticiAktif = false;
                o.ManaKalkaniAktif = false;
                o.IzliBonus = 0;
            }
            return SonEtkiler;
        }
    }
}
