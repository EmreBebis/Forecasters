using UnityEngine;
using Forecasters.Kurallar;

[CreateAssetMenu(fileName = "YeniKart", menuName = "Forecasters/Kart Verisi")]
public class CardData : ScriptableObject
{
    [Header("Temel Bilgiler")]
    public string kartAdi;
    [TextArea(2, 3)] public string aciklama;
    public string hasarEtkiYazisi; // Kartta görünen hasar/etki (ör. "4", "X", "5 kalkan")
    public Sprite kartGorseli;

    [Header("Deste ve Sınıf Kuralları")]
    public KarakterSinifi sinifKisitlamasi;
    public KartKategorisi kategori;

    [Header("Temel Mekanikler")]
    public int apBedeli;
    public int hasar; // Hasar vermiyorsa 0
    public int kalkan; // Kalkan vermiyorsa 0
    public int menzil; // Karakterin karesi dahil (3 = en fazla 2 kare uzak), çapraz adım da 1 kare; 0 = sınırsız

    [Header("Hedefleme (GDD 3.10)")]
    public HedefTipi hedefTipi = HedefTipi.Kare;
    public AlanSekli alanSekli = AlanSekli.TekKare;
    public HareketEtkisi hareketEtkisi = HareketEtkisi.Yok;
    public bool yonelimSecilir; // Ateş Duvarı, Baskı Ateşi, Sarmaşık: yatay/dikey
    public bool kalintiBirakir; // Büyü: hedef merkez kare oyun boyu Büyü Kalıntısı olur

    [Header("Etki (kart tablosundan)")]
    public EtkiZamani etkiZamani = EtkiZamani.Anlik;
    public int tickHasari;          // Alanın tick başı hasarı; 0 ise ana hasar kullanılır
    public bool stunVerir;
    public bool atislariEngeller;   // Ateş Duvarı
    public OzelEtki ozelEtki = OzelEtki.Yok;
    public int bonusHasar;          // İzli Mermi +2, Kuyruk Atışı +3

    [Header("GDD - Stun ve AP Manipülasyonu")]
    public int stunMiktari; // Sersemleme (Tick) kaydırması
    public int apSiler; // Örn: EMP Mermisi (2 AP siler)
    public int apCalar; // Örn: Enerji Sifonu (2 AP çalar)

    [Header("GDD - Kalkan ve Defans Özel Durumları")]
    public bool yansiticiKalkanMi; 
    public bool katmanliKalkanMi; 
    public bool manaKalkaniMi; // Alınan hasarı Can yerine AP'den düşürür

    [Header("GDD - Zemin ve Alan Kontrolü (Zoning)")]
    public bool zeminEtkisiBrakirMi; // Sarmaşık, Zehir, Tuzak veya Ateş Duvarı
    public ZeminTipi zeminTipi; // Hangi tip zemin bırakılacak?
    public int zeminEtkiSuresi; // Kaç tur kalacak? (Tur sonu siliniyorsa 1)

    [Header("GDD - Özel Durum Efektleri (Buff/Debuff)")]
    public bool rakibiIsaretlerMi; // İzli Mermi veya İşaret Fişeği (Silüet/Hasar artışı)
    public bool rakibiKorEderMi; // Kör Edici Atış (Rakip kartları göremez)
    public bool havalanmaSaglarMi; // Havalanma kartı (Engellerin üzerinden geçme)
    public bool sonHamleyseEkstraHasar; // Kuyruk Atışı koşulu

    public enum KartTipi { Saldiri, Savunma, Hareket, OzelYetenek }
    public KartTipi kartTipi;

    public enum KarakterSinifi { Tumu, Buyucu, KeskinNisanci, Muhafiz }
    public enum KartKategorisi { CharacterCard, SpecialCard, StandardCard }
    public enum ZeminTipi { Yok, Tuzak, Ates, Zehir, Sarmasik }
}