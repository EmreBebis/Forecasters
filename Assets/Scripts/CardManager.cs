using UnityEngine;
using UnityEngine.UI;
using Forecasters.Kurallar;

// Kart seçimini ve sol paneldeki kart detay görselini yönetir.
public class CardManager : MonoBehaviour
{
    public static CardManager instance;

    [Header("Sol Panel (İnfo) Bağlantısı")]
    public Image detayResmi;

    [Header("Canlı Takip")]
    public CardData seciliKart;
    public int seciliKartSahibi = 1;

    void Awake()
    {
        instance = this;
    }

    // Aynı karta tekrar tıklanırsa seçim iptal olur
    public void KartSec(CardData kart, int sahip)
    {
        if (GameManager.instance != null && !GameManager.instance.HazirliktaMi) return;

        if (seciliKart == kart && seciliKartSahibi == sahip)
        {
            SecimiIptalEt();
            Bildirim.Goster("Kart seçimi iptal edildi");
            return;
        }

        seciliKart = kart;
        seciliKartSahibi = sahip;
        DetayGoster(kart);
        string ad = string.IsNullOrEmpty(kart.kartAdi) ? kart.name : kart.kartAdi;
        Bildirim.Goster($"Oyuncu {sahip}: {ad} seçildi, hedef kareye tıkla");
    }

    public void KartSec(CardData kart) => KartSec(kart, 1);

    public void SecimiIptalEt()
    {
        seciliKart = null;
    }

    // Seçili kart kuyruğa eklendi
    public void KartOynandi()
    {
        SecimiIptalEt();
    }

    // Kuyruktaki bir kart geri alındı
    public void KartGeriAlindi(int oyuncuNo, CardData kart)
    {
    }

    public void DetayGoster(CardData kart)
    {
        if (detayResmi == null || kart == null || kart.kartGorseli == null) return;
        detayResmi.sprite = kart.kartGorseli;
        detayResmi.color = Color.white;
    }
}
