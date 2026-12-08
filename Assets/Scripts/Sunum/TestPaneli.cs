using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Forecasters.Kurallar;

// GEÇİCİ TEST PANELİ (deneme süreci için; oyunun parçası değil).
// Sol üstte: hazırlık süresini geç, iki oyuncunun AP'sini tavana doldur, paneli gizle/göster.
// Sahneye elle eklenmez: GameManager olan sahnede kendiliğinden kurulur.
// Kaldırmak için bu dosyayı silmek yeterli.
public class TestPaneli : MonoBehaviour
{
    private GameManager gm;
    private GameObject icerik;
    private TextMeshProUGUI sureYazisi;
    private TextMeshProUGUI gizleYazisi;
    private Button gecButonu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Baslat()
    {
        Kur();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= SahneYuklendi;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += SahneYuklendi;
    }

    private static void SahneYuklendi(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => Kur();

    private static void Kur()
    {
        if (FindAnyObjectByType<GameManager>() == null || FindAnyObjectByType<TestPaneli>() != null) return;
        Canvas canvas = null;
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { canvas = c; break; }
        if (canvas == null) return;

        var go = new GameObject("TestPaneli_GECICI", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        go.AddComponent<TestPaneli>().Olustur();
    }

    void Start()
    {
        gm = GameManager.instance;
    }

    void Update()
    {
        if (gm == null) gm = GameManager.instance;
        if (gm == null || sureYazisi == null) return;
        bool hazirlik = gm.HazirliktaMi;
        sureYazisi.text = hazirlik ? $"Hazırlık: {Mathf.CeilToInt(Mathf.Max(0f, gm.kalanSure))} sn" : "Aksiyon oynanıyor";
        gecButonu.interactable = hazirlik;
    }

    // ---------- Butonlar ----------

    public void SureyiGec()
    {
        if (gm == null || !gm.HazirliktaMi) return;
        gm.AksiyonAsamasinaGec();
        Bildirim.Goster("[Test] Hazırlık süresi geçildi", new Color(0.6f, 0.9f, 1f));
    }

    public void ApDoldur()
    {
        if (gm == null || gm.Mac == null) return;
        for (int no = 1; no <= Mac.OyuncuSayisi; no++)
        {
            OyuncuDurumu o = gm.OyuncuGetir(no);
            o.ApIadeEt(o.ApTavani);
        }
        gm.KuyrukGuncellendi();
        Bildirim.Goster("[Test] İki oyuncunun AP'si dolduruldu", new Color(0.6f, 0.9f, 1f));
    }

    public void GizleGoster()
    {
        icerik.SetActive(!icerik.activeSelf);
        gizleYazisi.text = icerik.activeSelf ? "Test paneli  ▲" : "Test paneli  ▼";
    }

    // ---------- Arayüz kurulumu ----------

    private void Olustur()
    {
        var rt = (RectTransform)transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(15f, -15f);
        rt.sizeDelta = new Vector2(260f, 0f);
        var dikey = gameObject.AddComponent<VerticalLayoutGroup>();
        dikey.spacing = 6f;
        dikey.childControlWidth = dikey.childControlHeight = true;
        dikey.childForceExpandHeight = false;
        gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        gizleYazisi = Buton(transform, "Test paneli  ▲", new Color(0.15f, 0.15f, 0.2f, 0.9f), GizleGoster, 30f);

        icerik = new GameObject("Icerik", typeof(RectTransform));
        icerik.transform.SetParent(transform, false);
        var arka = icerik.AddComponent<Image>();
        arka.color = new Color(0f, 0f, 0f, 0.55f);
        var ic = icerik.AddComponent<VerticalLayoutGroup>();
        ic.padding = new RectOffset(8, 8, 8, 8);
        ic.spacing = 6f;
        ic.childControlWidth = ic.childControlHeight = true;
        ic.childForceExpandHeight = false;

        sureYazisi = Yazi(icerik.transform, "", 20f);
        Buton(icerik.transform, "45 sn'yi geç (aksiyona başla)", new Color(0.2f, 0.45f, 0.75f, 1f), SureyiGec, 40f);
        gecButonu = icerik.transform.GetChild(icerik.transform.childCount - 1).GetComponent<Button>();
        Buton(icerik.transform, "AP takviyesi (iki oyuncu, tavana)", new Color(0.25f, 0.6f, 0.3f, 1f), ApDoldur, 40f);
        Yazi(icerik.transform, "Geçici: sadece deneme için", 14f).color = new Color(1f, 1f, 1f, 0.6f);
    }

    private static TextMeshProUGUI Yazi(Transform ebeveyn, string metin, float boyut)
    {
        var go = new GameObject("Yazi", typeof(RectTransform));
        go.transform.SetParent(ebeveyn, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = metin;
        t.fontSize = boyut;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        go.AddComponent<LayoutElement>().preferredHeight = boyut + 8f;
        return t;
    }

    private static TextMeshProUGUI Buton(Transform ebeveyn, string metin, Color renk, UnityEngine.Events.UnityAction tik, float yukseklik)
    {
        var go = new GameObject("Buton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(ebeveyn, false);
        go.GetComponent<Image>().color = renk;
        var b = go.GetComponent<Button>();
        b.onClick.AddListener(tik);
        var renkler = b.colors;
        renkler.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        b.colors = renkler;
        go.AddComponent<LayoutElement>().preferredHeight = yukseklik;

        var y = Yazi(go.transform, metin, 17f);
        var yrt = (RectTransform)y.transform;
        yrt.anchorMin = Vector2.zero;
        yrt.anchorMax = Vector2.one;
        yrt.offsetMin = yrt.offsetMax = Vector2.zero;
        Object.Destroy(y.GetComponent<LayoutElement>());
        return y;
    }
}
