using UnityEngine;
using UnityEngine.InputSystem;
using Forecasters.Kurallar;

// GEÇİCİ (adım 3): eski fare akışı yeni oyuncu kuyruklarına bağlandı.
// Adım 4'te girdi tamamen yeniden yazılacak (arayüz tıklamaları, sağ tık, geri alma, hayalet).
public class MouseController : MonoBehaviour
{
    [Header("Etkileşim Ayarları")]
    public LayerMask gridLayer;
    public LayerMask piyonLayer;

    [Header("Animasyonlu Hayalet (Hologram)")]
    public GhostController ghostPrefab;
    private GhostController aktifGhost;

    [Header("Seçim Durumu")]
    public GridMovement seciliPiyon;

    void Update()
    {
        GameManager gm = GameManager.instance;
        if (gm == null || gm.Mac == null) return;

        if (!gm.HazirliktaMi)
        {
            if (aktifGhost != null) Destroy(aktifGhost.gameObject);
            return;
        }

        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;

        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        // DURUM 1: KART
        if (CardManager.instance != null && CardManager.instance.seciliKart != null)
        {
            if (seciliPiyon != null && Physics.Raycast(ray, out hit, 100f, gridLayer))
            {
                Koordinat hedef = GridManager.instance.DunyadanKoordinat(hit.point);
                var sonuc = gm.KuyrukGetir(seciliPiyon.oyuncuNo).KartEkle(gm.Mac.Harita, CardManager.instance.seciliKart, hedef);
                Debug.Log($"Kart ekleme: {sonuc}");
                CardManager.instance.seciliKart = null;
                gm.KuyrukGuncellendi();
            }
            return;
        }

        // DURUM 2: PİYON SEÇME
        if (Physics.Raycast(ray, out hit, 100f, piyonLayer))
        {
            seciliPiyon = hit.collider.GetComponent<GridMovement>();
            HayaletiKur();
            return;
        }

        // DURUM 3: HAREKET
        if (seciliPiyon != null && Physics.Raycast(ray, out hit, 100f, gridLayer))
        {
            Koordinat hedef = GridManager.instance.DunyadanKoordinat(hit.point);
            var sonuc = gm.KuyrukGetir(seciliPiyon.oyuncuNo).HareketEkle(gm.Mac.Harita, hedef, gm.ayarlar.temelHareketAp);
            if (sonuc == EklemeSonucu.Eklendi)
            {
                if (aktifGhost != null) aktifGhost.RotayaEkle(seciliPiyon.KareMerkezi(hedef));
                gm.KuyrukGuncellendi();
            }
            else if (sonuc == EklemeSonucu.YetersizAp)
            {
                Debug.Log("<color=orange>Yetersiz AP</color>");
            }
        }
    }

    // Seçili piyonun hayaletini kuyruktaki rotayla yeniden kurar
    private void HayaletiKur()
    {
        if (aktifGhost != null) Destroy(aktifGhost.gameObject);
        if (ghostPrefab == null || seciliPiyon == null) return;

        aktifGhost = Instantiate(ghostPrefab, seciliPiyon.transform.position, Quaternion.identity);
        aktifGhost.baslangicNoktasi = seciliPiyon.transform.position;
        aktifGhost.hareketHizi = seciliPiyon.hareketHizi;

        foreach (Hamle h in GameManager.instance.KuyrukGetir(seciliPiyon.oyuncuNo).Hamleler)
        {
            if (h.Tip == HamleTipi.Hareket) aktifGhost.RotayaEkle(seciliPiyon.KareMerkezi(h.Hedef));
        }
    }
}
