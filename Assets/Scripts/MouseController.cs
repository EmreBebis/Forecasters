using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class MouseController : MonoBehaviour
{
    [Header("Etkileşim Ayarları")]
    public LayerMask gridLayer; 
    public LayerMask piyonLayer; 
    public float kareBoyutu = 1f;

    [Header("Animasyonlu Hayalet (Hologram)")]
    public GhostController ghostPrefab; // Inspector'dan yeni prefab'ı buraya sürükle
    private GhostController aktifGhost; // Sahnede o an tur atan hayaleti tutar

    [Header("Seçim Durumu")]
    public GridMovement seciliPiyon;
    public int sanalX; 
    public int sanalZ;

    [System.Serializable] 
    public struct Hamle
    {
        public string hamleTipi; 
        public string detay;
        public GridMovement piyon; 
        public int hedefX;         
        public int hedefZ;         
    }
    
    public List<Hamle> eylemKuyrugu = new List<Hamle>();

    void Update()
    {
        // AKSİYON BAŞLADIĞINDA HAYALETİ YOK ET
        if (GameManager.instance != null && GameManager.instance.mevcutDurum == OyunDurumu.Aksiyon)
        {
            if (aktifGhost != null) Destroy(aktifGhost.gameObject); 
            return; 
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 mousePosition = Mouse.current.position.ReadValue();
            Ray ray = Camera.main.ScreenPointToRay(mousePosition);
            RaycastHit hit;

            // DURUM 1: KART (Aynı kalıyor)
            if (CardManager.instance != null && CardManager.instance.seciliKart != null)
            {
                if (Physics.Raycast(ray, out hit, 100f, gridLayer))
                {
                    Tile tiklananKare = hit.collider.GetComponentInParent<Tile>();
                    if (tiklananKare != null && tiklananKare.CompareTag("Engel")) return;

                    int hX = Mathf.RoundToInt(hit.point.x / kareBoyutu);
                    int hZ = Mathf.RoundToInt(hit.point.z / kareBoyutu);
                    
                    eylemKuyrugu.Add(new Hamle { hamleTipi = "Kart", detay = "Kart", piyon = null, hedefX = hX, hedefZ = hZ });
                    CardManager.instance.seciliKart = null;
                }
                return; 
            }

            // DURUM 2: PİYON SEÇME (HAYALETİ YARATTIĞIMIZ YER)
            if (Physics.Raycast(ray, out hit, 100f, piyonLayer))
            {
                seciliPiyon = hit.collider.GetComponent<GridMovement>();
                sanalX = seciliPiyon.guncelX;
                sanalZ = seciliPiyon.guncelZ;

                // Başka bir hayalet varsa sil ve yenisini piyonun üzerinde yarat
                if (aktifGhost != null) Destroy(aktifGhost.gameObject);
                if (ghostPrefab != null)
                {
                    aktifGhost = Instantiate(ghostPrefab, seciliPiyon.transform.position, Quaternion.identity);
                    aktifGhost.baslangicNoktasi = seciliPiyon.transform.position;
                    aktifGhost.hareketHizi = seciliPiyon.hareketHizi; // Hızını gerçek piyonla eşitle
                }
                return;
            }

            // DURUM 3: HAREKET ZİNCİRİ (HAYALETE ROTA VERDİĞİMİZ YER)
            if (seciliPiyon != null && Physics.Raycast(ray, out hit, 100f, gridLayer))
            {
                Tile hedefKare = hit.collider.GetComponentInParent<Tile>();
                if (hedefKare != null && hedefKare.CompareTag("Engel")) return;

                int hX = Mathf.RoundToInt(hit.point.x / kareBoyutu);
                int hZ = Mathf.RoundToInt(hit.point.z / kareBoyutu);
                int mesafe = Mathf.Abs(sanalX - hX) + Mathf.Abs(sanalZ - hZ);

                if (mesafe == 1)
                {
                    Tile mevcutKare = GetTileAt(sanalX, sanalZ);
                    bool duvarVar = false;
                    if (mevcutKare != null && hedefKare != null)
                    {
                        if (hX > sanalX && (mevcutKare.doguDuvar || hedefKare.batiDuvar)) duvarVar = true;
                        if (hX < sanalX && (mevcutKare.batiDuvar || hedefKare.doguDuvar)) duvarVar = true;
                        if (hZ > sanalZ && (mevcutKare.kuzeyDuvar || hedefKare.guneyDuvar)) duvarVar = true;
                        if (hZ < sanalZ && (mevcutKare.guneyDuvar || hedefKare.kuzeyDuvar)) duvarVar = true;
                    }
                    if (duvarVar) return; 

                    // Kuyruğa Ekle
                    eylemKuyrugu.Add(new Hamle { hamleTipi = "Hareket", piyon = seciliPiyon, hedefX = hX, hedefZ = hZ });
                    sanalX = hX;
                    sanalZ = hZ;

                    // HAYALETE "BU KAREYE DE UĞRA" DİYORUZ
                    if (aktifGhost != null)
                    {
                        Vector3 yeniHedef = new Vector3(hX * kareBoyutu, seciliPiyon.transform.position.y, hZ * kareBoyutu);
                        aktifGhost.RotayaEkle(yeniHedef);
                    }
                }
            }
        }
    }

    private Tile GetTileAt(int x, int z)
    {
        Vector3 rayOrigin = new Vector3(x * kareBoyutu, 50f, z * kareBoyutu); 
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 100f, gridLayer))
        {
            return hit.collider.GetComponentInParent<Tile>();
        }
        return null;
    }
}