using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Forecasters.Kurallar;

// Harita daralmasının görselleri (GDD 4.2):
// - Uyarı varken kopacak kareler kırmızı yanıp söner (kopma turunda daha hızlı)
// - Hazırlık başında uyarı yazısı
// - Halka kopunca zemin, blok ve duvarlar aşağı düşüp kaybolur, kare çukur olur
// - Kopan karede kalan piyon aşağı düşer
// Sahneye elle eklenmez: GameManager olan sahnede kendiliğinden kurulur.
public class DaralmaGorseli : MonoBehaviour
{
    public Color uyariRengi = new Color(1f, 0.12f, 0.1f, 0.55f);
    public float yavasNabiz = 3f;
    public float hizliNabiz = 8f;
    public float dusmeSuresi = 1.1f;
    public float dusmeMesafesi = 6f;

    private GameManager gm;
    private float zeminUstu = 0.05f;
    private readonly List<Renderer> kareler = new List<Renderer>();
    private int kullanilan;
    private Material malzeme;
    private MaterialPropertyBlock blok;

    // Testler için
    public int YananKareSayisi { get; private set; }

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
        if (FindAnyObjectByType<GameManager>() == null || FindAnyObjectByType<DaralmaGorseli>() != null) return;
        new GameObject("DaralmaGorseli").AddComponent<DaralmaGorseli>();
    }

    void Start()
    {
        gm = GameManager.instance;
        if (gm == null) return;
        gm.EtkilerOldu += EtkilerOldu;
        gm.FazDegisti += FazDegisti;
        blok = new MaterialPropertyBlock();

        Tile ornek = GridManager.instance.KareGetir(new Koordinat(0, 0));
        if (ornek != null && ornek.floorVisual != null)
        {
            Renderer r = ornek.floorVisual.GetComponent<Renderer>();
            if (r != null) zeminUstu = r.bounds.max.y;
        }

        // Sahne ilk hazırlıkla açılırsa FazDegisti kaçmış olabilir
        if (gm.Mac != null && gm.HazirliktaMi) FazDegisti(OyunDurumu.Planlama);
    }

    void OnDestroy()
    {
        if (gm == null) return;
        gm.EtkilerOldu -= EtkilerOldu;
        gm.FazDegisti -= FazDegisti;
    }

    // ---------- Uyarı ----------

    private void FazDegisti(OyunDurumu durum)
    {
        if (durum != OyunDurumu.Planlama || gm.Mac == null || !gm.Mac.DaralmaUyarisi) return;
        string mesaj = gm.Mac.BuTurKopacak
            ? "HARİTA DARALIYOR: kırmızı kareler bu aksiyonun sonunda kopacak! Aksiyon bittiğinde üstünde kalan düşer."
            : "HARİTA DARALIYOR: kırmızı kareler sonraki turun aksiyon sonunda kopacak.";
        Bildirim.Goster(mesaj, new Color(1f, 0.35f, 0.3f));
    }

    void LateUpdate()
    {
        kullanilan = 0;
        YananKareSayisi = 0;
        if (gm != null && gm.Mac != null && !gm.Mac.Bitti && gm.Mac.DaralmaUyarisi)
        {
            float hiz = gm.Mac.BuTurKopacak ? hizliNabiz : yavasNabiz;
            float guc = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(Time.time * hiz));
            Color renk = uyariRengi;
            renk.a *= guc;
            foreach (Koordinat k in gm.Mac.KopacakKareler)
            {
                KareCiz(k, renk);
                YananKareSayisi++;
            }
        }
        for (int i = kullanilan; i < kareler.Count; i++) kareler[i].gameObject.SetActive(false);
    }

    private void KareCiz(Koordinat k, Color renk)
    {
        if (kullanilan >= kareler.Count)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "DaralmaUyarisi";
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(transform, false);
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            float boy = GridManager.instance.kareBoyutu * 0.96f;
            q.transform.localScale = new Vector3(boy, boy, 1f);
            Renderer yeni = q.GetComponent<Renderer>();
            yeni.shadowCastingMode = ShadowCastingMode.Off;
            yeni.receiveShadows = false;
            kareler.Add(yeni);
        }
        Renderer r = kareler[kullanilan++];
        r.gameObject.SetActive(true);
        Vector3 p = GridManager.instance.DunyaKonumu(k);
        r.transform.position = new Vector3(p.x, zeminUstu + 0.008f, p.z);
        if (malzeme == null) malzeme = SaydamMalzeme();
        r.sharedMaterial = malzeme;
        blok.SetColor("_BaseColor", renk);
        r.SetPropertyBlock(blok);
    }

    private static Material SaydamMalzeme()
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        return m;
    }

    // ---------- Kopma ----------

    private void EtkilerOldu(List<EtkiOlayi> etkiler)
    {
        foreach (EtkiOlayi e in etkiler)
        {
            if (e.Tip == OlayTipi.HaritaDaraldi && e.Kareler != null)
            {
                foreach (Koordinat k in e.Kareler) KareyiDusur(k);
                Bildirim.Goster("Harita daraldı!", new Color(1f, 0.35f, 0.3f));
            }
            else if (e.Tip == OlayTipi.Dustu)
            {
                GridMovement piyon = gm.PiyonGetir(e.OyuncuNo);
                if (piyon != null) StartCoroutine(Dusur(piyon.gameObject, sil: false));
            }
        }
    }

    // Karenin görünen parçaları kopyalanıp aşağı düşürülür, kare hemen çukur olur
    private void KareyiDusur(Koordinat k)
    {
        Tile tile = GridManager.instance.KareGetir(k);
        if (tile == null) return;
        foreach (GameObject parca in new[] { tile.floorVisual, tile.blockVisual, tile.wallNorth, tile.wallSouth, tile.wallEast, tile.wallWest })
        {
            if (parca == null || !parca.activeInHierarchy) continue;
            GameObject kopya = Instantiate(parca, parca.transform.position, parca.transform.rotation);
            kopya.transform.localScale = parca.transform.lossyScale;
            foreach (Collider c in kopya.GetComponentsInChildren<Collider>()) Destroy(c);
            StartCoroutine(Dusur(kopya, sil: true, gecikme: Random.Range(0f, 0.25f)));
        }
        tile.ModeldenAyarla(KareTipi.Cukur, Kenar.Yok);
    }

    private IEnumerator Dusur(GameObject nesne, bool sil, float gecikme = 0f)
    {
        var hareket = nesne.GetComponent<GridMovement>();
        if (hareket != null) hareket.enabled = false; // hedef karesine geri çekmesin
        if (gecikme > 0f) yield return new WaitForSeconds(gecikme);

        Vector3 bas = nesne.transform.position;
        Quaternion donus = nesne.transform.rotation;
        Vector3 eksen = Random.onUnitSphere;
        float aci = Random.Range(20f, 60f);
        float t = 0f;
        while (t < dusmeSuresi && nesne != null)
        {
            t += Time.deltaTime;
            float u = t / dusmeSuresi;
            nesne.transform.position = bas + Vector3.down * (dusmeMesafesi * u * u);
            nesne.transform.rotation = donus * Quaternion.AngleAxis(aci * u, eksen);
            yield return null;
        }
        if (nesne == null) yield break;
        if (sil) Destroy(nesne);
        else nesne.SetActive(false);
    }
}
