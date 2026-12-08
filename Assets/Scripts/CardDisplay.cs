using UnityEngine;
using UnityEngine.UI;

// Eldeki tek bir kartın görünümü. Tıklanınca kartı sahibi adına seçer.
// Şu an oynanamayan kart (AP yetmiyor, geçerli hedef yok, faz uygun değil) soluk görünür.
public class CardDisplay : MonoBehaviour
{
    public CardData kartVerisi;
    public int sahip = 1;
    public Image kartGorselAlani;
    public float seciliOlcek = 1.12f;
    public Color solukRenk = new Color(0.42f, 0.42f, 0.42f, 1f);

    private Vector3 temelOlcek = Vector3.one;
    private Color temelRenk = Color.white;

    public bool Oynanabilir { get; private set; } = true;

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

    void Update()
    {
        CardManager cm = CardManager.instance;

        // Seçili kart biraz büyür
        bool secili = cm != null && cm.seciliKart != null && cm.seciliGorunum == this;
        Vector3 hedef = secili ? temelOlcek * seciliOlcek : temelOlcek;
        if (transform.localScale != hedef) transform.localScale = hedef;

        // Oynanamayan kart soluk
        Oynanabilir = cm == null || cm.OynanamamaNedeni(kartVerisi, sahip) == null;
        if (kartGorselAlani != null)
        {
            Color renk = Oynanabilir ? temelRenk : temelRenk * solukRenk;
            renk.a = 1f;
            if (kartGorselAlani.color != renk) kartGorselAlani.color = renk;
        }
    }

    private void GorseliGuncelle()
    {
        if (kartVerisi == null || kartGorselAlani == null) return;
        KartGorseli.Uygula(kartGorselAlani, kartVerisi);
        temelRenk = kartGorselAlani.color;
    }

    // Kartın Button bileşeni bunu çağırır
    public void KartaTiklandi()
    {
        if (CardManager.instance != null && kartVerisi != null)
            CardManager.instance.KartSec(kartVerisi, sahip, this);
    }
}
