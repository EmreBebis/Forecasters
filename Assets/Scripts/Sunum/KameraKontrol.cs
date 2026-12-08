using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Yarı serbest kamera:
// - Orta tuş basılı + sürükle: harita üzerinde kayar (harita sınırında durur)
// - Alt + orta tuş + sürükle: haritanın etrafında döner (yukarı-aşağı eğim sınırlı)
// - Teker: yakınlaştır / uzaklaştır (sınırlı). Yönü seçilen bir kart (duvar / hat) seçiliyken teker yönü çevirir.
// - Space: varsayılan kameraya döner
// Bütün hareketler yumuşatılır. Sahneye elle eklenmez: GameManager olan sahnede ana kameraya kendiliğinden kurulur.
public class KameraKontrol : MonoBehaviour
{
    [Header("Hassasiyet")]
    public float donmeHassasiyeti = 0.25f;     // derece / piksel
    public float kaydirmaHassasiyeti = 0.0016f; // uzaklık başına / piksel
    public float zoomAdimi = 0.12f;            // her teker çentiğinde uzaklığın oranı

    [Header("Sınırlar")]
    public float minEgim = 25f;
    public float maxEgim = 80f;
    public float minZoomOrani = 0.55f;   // varsayılan uzaklığa göre
    public float maxZoomOrani = 1.25f;
    public float haritaPayi = 1f;        // kaydırmada haritanın dışına taşabileceği kare

    [Header("Yumuşaklık")]
    public float yumusatmaSuresi = 0.12f;

    // Varsayılan (Space ile dönülen)
    private Vector3 varsayilanMerkez;
    private float varsayilanYaw, varsayilanEgim, varsayilanUzaklik;

    // Hedef ve anlık değerler
    private Vector3 hedefMerkez, merkez, merkezHizi;
    private float hedefYaw, yaw, yawHizi;
    private float hedefEgim, egim, egimHizi;
    private float hedefUzaklik, uzaklik, uzaklikHizi;

    private bool surukleniyor;
    private GameManager gm;
    private MouseController mc;

    public bool VarsayilandaMi => Vector3.Distance(merkez, varsayilanMerkez) < 0.01f &&
                                  Mathf.Abs(Mathf.DeltaAngle(yaw, varsayilanYaw)) < 0.1f &&
                                  Mathf.Abs(egim - varsayilanEgim) < 0.1f && Mathf.Abs(uzaklik - varsayilanUzaklik) < 0.01f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Baslat()
    {
        Kur();
        SceneManager.sceneLoaded -= SahneYuklendi;
        SceneManager.sceneLoaded += SahneYuklendi;
    }

    private static void SahneYuklendi(Scene s, LoadSceneMode m) => Kur();

    private static void Kur()
    {
        Camera kamera = Camera.main;
        if (kamera == null || FindAnyObjectByType<GameManager>() == null) return;
        if (kamera.GetComponent<KameraKontrol>() == null) kamera.gameObject.AddComponent<KameraKontrol>();
    }

    void Start()
    {
        gm = GameManager.instance;

        // Kameranın baktığı zemin noktası dönme merkezi olur
        Transform t = transform;
        Vector3 ileri = t.forward;
        float zeminY = 0f;
        if (Mathf.Abs(ileri.y) > 0.01f)
        {
            float mesafe = (zeminY - t.position.y) / ileri.y;
            varsayilanMerkez = t.position + ileri * Mathf.Max(0.1f, mesafe);
        }
        else
        {
            varsayilanMerkez = t.position + ileri * 10f;
        }

        Vector3 ofset = t.position - varsayilanMerkez;
        varsayilanUzaklik = ofset.magnitude;
        varsayilanEgim = t.eulerAngles.x;
        varsayilanYaw = t.eulerAngles.y;

        hedefMerkez = merkez = varsayilanMerkez;
        hedefYaw = yaw = varsayilanYaw;
        hedefEgim = egim = varsayilanEgim;
        hedefUzaklik = uzaklik = varsayilanUzaklik;
    }

    void Update()
    {
        if (DuraklatmaMenusu.Acik) return;

        Mouse fare = Mouse.current;
        Keyboard klavye = Keyboard.current;

        if (klavye != null && klavye.spaceKey.wasPressedThisFrame) VarsayilanaDon();

        if (fare != null)
        {
            Vector2 ekran = fare.position.ReadValue();

            // Orta tuş: arayüzün üstünde başlarsa sürükleme başlamaz
            if (fare.middleButton.wasPressedThisFrame) surukleniyor = !ArayuzUzerinde(ekran);
            if (!fare.middleButton.isPressed) surukleniyor = false;

            if (surukleniyor)
            {
                Vector2 d = fare.delta.ReadValue();
                bool alt = klavye != null && klavye.altKey.isPressed;
                if (alt) Dondur(d);
                else Kaydir(d);
            }

            float teker = fare.scroll.ReadValue().y;
            if (teker != 0f && !TekerYonIcin() && !ArayuzUzerinde(ekran)) Yakinlastir(Mathf.Sign(teker));
        }

        // Yumuşak takip
        merkez = Vector3.SmoothDamp(merkez, hedefMerkez, ref merkezHizi, yumusatmaSuresi);
        yaw = Mathf.SmoothDampAngle(yaw, hedefYaw, ref yawHizi, yumusatmaSuresi);
        egim = Mathf.SmoothDamp(egim, hedefEgim, ref egimHizi, yumusatmaSuresi);
        uzaklik = Mathf.SmoothDamp(uzaklik, hedefUzaklik, ref uzaklikHizi, yumusatmaSuresi);
        Uygula();
    }

    private void Uygula()
    {
        Quaternion donus = Quaternion.Euler(egim, yaw, 0f);
        transform.SetPositionAndRotation(merkez - donus * Vector3.forward * uzaklik, donus);
    }

    // ---------- Hareketler ----------

    public void Dondur(Vector2 piksel)
    {
        hedefYaw += piksel.x * donmeHassasiyeti;
        hedefEgim = Mathf.Clamp(hedefEgim - piksel.y * donmeHassasiyeti, minEgim, maxEgim);
    }

    public void Kaydir(Vector2 piksel)
    {
        // Ekranda sürüklenen yöne harita kayar (kamera tersine gider); yön kameranın dönüşüne göre
        Quaternion yatay = Quaternion.Euler(0f, hedefYaw, 0f);
        Vector3 sag = yatay * Vector3.right, ileri = yatay * Vector3.forward;
        float olcek = kaydirmaHassasiyeti * hedefUzaklik;
        hedefMerkez -= (sag * piksel.x + ileri * piksel.y) * olcek;
        hedefMerkez = SinirlaMerkez(hedefMerkez);
    }

    public void Yakinlastir(float yon)
    {
        hedefUzaklik = Mathf.Clamp(hedefUzaklik * (1f - yon * zoomAdimi),
            varsayilanUzaklik * minZoomOrani, varsayilanUzaklik * maxZoomOrani);
    }

    public void VarsayilanaDon()
    {
        hedefMerkez = varsayilanMerkez;
        // En kısa yoldan dönsün (360 tur atmasın)
        hedefYaw = yaw + Mathf.DeltaAngle(yaw, varsayilanYaw);
        hedefEgim = varsayilanEgim;
        hedefUzaklik = varsayilanUzaklik;
    }

    private Vector3 SinirlaMerkez(Vector3 p)
    {
        GridManager g = GridManager.instance;
        if (g == null || g.Model == null) return p;
        float kb = g.kareBoyutu;
        float minX = -haritaPayi * kb, maxX = (g.Model.Genislik - 1 + haritaPayi) * kb;
        float minZ = -haritaPayi * kb, maxZ = (g.Model.Uzunluk - 1 + haritaPayi) * kb;
        // Varsayılan merkez harita dışında olabilir (kamera haritanın önüne bakıyorsa): onu da kapsa
        minX = Mathf.Min(minX, varsayilanMerkez.x); maxX = Mathf.Max(maxX, varsayilanMerkez.x);
        minZ = Mathf.Min(minZ, varsayilanMerkez.z); maxZ = Mathf.Max(maxZ, varsayilanMerkez.z);
        return new Vector3(Mathf.Clamp(p.x, minX, maxX), p.y, Mathf.Clamp(p.z, minZ, maxZ));
    }

    // ---------- Yardımcılar ----------

    // Hazırlıkta yönü seçilen bir kart (duvar / hat) seçiliyse teker yönü çevirir, zoom yapmaz
    private bool TekerYonIcin()
    {
        CardManager cm = CardManager.instance;
        return gm != null && gm.HazirliktaMi && cm != null && cm.seciliKart != null && cm.seciliKart.yonelimSecilir;
    }

    // Kart ve butonların üstünde kamera hareket etmez (paneller ekranın çoğunu kapladığı için sadece tıklanabilir öğeler)
    private bool ArayuzUzerinde(Vector2 ekran)
    {
        if (mc == null) mc = FindAnyObjectByType<MouseController>();
        return mc != null && mc.TiklanabilirArayuzUzerinde(ekran);
    }
}
