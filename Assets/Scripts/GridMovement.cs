using UnityEngine;

public class GridMovement : MonoBehaviour
{
    [Header("Harita Sınırları")]
    public int maxSutunX = 8;
    public int maxSatirZ = 8;
    public float kareBoyutu = 1f;

    [Header("Mevcut Grid Konumu")]
    public int guncelX = 0;
    public int guncelZ = 0;

    [Header("Hareket Animasyonu")]
    public float hareketHizi = 5f; // Kayma hızını Inspector'dan ayarlayabilirsin
    private Vector3 hedefKonum;

    void Start()
    {
        // Oyun ilk başladığında piyonu başlangıç karesine anında oturt (ışınla)
        hedefKonum = new Vector3(guncelX * kareBoyutu, transform.position.y, guncelZ * kareBoyutu);
        transform.position = hedefKonum;
    }

    void Update()
    {
        // Eğer piyon henüz hedef konumuna ulaşmadıysa, o noktaya doğru yumuşakça kaydır
        if (Vector3.Distance(transform.position, hedefKonum) > 0.01f)
        {
            transform.position = Vector3.MoveTowards(transform.position, hedefKonum, hareketHizi * Time.deltaTime);
        }
    }

    public void PozisyonuGuncelle()
    {
        // GameManager bu komutu tetiklediğinde piyonu ışınlama, sadece yeni hedefini belirle
        hedefKonum = new Vector3(guncelX * kareBoyutu, transform.position.y, guncelZ * kareBoyutu);
    }
}