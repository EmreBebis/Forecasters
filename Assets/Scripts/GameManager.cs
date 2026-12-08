using UnityEngine;
using System.Collections;
using TMPro;
using Forecasters.Kurallar;

public enum OyunDurumu { Planlama, Aksiyon }

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Ayarlar")]
    public OyunAyarlari ayarlar;

    [Header("Sahnedeki Karakterler")]
    public GridMovement player1;
    public GridMovement player2;

    [Header("Arayüz")]
    public TextMeshProUGUI apText;

    [Header("Canlı Takip (Sadece Bilgi İçin)")]
    public float kalanSure;
    public OyunDurumu mevcutDurum;
    public int oyuncu1Ap;
    public int oyuncu2Ap;

    public OyuncuDurumu Oyuncu1 { get; private set; }
    public OyuncuDurumu Oyuncu2 { get; private set; }

    private bool ilkTur = true;

    void Awake()
    {
        instance = this;

        if (ayarlar == null)
        {
            Debug.LogWarning("GameManager: 'ayarlar' atanmamış, varsayılan değerler kullanılıyor.");
            ayarlar = ScriptableObject.CreateInstance<OyunAyarlari>();
        }

        Oyuncu1 = ayarlar.YeniOyuncu(1);
        Oyuncu2 = ayarlar.YeniOyuncu(2);

        // Piyonların sahipliği GameManager'daki player1/player2 atamasından gelir
        if (player1 != null) player1.oyuncuNo = 1;
        if (player2 != null) player2.oyuncuNo = 2;
    }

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

    public OyuncuDurumu OyuncuGetir(int oyuncuNo)
    {
        if (oyuncuNo == 1) return Oyuncu1;
        if (oyuncuNo == 2) return Oyuncu2;
        return null;
    }

    public void PlanlamaAsamasinaGec()
    {
        // İlk tur 5 AP ile başlar; sonraki her hazırlıkta +3 eklenir (tavan 10)
        if (!ilkTur)
        {
            Oyuncu1.TurBasiYenile();
            Oyuncu2.TurBasiYenile();
        }
        ilkTur = false;

        mevcutDurum = OyunDurumu.Planlama;
        kalanSure = ayarlar.hazirlikSuresi;
        ApGostergesiniGuncelle();
        Debug.Log("<color=yellow>--- PLANLAMA AŞAMASI BAŞLADI ---</color>");
    }

    public void AksiyonAsamasinaGec()
    {
        mevcutDurum = OyunDurumu.Aksiyon;
        kalanSure = 0;
        Debug.Log("<color=red>--- AKSİYON AŞAMASI BAŞLADI ---</color>");
        StartCoroutine(AksiyonlariOynat());
    }

    public void ApGostergesiniGuncelle()
    {
        oyuncu1Ap = Oyuncu1.Ap;
        oyuncu2Ap = Oyuncu2.Ap;

        if (apText != null)
        {
            apText.text = $"Oyuncu 1 AP: {Oyuncu1.Ap}/{Oyuncu1.ApTavani}\nOyuncu 2 AP: {Oyuncu2.Ap}/{Oyuncu2.ApTavani}";
        }
    }

    IEnumerator AksiyonlariOynat()
    {
        MouseController fareKontrol = FindFirstObjectByType<MouseController>();

        if (fareKontrol != null && fareKontrol.eylemKuyrugu.Count > 0)
        {
            foreach (var hamle in fareKontrol.eylemKuyrugu)
            {
                string kartAdi = hamle.kart != null ? $" ({hamle.kart.kartAdi})" : "";
                Debug.Log($"<color=magenta>[OYNATILIYOR]</color> Oyuncu {hamle.oyuncuNo}: {hamle.hamleTipi}{kartAdi}");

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
