using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Forecasters.Kurallar;

// Hazırlık aşamasındaki fare girdisi.
// Sol tık: piyon seç / bitişik kareye hareket ekle / seçili kartı hedef kareye oyna
//          (kendine oynanan kart için kendi karakterine tıklanır).
// Sağ tık: kart seçiliyse seçimi iptal et, değilse son hamleyi geri al.
// Fare tekeri: duvar / hat kartının yönünü çevir.
// Kart ve butonlara yapılan tıklamalar haritaya geçmez.
public class MouseController : MonoBehaviour
{
    [Header("Etkileşim Ayarları")]
    public LayerMask gridLayer;
    public LayerMask piyonLayer;

    [Header("Seçim Durumu (Sadece Bilgi İçin)")]
    public GridMovement seciliPiyon;

    [Header("Geri Alma İşareti Renkleri")]
    public Color geriAlRengiOyuncu1 = new Color(1f, 0.85f, 0.2f);
    public Color geriAlRengiOyuncu2 = new Color(1f, 0.55f, 0.2f);

    // Seçili piyon yokken Geri Al butonunun hangi oyuncuya uygulanacağı
    private int sonIslemYapanOyuncu = 1;

    private GameManager gm;

    void Start()
    {
        gm = GameManager.instance;
    }

    void Update()
    {
        if (gm == null || gm.Mac == null || Mouse.current == null) return;
        if (!gm.HazirliktaMi || DuraklatmaMenusu.Acik) return;

        // Her zaman bir oyuncu seçili olsun (kimi kontrol ettiğin belli olsun)
        if (seciliPiyon == null) PiyonSec(1, sessiz: true);

        // Fare tekeri: duvar / hat kartının yönünü yatay-dikey çevirir
        if (Mouse.current.scroll.ReadValue().y != 0f) TekerDondu();

        bool sol = Mouse.current.leftButton.wasPressedThisFrame;
        bool sag = Mouse.current.rightButton.wasPressedThisFrame;
        if (!sol && !sag) return;

        Vector2 ekranNoktasi = Mouse.current.position.ReadValue();

        if (sag)
        {
            SagTik();
            return;
        }

        if (TiklanabilirArayuzUzerinde(ekranNoktasi)) return;
        SolTik(ekranNoktasi);
    }

    // ---------- Fare olayları ----------

    public void SolTik(Vector2 ekranNoktasi)
    {
        Ray ray = Camera.main.ScreenPointToRay(ekranNoktasi);

        GridMovement tiklananPiyon = null;
        if (Physics.Raycast(ray, out RaycastHit piyonHit, 100f, piyonLayer))
            tiklananPiyon = piyonHit.collider.GetComponentInParent<GridMovement>();

        Koordinat? tiklananKare = null;
        if (Physics.Raycast(ray, out RaycastHit kareHit, 100f, gridLayer))
            tiklananKare = GridManager.instance.DunyadanKoordinat(kareHit.point);

        if (YetenekSeciliMi)
        {
            int sahip = CardManager.instance.seciliYetenekSahibi;
            AktifYetenek y = gm.KuyrukGetir(sahip).Oyuncu.Yetenek;
            if (!Yetenekler.HedefGerekir(y))
            {
                Koordinat sanal = gm.KuyrukGetir(sahip).SanalKonum;
                bool kendine = (tiklananPiyon != null && tiklananPiyon.oyuncuNo == sahip) ||
                               (tiklananKare.HasValue && tiklananKare.Value == sanal);
                if (kendine) YetenegiHedefle(sanal);
                else Bildirim.Goster($"{Yetenekler.Ad(y)} kendine kullanılır: karakterine tıkla", new Color(1f, 0.8f, 0.4f));
                return;
            }
            Koordinat? merkez = tiklananPiyon != null ? tiklananPiyon.Konum : tiklananKare;
            if (merkez.HasValue) YetenegiHedefle(merkez.Value);
            return;
        }

        if (KartSeciliMi)
        {
            CardData secili = CardManager.instance.seciliKart;
            int sahip = CardManager.instance.seciliKartSahibi;
            if (!HedefKurallari.HedefGerekir(secili))
            {
                // Kendine oynanan kart: kendi karakterine ya da silüetinin (son konumunun) karesine tıkla
                Koordinat sanal = gm.KuyrukGetir(sahip).SanalKonum;
                bool kendine = (tiklananPiyon != null && tiklananPiyon.oyuncuNo == sahip) ||
                               (tiklananKare.HasValue && tiklananKare.Value == sanal);
                if (kendine) KartiHedefle(sanal);
                else Bildirim.Goster($"{KartAdi(secili)} kendine oynanır: karakterine tıkla", new Color(1f, 0.8f, 0.4f));
                return;
            }

            // Kart seçiliyken piyona tıklamak o piyonun karesini hedeflemektir
            Koordinat? hedef = tiklananPiyon != null ? tiklananPiyon.Konum : tiklananKare;
            if (hedef.HasValue) KartiHedefle(KistirilmisHedef(secili, sahip, hedef.Value));
            return;
        }

        if (tiklananPiyon != null)
        {
            PiyonSec(tiklananPiyon.oyuncuNo);
            return;
        }

        if (seciliPiyon != null && tiklananKare.HasValue)
        {
            HareketEkle(tiklananKare.Value);
        }
    }

    public void SagTik()
    {
        if (KartSeciliMi || YetenekSeciliMi)
        {
            bool yetenek = YetenekSeciliMi;
            KartSeciminiIptalEt();
            Bildirim.Goster(yetenek ? "Yetenek seçimi iptal edildi" : "Kart seçimi iptal edildi");
            return;
        }
        GeriAl();
    }

    public void TekerDondu()
    {
        if (YetenekSeciliMi && gm.KuyrukGetir(CardManager.instance.seciliYetenekSahibi).Oyuncu.Yetenek == AktifYetenek.Sicrayis)
        {
            EtkiAyarlari a = gm.Mac.Ayarlar;
            CardManager.instance.yetenekSecenegi = 1 - CardManager.instance.yetenekSecenegi;
            Bildirim.Goster(CardManager.instance.yetenekSecenegi == 0
                ? $"Sıçrayış: balta (3x3, {a.sicrayisBaltaHasari} hasar)"
                : $"Sıçrayış: kalkan (5x5, {a.sicrayisKalkanHasari} hasar)");
            return;
        }
        if (!KartSeciliMi || !CardManager.instance.seciliKart.yonelimSecilir) return;
        CardManager.instance.YonelimDegistir();
        Bildirim.Goster(CardManager.instance.yonelim == Yonelim.Yatay ? "Yön: yatay" : "Yön: dikey");
    }

    // "Geri Al" butonu bunu çağırır
    public void GeriAlButonu()
    {
        if (gm == null || !gm.HazirliktaMi) return;
        GeriAl();
    }

    // ---------- İşlemler (testlerden de çağrılabilir) ----------

    public void PiyonSec(int oyuncuNo, bool sessiz = false)
    {
        if (gm == null) gm = GameManager.instance;
        seciliPiyon = gm.PiyonGetir(oyuncuNo);
        sonIslemYapanOyuncu = oyuncuNo;
        if (sessiz) return;
        string karakter = KarakterAdi(gm.OyuncuGetir(oyuncuNo)?.Karakter ?? CardData.KarakterSinifi.Tumu);
        Bildirim.Goster($"Oyuncu {oyuncuNo}{karakter} seçildi");
    }

    private static string KarakterAdi(CardData.KarakterSinifi k) =>
        k == CardData.KarakterSinifi.Tumu ? "" : $" ({Karakterler.Ad(k)})";

    public EklemeSonucu HareketEkle(Koordinat hedef)
    {
        if (seciliPiyon == null) return EklemeSonucu.GecersizAdim;
        int no = seciliPiyon.oyuncuNo;
        sonIslemYapanOyuncu = no;

        EklemeSonucu sonuc = gm.KuyrukGetir(no).HareketEkle(gm.Mac.Harita, hedef, gm.ayarlar.temelHareketAp);
        switch (sonuc)
        {
            case EklemeSonucu.Eklendi:
                gm.KuyrukGuncellendi();
                break;
            case EklemeSonucu.YetersizAp:
                Bildirim.Goster($"Yetersiz AP (Oyuncu {no})", new Color(1f, 0.6f, 0.2f));
                break;
            default:
                Bildirim.Goster("Rotanın son karesine bitişik, yürünebilir bir kare seç", new Color(1f, 0.8f, 0.4f));
                break;
        }
        return sonuc;
    }

    public bool KartSeciliMi => CardManager.instance != null && CardManager.instance.seciliKart != null;

    public EklemeSonucu KartiHedefle(Koordinat hedef)
    {
        if (!KartSeciliMi) return EklemeSonucu.KartYok;
        CardData kart = CardManager.instance.seciliKart;
        int no = CardManager.instance.seciliKartSahibi;
        sonIslemYapanOyuncu = no;

        EklemeSonucu sonuc = gm.KuyrukGetir(no).KartEkle(gm.Mac.Harita, kart, hedef, CardManager.instance.yonelim, gm.Mac.PlanlamaKalintilari(no));
        switch (sonuc)
        {
            case EklemeSonucu.Eklendi:
                CardManager.instance.KartOynandi(no, kart);
                gm.KuyrukGuncellendi();
                Bildirim.Goster($"{KartAdi(kart)} kuyruğa eklendi");
                break;
            case EklemeSonucu.YetersizAp:
                Bildirim.Goster($"Yetersiz AP: {KartAdi(kart)} {kart.apBedeli} AP istiyor", new Color(1f, 0.6f, 0.2f));
                KartSeciminiIptalEt();
                break;
            case EklemeSonucu.SinifUyumsuz:
                Bildirim.Goster($"{KartAdi(kart)} bu karakterin kartı değil", new Color(1f, 0.6f, 0.2f));
                KartSeciminiIptalEt();
                break;
            default:
                Bildirim.Goster("Bu kart oraya oynanamaz", new Color(1f, 0.8f, 0.4f));
                break;
        }
        return sonuc;
    }

    public bool YetenekSeciliMi => CardManager.instance != null && CardManager.instance.YetenekSeciliMi;

    public EklemeSonucu YetenegiHedefle(Koordinat hedef)
    {
        if (!YetenekSeciliMi) return EklemeSonucu.YetenekHazirDegil;
        int no = CardManager.instance.seciliYetenekSahibi;
        sonIslemYapanOyuncu = no;
        OyuncuKuyrugu kuyruk = gm.KuyrukGetir(no);
        string ad = Yetenekler.Ad(kuyruk.Oyuncu.Yetenek);

        AktifYetenek yetenek = kuyruk.Oyuncu.Yetenek;
        int secenek = CardManager.instance.yetenekSecenegi;
        EklemeSonucu sonuc = kuyruk.YetenekEkle(gm.Mac.Harita, hedef, secenek, gm.Mac.Ayarlar);
        if (sonuc == EklemeSonucu.Eklendi && yetenek == AktifYetenek.Sicrayis) ad += secenek == 0 ? " (balta)" : " (kalkan)";
        switch (sonuc)
        {
            case EklemeSonucu.Eklendi:
                CardManager.instance.SecimiIptalEt();
                gm.KuyrukGuncellendi();
                Bildirim.Goster($"{ad} kuyruğa eklendi");
                break;
            case EklemeSonucu.YetenekHazirDegil:
                Bildirim.Goster($"{ad} şu an kullanılamaz", new Color(1f, 0.6f, 0.2f));
                KartSeciminiIptalEt();
                break;
            case EklemeSonucu.SonHamleVar:
                Bildirim.Goster("Döne Döne Vurma her zaman son hamle: arkasına hamle eklenemez", new Color(1f, 0.8f, 0.4f));
                break;
            default:
                Bildirim.Goster(yetenek == AktifYetenek.Sicrayis
                        ? $"Sıçrayış en fazla {gm.Mac.Ayarlar.sicrayisMenzili - 1} kare öteye, üzerinde durulabilen bir kareye iner"
                        : "Girdap haritaya tam sığmalı ve merkezi üzerinde durulabilen bir kare olmalı", new Color(1f, 0.8f, 0.4f));
                break;
        }
        return sonuc;
    }

    // Menzilli alan kartında tıklanan kare, alanı menzilin içinde kalacak hedefe kıstırılır (önizlemeyle aynı)
    private Koordinat KistirilmisHedef(CardData kart, int sahip, Koordinat tiklanan)
    {
        Koordinat konum = gm.KuyrukGetir(sahip).SanalKonum;
        Koordinat? k = HedefKurallari.KistirilmisHedef(gm.Mac.Harita, kart, konum, tiklanan,
            gm.Mac.PlanlamaKalintilari(sahip), CardManager.instance.yonelim);
        return k ?? tiklanan;
    }

    public void KartSeciminiIptalEt()
    {
        if (CardManager.instance != null) CardManager.instance.SecimiIptalEt();
    }

    public Hamle GeriAl()
    {
        int no = seciliPiyon != null ? seciliPiyon.oyuncuNo : sonIslemYapanOyuncu;
        Hamle silinen = gm.KuyrukGetir(no).SonuncuyuGeriAl();
        if (silinen == null)
        {
            Bildirim.Goster($"Oyuncu {no}: geri alınacak hamle yok", new Color(0.8f, 0.8f, 0.8f));
            return null;
        }

        if (silinen.Tip == HamleTipi.Kart && CardManager.instance != null)
            CardManager.instance.KartGeriAlindi(silinen.OyuncuNo, silinen.Kart);

        gm.KuyrukGuncellendi();

        Color renk = no == 1 ? geriAlRengiOyuncu1 : geriAlRengiOyuncu2;
        GeriAlIsareti.Goster(GridManager.instance.DunyaKonumu(silinen.Hedef), renk);
        string ne = silinen.Tip == HamleTipi.Kart ? KartAdi(silinen.Kart)
            : silinen.Tip == HamleTipi.Yetenek ? Yetenekler.Ad(silinen.Yetenek) : "hareket";
        Bildirim.Goster($"Geri alındı: Oyuncu {no}, {ne}", renk);
        return silinen;
    }

    // ---------- Yardımcılar ----------

    private static string KartAdi(CardData kart) => CardManager.KartAdi(kart);

    // Arayüz panellerinin görselleri ekranın çoğunu kapladığı için sadece tıklanabilir öğeler (kart, buton) sayılır
    private readonly List<RaycastResult> uiSonuclari = new List<RaycastResult>();

    public bool TiklanabilirArayuzUzerinde(Vector2 ekranNoktasi)
    {
        if (EventSystem.current == null) return false;
        var veri = new PointerEventData(EventSystem.current) { position = ekranNoktasi };
        uiSonuclari.Clear();
        EventSystem.current.RaycastAll(veri, uiSonuclari);
        foreach (RaycastResult r in uiSonuclari)
        {
            if (r.gameObject.GetComponentInParent<Selectable>() != null) return true;
            if (r.gameObject.GetComponentInParent<CardDisplay>() != null) return true;
        }
        return false;
    }
}
