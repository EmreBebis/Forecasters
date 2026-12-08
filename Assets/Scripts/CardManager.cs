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

    // Aynı karta tekrar tıklanırsa seçim iptal olur
    public void KartSec(CardData kart, int sahip, CardDisplay gorunum = null)
    {
        if (kart == null) return;
        if (GameManager.instance != null && !GameManager.instance.HazirliktaMi) return;

        // Kart o oyuncunun elinde olmalı
        if (DeckManager.instance != null && !Icerir(DeckManager.instance.DesteGetir(sahip).El, kart)) return;

        bool ayniKart = gorunum != null ? seciliGorunum == gorunum : (seciliKart == kart && seciliKartSahibi == sahip);
        if (seciliKart != null && ayniKart)
        {
            SecimiIptalEt();
            Bildirim.Goster("Kart seçimi iptal edildi");
            return;
        }

        seciliKart = kart;
        seciliKartSahibi = sahip;
        seciliGorunum = gorunum;
        DetayGoster(kart);
        Bildirim.Goster($"Oyuncu {sahip}: {KartAdi(kart)} seçildi, hedef kareye tıkla");
    }

    public void KartSec(CardData kart) => KartSec(kart, 1);

    public void SecimiIptalEt()
    {
        seciliKart = null;
        seciliGorunum = null;
    }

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
        if (detayResmi == null || kart == null || kart.kartGorseli == null) return;
        detayResmi.sprite = kart.kartGorseli;
        detayResmi.color = Color.white;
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
