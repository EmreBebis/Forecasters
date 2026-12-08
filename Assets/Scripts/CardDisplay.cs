using UnityEngine;
using UnityEngine.UI;

// Eldeki tek bir kartın görünümü. Tıklanınca kartı sahibi adına seçer.
public class CardDisplay : MonoBehaviour
{
    public CardData kartVerisi;
    public int sahip = 1;
    public Image kartGorselAlani;

    public void Kur(CardData kart, int sahipNo)
    {
        kartVerisi = kart;
        sahip = sahipNo;
        GorseliGuncelle();
    }

    void Start()
    {
        GorseliGuncelle();
    }

    private void GorseliGuncelle()
    {
        if (kartVerisi != null && kartVerisi.kartGorseli != null && kartGorselAlani != null)
            kartGorselAlani.sprite = kartVerisi.kartGorseli;
    }

    // Kartın Button bileşeni bunu çağırır
    public void KartaTiklandi()
    {
        if (CardManager.instance != null && kartVerisi != null)
            CardManager.instance.KartSec(kartVerisi, sahip);
    }
}
