using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Forecasters.Kurallar;

// Seçili oyuncunun hamle kuyruğunu tick sırasıyla yuvarlaklar halinde gösterir
// (Figma: "sıraya eklenen hamle sayısı eklendikçe yuvarlaklar dolacak").
// Hareket = yön oku, kart = kartın baş harfleri.
public class KuyrukSeridi : MonoBehaviour
{
    public RectTransform yuvarlakAlani;
    public TextMeshProUGUI baslik;
    public float yuvarlakBoyutu = 34f;
    public Color oyuncu1Rengi = new Color(0.2f, 0.45f, 1f, 1f);
    public Color oyuncu2Rengi = new Color(1f, 0.25f, 0.2f, 1f);

    private readonly List<Image> yuvarlaklar = new List<Image>();
    private GameManager gm;
    private MouseController mc;
    private Sprite daire;
    private int sonOyuncu = -1;
    private int sonSayi = -1;
    private int sonImza;

    public int GosterilenSayi { get; private set; }

    void Start()
    {
        gm = GameManager.instance;
        mc = FindAnyObjectByType<MouseController>();
        daire = DaireYap(64);
    }

    void LateUpdate()
    {
        if (gm == null || gm.Mac == null || yuvarlakAlani == null) return;

        int no = mc != null && mc.seciliPiyon != null ? mc.seciliPiyon.oyuncuNo : 1;
        IReadOnlyList<Hamle> hamleler = gm.KuyrukGetir(no).Hamleler;

        int imza = 17;
        foreach (Hamle h in hamleler) imza = imza * 31 + h.GetHashCode();
        if (no == sonOyuncu && hamleler.Count == sonSayi && imza == sonImza) return;
        sonOyuncu = no;
        sonSayi = hamleler.Count;
        sonImza = imza;
        Ciz(no, hamleler);
    }

    private void Ciz(int no, IReadOnlyList<Hamle> hamleler)
    {
        Color renk = no == 1 ? oyuncu1Rengi : oyuncu2Rengi;
        if (baslik != null)
        {
            baslik.text = hamleler.Count == 0 ? $"Oyuncu {no} sırası: boş" : $"Oyuncu {no} sırası: {hamleler.Count} hamle";
            baslik.color = Color.Lerp(renk, Color.white, 0.5f);
        }

        while (yuvarlaklar.Count < hamleler.Count) yuvarlaklar.Add(YuvarlakYap());
        for (int i = 0; i < yuvarlaklar.Count; i++)
        {
            bool var = i < hamleler.Count;
            yuvarlaklar[i].gameObject.SetActive(var);
            if (!var) continue;
            Hamle h = hamleler[i];
            yuvarlaklar[i].color = h.Tip != HamleTipi.Hareket ? renk : Color.Lerp(renk, Color.white, 0.45f);
            yuvarlaklar[i].GetComponentInChildren<TextMeshProUGUI>().text = Kisaltma(h);
        }
        GosterilenSayi = hamleler.Count;
    }

    public static string Kisaltma(Hamle h)
    {
        if (h.Tip == HamleTipi.Hareket)
        {
            int dx = h.Hedef.X - h.Baslangic.X, dz = h.Hedef.Z - h.Baslangic.Z;
            if (dx > 0) return "→";
            if (dx < 0) return "←";
            if (dz > 0) return "↑";
            return "↓";
        }
        string ad = h.Tip == HamleTipi.Yetenek ? Yetenekler.Ad(h.Yetenek) : CardManager.KartAdi(h.Kart);
        string[] kelimeler = ad.Split(' ');
        string k = kelimeler.Length > 1 ? $"{kelimeler[0][0]}{kelimeler[1][0]}" : ad.Substring(0, Mathf.Min(2, ad.Length));
        return k.ToUpperInvariant();
    }

    // Kenarı yumuşatılmış beyaz daire
    private static Sprite DaireYap(int boyut)
    {
        var t = new Texture2D(boyut, boyut, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float r = boyut * 0.5f;
        var pikseller = new Color32[boyut * boyut];
        for (int y = 0; y < boyut; y++)
            for (int x = 0; x < boyut; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                byte a = (byte)(Mathf.Clamp01(r - d) * 255);
                pikseller[y * boyut + x] = new Color32(255, 255, 255, a);
            }
        t.SetPixels32(pikseller);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, boyut, boyut), new Vector2(0.5f, 0.5f));
    }

    private Image YuvarlakYap()
    {
        var go = new GameObject("Yuvarlak", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        go.transform.SetParent(yuvarlakAlani, false);
        var le = go.GetComponent<LayoutElement>();
        le.preferredWidth = le.preferredHeight = yuvarlakBoyutu;
        le.minWidth = le.minHeight = 16f;
        var img = go.GetComponent<Image>();
        img.sprite = daire;
        img.raycastTarget = false;

        var yGo = new GameObject("Yazi", typeof(RectTransform));
        yGo.transform.SetParent(go.transform, false);
        var rt = (RectTransform)yGo.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = yGo.AddComponent<TextMeshProUGUI>();
        t.alignment = TextAlignmentOptions.Center;
        t.fontSize = 15;
        t.fontStyle = FontStyles.Bold;
        t.color = Color.white;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(0, 0, 0, 255);
        t.raycastTarget = false;
        return img;
    }
}
