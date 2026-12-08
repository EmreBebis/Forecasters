using UnityEngine;
using UnityEngine.UI;

// Eldeki tek bir kartın görünümü. Tıklanınca kartı sahibi adına seçer.
public class CardDisplay : MonoBehaviour
{
    public CardData kartVerisi;
    public int sahip = 1;
    public Image kartGorselAlani;
    public float seciliOlcek = 1.12f;

    private Vector3 temelOlcek = Vector3.one;

    void Awake()
    {
        temelOlcek = transform.localScale;
    }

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

    // Seçili kart biraz büyür
    void Update()
    {
        bool secili = CardManager.instance != null && CardManager.instance.seciliKart != null && CardManager.instance.seciliGorunum == this;
        Vector3 hedef = secili ? temelOlcek * seciliOlcek : temelOlcek;
        if (transform.localScale != hedef) transform.localScale = hedef;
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
            CardManager.instance.KartSec(kartVerisi, sahip, this);
    }
}
