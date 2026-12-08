using UnityEngine;
using Forecasters.Kurallar;

// Sahnedeki tek bir kare. Tipi ve kenar duvarları Inspector'dan ayarlanır;
// oyun başında GridManager bu bilgileri Harita modeline okur.
public class Tile : MonoBehaviour
{
    public enum TileType { Normal, Cukur, TamBlok }

    [Header("Karenin Durumu")]
    public TileType kareTipi = TileType.Normal;

    [Header("Kenar Duvarları")]
    public bool kuzeyDuvar;
    public bool guneyDuvar;
    public bool doguDuvar;
    public bool batiDuvar;

    [Header("Görsel Referanslar")]
    public GameObject floorVisual;
    public GameObject blockVisual;
    public GameObject wallNorth;
    public GameObject wallSouth;
    public GameObject wallEast;
    public GameObject wallWest;

    [Header("Materyaller (Sahnede Sürükle Bırak)")]
    public Material matZemin1;
    public Material matZemin2;
    public Material matEngel;
    public Material matDuvar;

    public KareTipi ModelTipi
    {
        get
        {
            switch (kareTipi)
            {
                case TileType.Cukur: return KareTipi.Cukur;
                case TileType.TamBlok: return KareTipi.TamBlok;
                default: return KareTipi.Normal;
            }
        }
    }

    public Kenar ModelDuvarlari
    {
        get
        {
            Kenar k = Kenar.Yok;
            if (kuzeyDuvar) k |= Kenar.Kuzey;
            if (guneyDuvar) k |= Kenar.Guney;
            if (doguDuvar) k |= Kenar.Dogu;
            if (batiDuvar) k |= Kenar.Bati;
            return k;
        }
    }

    // Kural modelindeki tip ve duvarlarla kareyi ayarlar (rastgele / kayıtlı harita)
    public void ModeldenAyarla(KareTipi tip, Kenar duvar)
    {
        kareTipi = tip == KareTipi.TamBlok ? TileType.TamBlok : tip == KareTipi.Cukur ? TileType.Cukur : TileType.Normal;
        kuzeyDuvar = (duvar & Kenar.Kuzey) != 0;
        guneyDuvar = (duvar & Kenar.Guney) != 0;
        doguDuvar = (duvar & Kenar.Dogu) != 0;
        batiDuvar = (duvar & Kenar.Bati) != 0;
        GorselleriGuncelle();
    }

    // GridManager kareyi yaratırken çağırır (konum zaten verilmiş olur)
    public void Init(int x, int z)
    {
        GorselleriGuncelle();
    }

    // OnValidate içinde SetActive uyarı ürettiği için güncelleme bir sonraki editör karesine ertelenir
    private void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null) GorselleriGuncelle();
        };
#endif
    }

    public void GorselleriGuncelle()
    {
        // Satranç deseni için koordinat konumdan hesaplanır
        int gx = Mathf.RoundToInt(transform.position.x);
        int gz = Mathf.RoundToInt(transform.position.z);

        if (floorVisual != null)
        {
            floorVisual.SetActive(kareTipi == TileType.Normal);
            MeshRenderer mr = floorVisual.GetComponent<MeshRenderer>();
            if (mr != null && matZemin1 != null && matZemin2 != null)
            {
                mr.sharedMaterial = ((gx + gz) % 2 == 0) ? matZemin1 : matZemin2;
            }
        }

        if (blockVisual != null)
        {
            blockVisual.SetActive(kareTipi == TileType.TamBlok);
            MeshRenderer mr = blockVisual.GetComponent<MeshRenderer>();
            if (mr != null && matEngel != null) mr.sharedMaterial = matEngel;
        }

        DuvarAyarla(wallNorth, kuzeyDuvar);
        DuvarAyarla(wallSouth, guneyDuvar);
        DuvarAyarla(wallEast, doguDuvar);
        DuvarAyarla(wallWest, batiDuvar);
    }

    private void DuvarAyarla(GameObject duvarObj, bool aktifMi)
    {
        if (duvarObj == null) return;
        duvarObj.SetActive(aktifMi);
        MeshRenderer mr = duvarObj.GetComponent<MeshRenderer>();
        if (mr != null && matDuvar != null) mr.sharedMaterial = matDuvar;
    }
}
