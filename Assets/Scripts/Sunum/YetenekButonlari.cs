using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Forecasters.Kurallar;

// Her oyuncunun elinin solunda aktif yetenek butonu (GDD 3.6).
// Yeteneğin adı ve durumu (hazır / kuyrukta / N tur) iki oyuncuya da açıktır.
// Tıklanınca yetenek seçilir: Pelerin'de karaktere, Girdap'ta 3x3 alanın merkezine tıklanarak kuyruğa eklenir.
// Sahneye elle eklenmez: GameManager olan sahnede kendiliğinden kurulur.
public class YetenekButonlari : MonoBehaviour
{
    public float genislik = 165f;
    public float bosluk = 12f;

    private GameManager gm;
    private readonly Button[] butonlar = new Button[2];
    private readonly TextMeshProUGUI[] adlar = new TextMeshProUGUI[2];
    private readonly TextMeshProUGUI[] durumlar = new TextMeshProUGUI[2];

    // Testler için
    public Button Buton(int no) => butonlar[no - 1];
    public string DurumYazisi(int no) => durumlar[no - 1] != null ? durumlar[no - 1].text : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Baslat()
    {
        Kur();
        SceneManager.sceneLoaded -= SahneYuklendi;
        SceneManager.sceneLoaded += SahneYuklendi;
    }

    private static void SahneYuklendi(Scene s, LoadSceneMode m) => Kur();

    private static void Kur()
    {
        if (FindAnyObjectByType<GameManager>() == null || FindAnyObjectByType<YetenekButonlari>() != null) return;
        new GameObject("YetenekButonlari").AddComponent<YetenekButonlari>();
    }

    void Start()
    {
        gm = GameManager.instance;
        DeckManager dm = DeckManager.instance;
        if (gm == null || dm == null) return;
        Olustur(1, dm.oyuncu1ElPaneli);
        Olustur(2, dm.oyuncu2ElPaneli);
    }

    // Buton elin paneliyle aynı canvas'a, panelin hemen soluna konur
    // (panel ölçeği eğik olabildiği için panelin dünya köşelerinden hesaplanır)
    private void Olustur(int no, Transform elPaneli)
    {
        if (elPaneli == null) return;
        Canvas canvas = elPaneli.GetComponentInParent<Canvas>().rootCanvas;
        var canvasRt = (RectTransform)canvas.transform;
        var koseler = new Vector3[4];
        ((RectTransform)elPaneli).GetWorldCorners(koseler);
        Vector2 min = canvasRt.InverseTransformPoint(koseler[0]);
        Vector2 max = canvasRt.InverseTransformPoint(koseler[2]);
        float yukseklik = (max.y - min.y) * 0.8f;

        Button b = Arayuz.Buton(canvas.transform, "", () => Tiklandi(no), Arayuz.Ikincil, yukseklik, genislik);
        b.name = $"Yetenek_Oyuncu{no}";
        var rt = (RectTransform)b.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.sizeDelta = new Vector2(genislik, yukseklik);
        rt.anchoredPosition = new Vector2(min.x - bosluk, (min.y + max.y) * 0.5f);
        rt.SetSiblingIndex(elPaneli.GetSiblingIndex() + 1);

        // Arayuz.Buton'un tek yazısı ad olur, altına durum yazısı eklenir
        TextMeshProUGUI ad = b.GetComponentInChildren<TextMeshProUGUI>();
        ad.fontSize = 22;
        ad.fontStyle = FontStyles.Bold;
        ad.textWrappingMode = TextWrappingModes.Normal;
        ad.alignment = TextAlignmentOptions.Bottom;
        Arayuz.Doldur(ad.rectTransform, 8, 8, 6, yukseklik * 0.5f);

        TextMeshProUGUI durum = Arayuz.Yazi(b.transform, "", 20, TextAlignmentOptions.Top, Arayuz.Soluk);
        Arayuz.Doldur(durum.rectTransform, 8, 8, yukseklik * 0.5f + 4f, 6);

        butonlar[no - 1] = b;
        adlar[no - 1] = ad;
        durumlar[no - 1] = durum;
    }

    private void Tiklandi(int no)
    {
        if (DuraklatmaMenusu.Acik || CardManager.instance == null) return;
        CardManager.instance.YetenekSec(no);
    }

    void Update()
    {
        if (gm == null || gm.Mac == null) return;
        for (int no = 1; no <= 2; no++) Guncelle(no);
    }

    private void Guncelle(int no)
    {
        Button b = butonlar[no - 1];
        if (b == null) return;
        OyuncuKuyrugu kuyruk = gm.KuyrukGetir(no);
        OyuncuDurumu o = kuyruk.Oyuncu;
        bool var = o.Yetenek != AktifYetenek.Yok;
        b.gameObject.SetActive(var);
        if (!var) return;

        CardManager cm = CardManager.instance;
        bool secili = cm != null && cm.seciliYetenekSahibi == no;
        bool kuyrukta = gm.HazirliktaMi && kuyruk.YetenekKuyrukta;

        adlar[no - 1].text = Yetenekler.Ad(o.Yetenek);
        string durum;
        Color renk;
        if (secili && o.Yetenek == AktifYetenek.Sicrayis) { durum = cm.yetenekSecenegi == 0 ? "Balta (teker)" : "Kalkan (teker)"; renk = Arayuz.Secili; }
        else if (secili) { durum = "Seçildi"; renk = Arayuz.Secili; }
        else if (kuyrukta) { durum = "Kuyrukta"; renk = Color.Lerp(Arayuz.Secili, Arayuz.Ikincil, 0.45f); }
        else if (o.YetenekBeklemesi > 0) { durum = $"{o.YetenekBeklemesi} tur sonra"; renk = new Color(0.22f, 0.23f, 0.27f, 1f); }
        else { durum = "Hazır"; renk = Arayuz.Ana; }

        durumlar[no - 1].text = durum;
        Color yazi = secili ? new Color(0.12f, 0.1f, 0.05f, 1f) : Color.white;
        adlar[no - 1].color = yazi;
        durumlar[no - 1].color = secili ? yazi : Arayuz.Soluk;
        Arayuz.ButonRengi(b, renk);
        b.interactable = gm.HazirliktaMi && !gm.Mac.Bitti;
    }
}
