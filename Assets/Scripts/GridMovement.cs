using UnityEngine;
using Forecasters.Kurallar;

// Sahnedeki piyon: hangi oyuncuya ait olduğu ve haritadaki karesi.
// Konum değişince yeni kareye yumuşakça kayar.
public class GridMovement : MonoBehaviour
{
    [Header("Sahiplik")]
    [Range(1, 2)] public int oyuncuNo = 1;

    [Header("Mevcut Grid Konumu")]
    public int guncelX = 0;
    public int guncelZ = 0;

    [Header("Hareket Animasyonu")]
    public float hareketHizi = 5f;
    private Vector3 hedefKonum;

    public Koordinat Konum => new Koordinat(guncelX, guncelZ);

    void Start()
    {
        // Oyun ilk başladığında piyonu başlangıç karesine anında oturt
        hedefKonum = KareMerkezi(Konum);
        transform.position = hedefKonum;
    }

    void Update()
    {
        if (Vector3.Distance(transform.position, hedefKonum) > 0.01f)
        {
            transform.position = Vector3.MoveTowards(transform.position, hedefKonum, hareketHizi * Time.deltaTime);
        }
    }

    // Maç başında doğma karesine anında yerleştirir
    public void Yerlestir(Koordinat k)
    {
        guncelX = k.X;
        guncelZ = k.Z;
        hedefKonum = KareMerkezi(k);
        transform.position = hedefKonum;
    }

    // Aksiyon aşamasında GameManager çağırır: yeni kareye kayarak gider
    public void KonumaGit(Koordinat k)
    {
        guncelX = k.X;
        guncelZ = k.Z;
        hedefKonum = KareMerkezi(k);
    }

    // Piyonun kendi yüksekliğini koruyarak bir karenin merkezi
    public Vector3 KareMerkezi(Koordinat k)
    {
        if (GridManager.instance != null) return GridManager.instance.DunyaKonumu(k, transform.position.y);
        return new Vector3(k.X, transform.position.y, k.Z);
    }
}
