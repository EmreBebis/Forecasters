using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using TMPro;
using Forecasters.Kurallar;

// İki oyuncunun destesini ve elini tutar, elleri arayüze çizer.
// Oyuncu 1'in eli alt panelde (OyuncuEl_Panel), Oyuncu 2'ninki üst panelde (RakipEl_Panel).
public class DeckManager : MonoBehaviour
{
    public static DeckManager instance;

    [Header("Desteler (menüden seçilmediyse bunlar; Forecasters > Deste Düzenleyici ile atanır)")]
    public DesteTanimi oyuncu1Destesi;
    public DesteTanimi oyuncu2Destesi;
    public int elBoyutu = Deste<CardData>.VarsayilanElBoyutu;

    [Header("Arayüz Bağlantıları")]
    public TextMeshProUGUI desteSayaciText;
    [FormerlySerializedAs("oyuncuEliPaneli")] public Transform oyuncu1ElPaneli;
    public Transform oyuncu2ElPaneli;
    public GameObject kartSablonuPrefab;

    private readonly Deste<CardData>[] desteler = new Deste<CardData>[2];
    private readonly CardData.KarakterSinifi[] karakterler = new CardData.KarakterSinifi[2];

    void Awake()
    {
        instance = this;
        int tohum = System.Environment.TickCount;
        for (int i = 0; i < desteler.Length; i++)
        {
            List<CardData> liste;
            KayitliDeste secilen = MacKurulumu.Deste(i + 1);
            if (secilen != null)
            {
                // Menüden seçilen kayıtlı deste
                liste = secilen.KartListesi(OyunVerisi.KartBul);
                karakterler[i] = secilen.karakter;
            }
            else
            {
                DesteTanimi tanim = DesteTanimiGetir(i + 1);
                if (tanim == null) Debug.LogWarning($"DeckManager: Oyuncu {i + 1} için deste atanmamış.");
                liste = tanim != null ? tanim.KartListesi() : new List<CardData>();
                karakterler[i] = tanim != null ? tanim.karakter : CardData.KarakterSinifi.Tumu;
            }
            desteler[i] = new Deste<CardData>(liste, tohum + i * 7919);
        }
    }

    void Start()
    {
        if (GameManager.instance != null) GameManager.instance.FazDegisti += FazDegisti;
        ElleriDoldur();
    }

    void OnDestroy()
    {
        if (GameManager.instance != null) GameManager.instance.FazDegisti -= FazDegisti;
    }

    public Deste<CardData> DesteGetir(int oyuncuNo) => desteler[oyuncuNo - 1];

    public DesteTanimi DesteTanimiGetir(int oyuncuNo) => oyuncuNo == 1 ? oyuncu1Destesi : oyuncu2Destesi;

    // Oyuncunun karakteri destesinden gelir
    public CardData.KarakterSinifi Karakter(int oyuncuNo) => karakterler[oyuncuNo - 1];

    private void FazDegisti(OyunDurumu durum)
    {
        if (durum != OyunDurumu.Planlama) return;
        // Geçen turun aksiyonunda oynanan kartlar ıskartaya gider, eller 5'e tamamlanır
        foreach (Deste<CardData> deste in desteler) deste.BekleyenleriIskartayaAt();
        ElleriDoldur();
    }

    // Kart kuyruğa girdi: elden çıkar, aksiyon bitene kadar bekler
    public bool KartOyna(int oyuncuNo, CardData kart)
    {
        bool oldu = DesteGetir(oyuncuNo).Oyna(kart);
        if (oldu) ArayuzuYenile();
        return oldu;
    }

    // Kuyruktan geri alınan kart ele döner
    public bool KartGeriAl(int oyuncuNo, CardData kart)
    {
        bool oldu = DesteGetir(oyuncuNo).GeriAl(kart);
        if (oldu) ArayuzuYenile();
        return oldu;
    }

    public void ElleriDoldur()
    {
        foreach (Deste<CardData> deste in desteler) deste.EliDoldur(elBoyutu);
        ArayuzuYenile();
    }

    public void ArayuzuYenile()
    {
        ElCiz(1, oyuncu1ElPaneli);
        ElCiz(2, oyuncu2ElPaneli);
        SayaciGuncelle();
    }

    private void ElCiz(int oyuncuNo, Transform panel)
    {
        if (panel == null || kartSablonuPrefab == null) return;

        for (int i = panel.childCount - 1; i >= 0; i--)
        {
            Transform eski = panel.GetChild(i);
            eski.SetParent(null, false);
            Destroy(eski.gameObject);
        }

        foreach (CardData kart in DesteGetir(oyuncuNo).El)
        {
            GameObject yeni = Instantiate(kartSablonuPrefab, panel);
            yeni.GetComponent<CardDisplay>().Kur(kart, oyuncuNo);
        }
    }

    private void SayaciGuncelle()
    {
        if (desteSayaciText == null) return;
        desteSayaciText.text = $"O1 deste: {DesteGetir(1).CekilecekSayisi}  ıskarta: {DesteGetir(1).Iskarta.Count}\nO2 deste: {DesteGetir(2).CekilecekSayisi}  ıskarta: {DesteGetir(2).Iskarta.Count}";
    }
}
