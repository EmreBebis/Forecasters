using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Forecasters.Kurallar;

// Kart etkilerinin görünümü:
// - Piyonların üstünde can / kalkan ve durumlar (Yansıtıcı, Mana, Delici, İzli, Kör, İşaretli)
// - Uçan yazılar: hasar, kalkanın emdiği, yansıtma, ıska, sersem, AP silme/çalma, tuzak
// - Aksiyon boyu alanlar, tuzaklar ve bekleyen Gecikmeli Yıldırım haritada
// - Oynanan kartın adı karakterin üstünde
// - Anlık alan saldırılarında (koni, 2x2, kalıntı patlaması, Gecikmeli) taranan kareler yanıp söner
// - Mermi / lazer atışında nişancıdan çıkıp gerçek yolunu (sekmeler dahil) izleyen ışın, ucunda isabet / engel
// - Sağdaki karakter panelinde iki oyuncunun durumu
// - Maç sonu ekranı ve "Yeniden başla"
// Sahneye elle eklenmez: GameManager olan sahnede kendiliğinden kurulur.
public class SavasGorseli : MonoBehaviour
{
    public Color oyuncu1Rengi = new Color(0.2f, 0.45f, 1f, 1f);
    public Color oyuncu2Rengi = new Color(1f, 0.25f, 0.2f, 1f);
    public Color alanRengi = new Color(1f, 0.5f, 0.1f, 0.5f);
    public Color yildirimRengi = new Color(1f, 0.95f, 0.2f, 0.55f);
    public Color girdapRengi = new Color(0.6f, 0.25f, 1f, 0.45f);
    public Color pelerinRengi = new Color(0.55f, 0.95f, 1f, 0.5f);
    public Color baltaRengi = new Color(0.82f, 0.86f, 0.92f, 0.7f);
    public float yaziSuresi = 1.3f;
    public float isinSuresi = 1.0f;
    public float isinUcusSuresi = 0.22f;   // ışının nişancıdan bitiş noktasına varması
    public float isinKalinligi = 0.1f;
    public float parlamaSuresi = 0.9f;

    private GameManager gm;
    private float zeminUstu = 0.05f;
    private readonly TextMeshPro[] piyonYazilari = new TextMeshPro[2];
    private TextMeshProUGUI panelYazisi;
    private GameObject sonEkrani;

    private class UcanYazi { public TextMeshPro Yazi; public Vector3 Baslangic; public float Zaman; }
    private readonly List<UcanYazi> ucanYazilar = new List<UcanYazi>();

    private class Isin { public LineRenderer Hale, Cekirdek; public List<Vector3> Tam; public Color Renk; public float Zaman; }
    private readonly List<Isin> isinlar = new List<Isin>();

    // Yanıp sönen kareler (alan saldırısı, isabet)
    private class Parlama { public List<Koordinat> Kareler; public Koordinat? Vurulan; public Color Renk; public float Zaman; public float Sure; }
    private readonly List<Parlama> parlamalar = new List<Parlama>();

    private readonly List<Renderer> kareler = new List<Renderer>();
    private int kullanilanKare;
    private Material kareMalzemesi;
    private MaterialPropertyBlock kareBlok;

    // Testler için
    public int SonGosterilenOlaySayisi { get; private set; }
    public bool SonEkraniAcik => sonEkrani != null && sonEkrani.activeSelf;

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
        if (FindAnyObjectByType<GameManager>() == null || FindAnyObjectByType<SavasGorseli>() != null) return;
        new GameObject("SavasGorseli").AddComponent<SavasGorseli>();
    }

    void Start()
    {
        gm = GameManager.instance;
        if (gm == null) return;
        gm.EtkilerOldu += EtkileriGoster;
        gm.MacBitti += MacBitti;

        Tile ornek = GridManager.instance.KareGetir(new Koordinat(0, 0));
        if (ornek != null && ornek.floorVisual != null)
        {
            Renderer r = ornek.floorVisual.GetComponent<Renderer>();
            if (r != null) zeminUstu = r.bounds.max.y;
        }

        for (int no = 1; no <= 2; no++) piyonYazilari[no - 1] = DunyaYazisi($"Durum_Oyuncu{no}", 2.4f);
        PaneliKur();
    }

    void OnDestroy()
    {
        if (gm != null)
        {
            gm.EtkilerOldu -= EtkileriGoster;
            gm.MacBitti -= MacBitti;
        }
    }

    void LateUpdate()
    {
        if (gm == null || gm.Mac == null) return;
        for (int no = 1; no <= 2; no++) PiyonYazisiGuncelle(no);
        PanelGuncelle();

        kullanilanKare = 0;
        AlanlariCiz();
        ParlamalariCiz();
        for (int i = kullanilanKare; i < kareler.Count; i++) kareler[i].gameObject.SetActive(false);

        UcanYazilariGuncelle();
        IsinlariGuncelle();
    }

    // ---------- Piyon üstü ----------

    private Color Renk(int no) => no == 1 ? oyuncu1Rengi : oyuncu2Rengi;

    private Vector3 PiyonUstu(int no, float ek = 0f)
    {
        GridMovement p = gm.PiyonGetir(no);
        if (p == null) return Vector3.zero;
        Renderer r = p.GetComponentInChildren<Renderer>();
        float ust = r != null ? r.bounds.max.y : p.transform.position.y + 0.5f;
        return new Vector3(p.transform.position.x, ust + 0.35f + ek, p.transform.position.z);
    }

    private static string Durumlar(OyuncuDurumu o, string ayrac)
    {
        var d = new List<string>();
        if (o.PelerinAktif) d.Add("Pelerin");
        if (o.YansiticiAktif) d.Add("Yansıtıcı");
        if (o.ManaKalkaniAktif) d.Add("Mana Kalkanı");
        if (o.DeliciHak > 0) d.Add($"Delici x{o.DeliciHak}");
        if (o.IzliBonus > 0) d.Add($"İzli +{o.IzliBonus}");
        if (o.KorEdildi) d.Add("Kör");
        if (o.FisekIsaretli) d.Add("İşaretli");
        if (o.MisillemeHasari > 0) d.Add($"Misilleme {o.MisillemeHasari}");
        if (o.ZirhAzaltma > 0) d.Add($"Zincir Zırh -{o.ZirhAzaltma}");
        if (o.Sarsilmaz) d.Add("Sarsılmaz");
        if (!o.BaltaElde) d.Add("Balta yerde");
        return string.Join(ayrac, d);
    }

    private static string CanKalkan(OyuncuDurumu o)
    {
        string s = $"{o.Hp}/{o.MaxHp} HP";
        if (o.Kalkan > 0) s += $"  <color=#7FD4FF>{o.Kalkan} kalkan{(o.AgirKalkan ? " (Ağır)" : "")}</color>";
        return s;
    }

    private void PiyonYazisiGuncelle(int no)
    {
        TextMeshPro y = piyonYazilari[no - 1];
        if (y == null) return;
        GridMovement piyon = gm.PiyonGetir(no);
        y.gameObject.SetActive(piyon != null && piyon.gameObject.activeInHierarchy); // düşen piyonun yazısı kalmasın
        if (!y.gameObject.activeSelf) return;
        OyuncuDurumu o = gm.OyuncuGetir(no);
        string durum = Durumlar(o, ", ");
        y.text = durum.Length > 0 ? $"{CanKalkan(o)}\n<size=75%>{durum}</size>" : CanKalkan(o);
        y.color = Color.Lerp(Renk(no), Color.white, 0.55f);
        y.transform.position = PiyonUstu(no);
        if (Camera.main != null) y.transform.rotation = Camera.main.transform.rotation;
    }

    // ---------- Sağ panel ----------

    private void PaneliKur()
    {
        GameObject panel = GameObject.Find("KarakterStats_Panel");
        if (panel == null) return;
        foreach (TextMeshProUGUI t in panel.GetComponentsInChildren<TextMeshProUGUI>(true)) t.gameObject.SetActive(false);

        // Panel ölçeği eğik (x ve y farklı) olduğu için yazı panelin içine değil, Canvas'a panelin kapladığı yere konur
        Canvas canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
        var canvasRt = (RectTransform)canvas.transform;
        var koseler = new Vector3[4];
        ((RectTransform)panel.transform).GetWorldCorners(koseler);
        Vector2 min = canvasRt.InverseTransformPoint(koseler[0]);
        Vector2 max = canvasRt.InverseTransformPoint(koseler[2]);

        var go = new GameObject("SavasDurumu", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        go.transform.SetSiblingIndex(panel.transform.GetSiblingIndex() + 1);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = (min + max) * 0.5f;
        rt.sizeDelta = (max - min) - new Vector2(24f, 24f);
        panelYazisi = go.AddComponent<TextMeshProUGUI>();
        panelYazisi.fontSize = 22;
        panelYazisi.alignment = TextAlignmentOptions.TopLeft;
        panelYazisi.raycastTarget = false;
        panelYazisi.textWrappingMode = TextWrappingModes.Normal;
    }

    private void PanelGuncelle()
    {
        if (panelYazisi == null) return;
        var sb = new System.Text.StringBuilder();
        for (int no = 1; no <= 2; no++)
        {
            OyuncuDurumu o = gm.OyuncuGetir(no);
            string renk = ColorUtility.ToHtmlStringRGB(Color.Lerp(Renk(no), Color.white, 0.4f));
            string karakter = Karakterler.Ad(o.Karakter);
            sb.Append($"<color=#{renk}><b>Oyuncu {no}</b> {karakter}</color>\n");
            sb.Append($"{CanKalkan(o)}\n");
            string durum = Durumlar(o, "\n");
            if (durum.Length > 0) sb.Append($"<size=80%>{durum}</size>\n");
            if (o.Yetenek != AktifYetenek.Yok)
            {
                string hazir = o.YetenekBeklemesi > 0 ? $"<color=#FFB060>{o.YetenekBeklemesi} tur sonra</color>" : "<color=#8CFF9E>hazır</color>";
                sb.Append($"<size=80%>{Yetenekler.Ad(o.Yetenek)}: {hazir}</size>\n");
            }
            sb.Append("\n");
        }
        int? kalan = gm.Mac.KopmayaKalanTur;
        if (kalan.HasValue && !gm.Mac.Bitti)
        {
            string ne = gm.Mac.KopanHalka == 0 ? "Daralma" : "Sonraki halka";
            string zaman = kalan.Value <= 0 ? "bu aksiyonun sonunda" : $"{kalan.Value} tur sonra";
            sb.Append($"<color=#D8281E><b>{ne}:</b> {zaman}</color>\n");
        }
        panelYazisi.text = sb.ToString();
    }

    // ---------- Haritadaki alanlar ----------

    private void AlanlariCiz()
    {
        Mac mac = gm.Mac;
        foreach (AlanEtkisi alan in mac.Alanlar)
        {
            Color renk = Color.Lerp(alanRengi, Renk(alan.SahipNo), 0.3f);
            renk.a = alanRengi.a;
            foreach (Koordinat k in alan.Kareler) KareCiz(k, renk, 0.015f);
        }
        foreach (Tuzak t in mac.Tuzaklar)
        {
            // Rakibe görünmez (çevrim içinde gizlenecek); aynı ekranda soluk gösterilir
            Color renk = Renk(t.SahipNo);
            renk.a = 0.22f;
            KareCiz(t.Kare, renk, 0.016f);
        }
        foreach (Hamle g in mac.BekleyenGecikmeliler) KareCiz(g.Hedef, yildirimRengi, 0.017f);

        // Muhafız: yerdeki balta (gümüş, hafif nabız)
        for (int no = 1; no <= 2; no++)
        {
            OyuncuDurumu o = gm.OyuncuGetir(no);
            if (o.BaltaElde) continue;
            Color c = Color.Lerp(baltaRengi, Renk(no), 0.25f);
            c.a *= 0.75f + 0.25f * Mathf.Sin(Time.time * 6f);
            KareCiz(o.BaltaKaresi, c, 0.022f);
        }

        // Kozmik Girdap: nabız gibi atan mor alan, merkezi daha koyu; rakip yakalanınca daha parlak
        float nabiz = 0.75f + 0.25f * Mathf.Sin(Time.time * 5f);
        foreach (Girdap g in mac.Girdaplar)
        {
            Color c = girdapRengi;
            c.a *= nabiz * (g.Isaretli ? 1.5f : 1f);
            foreach (Koordinat k in g.Kareler) KareCiz(k, c, 0.018f);
            Color merkez = c;
            merkez.a = Mathf.Min(1f, c.a + 0.25f);
            KareCiz(g.Merkez, merkez, 0.019f);
        }

        // Taktiksel Pelerin: açıkken piyonun altında hafif ışıltı
        for (int no = 1; no <= 2; no++)
        {
            if (!gm.OyuncuGetir(no).PelerinAktif) continue;
            GridMovement p = gm.PiyonGetir(no);
            if (p == null) continue;
            Color c = pelerinRengi;
            c.a *= 0.6f + 0.4f * Mathf.Sin(Time.time * 4f);
            KareCiz(p.Konum, c, 0.021f);
        }
    }

    private void KareCiz(Koordinat k, Color renk, float ek)
    {
        if (kullanilanKare >= kareler.Count)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "SavasKaresi";
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(transform, false);
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            float boy = GridManager.instance.kareBoyutu * 0.86f;
            q.transform.localScale = new Vector3(boy, boy, 1f);
            Renderer r = q.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            kareler.Add(r);
        }
        Renderer kare = kareler[kullanilanKare++];
        kare.gameObject.SetActive(true);
        Vector3 p = GridManager.instance.DunyaKonumu(k);
        kare.transform.position = new Vector3(p.x, zeminUstu + 0.01f + ek, p.z);
        // Tek malzeme, renk kare başına: sönen parlamalar her karede yeni malzeme üretmesin
        if (kareMalzemesi == null) kareMalzemesi = SaydamMalzeme();
        if (kareBlok == null) kareBlok = new MaterialPropertyBlock();
        kare.sharedMaterial = kareMalzemesi;
        kareBlok.SetColor("_BaseColor", renk);
        kare.SetPropertyBlock(kareBlok);
    }

    // ---------- Parlamalar ----------

    private void ParlamaEkle(List<Koordinat> kareler, Color renk, Koordinat? vurulan = null, float gecikme = 0f, float sure = -1f)
    {
        if (kareler == null || kareler.Count == 0) return;
        parlamalar.Add(new Parlama
        {
            Kareler = new List<Koordinat>(kareler), Vurulan = vurulan, Renk = renk,
            Zaman = Time.time + gecikme, Sure = sure > 0f ? sure : parlamaSuresi
        });
    }

    // Kısa bir parlayıp sönme: ilk anda hızla yanar, sonra yavaşça kaybolur
    private void ParlamalariCiz()
    {
        for (int i = parlamalar.Count - 1; i >= 0; i--)
        {
            Parlama p = parlamalar[i];
            float t = (Time.time - p.Zaman) / p.Sure;
            if (t < 0f) continue;
            if (t >= 1f)
            {
                parlamalar.RemoveAt(i);
                continue;
            }
            float guc = t < 0.12f ? t / 0.12f : 1f - (t - 0.12f) / 0.88f;
            Color renk = p.Renk;
            renk.a = p.Renk.a * guc;
            foreach (Koordinat k in p.Kareler) KareCiz(k, renk, 0.02f);
            if (p.Vurulan.HasValue)
            {
                Color beyaz = new Color(1f, 1f, 1f, 0.75f * guc);
                KareCiz(p.Vurulan.Value, beyaz, 0.022f);
            }
        }
    }

    private Material SaydamMalzeme()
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

    // ---------- Olaylar ----------

    private static readonly Color Kirmizi = new Color(1f, 0.3f, 0.25f);
    private static readonly Color Mavi = new Color(0.5f, 0.85f, 1f);
    private static readonly Color Sari = new Color(1f, 0.9f, 0.3f);
    private static readonly Color Mor = new Color(0.8f, 0.5f, 1f);
    private static readonly Color Gri = new Color(0.8f, 0.8f, 0.8f);

    private Vector3 KareUstu(Koordinat k) => GridManager.instance.DunyaKonumu(k) + Vector3.up * (zeminUstu + 0.6f);

    public void EtkileriGoster(List<EtkiOlayi> etkiler)
    {
        SonGosterilenOlaySayisi = etkiler.Count;
        var sira = new int[3]; // aynı oyuncuya üst üste binmesin
        foreach (EtkiOlayi e in etkiler)
        {
            int no = Mathf.Clamp(e.OyuncuNo, 0, 2);
            Vector3 Ust() => PiyonUstu(e.OyuncuNo, 0.35f + 0.35f * sira[no]++);
            switch (e.Tip)
            {
                case OlayTipi.Hasar:
                    if (e.Miktar > 0) Yazi(Ust(), $"-{e.Miktar}", Kirmizi, 1.4f);
                    if (e.Sonuc != null && e.Sonuc.KalkanEmdi > 0) Yazi(Ust(), $"kalkan -{e.Sonuc.KalkanEmdi}", Mavi, 0.9f);
                    if (e.Sonuc != null && e.Sonuc.ApDustu > 0) Yazi(Ust(), $"-{e.Sonuc.ApDustu} AP (Mana)", Mor, 0.9f);
                    if (e.Sonuc != null && e.Sonuc.KalkanKirildi) Yazi(Ust(), "KALKAN KIRILDI", Mavi, 1.1f);
                    if (e.Miktar == 0 && (e.Sonuc == null || (e.Sonuc.KalkanEmdi == 0 && e.Sonuc.ApDustu == 0)))
                        Yazi(Ust(), "0", Gri, 1f);
                    break;
                case OlayTipi.Yansitildi:
                    Yazi(Ust(), "YANSITILDI", Mavi, 1.1f);
                    break;
                case OlayTipi.Iskaladi:
                    if (!AtisMi(e.Kart)) Yazi(KareUstu(e.Kare), "ıska", Gri, 0.9f); // atışta ışının ucunda yazılır
                    break;
                case OlayTipi.Stun:
                    Yazi(Ust(), "SERSEM!", Sari, 1.2f);
                    break;
                case OlayTipi.KuyruktanSilindi:
                    Yazi(Ust(), e.Miktar > 0 ? $"hamle düştü (+{e.Miktar} AP sonraki tur)" : "hamle düştü", Gri, 0.85f);
                    break;
                case OlayTipi.ApSilindi:
                    Yazi(Ust(), $"-{e.Miktar} AP", Mor, 1.1f);
                    break;
                case OlayTipi.ApCalindi:
                    Yazi(Ust(), $"{e.Miktar} AP çalındı", Mor, 1f);
                    break;
                case OlayTipi.Iyilesti:
                    Yazi(Ust(), e.Miktar > 0 ? $"+{e.Miktar} HP" : "can dolu", new Color(0.45f, 1f, 0.5f), 1.2f);
                    break;
                case OlayTipi.Buff:
                    Yazi(Ust(), e.Miktar > 0 ? $"+{e.Miktar} kalkan" : CardManager.KartAdi(e.Kart), Mavi, 1f);
                    break;
                case OlayTipi.IzliIsaret:
                    Yazi(Ust(), $"İZLİ +{e.Miktar}", Sari, 1f);
                    break;
                case OlayTipi.KorEdildi:
                    Yazi(Ust(), "KÖR", Mor, 1.1f);
                    break;
                case OlayTipi.FisekIsaretledi:
                    Yazi(Ust(), "İŞARETLENDİ", Sari, 1f);
                    break;
                case OlayTipi.TuzakTetiklendi:
                    Yazi(Ust(), "TUZAK!", Kirmizi, 1.1f);
                    ParlamaEkle(new List<Koordinat> { e.Kare }, ParlamaRengi(e.KaynakNo), e.Kare);
                    break;
                case OlayTipi.KartOynandi:
                    Yazi(Ust(), CardManager.KartAdi(e.Kart), Color.Lerp(Renk(e.KaynakNo), Color.white, 0.5f), 0.95f);
                    break;
                case OlayTipi.AlanVurdu:
                    {
                        Koordinat? vurulan = e.Miktar > 0 && e.OyuncuNo > 0 ? gm.OyuncuGetir(e.OyuncuNo).Konum : (Koordinat?)null;
                        ParlamaEkle(e.Kareler, ParlamaRengi(e.KaynakNo), vurulan);
                        break;
                    }
                case OlayTipi.AlanKuruldu:
                    {
                        Color c = ParlamaRengi(e.KaynakNo);
                        c.a *= 0.7f;
                        ParlamaEkle(e.Kareler, c, null, 0f, 0.6f);
                        break;
                    }
                case OlayTipi.KalintiPatladi:
                    if (e.Kareler != null)
                        foreach (Koordinat k in e.Kareler) Yazi(KareUstu(k), "PATLAMA", Mor, 1f);
                    break;
                case OlayTipi.Atis:
                    IsinCiz(e);
                    break;
                case OlayTipi.Dustu:
                    Yazi(Ust(), "DÜŞTÜ", Kirmizi, 1.4f);
                    break;
                case OlayTipi.YetenekKullanildi:
                    if (e.Hamle != null && e.Hamle.Yetenek != AktifYetenek.Sicrayis)
                        Yazi(Ust(), Yetenekler.Ad(e.Hamle.Yetenek), Color.Lerp(Renk(e.KaynakNo), Color.white, 0.5f), 1.05f);
                    if (e.Kareler != null)
                    {
                        Color c = girdapRengi;
                        c.a = 0.8f;
                        ParlamaEkle(e.Kareler, c, null, 0f, 0.7f);
                    }
                    break;
                case OlayTipi.TehditAlani:
                    Yazi(Ust(), "TEHDİT", new Color(1f, 0.6f, 0.3f), 0.8f);
                    break;
                case OlayTipi.BaltaDustu:
                    Yazi(KareUstu(e.Kare), "BALTA", baltaRengi, 0.95f);
                    break;
                case OlayTipi.BaltaAlindi:
                    Yazi(Ust(), "BALTA ALINDI", baltaRengi, 0.9f);
                    break;
                case OlayTipi.BaltaDondu:
                    {
                        Koordinat? vurulan = e.Miktar > 0 && e.OyuncuNo > 0 ? gm.OyuncuGetir(e.OyuncuNo).Konum : (Koordinat?)null;
                        Color c = baltaRengi;
                        c.a = 0.75f;
                        if (e.Kareler != null) ParlamaEkle(e.Kareler, c, vurulan, 0f, 0.6f);
                        Yazi(PiyonUstu(e.KaynakNo, 0.35f + 0.35f * sira[Mathf.Clamp(e.KaynakNo, 0, 2)]++), "BALTA DÖNDÜ", baltaRengi, 0.85f);
                        break;
                    }
                case OlayTipi.Cekildi:
                    {
                        Color c = ParlamaRengi(e.KaynakNo);
                        var iki = new List<Koordinat> { e.Kare };
                        if (e.Kareler != null) iki.AddRange(e.Kareler);
                        ParlamaEkle(iki, c, e.Kare, 0f, 0.8f);
                        Yazi(Ust(), "ÇEKİLDİ", Sari, 1.1f);
                        break;
                    }
                case OlayTipi.EngelYikildi:
                    if (e.Kareler != null)
                    {
                        Harita h = gm.Mac.Harita;
                        foreach (Koordinat k in e.Kareler)
                        {
                            Tile t = GridManager.instance.KareGetir(k);
                            if (t != null) t.ModeldenAyarla(h.KareTipiAl(k), h.DuvarlariAl(k));
                        }
                    }
                    Yazi(Ust(), "DUVAR YIKILDI", Sari, 1f);
                    break;
                case OlayTipi.MisillemeVurdu:
                    Yazi(Ust(), "MİSİLLEME", new Color(1f, 0.55f, 0.3f), 1.1f);
                    break;
                case OlayTipi.KalkanlarKirildi:
                    Yazi(Ust(), "KALKANLAR KIRILDI", Mavi, 1.05f);
                    break;
                case OlayTipi.BaltaYok:
                    Yazi(Ust(), e.Miktar > 0 ? "YUMRUK (yarı hasar)" : "BALTA YOK", Gri, 0.9f);
                    break;
                case OlayTipi.Sicradi:
                    {
                        Koordinat? vurulan = e.OyuncuNo > 0 ? gm.OyuncuGetir(e.OyuncuNo).Konum : (Koordinat?)null;
                        if (e.Kareler != null) ParlamaEkle(e.Kareler, ParlamaRengi(e.KaynakNo), vurulan);
                        Yazi(PiyonUstu(e.KaynakNo, 0.35f + 0.35f * sira[Mathf.Clamp(e.KaynakNo, 0, 2)]++),
                            e.Miktar == 1 ? "SIÇRAYIŞ: BALTA" : "SIÇRAYIŞ: KALKAN", Color.Lerp(Renk(e.KaynakNo), Color.white, 0.5f), 1.05f);
                        break;
                    }
                case OlayTipi.PelerinEngelledi:
                    Yazi(Ust(), "PELERİN", new Color(0.55f, 0.95f, 1f), 1.1f);
                    break;
                case OlayTipi.GirdapIsaretledi:
                    Yazi(Ust(), "GİRDAP!", Mor, 1.15f);
                    break;
                case OlayTipi.GirdapIsinladi:
                    {
                        Color c = girdapRengi;
                        c.a = 0.9f;
                        var iki = new List<Koordinat> { e.Kare };
                        if (e.Kareler != null) iki.AddRange(e.Kareler);
                        ParlamaEkle(iki, c, e.Kare, 0f, 1f);
                        Yazi(Ust(), "IŞINLANDI", Mor, 1.1f);
                        break;
                    }
            }
        }
    }

    private static bool AtisMi(CardData kart) =>
        kart != null && (kart.alanSekli == AlanSekli.MermiCizgisi || kart.alanSekli == AlanSekli.SekenLazer);

    // Alan saldırısının yanıp sönme rengi: büyüyü yapanın rengi, biraz açık
    private Color ParlamaRengi(int no)
    {
        Color c = no >= 1 && no <= 2 ? Color.Lerp(Renk(no), Color.white, 0.25f) : alanRengi;
        c.a = 0.8f;
        return c;
    }

    // Nişancıdan çıkıp merminin gerçek yolunu (sekmeler dahil) izleyen ışın.
    // Ucunda: isabet = kare parlar, engele çarptıysa "ENGEL", boşa gittiyse "ıska".
    private void IsinCiz(EtkiOlayi e)
    {
        if (e.KaynakNo < 1 || e.KaynakNo > 2 || e.Noktalar == null || e.Noktalar.Count < 2) return;
        float y = zeminUstu + 0.5f;
        List<Vector3> tam = AtisCizimi.Dunya(e.Noktalar, y);
        Color renk = Color.Lerp(Renk(e.KaynakNo), Color.white, 0.2f);

        LineRenderer hale = AtisCizimi.CizgiYap(transform, "AtisIsini_Hale");
        hale.widthMultiplier = isinKalinligi * 2f;
        LineRenderer cekirdek = AtisCizimi.CizgiYap(transform, "AtisIsini");
        cekirdek.widthMultiplier = isinKalinligi;
        isinlar.Add(new Isin { Hale = hale, Cekirdek = cekirdek, Tam = tam, Renk = renk, Zaman = Time.time });
        IsinGuncelle(isinlar[isinlar.Count - 1], 0f);

        Nokta son = e.Noktalar[e.Noktalar.Count - 1];
        Vector3 uc = AtisCizimi.Dunya(son, zeminUstu + 0.6f);
        if (e.Miktar > 0 && e.OyuncuNo > 0)
        {
            Koordinat vurulan = gm.OyuncuGetir(e.OyuncuNo).Konum;
            ParlamaEkle(new List<Koordinat> { vurulan }, ParlamaRengi(e.KaynakNo), vurulan, isinUcusSuresi, 0.7f);
            return;
        }
        bool hedefeVardi = System.Math.Abs(son.X - e.Kare.X) < 0.3 && System.Math.Abs(son.Z - e.Kare.Z) < 0.3;
        bool engel = e.Kart != null && e.Kart.alanSekli == AlanSekli.MermiCizgisi && !hedefeVardi;
        Yazi(uc, engel ? "ENGEL" : "ıska", engel ? Sari : Gri, 0.9f);
    }

    private void IsinGuncelle(Isin s, float gecen)
    {
        float oran = isinUcusSuresi <= 0f ? 1f : gecen / isinUcusSuresi;
        List<Vector3> gorunen = AtisCizimi.Kismi(s.Tam, oran);
        float t = gecen / isinSuresi;
        float alfa = t < 0.55f ? 1f : Mathf.Clamp01(1f - (t - 0.55f) / 0.45f);

        Color hale = s.Renk;
        hale.a = 0.35f * alfa;
        Color cekirdek = Color.Lerp(s.Renk, Color.white, 0.55f);
        cekirdek.a = alfa;
        foreach (var (lr, c) in new[] { (s.Hale, hale), (s.Cekirdek, cekirdek) })
        {
            if (lr == null) continue;
            lr.positionCount = gorunen.Count;
            lr.SetPositions(gorunen.ToArray());
            lr.startColor = lr.endColor = c;
        }
    }

    private void IsinlariGuncelle()
    {
        for (int i = isinlar.Count - 1; i >= 0; i--)
        {
            Isin s = isinlar[i];
            float gecen = Time.time - s.Zaman;
            if (gecen >= isinSuresi || s.Cekirdek == null)
            {
                if (s.Hale != null) Destroy(s.Hale.gameObject);
                if (s.Cekirdek != null) Destroy(s.Cekirdek.gameObject);
                isinlar.RemoveAt(i);
                continue;
            }
            IsinGuncelle(s, gecen);
        }
    }

    // ---------- Uçan yazılar ----------

    private TextMeshPro DunyaYazisi(string ad, float boyut)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(transform, false);
        var t = go.AddComponent<TextMeshPro>();
        t.fontSize = boyut;
        t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta = new Vector2(5f, 1f);
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(0, 0, 0, 255);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.isOverlay = true;
        return t;
    }

    private void Yazi(Vector3 konum, string metin, Color renk, float olcek)
    {
        TextMeshPro t = DunyaYazisi("UcanYazi", 3.2f * olcek);
        t.text = metin;
        t.color = renk;
        t.transform.position = konum;
        if (Camera.main != null) t.transform.rotation = Camera.main.transform.rotation;
        ucanYazilar.Add(new UcanYazi { Yazi = t, Baslangic = konum, Zaman = Time.time });
    }

    private void UcanYazilariGuncelle()
    {
        for (int i = ucanYazilar.Count - 1; i >= 0; i--)
        {
            UcanYazi u = ucanYazilar[i];
            float t = (Time.time - u.Zaman) / yaziSuresi;
            if (t >= 1f || u.Yazi == null)
            {
                if (u.Yazi != null) Destroy(u.Yazi.gameObject);
                ucanYazilar.RemoveAt(i);
                continue;
            }
            u.Yazi.transform.position = u.Baslangic + Vector3.up * (0.7f * t);
            if (Camera.main != null) u.Yazi.transform.rotation = Camera.main.transform.rotation;
            u.Yazi.alpha = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        }
    }

    // ---------- Maç sonu ----------

    private void MacBitti(int kazanan)
    {
        Canvas canvas = null;
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { canvas = c; break; }
        if (canvas == null) return;

        sonEkrani = new GameObject("MacSonu", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        sonEkrani.transform.SetParent(canvas.transform, false);
        sonEkrani.transform.SetAsLastSibling();
        var rt = (RectTransform)sonEkrani.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        sonEkrani.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

        var yGo = new GameObject("Sonuc", typeof(RectTransform));
        yGo.transform.SetParent(sonEkrani.transform, false);
        var yrt = (RectTransform)yGo.transform;
        yrt.anchoredPosition = new Vector2(0f, 80f);
        yrt.sizeDelta = new Vector2(1200f, 160f);
        var yazi = yGo.AddComponent<TextMeshProUGUI>();
        yazi.alignment = TextAlignmentOptions.Center;
        yazi.fontSize = 72;
        yazi.raycastTarget = false;
        if (kazanan == 0)
        {
            yazi.text = "BERABERE";
            yazi.color = Color.white;
        }
        else
        {
            yazi.text = $"OYUNCU {kazanan} KAZANDI";
            yazi.color = Color.Lerp(Renk(kazanan), Color.white, 0.3f);
        }

        RectTransform satir = Arayuz.Yatay(sonEkrani.transform, 20, 0, "Butonlar");
        satir.anchorMin = satir.anchorMax = new Vector2(0.5f, 0.5f);
        satir.anchoredPosition = new Vector2(0f, -70f);
        satir.sizeDelta = new Vector2(1000f, 70f);
        satir.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        Arayuz.Buton(satir, "Yeniden başla", YenidenBasla, Arayuz.Ana, 66, 290, 28);
        GecmisKaydi kayit = gm.GecmisKaydi;
        if (kayit != null)
        {
            Button fav = null;
            fav = Arayuz.Buton(satir, kayit.favori ? "Favoride" : "Haritayı favorile", () =>
            {
                HaritaGecmisiDeposu.Gecmis.FavoriDegistir(kayit.id);
                HaritaGecmisiDeposu.Kaydet();
                Arayuz.ButonYazisi(fav, kayit.favori ? "Favoride" : "Haritayı favorile");
                Arayuz.ButonRengi(fav, kayit.favori ? Arayuz.Secili : Arayuz.Ikincil);
            }, kayit.favori ? Arayuz.Secili : Arayuz.Ikincil, 66, 290, 28);
        }
        Arayuz.Buton(satir, "Ana menü", AnaMenuyeDon, Arayuz.Ikincil, 66, 290, 28);
    }

    public void AnaMenuyeDon()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(MacKurulumu.MenuSahnesi);
    }

    // Aynı harita ve aynı destelerle maçı baştan başlatır
    public void YenidenBasla()
    {
        if (gm != null && gm.Harita != null) MacKurulumu.Harita = gm.Harita.Kopya();
        Scene sahne = SceneManager.GetActiveScene();
        if (sahne.buildIndex >= 0)
        {
            SceneManager.LoadScene(sahne.buildIndex);
            return;
        }
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(sahne.path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
    }
}
