using System.Collections.Generic;
using UnityEngine;
using Forecasters.Kurallar;

// Her oyuncunun kuyruğundaki hareketleri (hareket kartları dahil) bir hayaletle önizler.
// Kuyruk değiştikçe rota yeniden kurulur; aksiyon başlayınca hayaletler kaldırılır.
public class HayaletYoneticisi : MonoBehaviour
{
    [Header("Oyuncu başına hayalet prefab'ı")]
    public GhostController hayaletOyuncu1;
    public GhostController hayaletOyuncu2;

    private readonly GhostController[] aktif = new GhostController[2];
    private GameManager gm;

    void Start()
    {
        gm = GameManager.instance;
        gm.KuyrukDegisti += Yenile;
        gm.FazDegisti += _ => Yenile();
        Yenile();
    }

    void OnDestroy()
    {
        if (gm != null) gm.KuyrukDegisti -= Yenile;
    }

    public void Yenile()
    {
        if (gm == null || gm.Mac == null) return;
        for (int no = 1; no <= Mac.OyuncuSayisi; no++) OyuncuyuYenile(no);
    }

    // Test ve hata ayıklama için: oyuncunun hayaleti şu an görünüyor mu
    public bool HayaletVarMi(int oyuncuNo) => aktif[oyuncuNo - 1] != null;

    private void OyuncuyuYenile(int no)
    {
        GridMovement piyon = gm.PiyonGetir(no);
        var noktalar = new List<Vector3>();

        if (gm.HazirliktaMi && piyon != null)
        {
            // Her hamlenin bitiş karesi (hareket kartları dahil); yerinde kalan kart hamlesi bekleme olur
            bool konumDegisti = false;
            foreach (Hamle h in gm.KuyrukGetir(no).Hamleler)
            {
                noktalar.Add(piyon.KareMerkezi(h.SonKonum));
                if (h.KonumDegistirir) konumDegisti = true;
            }
            if (!konumDegisti) noktalar.Clear();
        }

        if (noktalar.Count == 0)
        {
            if (aktif[no - 1] != null) Destroy(aktif[no - 1].gameObject);
            aktif[no - 1] = null;
            return;
        }

        if (aktif[no - 1] == null)
        {
            GhostController prefab = no == 1 ? hayaletOyuncu1 : hayaletOyuncu2;
            if (prefab == null) return;
            aktif[no - 1] = Instantiate(prefab, piyon.transform.position, Quaternion.identity);
            aktif[no - 1].name = $"Hayalet_Oyuncu{no}";
            aktif[no - 1].hareketHizi = piyon.hareketHizi;
        }

        aktif[no - 1].RotayiKur(piyon.transform.position, noktalar);
    }
}
