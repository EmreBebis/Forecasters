using UnityEngine;
using System.Collections; 

public enum OyunDurumu { Planlama, Aksiyon }

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Tur Ayarları")]
    public float planlamaSuresi = 5f;

    [Header("Sahnedeki Karakterler")]
    public GridMovement player1;
    public GridMovement player2;

    [Header("Canlı Takip (Sadece Bilgi İçin)")]
    public float kalanSure;
    public OyunDurumu mevcutDurum;

    void Awake() { instance = this; }

    void Start()
    {
        PlanlamaAsamasinaGec();
    }

    void Update()
    {
        if (mevcutDurum == OyunDurumu.Planlama)
        {
            kalanSure -= Time.deltaTime;
            if (kalanSure <= 0)
            {
                AksiyonAsamasinaGec();
            }
        }
    }

    public void PlanlamaAsamasinaGec()
    {
        mevcutDurum = OyunDurumu.Planlama;
        kalanSure = planlamaSuresi;
        Debug.Log("<color=yellow>--- PLANLAMA AŞAMASI BAŞLADI ---</color>");
    }

    public void AksiyonAsamasinaGec()
    {
        mevcutDurum = OyunDurumu.Aksiyon;
        kalanSure = 0;
        Debug.Log("<color=red>--- AKSİYON AŞAMASI BAŞLADI ---</color>");
        StartCoroutine(AksiyonlariOynat());
    }

    IEnumerator AksiyonlariOynat()
    {
        MouseController fareKontrol = FindObjectOfType<MouseController>();
        
        if (fareKontrol != null && fareKontrol.eylemKuyrugu.Count > 0)
        {
            foreach (var hamle in fareKontrol.eylemKuyrugu)
            {
                Debug.Log($"<color=magenta>[OYNATILIYOR]</color> {hamle.hamleTipi} - {hamle.detay}");
                
                // PİYONU FİZİKSEL OLARAK HAREKET ETTİREN VE YENİ YERİNE SABİTLEYEN KISIM BURASI
                if (hamle.hamleTipi == "Hareket" && hamle.piyon != null)
                {
                    hamle.piyon.guncelX = hamle.hedefX;
                    hamle.piyon.guncelZ = hamle.hedefZ;
                    hamle.piyon.PozisyonuGuncelle();
                }
                
                yield return new WaitForSeconds(1f); 
            }

            fareKontrol.eylemKuyrugu.Clear();
        }
        else
        {
            Debug.Log("Kuyrukta hiç eylem yok, pas geçildi.");
        }

        PlanlamaAsamasinaGec();
    }
}