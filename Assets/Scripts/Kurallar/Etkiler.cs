using System;
using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    // Kartın etkisi ne zaman ve ne kadar süre işler
    public enum EtkiZamani
    {
        Anlik,        // Kendi tick'inde bir kez (saldırı, buff)
        AksiyonBoyu,  // Kendi tick'inden aksiyon aşaması sonuna kadar duran alan (Baskı Ateşi, Ateş Duvarı, Zehir, Sarmaşık)
        AksiyonSonu,  // Aksiyon aşamasının en sonunda (Gecikmeli Yıldırım)
        Tuzak         // Rakip basana kadar haritada kalır (Şarapnel Kapanı)
    }

    // Karta özgü, tablodaki sayılarla anlatılamayan davranışlar
    public enum OzelEtki
    {
        Yok,
        YansiticiKalkan,  // Kendi tick'inden aksiyon sonuna kadar ilk hasarı engeller, kaynağa sabit hasar yansıtır
        ManaKalkani,      // Kendi tick'inden aksiyon sonuna kadar hasar önce AP'den düşer
        DeliciMuhimmat,   // Sonraki N atış engelleri (Tam Blok hariç) delip geçer; tur aşırı taşınır
        IzliMermi,        // İsabet ederse aynı aksiyonda bu hedefe sonraki atışa +bonus
        KorEdiciAtis,     // İsabet ederse rakip sonraki hazırlıkta elini göremez
        IsaretFisegi,     // Alandaki rakip sonraki hazırlıkta ilk hamlesini belli eder
        KuyrukAtisi,      // Kuyruğun en son hamlesi olarak planlandıysa +bonus

        // Muhafız
        BaltaFirlatma,    // Atış: balta durduğu karede kalır, aksiyon sonunda döner (dönüş yolunda hasar)
        BaltaCagir,       // Yerdeki baltayı hemen çağırır (dönüş yolunda hasar)
        DoneDoneVurma,    // Kuyruğun son hamlesi; aksiyonun son tick'inde 5x5 vurur, rakibi bitişiğe çeker
        KalkanKiran,      // İsabette önce rakibin bütün kalkanlarını kırar
        Misilleme,        // Aksiyon sonuna kadar: bitişikten vurulunca saldırana bonus hasar (bir kez)
        ZincirZirh,       // Aksiyon sonuna kadar: bitişikten gelmeyen hasar -bonus
        Sarsilmaz,        // Aksiyon sonuna kadar stun almaz
        KalkanDuvari,     // Önüne 3x1 atış geçirmeyen fiziksel duvar (Döne Döne çekmesi yıkar)

        // Standard (yeni değerler sona eklenir: kayıtlı kart dosyaları sayıyla tutar)
        Soluklan          // Anında HP iyileştirir (miktar: bonus hasar sütunu), can üst sınırını aşmaz
    }

    // Etki sayıları: testlere göre değişebilir, Oyun Ayarları'ndan düzenlenir
    [Serializable]
    public class EtkiAyarlari
    {
        public int kalkanTavani = 20;
        public int agirKalkanEsigi = 20;
        public int kirilmaEsigi = 10;          // Ağır Kalkan bunun altına düşerse kırılır
        public int normalEmmeYuzdesi = 50;     // Normal kalkanın emdiği pay (aşağı yuvarlanır)
        public int yansitmaHasari = 6;
        public int deliciAtisSayisi = 3;

        // Aktif yetenek: kullanıldığı turdan sonra kaç tur kullanılamaz
        public int yetenekBeklemesi = 2;

        // Muhafız
        public int tehditHasari = 1;            // Pasif Tehdit Alanı: tick sonunda bitişikteki rakibe
        public int baltaYokHasarYuzdesi = 50;   // Balta elde değilken balta vuruşları (yumruk), aşağı yuvarlanır
        public int baltaDonusHasari = 2;        // Balta geri dönerken yolundaki rakibe
        public int doneDoneMenzili = 2;         // Döne Döne Vurma: Chebyshev (2 = 5x5)
        public int cekmeEngelHasari = 1;        // Çekilen rakip engeli yıkarsa ek hasar
        public int sicrayisMenzili = 4;         // Karakterin karesi dahil (4 = en fazla 3 kare)
        public int sicrayisBaltaHasari = 5;     // 3x3
        public int sicrayisKalkanHasari = 2;    // 5x5

        // Harita daralması (GDD 4.2)
        public DaralmaAyarlari daralma = new DaralmaAyarlari();

        // Nişancı mesafe bonusu (Chebyshev): 0-3 +0, 4-6 +1, 7+ +2
        public int mesafeEsigi1 = 4;
        public int mesafeBonusu1 = 1;
        public int mesafeEsigi2 = 7;
        public int mesafeBonusu2 = 2;

        // Sarmaşık gibi stun veren alanlar: true = alana her girişte (ya da kurulduğunda içindeyse) bir kez stun;
        // false = temas edilen her tick stun
        public bool alanStunuHerGiriste = true;

        public int MesafeBonusu(int mesafe)
        {
            if (mesafe >= mesafeEsigi2) return mesafeBonusu2;
            if (mesafe >= mesafeEsigi1) return mesafeBonusu1;
            return 0;
        }
    }

    public class HasarSonucu
    {
        public int Gelen;
        public bool Yansitildi;
        public int KalkanEmdi;
        public int ApDustu;
        public int HpDustu;
        public bool KalkanKirildi;
    }

    // Hasarın savunmalardan geçiş sırası (GDD 3.8, 3.11):
    // Yansıtıcı Kalkan → Katmanlı / Ağır Kalkan → Mana Kalkanı → Can
    public static class HasarKurallari
    {
        public static HasarSonucu Uygula(OyuncuDurumu hedef, int miktar, EtkiAyarlari a, bool yansitilabilir = true)
        {
            var s = new HasarSonucu { Gelen = Math.Max(0, miktar) };
            if (s.Gelen == 0) return s;

            if (yansitilabilir && hedef.YansiticiAktif)
            {
                hedef.YansiticiAktif = false;
                s.Yansitildi = true;
                return s;
            }

            int kalan = s.Gelen;
            if (hedef.Kalkan > 0)
            {
                if (hedef.AgirKalkan)
                {
                    int emilen = Math.Min(hedef.Kalkan, kalan);
                    hedef.KalkanDus(emilen);
                    s.KalkanEmdi = emilen;
                    kalan -= emilen;
                    if (hedef.Kalkan < a.kirilmaEsigi)
                    {
                        // Kırılma: kalkan sıfırlanır, Stun, o darbenin can hasarı engellenir
                        hedef.KalkanKir();
                        s.KalkanKirildi = true;
                        kalan = 0;
                    }
                }
                else
                {
                    int emilen = Math.Min(hedef.Kalkan, kalan * a.normalEmmeYuzdesi / 100);
                    hedef.KalkanDus(emilen);
                    s.KalkanEmdi = emilen;
                    kalan -= emilen;
                }
            }

            if (kalan > 0 && hedef.ManaKalkaniAktif)
            {
                int ap = hedef.ApSil(kalan);
                s.ApDustu = ap;
                kalan -= ap;
            }

            hedef.HpDus(kalan);
            s.HpDustu = kalan;
            return s;
        }
    }

    public enum OlayTipi
    {
        Hasar,            // Miktar = cana geçen; Sonuc ayrıntılı
        Yansitildi,       // Yansıtıcı Kalkan saldırıyı engelledi
        Buff,             // Kalkan/yansıtıcı/mana/delici devreye girdi
        Iyilesti,         // Miktar = kazanılan HP
        AlanKuruldu,
        TuzakKuruldu,
        TuzakTetiklendi,
        Isaretlendi,      // Gecikmeli Yıldırım hedefi işaretlendi
        Atis,             // Mermi/lazer yolu (Kareler)
        Iskaladi,
        Stun,
        KuyruktanSilindi, // Stun yüzünden kuyruğun sonundan düşen hamle
        ApSilindi,
        ApCalindi,
        IzliIsaret,
        KorEdildi,
        FisekIsaretledi,
        KalintiPatladi,
        MacBitti,
        AlanVurdu,        // Anlık alan saldırısının taradığı kareler (Kareler); Miktar 1 = rakibe değdi
        KartOynandi,      // Tick'te oynanan kart (görsel: kart adı)
        YetenekKullanildi,// Hamle.Yetenek; Girdap'ta Kareler = 3x3 alan
        PelerinEngelledi, // Pelerin hareket tick'inde hasarı (ya da Girdap işaretini) engelledi
        GirdapIsaretledi, // Rakip girdaba değdi
        GirdapIsinladi,   // Aksiyon sonu: rakip girdabın merkezine (Kare) ışınlandı; Kareler[0] = eski kare
        HaritaDaraldi,    // Aksiyon başı: halka koptu (Kareler); Miktar = kopan halka sayısı
        Dustu,            // Kopan karede kalan oyuncu düştü

        // Muhafız
        TehditAlani,      // Pasif: tick sonunda bitişikteki rakip (OyuncuNo) hasar aldı (ayrıca Hasar olayı)
        BaltaDustu,       // Fırlatılan balta Kare'de duruyor
        BaltaAlindi,      // Muhafız baltayı yerden aldı (Kare)
        BaltaDondu,       // Balta Kareler yolu boyunca sahibine döndü; Miktar 1 = rakibe değdi
        Cekildi,          // Rakip Kareler[0]'dan Kare'ye çekildi
        EngelYikildi,     // Çekme yolundaki duvar(lar) yıkıldı (Kareler)
        MisillemeVurdu,   // Misilleme saldırana döndü
        KalkanlarKirildi, // Kalkan Kıran rakibin kalkanlarını kırdı
        BaltaYok,         // Balta elde değil: Balta Fırlatma boşa gitti ya da vuruş yumrukla yapıldı (Miktar 1 = yumruk)
        Sicradi           // Sıçrayış: Muhafız Kare'ye indi; Kareler = vuruş alanı; Miktar 1 = balta, 2 = kalkan
    }

    // Aksiyon aşamasında olan her şeyin kaydı (sunum katmanı bunları gösterir)
    public class EtkiOlayi
    {
        public int Tick;
        public OlayTipi Tip;
        public int OyuncuNo;      // Etkilenen oyuncu
        public int KaynakNo;      // Etkiyi yapan oyuncu
        public int Miktar;
        public Koordinat Kare;
        public CardData Kart;
        public List<Koordinat> Kareler;
        public HasarSonucu Sonuc;
        public Hamle Hamle;
        public List<Nokta> Noktalar; // Atış: merminin/lazerin çizgisi (başlangıç, sekmeler, bitiş)

        public override string ToString() => $"[{Tick + 1}] {Tip} O{OyuncuNo} <- O{KaynakNo} {Miktar} {(Kart != null ? Kart.kartAdi : "")} {Kare}";
    }

    // Aksiyon boyu duran alan (Baskı Ateşi, Ateş Duvarı, Zehir Bulutu, Sarmaşık Koridoru)
    public class AlanEtkisi
    {
        public int SahipNo;
        public CardData Kart;
        public HashSet<Koordinat> Kareler;
        public int KurulduguTick;
        public int TickHasari;
        public bool Stun;
        public bool AtislariEngeller;
        public bool Fiziksel; // Kalkan Duvarı: çekilen rakip çarparsa yıkılır
        public readonly bool[] OncekiTemas = new bool[Mac.OyuncuSayisi];

        public AlanEtkisi Kopya()
        {
            var a = new AlanEtkisi
            {
                SahipNo = SahipNo, Kart = Kart, Kareler = new HashSet<Koordinat>(Kareler), KurulduguTick = KurulduguTick,
                TickHasari = TickHasari, Stun = Stun, AtislariEngeller = AtislariEngeller, Fiziksel = Fiziksel
            };
            System.Array.Copy(OncekiTemas, a.OncekiTemas, OncekiTemas.Length);
            return a;
        }
    }

    // Rakip basana kadar duran tuzak (Şarapnel Kapanı)
    public class Tuzak
    {
        public int SahipNo;
        public CardData Kart;
        public Koordinat Kare;
    }
}
