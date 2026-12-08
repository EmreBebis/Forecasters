using UnityEngine;
using Forecasters.Kurallar;

// Sahnedeki karelerden Harita modelini kurar ve dünya konumu <-> kare koordinatı dönüşümlerini yapar.
public class GridManager : MonoBehaviour
{
    public static GridManager instance;

    [Header("Harita Boyutu")]
    public int genislik = 10;
    public int uzunluk = 10;
    public float kareBoyutu = 1f;

    [Header("Editörde Harita Oluşturma")]
    public GameObject tilePrefab;

    public Harita Model { get; private set; }
    private Tile[,] kareler;

    void Awake()
    {
        instance = this;
        ModeliOku();
    }

    // Sahnedeki Tile objelerini okuyup kural modelini kurar
    public void ModeliOku()
    {
        Model = new Harita(genislik, uzunluk);
        kareler = new Tile[genislik, uzunluk];

        foreach (Tile t in GetComponentsInChildren<Tile>(true))
        {
            Koordinat k = DunyadanKoordinat(t.transform.position);
            if (!Model.SinirIcinde(k))
            {
                Debug.LogWarning($"{t.name} harita sınırı dışında ({k}), yok sayıldı.");
                continue;
            }
            kareler[k.X, k.Z] = t;
            Model.KareTipiAyarla(k, t.ModelTipi);
            Model.DuvarEkle(k, t.ModelDuvarlari);
        }
    }

    // Kaydedilmiş / üretilmiş haritayı sahnedeki karelere uygular ve modeli yeniden kurar.
    // Kareler sahnede yoksa prefab'tan yaratılır.
    public void VeriyiUygula(HaritaVerisi v)
    {
        if (v == null || !v.GecerliMi) return;
        genislik = v.genislik;
        uzunluk = v.uzunluk;
        Harita h = v.HaritaKur();
        var mevcut = new Tile[genislik, uzunluk];
        foreach (Tile t in GetComponentsInChildren<Tile>(true))
        {
            Koordinat k = DunyadanKoordinat(t.transform.position);
            if (h.SinirIcinde(k)) mevcut[k.X, k.Z] = t;
            else t.gameObject.SetActive(false);
        }

        for (int x = 0; x < genislik; x++)
            for (int z = 0; z < uzunluk; z++)
            {
                Tile t = mevcut[x, z];
                if (t == null)
                {
                    if (tilePrefab == null) continue;
                    GameObject yeni = Instantiate(tilePrefab, new Vector3(x * kareBoyutu, 0, z * kareBoyutu), Quaternion.identity, transform);
                    yeni.name = $"Kare_{x}_{z}";
                    t = yeni.GetComponent<Tile>();
                    if (t == null) continue;
                }
                var k = new Koordinat(x, z);
                t.ModeldenAyarla(h.KareTipiAl(k), h.DuvarlariAl(k));
            }
        ModeliOku();
    }

    // Sahnedeki haritanın kaydı (doğma noktaları verilir)
    public HaritaVerisi SahneVerisi(Koordinat dogma1, Koordinat dogma2) => HaritaVerisi.Kaydet(Model, dogma1, dogma2);

    public Tile KareGetir(Koordinat k)
    {
        if (Model == null || !Model.SinirIcinde(k)) return null;
        return kareler[k.X, k.Z];
    }

    public Vector3 DunyaKonumu(Koordinat k, float y = 0f)
    {
        return new Vector3(k.X * kareBoyutu, y, k.Z * kareBoyutu);
    }

    public Koordinat DunyadanKoordinat(Vector3 p)
    {
        return new Koordinat(Mathf.RoundToInt(p.x / kareBoyutu), Mathf.RoundToInt(p.z / kareBoyutu));
    }

    [ContextMenu("Haritayi Olustur")]
    public void HaritaOlustur()
    {
        while (transform.childCount > 0)
        {
            DestroyImmediate(transform.GetChild(0).gameObject);
        }

        for (int x = 0; x < genislik; x++)
        {
            for (int z = 0; z < uzunluk; z++)
            {
                GameObject yeniKare = Instantiate(tilePrefab, new Vector3(x * kareBoyutu, 0, z * kareBoyutu), Quaternion.identity);
                yeniKare.name = $"Kare_{x}_{z}";
                yeniKare.transform.SetParent(transform);

                Tile tileScript = yeniKare.GetComponent<Tile>();
                if (tileScript != null) tileScript.Init(x, z);
            }
        }
    }
}
