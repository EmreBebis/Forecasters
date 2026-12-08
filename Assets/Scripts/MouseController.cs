using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using Forecasters.Kurallar;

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
        public int oyuncuNo;       // Hamlenin sahibi
        public int apBedeli;       // Kuyruğa eklenirken düşülen AP (geri almada iade için)
        public CardData kart;      // Kart hamlesiyse oynanan kart, değilse null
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

            // DURUM 1: KART
            if (CardManager.instance != null && CardManager.instance.seciliKart != null)
            {
                if (Physics.Raycast(ray, out hit, 100f, gridLayer))
                {
                    Tile tiklananKare = hit.collider.GetComponentInParent<Tile>();
                    if (tiklananKare != null && tiklananKare.CompareTag("Engel")) return;

                    CardData kart = CardManager.instance.seciliKart;

                    // Kartın sahibi seçili piyonun sahibidir; piyon seçilmeden kart oynanamaz
                    if (seciliPiyon == null)
                    {
                        Debug.Log("Kart oynamak için önce kendi piyonunu seç.");
                        return;
                    }

                    OyuncuDurumu sahip = SahibiGetir(seciliPiyon);
                    if (sahip == null) return;

                    if (!sahip.ApHarca(kart.apBedeli))
                    {
                        Debug.Log($"<color=orange>Yetersiz AP:</color> {kart.kartAdi} {kart.apBedeli} AP istiyor, Oyuncu {sahip.OyuncuNo}'in {sahip.Ap} AP'si var.");
                        CardManager.instance.seciliKart = null;
                        return;
                    }

                    int hX = Mathf.RoundToInt(hit.point.x / kareBoyutu);
                    int hZ = Mathf.RoundToInt(hit.point.z / kareBoyutu);

                    eylemKuyrugu.Add(new Hamle
                    {
                        hamleTipi = "Kart",
                        detay = kart.kartAdi,
                        oyuncuNo = sahip.OyuncuNo,
                        apBedeli = kart.apBedeli,
                        kart = kart,
                        piyon = seciliPiyon,
                        hedefX = hX,
                        hedefZ = hZ
                    });
                    CardManager.instance.seciliKart = null;
                    GameManager.instance.ApGostergesiniGuncelle();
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

                    // AP kontrolü: temel hareket kartsız, ayarlardaki bedel kadar (1 AP)
                    OyuncuDurumu sahip = SahibiGetir(seciliPiyon);
                    if (sahip == null) return;

                    int hareketBedeli = GameManager.instance.ayarlar.temelHareketAp;
                    if (!sahip.ApHarca(hareketBedeli))
                    {
                        Debug.Log($"<color=orange>Yetersiz AP:</color> Hareket {hareketBedeli} AP istiyor, Oyuncu {sahip.OyuncuNo}'in {sahip.Ap} AP'si var.");
                        return;
                    }

                    // Kuyruğa Ekle
                    eylemKuyrugu.Add(new Hamle
                    {
                        hamleTipi = "Hareket",
                        oyuncuNo = sahip.OyuncuNo,
                        apBedeli = hareketBedeli,
                        piyon = seciliPiyon,
                        hedefX = hX,
                        hedefZ = hZ
                    });
                    sanalX = hX;
                    sanalZ = hZ;
                    GameManager.instance.ApGostergesiniGuncelle();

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

    private OyuncuDurumu SahibiGetir(GridMovement piyon)
    {
        if (GameManager.instance == null || piyon == null) return null;
        OyuncuDurumu sahip = GameManager.instance.OyuncuGetir(piyon.oyuncuNo);
        if (sahip == null) Debug.LogWarning($"{piyon.name} için oyuncuNo geçersiz: {piyon.oyuncuNo}");
        return sahip;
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
