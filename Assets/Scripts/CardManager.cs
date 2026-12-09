using UnityEngine;
using UnityEngine.UI;
using Forecasters.Kurallar;

// Kart seçimini ve sol paneldeki kart detay görselini yönetir.
// Kartın elden çıkması / ele dönmesi DeckManager'a iletilir.
public class CardManager : MonoBehaviour
{
    public static CardManager instance;

    [Header("Sol Panel (İnfo) Bağlantısı")]
    public Image detayResmi;

    [Header("Canlı Takip")]
    public CardData seciliKart;
    public int seciliKartSahibi = 1;
    public CardDisplay seciliGorunum;

    // Aktif yetenek seçiliyse sahibi (0 = seçili yetenek yok). Kart seçimiyle birlikte olmaz.
    public int seciliYetenekSahibi;
    public bool YetenekSeciliMi => seciliYetenekSahibi != 0;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        if (GameManager.instance != null) GameManager.instance.FazDegisti += FazDegisti;
    }

    void OnDestroy()
    {
        if (GameManager.instance != null) GameManager.instance.FazDegisti -= FazDegisti;
    }

    private void FazDegisti(OyunDurumu durum)
    {
        SecimiIptalEt();
    }

    // Kart şu an oynanamıyorsa nedeni, oynanabiliyorsa null
    public string OynanamamaNedeni(CardData kart, int sahip)
    {
        if (kart == null) return "Kart yok";
        GameManager gm = GameManager.instance;
        if (gm == null || gm.Mac == null) return null;
        if (!gm.HazirliktaMi) return "Sadece hazırlık aşamasında kart oynanır";

        OyuncuKuyrugu kuyruk = gm.KuyrukGetir(sahip);
        OyuncuDurumu oyuncu = kuyruk.Oyuncu;
        if (!HedefKurallari.SinifUygunMu(kart, oyuncu.Karakter)) return $"{KartAdi(kart)} bu karakterin kartı değil";
        if (oyuncu.Ap < kart.apBedeli) return $"Yetersiz AP: {KartAdi(kart)} {kart.apBedeli} AP istiyor (Oyuncu {sahip}: {oyuncu.Ap} AP)";
        if (HedefKurallari.HedefGerekir(kart) &&
            HedefKurallari.GecerliHedefler(gm.Mac.Harita, kart, kuyruk.SanalKonum, gm.Mac.PlanlamaKalintilari(sahip), Yonelim.Yatay).Count == 0 &&
            (!kart.yonelimSecilir ||
             HedefKurallari.GecerliHedefler(gm.Mac.Harita, kart, kuyruk.SanalKonum, gm.Mac.PlanlamaKalintilari(sahip), Yonelim.Dikey).Count == 0))
            return $"{KartAdi(kart)} için şu an geçerli hedef yok";
        return null;
    }

    // Aynı karta tekrar tıklanırsa seçim iptal olur.
    // Kendine oynanan kart, oyuncu kendi karakterine (ya da silüetinin karesine) tıklayınca kuyruğa eklenir.
    public void KartSec(CardData kart, int sahip, CardDisplay gorunum = null)
    {
        if (kart == null) return;
        if (GameManager.instance != null && !GameManager.instance.HazirliktaMi) return;

        // Kart o oyuncunun elinde olmalı
        if (DeckManager.instance != null && !Icerir(DeckManager.instance.DesteGetir(sahip).El, kart)) return;

        string neden = OynanamamaNedeni(kart, sahip);
        if (neden != null)
        {
            Bildirim.Goster(neden, new Color(1f, 0.6f, 0.2f));
            DetayGoster(kart);
            return;
        }

        bool ayniKart = gorunum != null ? seciliGorunum == gorunum : (seciliKart == kart && seciliKartSahibi == sahip);
        if (seciliKart != null && ayniKart)
        {
            SecimiIptalEt();
            Bildirim.Goster("Kart seçimi iptal edildi");
            return;
        }

        seciliYetenekSahibi = 0;
        seciliKart = kart;
        seciliKartSahibi = sahip;
        seciliGorunum = gorunum;
        DetayGoster(kart);
        KartSecildi?.Invoke();

        // Kartın sahibinin piyonu seçilir: hedefler onun son konumundan gösterilir
        MouseController mc = FindAnyObjectByType<MouseController>();
        if (mc != null) mc.PiyonSec(sahip, sessiz: true);

        if (!HedefKurallari.HedefGerekir(kart))
        {
            Bildirim.Goster($"Oyuncu {sahip}: {KartAdi(kart)} seçildi, kullanmak için karakterine tıkla");
            return;
        }

        string ipucu = kart.yonelimSecilir ? " (fare tekeri: yatay/dikey)" : "";
        Bildirim.Goster($"Oyuncu {sahip}: {KartAdi(kart)} seçildi, yanan karelerden birine tıkla{ipucu}");
    }

    public void KartSec(CardData kart) => KartSec(kart, 1);

    // ---------- Aktif yetenek ----------

    // Yetenek şu an kullanılamıyorsa nedeni, kullanılabiliyorsa null
    public string YetenekKullanilamamaNedeni(int sahip)
    {
        GameManager gm = GameManager.instance;
        if (gm == null || gm.Mac == null) return "Maç yok";
        if (!gm.HazirliktaMi) return "Yetenek sadece hazırlık aşamasında kuyruğa eklenir";
        OyuncuKuyrugu kuyruk = gm.KuyrukGetir(sahip);
        OyuncuDurumu o = kuyruk.Oyuncu;
        if (o.Yetenek == AktifYetenek.Yok) return $"Oyuncu {sahip}: karakterin aktif yeteneği yok";
        string ad = Yetenekler.Ad(o.Yetenek);
        if (kuyruk.YetenekKuyrukta) return $"{ad} bu tur zaten kuyrukta";
        if (o.YetenekBeklemesi > 0) return $"{ad} {o.YetenekBeklemesi} tur sonra hazır";
        return null;
    }

    // Aynı yeteneğe tekrar tıklanırsa seçim iptal olur
    public void YetenekSec(int sahip)
    {
        string neden = YetenekKullanilamamaNedeni(sahip);
        if (neden != null)
        {
            Bildirim.Goster(neden, new Color(1f, 0.6f, 0.2f));
            return;
        }
        if (seciliYetenekSahibi == sahip)
        {
            SecimiIptalEt();
            Bildirim.Goster("Yetenek seçimi iptal edildi");
            return;
        }

        seciliKart = null;
        seciliGorunum = null;
        yonelim = Yonelim.Yatay;
        seciliYetenekSahibi = sahip;
        KartSecildi?.Invoke();

        MouseController mc = FindAnyObjectByType<MouseController>();
        if (mc != null) mc.PiyonSec(sahip, sessiz: true);

        AktifYetenek y = GameManager.instance.KuyrukGetir(sahip).Oyuncu.Yetenek;
        yetenekSecenegi = 0;
        string nasil = y == AktifYetenek.Sicrayis ? "iniş karesini seç (fare tekeri: balta/kalkan)"
            : Yetenekler.HedefGerekir(y) ? "3x3 alanın merkezini seç" : "kullanmak için karakterine tıkla";
        Bildirim.Goster($"Oyuncu {sahip}: {Yetenekler.Ad(y)} seçildi, {nasil}");
    }

    public void SecimiIptalEt()
    {
        bool vardi = seciliKart != null || seciliYetenekSahibi != 0;
        seciliKart = null;
        seciliYetenekSahibi = 0;
        seciliGorunum = null;
        yonelim = Yonelim.Yatay;
        yetenekSecenegi = 0;
        if (vardi) KartSecildi?.Invoke();
    }

    // Sıçrayış: 0 = balta (3x3, çok hasar), 1 = kalkan (5x5, az hasar); fare tekeriyle değişir
    public int yetenekSecenegi;

    // Duvar / hat kartlarının yönü (fare tekeriyle değişir)
    public Yonelim yonelim = Yonelim.Yatay;

    public void YonelimDegistir()
    {
        yonelim = yonelim == Yonelim.Yatay ? Yonelim.Dikey : Yonelim.Yatay;
        KartSecildi?.Invoke();
    }

    // Seçim ya da yön değişince (görsel önizlemeler dinler)
    public event System.Action KartSecildi;

    // Seçili kart kuyruğa eklendi: elden çıkar
    public void KartOynandi(int oyuncuNo, CardData kart)
    {
        SecimiIptalEt();
        if (DeckManager.instance != null) DeckManager.instance.KartOyna(oyuncuNo, kart);
    }

    // Kuyruktaki bir kart geri alındı: ele döner
    public void KartGeriAlindi(int oyuncuNo, CardData kart)
    {
        if (DeckManager.instance != null) DeckManager.instance.KartGeriAl(oyuncuNo, kart);
    }

    public void DetayGoster(CardData kart)
    {
        if (detayResmi == null || kart == null) return;
        KartGorseli.Uygula(detayResmi, kart);
    }

    public static string KartAdi(CardData kart)
    {
        if (kart == null) return "Kart";
        return string.IsNullOrEmpty(kart.kartAdi) ? kart.name : kart.kartAdi;
    }

    private static bool Icerir(System.Collections.Generic.IReadOnlyList<CardData> liste, CardData kart)
    {
        for (int i = 0; i < liste.Count; i++)
            if (liste[i] == kart) return true;
        return false;
    }
}
