using UnityEngine;
using TMPro;

// Ekranda kısa süre görünüp sönen bilgi yazısı ("Geri alındı", "Yetersiz AP" vb.)
[RequireComponent(typeof(TextMeshProUGUI))]
public class Bildirim : MonoBehaviour
{
    public static Bildirim instance;

    public float gorunmeSuresi = 1.2f;
    public float sonmeSuresi = 0.4f;

    private TextMeshProUGUI yazi;
    private float baslangic = -100f;

    // Test ve hata ayıklama için son gösterilen mesaj
    public string SonMesaj { get; private set; } = "";

    void Awake()
    {
        instance = this;
        yazi = GetComponent<TextMeshProUGUI>();
        yazi.raycastTarget = false;
        yazi.alpha = 0f;
    }

    public static void Goster(string mesaj, Color renk)
    {
        if (instance == null)
        {
            Debug.Log(mesaj);
            return;
        }
        instance.SonMesaj = mesaj;
        instance.yazi.text = mesaj;
        instance.yazi.color = renk;
        instance.baslangic = Time.time;
    }

    public static void Goster(string mesaj) => Goster(mesaj, Color.white);

    void Update()
    {
        float gecen = Time.time - baslangic;
        float alfa;
        if (gecen < gorunmeSuresi) alfa = 1f;
        else if (gecen < gorunmeSuresi + sonmeSuresi) alfa = 1f - (gecen - gorunmeSuresi) / sonmeSuresi;
        else alfa = 0f;
        yazi.alpha = alfa;
    }
}
