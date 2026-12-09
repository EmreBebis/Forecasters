using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Forecasters.Kurallar;

public enum OyunDurumu { Planlama, Aksiyon }

// Maçı sahnede yürütür: kural modelini (Mac) kurar, hazırlık sayacını işletir,
// aksiyon aşamasında tick'leri sırayla oynatıp piyonları hareket ettirir.
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Ayarlar")]
    public OyunAyarlari ayarlar;

    [Header("Sahnedeki Karakterler")]
    public GridMovement player1;
    public GridMovement player2;

    [Header("Harita")]
    [Tooltip("Açıksa sahnede elle kurulan harita ve piyon konumları kullanılır (harita düzenlemek için). Kapalıysa menüden seçilen ya da rastgele harita.")]
    public bool sahneHaritasiniKullan = false;

    [Header("Arayüz")]
    public TextMeshProUGUI apText;

    [Header("Canlı Takip (Sadece Bilgi İçin)")]
    public float kalanSure;
    public OyunDurumu mevcutDurum;
    public int turNo;
    public int oyuncu1Ap;
    public int oyuncu2Ap;

    public Mac Mac { get; private set; }

    // Kuyruklar veya AP değiştiğinde (hayalet, arayüz vb. dinler)
    public event Action KuyrukDegisti;
    // Hazırlık veya aksiyon aşaması başladığında
    public event Action<OyunDurumu> FazDegisti;

    void Awake()
    {
        instance = this;

        if (ayarlar == null)
        {
            Debug.LogWarning("GameManager: 'ayarlar' atanmamış, varsayılan değerler kullanılıyor.");
            ayarlar = ScriptableObject.CreateInstance<OyunAyarlari>();
        }

        // Piyonların sahipliği player1/player2 atamasından gelir
        if (player1 != null) player1.oyuncuNo = 1;
        if (player2 != null) player2.oyuncuNo = 2;
    }

    void Start()
    {
        // GridManager sahnedeki haritayı Awake'te okur; burada maçın haritası seçilip uygulanır.
        HaritayiHazirla();

        OyuncuDurumu o1 = ayarlar.YeniOyuncu(1);
        OyuncuDurumu o2 = ayarlar.YeniOyuncu(2);
        o1.Konum = player1.Konum;
        o2.Konum = player2.Konum;
        if (DeckManager.instance != null)
        {
            o1.Karakter = DeckManager.instance.Karakter(1);
            o2.Karakter = DeckManager.instance.Karakter(2);
        }
        Mac = new Mac(GridManager.instance.Model, o1, o2, ayarlar.etki);
        GecmiseKaydet(o1, o2);

        HazirlikAsamasinaGec();
    }

    // Bu maçın harita geçmişindeki kaydı (maç sonu ekranından favorilenir)
    public GecmisKaydi GecmisKaydi { get; private set; }

    private void GecmiseKaydet(OyuncuDurumu o1, OyuncuDurumu o2)
    {
        HaritaGecmisi g = HaritaGecmisiDeposu.Gecmis;
        g.SabitHaritaEkle(MacKurulumu.SahneHaritasi, "Sahne haritası", HaritaGecmisiDeposu.Simdi - 1);
        GecmisKaydi = g.MacBasladi(Harita, MacKurulumu.KarakterAdi(o1.Karakter), MacKurulumu.KarakterAdi(o2.Karakter),
            HaritaGecmisiDeposu.Simdi);
        HaritaGecmisiDeposu.Kaydet();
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

    // Bu maçta oynanan harita (geçmişe kaydedilir)
    public HaritaVerisi Harita { get; private set; }

    private void HaritayiHazirla()
    {
        GridManager g = GridManager.instance;
        MacKurulumu.SahneHaritasi = g.SahneVerisi(player1.Konum, player2.Konum);
        if (sahneHaritasiniKullan)
        {
            Harita = MacKurulumu.SahneHaritasi;
            return;
        }

        Harita = MacKurulumu.Harita != null
            ? MacKurulumu.Harita.Kopya()
            : HaritaUretici.Uret(Environment.TickCount, ayarlar.harita);
        g.VeriyiUygula(Harita);
        player1.Yerlestir(Harita.Dogma(1));
        player2.Yerlestir(Harita.Dogma(2));
    }

    public OyuncuDurumu OyuncuGetir(int oyuncuNo) => Mac?.Oyuncu(oyuncuNo);
    public OyuncuKuyrugu KuyrukGetir(int oyuncuNo) => Mac?.Kuyruk(oyuncuNo);

    public GridMovement PiyonGetir(int oyuncuNo)
    {
        if (oyuncuNo == 1) return player1;
        if (oyuncuNo == 2) return player2;
        return null;
    }

    public bool HazirliktaMi => mevcutDurum == OyunDurumu.Planlama && Mac != null && Mac.Faz == Faz.Hazirlik;

    public void HazirlikAsamasinaGec()
    {
        Mac.HazirlikBaslat();
        turNo = Mac.TurNo;
        mevcutDurum = OyunDurumu.Planlama;
        kalanSure = ayarlar.hazirlikSuresi;
        Debug.Log($"<color=yellow>--- TUR {turNo}: HAZIRLIK AŞAMASI ---</color>");
        FazDegisti?.Invoke(mevcutDurum);
        KuyrukGuncellendi();
    }

    public void AksiyonAsamasinaGec()
    {
        if (mevcutDurum == OyunDurumu.Aksiyon) return;
        mevcutDurum = OyunDurumu.Aksiyon;
        kalanSure = 0;
        int tickSayisi = Mac.AksiyonBaslat();
        Debug.Log($"<color=red>--- AKSİYON AŞAMASI ({tickSayisi} tick) ---</color>");
        FazDegisti?.Invoke(mevcutDurum);
        StartCoroutine(AksiyonuOynat(tickSayisi));
    }

    IEnumerator AksiyonuOynat(int tickSayisi)
    {
        for (int t = 0; t < tickSayisi && !Mac.Bitti; t++)
        {
            foreach (TickOlayi olay in Mac.TickOynat(t))
            {
                Debug.Log($"<color=magenta>[Tick {t + 1}]</color> {(olay.Sersem ? $"Oyuncu {olay.OyuncuNo}: SERSEM" : olay.Hamle.ToString())}");
                if (olay.SonrakiKonum != olay.OncekiKonum)
                {
                    GridMovement piyon = PiyonGetir(olay.OyuncuNo);
                    if (piyon != null) piyon.KonumaGit(olay.SonrakiKonum);
                }
            }
            // Döne Döne Vurma çekmesi gibi tick içi konum değişiklikleri: piyon kural konumuna gider
            for (int no = 1; no <= Mac.OyuncuSayisi; no++)
            {
                GridMovement piyon = PiyonGetir(no);
                if (piyon != null && piyon.Konum != Mac.Oyuncu(no).Konum) piyon.KonumaGit(Mac.Oyuncu(no).Konum);
            }
            // Piyonlar yeni karelerine varınca etkiler (hasar, kalkan, stun...) gösterilir
            List<EtkiOlayi> etkiler = Mac.SonEtkiler;
            yield return new WaitForSeconds(ayarlar.tickSuresi * 0.45f);
            EtkileriBildir(etkiler);
            yield return new WaitForSeconds(ayarlar.tickSuresi * 0.55f);
        }

        if (!Mac.Bitti)
        {
            // Aksiyon sonu: Girdap ışınlar, Gecikmeli Yıldırım patlar, harita daralır, alanlar silinir
            List<EtkiOlayi> son = Mac.AksiyonSonu();
            // Kozmik Girdap ışınlaması: piyonlar kural konumuna anında taşınır
            for (int no = 1; no <= Mac.OyuncuSayisi; no++)
            {
                GridMovement piyon = PiyonGetir(no);
                if (piyon != null && piyon.Konum != Mac.Oyuncu(no).Konum) piyon.Yerlestir(Mac.Oyuncu(no).Konum);
            }
            if (son.Count > 0)
            {
                EtkileriBildir(son);
                yield return new WaitForSeconds(ayarlar.tickSuresi * 1.3f);
            }
        }

        if (Mac.Bitti)
        {
            Debug.Log($"<color=yellow>--- MAÇ BİTTİ: {(Mac.Kazanan == 0 ? "Berabere" : $"Oyuncu {Mac.Kazanan} kazandı")} ---</color>");
            if (GecmisKaydi != null)
            {
                HaritaGecmisiDeposu.Gecmis.MacBitti(GecmisKaydi.id, Mac.Kazanan);
                HaritaGecmisiDeposu.Kaydet();
            }
            MacBitti?.Invoke(Mac.Kazanan);
            yield break;
        }

        HazirlikAsamasinaGec();
    }

    // Kart etkileri olunca (sunum katmanı dinler)
    public event Action<List<EtkiOlayi>> EtkilerOldu;
    // Maç bitti: kazanan oyuncu (0 = berabere)
    public event Action<int> MacBitti;

    private void EtkileriBildir(List<EtkiOlayi> etkiler)
    {
        foreach (EtkiOlayi e in etkiler) Debug.Log($"<color=orange>{e}</color>");
        EtkilerOldu?.Invoke(etkiler);
        KuyrukGuncellendi(); // AP yazısı (EMP, Mana Kalkanı)
    }

    // Girdi tarafı kuyruğa ekleme/geri alma yaptıktan sonra çağırır
    public void KuyrukGuncellendi()
    {
        if (Mac == null) return;
        oyuncu1Ap = Mac.Oyuncu(1).Ap;
        oyuncu2Ap = Mac.Oyuncu(2).Ap;

        if (apText != null)
        {
            OyuncuDurumu o1 = Mac.Oyuncu(1), o2 = Mac.Oyuncu(2);
            apText.text = $"Oyuncu 1 AP: {o1.Ap}/{o1.ApTavani}\nOyuncu 2 AP: {o2.Ap}/{o2.ApTavani}";
        }

        KuyrukDegisti?.Invoke();
    }
}
