using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Forecasters.Kurallar
{
    // Kart tablosunun (CSV) bir satırı
    public class KartSatiri
    {
        public int SatirNo;
        public string Ad = "";
        public string Aciklama = "";
        public string HasarEtki = "";
        public string Gorsel = "";
        public CardData.KartKategorisi Kategori;
        public CardData.KarakterSinifi Karakter;
        public int Ap;
        public int Hasar;
        public int Kalkan;
        public int Menzil;
        public int ApSiler;
        public int ApCalar;
        public HedefTipi HedefTipi = HedefTipi.Kare;
        public AlanSekli AlanSekli = AlanSekli.TekKare;
        public HareketEtkisi HareketEtkisi = HareketEtkisi.Yok;
        public bool YonelimSecilir;
        public bool KalintiBirakir;
        public EtkiZamani EtkiZamani = EtkiZamani.Anlik;
        public int TickHasari;
        public bool Stun;
        public bool AtislariEngeller;
        public OzelEtki OzelEtki = OzelEtki.Yok;
        public int BonusHasar;

        // Görsel dosya adı (uzantısız); boşsa kart adı
        public string GorselAdi => string.IsNullOrWhiteSpace(Gorsel) ? Ad : Gorsel.Trim();

        // Tablodaki bilgileri kart verisine yazar (tabloda olmayan alanlara dokunmaz)
        public void Uygula(CardData kart)
        {
            kart.kartAdi = Ad;
            kart.aciklama = Aciklama;
            kart.kategori = Kategori;
            kart.sinifKisitlamasi = Karakter;
            kart.apBedeli = Ap;
            kart.hasar = Hasar;
            kart.kalkan = Kalkan;
            kart.menzil = Menzil;
            kart.apSiler = ApSiler;
            kart.apCalar = ApCalar;
            kart.hedefTipi = HedefTipi;
            kart.alanSekli = AlanSekli;
            kart.hareketEtkisi = HareketEtkisi;
            kart.yonelimSecilir = YonelimSecilir;
            kart.kalintiBirakir = KalintiBirakir;
            kart.etkiZamani = EtkiZamani;
            kart.tickHasari = TickHasari;
            kart.stunVerir = Stun;
            kart.atislariEngeller = AtislariEngeller;
            kart.ozelEtki = OzelEtki;
            kart.bonusHasar = BonusHasar;
            kart.hasarEtkiYazisi = HasarEtki;

            if (HareketEtkisi != HareketEtkisi.Yok && Hasar == 0) kart.kartTipi = CardData.KartTipi.Hareket;
            else if (Hasar > 0) kart.kartTipi = CardData.KartTipi.Saldiri;
            else if (Kalkan > 0 || HedefTipi == HedefTipi.Kendine) kart.kartTipi = CardData.KartTipi.Savunma;
            else kart.kartTipi = CardData.KartTipi.OzelYetenek;
        }
    }

    // Kart tablosunu okur. Sütunlar başlık adıyla bulunur, sıra önemli değil.
    // Ayraç ';' (Türkçe Excel), sekme ya da ',' olabilir. '#' ile başlayan satırlar yok sayılır.
    public static class KartTablosu
    {
        public const string SinifSutunu = "Kart Sınıfı";
        public const string AdSutunu = "Kart Adı";
        public const string KarakterSutunu = "Ait Olduğu Karakter";
        public const string ApSutunu = "AP";
        public const string HasarSutunu = "Hasar/Etki";
        public const string AciklamaSutunu = "Açıklama";
        public const string GorselSutunu = "Görsel";
        public const string HedefSutunu = "Hedef Tipi";
        public const string MenzilSutunu = "Menzil";
        public const string AlanSutunu = "Alan Şekli";
        public const string HareketSutunu = "Hareket Etkisi";
        public const string YonSutunu = "Yön Seçilir";
        public const string KalkanSutunu = "Kalkan";
        public const string ApSilerSutunu = "AP Siler";
        public const string ApCalarSutunu = "AP Çalar";
        public const string KalintiSutunu = "Kalıntı Bırakır";
        public const string ZamanSutunu = "Etki Zamanı";
        public const string TickHasariSutunu = "Tick Hasarı";
        public const string StunSutunu = "Stun";
        public const string EngelSutunu = "Atışları Engeller";
        public const string OzelSutunu = "Özel Etki";
        public const string BonusSutunu = "Bonus Hasar";

        public static readonly string[] Basliklar =
        {
            SinifSutunu, AdSutunu, KarakterSutunu, ApSutunu, HasarSutunu, AciklamaSutunu, GorselSutunu,
            HedefSutunu, MenzilSutunu, AlanSutunu, HareketSutunu, YonSutunu, KalkanSutunu, ApSilerSutunu, ApCalarSutunu,
            KalintiSutunu, ZamanSutunu, TickHasariSutunu, StunSutunu, EngelSutunu, OzelSutunu, BonusSutunu
        };

        private static readonly Dictionary<string, CardData.KartKategorisi> Kategoriler = new Dictionary<string, CardData.KartKategorisi>
        {
            { "standard", CardData.KartKategorisi.StandardCard }, { "standardcard", CardData.KartKategorisi.StandardCard },
            { "special", CardData.KartKategorisi.SpecialCard }, { "specialcard", CardData.KartKategorisi.SpecialCard },
            { "character", CardData.KartKategorisi.CharacterCard }, { "charactercard", CardData.KartKategorisi.CharacterCard },
        };

        private static readonly Dictionary<string, CardData.KarakterSinifi> Karakterler = new Dictionary<string, CardData.KarakterSinifi>
        {
            { "tumu", CardData.KarakterSinifi.Tumu }, { "hepsi", CardData.KarakterSinifi.Tumu },
            { "buyucu", CardData.KarakterSinifi.Buyucu },
            { "keskinnisanci", CardData.KarakterSinifi.KeskinNisanci }, { "nisanci", CardData.KarakterSinifi.KeskinNisanci },
            { "muhafiz", CardData.KarakterSinifi.Muhafiz },
        };

        private static readonly Dictionary<string, HedefTipi> HedefTipleri = new Dictionary<string, HedefTipi>
        {
            { "kare", HedefTipi.Kare }, { "kendine", HedefTipi.Kendine }, { "bitisik", HedefTipi.Bitisik },
            { "capraz", HedefTipi.Capraz }, { "yon", HedefTipi.Yon }, { "kanca", HedefTipi.Kanca },
            { "sicrama", HedefTipi.Sicrama }, { "kalinti", HedefTipi.Kalinti }, { "ikikare", HedefTipi.IkiKare },
        };

        private static readonly Dictionary<string, AlanSekli> Alanlar = new Dictionary<string, AlanSekli>
        {
            { "tekkare", AlanSekli.TekKare }, { "2x2", AlanSekli.Kare2x2 }, { "kare2x2", AlanSekli.Kare2x2 },
            { "koni", AlanSekli.Koni }, { "duvar3x1", AlanSekli.Duvar3x1 }, { "3x1", AlanSekli.Duvar3x1 },
            { "hat", AlanSekli.Hat }, { "sarmasikhatlari", AlanSekli.SarmasikHatlari },
            { "mermicizgisi", AlanSekli.MermiCizgisi }, { "mermi", AlanSekli.MermiCizgisi },
            { "sekenlazer", AlanSekli.SekenLazer }, { "kalintipatlamasi", AlanSekli.KalintiPatlamasi },
            { "hareket", AlanSekli.Hareket }, { "yok", AlanSekli.Yok },
        };

        private static readonly Dictionary<string, HareketEtkisi> Hareketler = new Dictionary<string, HareketEtkisi>
        {
            { "yok", HareketEtkisi.Yok }, { "", HareketEtkisi.Yok },
            { "hedefegider", HareketEtkisi.HedefeGider }, { "geriteper", HareketEtkisi.GeriTeper },
        };

        private static readonly Dictionary<string, EtkiZamani> Zamanlar = new Dictionary<string, EtkiZamani>
        {
            { "anlik", EtkiZamani.Anlik }, { "aksiyonboyu", EtkiZamani.AksiyonBoyu },
            { "aksiyonsonu", EtkiZamani.AksiyonSonu }, { "tuzak", EtkiZamani.Tuzak },
        };

        private static readonly Dictionary<string, OzelEtki> OzelEtkiler = new Dictionary<string, OzelEtki>
        {
            { "yok", OzelEtki.Yok }, { "yansiticikalkan", OzelEtki.YansiticiKalkan },
            { "manakalkani", OzelEtki.ManaKalkani }, { "delicimuhimmat", OzelEtki.DeliciMuhimmat },
            { "izlimermi", OzelEtki.IzliMermi }, { "korediciatis", OzelEtki.KorEdiciAtis },
            { "isaretfisegi", OzelEtki.IsaretFisegi }, { "kuyrukatisi", OzelEtki.KuyrukAtisi },
            { "baltafirlatma", OzelEtki.BaltaFirlatma }, { "baltacagir", OzelEtki.BaltaCagir },
            { "donedonevurma", OzelEtki.DoneDoneVurma }, { "kalkankiran", OzelEtki.KalkanKiran },
            { "misilleme", OzelEtki.Misilleme }, { "zincirzirh", OzelEtki.ZincirZirh },
            { "sarsilmaz", OzelEtki.Sarsilmaz }, { "soluklan", OzelEtki.Soluklan }, { "kalkanduvari", OzelEtki.KalkanDuvari },
        };

        // Büyük/küçük harf, Türkçe karakter, boşluk ve tire farkını yok sayar
        public static string Normal(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder();
            foreach (char c0 in s.Trim())
            {
                char c = c0;
                switch (c)
                {
                    case 'ı': case 'I': case 'İ': c = 'i'; break;
                    case 'ş': case 'Ş': c = 's'; break;
                    case 'ğ': case 'Ğ': c = 'g'; break;
                    case 'ü': case 'Ü': c = 'u'; break;
                    case 'ö': case 'Ö': c = 'o'; break;
                    case 'ç': case 'Ç': c = 'c'; break;
                    case '×': c = 'x'; break;
                }
                if (c == ' ' || c == '-' || c == '_' || c == '.') continue;
                sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        public static List<KartSatiri> Ayristir(string metin, List<string> hatalar)
        {
            var sonuc = new List<KartSatiri>();
            if (string.IsNullOrEmpty(metin)) { hatalar.Add("Tablo boş."); return sonuc; }
            metin = metin.TrimStart('﻿');

            string[] satirlar = metin.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int baslikSatiri = -1;
            for (int i = 0; i < satirlar.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(satirlar[i]) || satirlar[i].TrimStart().StartsWith("#")) continue;
                baslikSatiri = i;
                break;
            }
            if (baslikSatiri < 0) { hatalar.Add("Başlık satırı bulunamadı."); return sonuc; }

            string baslik = satirlar[baslikSatiri];
            char ayrac = baslik.Contains(";") ? ';' : baslik.Contains("\t") ? '\t' : ',';
            List<string> basliklar = Bol(baslik, ayrac);
            var sutun = new Dictionary<string, int>();
            for (int i = 0; i < basliklar.Count; i++) sutun[Normal(basliklar[i])] = i;

            foreach (string gerekli in new[] { SinifSutunu, AdSutunu, KarakterSutunu, ApSutunu })
                if (!sutun.ContainsKey(Normal(gerekli))) hatalar.Add($"Eksik sütun: '{gerekli}'");
            if (hatalar.Count > 0) return sonuc;

            var adlar = new HashSet<string>();
            for (int i = baslikSatiri + 1; i < satirlar.Length; i++)
            {
                string ham = satirlar[i];
                if (string.IsNullOrWhiteSpace(ham) || ham.TrimStart().StartsWith("#")) continue;
                List<string> h = Bol(ham, ayrac);
                int no = i + 1;
                string Al(string ad) => sutun.TryGetValue(Normal(ad), out int j) && j < h.Count ? h[j].Trim() : "";

                var s = new KartSatiri { SatirNo = no, Ad = Al(AdSutunu) };
                if (string.IsNullOrEmpty(s.Ad)) { hatalar.Add($"Satır {no}: kart adı boş"); continue; }
                if (!adlar.Add(Normal(s.Ad))) { hatalar.Add($"Satır {no}: '{s.Ad}' iki kez yazılmış"); continue; }

                s.Aciklama = Al(AciklamaSutunu);
                s.HasarEtki = Al(HasarSutunu);
                s.Gorsel = Al(GorselSutunu);

                bool tamam = true;
                tamam &= Esle(Kategoriler, Al(SinifSutunu), out s.Kategori, no, SinifSutunu, hatalar);
                tamam &= Esle(Karakterler, Al(KarakterSutunu), out s.Karakter, no, KarakterSutunu, hatalar);
                tamam &= Sayi(Al(ApSutunu), out s.Ap, no, ApSutunu, hatalar, zorunlu: true);
                tamam &= Sayi(Al(MenzilSutunu), out s.Menzil, no, MenzilSutunu, hatalar);
                tamam &= Sayi(Al(KalkanSutunu), out s.Kalkan, no, KalkanSutunu, hatalar);
                tamam &= Sayi(Al(ApSilerSutunu), out s.ApSiler, no, ApSilerSutunu, hatalar);
                tamam &= Sayi(Al(ApCalarSutunu), out s.ApCalar, no, ApCalarSutunu, hatalar);

                string hedef = Al(HedefSutunu);
                if (hedef != "") tamam &= Esle(HedefTipleri, hedef, out s.HedefTipi, no, HedefSutunu, hatalar);
                string alan = Al(AlanSutunu);
                if (alan != "") tamam &= Esle(Alanlar, alan, out s.AlanSekli, no, AlanSutunu, hatalar);
                tamam &= Esle(Hareketler, Al(HareketSutunu), out s.HareketEtkisi, no, HareketSutunu, hatalar);
                s.YonelimSecilir = Evet(Al(YonSutunu));
                s.KalintiBirakir = Evet(Al(KalintiSutunu));
                s.Stun = Evet(Al(StunSutunu));
                s.AtislariEngeller = Evet(Al(EngelSutunu));
                tamam &= Sayi(Al(TickHasariSutunu), out s.TickHasari, no, TickHasariSutunu, hatalar);
                tamam &= Sayi(Al(BonusSutunu), out s.BonusHasar, no, BonusSutunu, hatalar);
                string zaman = Al(ZamanSutunu);
                if (zaman != "") tamam &= Esle(Zamanlar, zaman, out s.EtkiZamani, no, ZamanSutunu, hatalar);
                string ozel = Al(OzelSutunu);
                if (ozel != "") tamam &= Esle(OzelEtkiler, ozel, out s.OzelEtki, no, OzelSutunu, hatalar);

                // Hasar: sadece sayıysa (X, "5 kalkan" gibi yazılar 0 sayılır)
                s.Hasar = int.TryParse(s.HasarEtki, NumberStyles.Integer, CultureInfo.InvariantCulture, out int hs) ? hs : 0;

                if (tamam) sonuc.Add(s);
            }
            return sonuc;
        }

        private static bool Evet(string deger)
        {
            string n = Normal(deger);
            return n == "evet" || n == "e" || n == "1" || n == "true";
        }

        private static bool Esle<T>(Dictionary<string, T> sozluk, string deger, out T sonuc, int no, string sutunAdi, List<string> hatalar)
        {
            if (sozluk.TryGetValue(Normal(deger), out sonuc)) return true;
            hatalar.Add($"Satır {no}: '{sutunAdi}' değeri anlaşılamadı: '{deger}'");
            return false;
        }

        private static bool Sayi(string deger, out int sonuc, int no, string sutunAdi, List<string> hatalar, bool zorunlu = false)
        {
            sonuc = 0;
            if (string.IsNullOrWhiteSpace(deger))
            {
                if (!zorunlu) return true;
                hatalar.Add($"Satır {no}: '{sutunAdi}' boş");
                return false;
            }
            if (int.TryParse(deger.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out sonuc) && sonuc >= 0) return true;
            hatalar.Add($"Satır {no}: '{sutunAdi}' sayı olmalı: '{deger}'");
            return false;
        }

        // Tırnak içindeki ayraçları bölmez ("a;b" tek hücre)
        public static List<string> Bol(string satir, char ayrac)
        {
            var hucreler = new List<string>();
            var sb = new StringBuilder();
            bool tirnak = false;
            for (int i = 0; i < satir.Length; i++)
            {
                char c = satir[i];
                if (c == '"')
                {
                    if (tirnak && i + 1 < satir.Length && satir[i + 1] == '"') { sb.Append('"'); i++; }
                    else tirnak = !tirnak;
                }
                else if (c == ayrac && !tirnak)
                {
                    hucreler.Add(sb.ToString());
                    sb.Clear();
                }
                else sb.Append(c);
            }
            hucreler.Add(sb.ToString());
            return hucreler;
        }
    }
}
