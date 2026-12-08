using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Forecasters.Kurallar;

// Maç içi Esc menüsü: Esc açar / kapatır, açıkken oyun durur (Time.timeScale = 0).
// Butonlar: Devam et, Yeniden başla, Haritayı favorile, Ana menü.
// Maç bittiyse açılmaz (maç sonu ekranı zaten açık).
// Açıkken haritaya tıklama, kart seçme ve kamera hareketleri çalışmaz (bkz. Acik).
// Sahneye elle eklenmez: GameManager olan sahnede kendiliğinden kurulur.
public class DuraklatmaMenusu : MonoBehaviour
{
    public static bool Acik { get; private set; }

    private GameObject katman;
    private Button favoriButonu;
    private GameManager gm;
    private SavasGorseli savas;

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
        if (FindAnyObjectByType<GameManager>() == null || FindAnyObjectByType<DuraklatmaMenusu>() != null) return;
        new GameObject("DuraklatmaMenusu").AddComponent<DuraklatmaMenusu>();
    }

    void Start()
    {
        gm = GameManager.instance;
        savas = FindAnyObjectByType<SavasGorseli>();
        Olustur();
        katman.SetActive(false);
        Acik = false;
    }

    void OnDestroy()
    {
        if (Acik) Time.timeScale = 1f;
        Acik = false;
    }

    void Update()
    {
        Keyboard klavye = Keyboard.current;
        if (klavye == null || !klavye.escapeKey.wasPressedThisFrame) return;

        if (Acik) Kapat();
        else if (AcilabilirMi()) Ac();
    }

    private bool AcilabilirMi()
    {
        if (gm == null || gm.Mac == null || gm.Mac.Bitti) return false;
        if (savas != null && savas.SonEkraniAcik) return false;
        return true;
    }

    public void Ac()
    {
        if (Acik) return;
        Acik = true;
        Time.timeScale = 0f;
        FavoriButonunuGuncelle();
        katman.SetActive(true);
    }

    public void Kapat()
    {
        if (!Acik) return;
        Acik = false;
        Time.timeScale = 1f;
        katman.SetActive(false);
    }

    // ---------- Butonlar ----------

    private void YenidenBasla()
    {
        Kapat();
        if (savas != null) savas.YenidenBasla();
    }

    private void AnaMenu()
    {
        Kapat();
        if (savas != null) savas.AnaMenuyeDon();
        else SceneManager.LoadScene(MacKurulumu.MenuSahnesi);
    }

    private void FavoriDegistir()
    {
        GecmisKaydi kayit = gm != null ? gm.GecmisKaydi : null;
        if (kayit == null) return;
        HaritaGecmisiDeposu.Gecmis.FavoriDegistir(kayit.id);
        HaritaGecmisiDeposu.Kaydet();
        FavoriButonunuGuncelle();
    }

    private void FavoriButonunuGuncelle()
    {
        GecmisKaydi kayit = gm != null ? gm.GecmisKaydi : null;
        favoriButonu.gameObject.SetActive(kayit != null);
        if (kayit == null) return;
        Arayuz.ButonYazisi(favoriButonu, kayit.favori ? "Favoride" : "Haritayı favorile");
        Arayuz.ButonRengi(favoriButonu, kayit.favori ? Arayuz.Secili : Arayuz.Ikincil);
    }

    // ---------- Arayüz ----------

    private void Olustur()
    {
        // Oyun arayüzünün üstünde duran ayrı bir canvas
        var canvasGo = new GameObject("DuraklatmaCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var olcek = canvasGo.GetComponent<CanvasScaler>();
        olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcek.referenceResolution = new Vector2(1920f, 1080f);
        olcek.matchWidthOrHeight = 0.5f;

        // Tam ekran karartma: arkadaki her şeye tıklamayı da engeller
        Image karartma = Arayuz.Panel(canvasGo.transform, new Color(0f, 0f, 0f, 0.65f), "Karartma");
        karartma.raycastTarget = true;
        Arayuz.Doldur(karartma.rectTransform);
        katman = karartma.gameObject;

        Image kutu = Arayuz.Panel(katman.transform, Arayuz.PanelRengi, "Kutu");
        RectTransform krt = kutu.rectTransform;
        krt.anchorMin = krt.anchorMax = new Vector2(0.5f, 0.5f);
        krt.sizeDelta = new Vector2(520f, 520f);

        RectTransform dikey = Arayuz.Dikey(kutu.transform, 18, 40);
        Arayuz.Doldur(dikey);
        dikey.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

        TextMeshProUGUI baslik = Arayuz.Yazi(dikey, "DURAKLATILDI", 48, TextAlignmentOptions.Center);
        baslik.fontStyle = FontStyles.Bold;
        baslik.textWrappingMode = TextWrappingModes.NoWrap;
        Arayuz.Boyut(baslik, 80);

        Arayuz.Buton(dikey, "Devam et", Kapat, Arayuz.Ana, 66, -1, 28);
        Arayuz.Buton(dikey, "Yeniden başla", YenidenBasla, Arayuz.Ikincil, 66, -1, 28);
        favoriButonu = Arayuz.Buton(dikey, "Haritayı favorile", FavoriDegistir, Arayuz.Ikincil, 66, -1, 28);
        Arayuz.Buton(dikey, "Ana menü", AnaMenu, Arayuz.Ikincil, 66, -1, 28);

        TextMeshProUGUI ipucu = Arayuz.Yazi(dikey, "Esc: devam et", 20, TextAlignmentOptions.Center, Arayuz.Soluk);
        Arayuz.Boyut(ipucu, 30);
    }
}
