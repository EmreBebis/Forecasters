using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Forecasters.Kurallar;

// Hazırlık aşamasında oyuncunun ne yapıp ne yapamayacağını haritada gösterir:
// - Seçili piyon parlayıp söner, altında halka döner
// - Kuyruğun bittiği karede şeffaf silüet durur (hamleler oradan devam eder)
// - Piyon seçiliyken gidilebilecek bitişik kareler yeşil yanar
// - Kart seçiliyken oynanabilir kareler sarı yanar; farenin altındaki geçerli karede etki alanı kırmızı önizlenir
//   (sınırsız menzilde sadece farenin altı)
// - Atış kartında karakterden çıkan nişan lazeri merminin gerçekten gidebileceği yolu çizer; mermi seçilen kareye
//   ulaşamıyorsa (engel) kare soluk kırmızı olur
// - Büyü kalıntıları mor görünür
// - Kuyruktaki kartların etki alanı oyuncu renginde soluk görünür, hedefinde tick numaralı etiket durur
public class GorselGeriBildirim : MonoBehaviour
{
    [Header("Renkler")]
    public Color hareketRengi = new Color(0.25f, 0.95f, 0.35f, 0.45f);
    public Color hedefRengi = new Color(1f, 0.85f, 0.2f, 0.40f);
    public Color alanRengi = new Color(1f, 0.25f, 0.15f, 0.65f);
    public Color kalintiRengi = new Color(0.65f, 0.3f, 1f, 0.6f);
    public Color girdapRengi = new Color(0.6f, 0.25f, 1f, 0.6f);
    public Color ulasilamazRengi = new Color(1f, 0.35f, 0.3f, 0.22f);
    public Color nisanLazeriRengi = new Color(1f, 0.2f, 0.15f, 0.95f);
    public float nisanLazeriKalinligi = 0.06f;
    public Color oyuncu1Rengi = new Color(0.2f, 0.45f, 1f, 1f);
    public Color oyuncu2Rengi = new Color(1f, 0.25f, 0.2f, 1f);
    [Range(0f, 1f)] public float kuyrukAlanSaydamligi = 0.22f;

    [Header("Seçili Piyon")]
    public float nabizHizi = 3f;
    [Range(0f, 1f)] public float nabizGucu = 0.55f;

    [Header("Silüet")]
    [Range(0f, 1f)] public float siluetSaydamligi = 0.35f;

    private GameManager gm;
    private MouseController mc;
    private HayaletYoneticisi hayaletler;
    private float zeminUstu = 0.05f;

    // Kare vurguları (havuz)
    private readonly List<Renderer> kareler = new List<Renderer>();
    private int kullanilanKare;
    private readonly Dictionary<Color, Material> malzemeler = new Dictionary<Color, Material>();

    // Nişan lazerleri (havuz)
    private readonly List<LineRenderer> cizgiler = new List<LineRenderer>();
    private int kullanilanCizgi;

    // Etiketler (havuz)
    private readonly List<TextMeshPro> etiketler = new List<TextMeshPro>();
    private int kullanilanEtiket;

    // Halkalar ve silüetler
    private Transform secimHalkasi;
    private Transform siluetHalkasi;
    private readonly GameObject[] siluetler = new GameObject[2];

    private MaterialPropertyBlock blok;
    private GridMovement nabizdakiPiyon;

    // Testler için son çizilen durum
    public int HedefKareSayisi { get; private set; }
    public int AlanKareSayisi { get; private set; }
    public int HareketKareSayisi { get; private set; }
    public bool? NisanUlasiyor { get; private set; }          // farenin altındaki atış hedefine mermi varıyor mu
    public int NisanCizgiNoktaSayisi { get; private set; }
    public bool SiluetGorunuyor(int no) => siluetler[no - 1] != null && siluetler[no - 1].activeSelf;
    public Vector3 SiluetKonumu(int no) => siluetler[no - 1] != null ? siluetler[no - 1].transform.position : Vector3.zero;
    public Koordinat? ZorlaFareKaresi;

    void Start()
    {
        gm = GameManager.instance;
        mc = FindAnyObjectByType<MouseController>();
        hayaletler = FindAnyObjectByType<HayaletYoneticisi>();
        blok = new MaterialPropertyBlock();

        Tile ornek = GridManager.instance.KareGetir(new Koordinat(0, 0));
        if (ornek != null && ornek.floorVisual != null)
        {
            Renderer r = ornek.floorVisual.GetComponent<Renderer>();
            if (r != null) zeminUstu = r.bounds.max.y;
        }

        secimHalkasi = HalkaYap("SecimHalkasi", 0.95f);
        siluetHalkasi = HalkaYap("SiluetHalkasi", 0.75f);
    }

    void LateUpdate()
    {
        kullanilanKare = 0;
        kullanilanEtiket = 0;
        kullanilanCizgi = 0;
        HedefKareSayisi = AlanKareSayisi = HareketKareSayisi = 0;
        NisanUlasiyor = null;
        NisanCizgiNoktaSayisi = 0;

        bool hazirlik = gm != null && gm.Mac != null && gm.HazirliktaMi;
        GridMovement secili = hazirlik && mc != null ? mc.seciliPiyon : null;

        NabzaUygula(secili);

        if (gm != null && gm.Mac != null) KalintilariCiz();

        if (hazirlik)
        {
            for (int no = 1; no <= Mac.OyuncuSayisi; no++) KuyrukCiz(no);
            if (secili != null) SecimCiz(secili);
        }
        for (int no = 1; no <= Mac.OyuncuSayisi; no++) SiluetGuncelle(no, hazirlik);
        HalkalariGuncelle(secili);

        for (int i = kullanilanKare; i < kareler.Count; i++) kareler[i].gameObject.SetActive(false);
        for (int i = kullanilanEtiket; i < etiketler.Count; i++) etiketler[i].gameObject.SetActive(false);
        for (int i = kullanilanCizgi; i < cizgiler.Count; i++) cizgiler[i].gameObject.SetActive(false);
    }

    // ---------- Seçim ----------

    // Sıçrayış: menzildeki iniş kareleri sarı, farenin altındaki iniş karesinin vuruş alanı kırmızı
    private void SicrayisCiz(Harita harita, Koordinat bas, Koordinat? fare, bool balta)
    {
        EtkiAyarlari a = gm.Mac.Ayarlar;
        int m = a.sicrayisMenzili - 1;
        for (int dz = -m; dz <= m; dz++)
            for (int dx = -m; dx <= m; dx++)
            {
                var k = new Koordinat(bas.X + dx, bas.Z + dz);
                if (!Yetenekler.SicrayisHedefiGecerli(harita, bas, k, a)) continue;
                KareCiz(k, hedefRengi, 0.01f);
                HedefKareSayisi++;
            }
        if (!fare.HasValue) return;
        bool gecerli = Yetenekler.SicrayisHedefiGecerli(harita, bas, fare.Value, a);
        foreach (Koordinat k in Yetenekler.SicrayisAlani(harita, fare.Value, balta))
        {
            Color c = gecerli ? alanRengi : ulasilamazRengi;
            if (gecerli && k == fare.Value) c.a = Mathf.Min(1f, c.a + 0.25f);
            KareCiz(k, c, 0.02f);
            AlanKareSayisi++;
        }
        NisanUlasiyor = gecerli;
    }

    private void SecimCiz(GridMovement piyon)
    {
        Harita harita = gm.Mac.Harita;
        CardManager cm = CardManager.instance;
        Koordinat? fare = FareKaresi();

        // Aktif yetenek: Pelerin'de kendi karesi, Girdap'ta farenin altında 3x3 önizleme
        // (geçerliyse mor, haritaya sığmıyor ya da merkez durulamıyorsa soluk kırmızı)
        if (cm != null && cm.YetenekSeciliMi)
        {
            OyuncuKuyrugu ykuyruk = gm.KuyrukGetir(cm.seciliYetenekSahibi);
            AktifYetenek y = ykuyruk.Oyuncu.Yetenek;
            if (!Yetenekler.HedefGerekir(y))
            {
                KareCiz(ykuyruk.SanalKonum, hedefRengi, 0.01f);
                HedefKareSayisi = 1;
                return;
            }
            if (y == AktifYetenek.Sicrayis)
            {
                SicrayisCiz(harita, ykuyruk.SanalKonum, fare, cm.yetenekSecenegi == 0);
                return;
            }
            if (!fare.HasValue) return;
            bool gecerli = Yetenekler.GirdapHedefiGecerli(harita, fare.Value);
            foreach (Koordinat k in Yetenekler.GirdapAlani(fare.Value))
            {
                if (!harita.OyunAlaninda(k)) continue;
                Color c = gecerli ? girdapRengi : ulasilamazRengi;
                if (gecerli && k == fare.Value) c.a = Mathf.Min(1f, c.a + 0.25f);
                KareCiz(k, c, 0.02f);
                AlanKareSayisi++;
            }
            NisanUlasiyor = gecerli;
            return;
        }

        if (cm != null && cm.seciliKart != null)
        {
            int sahip = cm.seciliKartSahibi;
            CardData kart = cm.seciliKart;
            Koordinat konum = gm.KuyrukGetir(sahip).SanalKonum;
            HashSet<Koordinat> kalintilar = gm.Mac.PlanlamaKalintilari(sahip);
            List<Koordinat> hedefler = HedefKurallari.GecerliHedefler(harita, kart, konum, kalintilar, cm.yonelim);
            bool fareGecerli = fare.HasValue && hedefler.Contains(fare.Value);

            // Atış kartları (mermi / lazer): bütün harita geçerli olduğu için kareler tek tek yakılmaz.
            // Farenin altındaki hedefe karakterden nişan lazeri çizilir; lazer merminin gerçekten gideceği yolu
            // gösterir (engelde biter, Seken Lazer seker). Mermi seçilen kareye varamıyorsa kare soluk kırmızı olur.
            // Döne Döne Vurma: son konumun etrafındaki 5x5 alan (aksiyonun son tick'inde vurur)
            if (kart.ozelEtki == OzelEtki.DoneDoneVurma)
            {
                Color c = alanRengi;
                c.a *= 0.55f;
                foreach (Koordinat k in Mac.DoneDoneAlani(harita, konum, gm.Mac.Ayarlar)) { KareCiz(k, c, 0.015f); AlanKareSayisi++; }
            }

            if (Atis(kart))
            {
                // Menzilli atış (Balta Fırlatma): menzilin tamamı sarı
                if (kart.menzil > 0)
                    foreach (Koordinat k in hedefler) { KareCiz(k, hedefRengi, 0.01f); HedefKareSayisi++; }
                if (!fareGecerli) return;
                bool delici = DeliciKalir(sahip, gm.KuyrukGetir(sahip).Hamleler.Count);
                AtisYolu iz = HedefKurallari.AtisIzi(harita, kart, konum, fare.Value, HedefKurallari.HaritaAtisEngeli(harita, delici));
                bool ulasir = kart.alanSekli == AlanSekli.SekenLazer ? iz.Kareler.Contains(fare.Value) : !iz.Engellendi;
                KareCiz(fare.Value, ulasir ? alanRengi : ulasilamazRengi, 0.02f);
                CizgiCiz(iz.Noktalar, nisanLazeriRengi, nisanLazeriKalinligi);
                AlanKareSayisi = 1;
                NisanUlasiyor = ulasir;
                NisanCizgiNoktaSayisi = iz.Noktalar.Count;
                return;
            }

            // Menzilli kare kartlarında sarı kareler menzilin tamamıdır; alan fare nerede olursa olsun
            // menzilin içine kıstırılır (menzil kenarında 2x2 içeri kayar)
            if (HedefKurallari.MenzilliKare(kart))
            {
                List<Koordinat> menzil = HedefKurallari.MenzilKareleri(harita, kart, konum);
                foreach (Koordinat k in menzil) KareCiz(k, hedefRengi, 0.01f);
                HedefKareSayisi = menzil.Count;
            }
            else if (!SinirsizKare(kart))
            {
                foreach (Koordinat k in hedefler) KareCiz(k, hedefRengi, 0.01f);
                HedefKareSayisi = hedefler.Count;
            }

            Koordinat? alanHedefi = fare.HasValue
                ? HedefKurallari.KistirilmisHedef(harita, kart, konum, fare.Value, kalintilar, cm.yonelim)
                : null;
            if (alanHedefi.HasValue)
            {
                List<Koordinat> alan = HedefKurallari.EtkiAlani(harita, kart, konum, alanHedefi.Value, cm.yonelim, kalintilar);
                foreach (Koordinat k in alan) KareCiz(k, alanRengi, 0.02f);
                AlanKareSayisi = alan.Count;
            }
            return;
        }

        // Kart yok: gidilebilecek bitişik kareler
        OyuncuKuyrugu kuyruk = gm.KuyrukGetir(piyon.oyuncuNo);
        if (kuyruk.Oyuncu.Ap < gm.ayarlar.temelHareketAp) return;
        Koordinat s = kuyruk.SanalKonum;
        foreach (var d in new[] { new Koordinat(1, 0), new Koordinat(-1, 0), new Koordinat(0, 1), new Koordinat(0, -1) })
        {
            var k = new Koordinat(s.X + d.X, s.Z + d.Z);
            if (!harita.TemelAdimGecerliMi(s, k)) continue;
            Color renk = hareketRengi;
            if (fare.HasValue && fare.Value == k) renk.a = Mathf.Min(1f, renk.a + 0.3f);
            KareCiz(k, renk, 0.01f);
            HareketKareSayisi++;
        }
    }

    // ---------- Kuyruk ----------

    private void KuyrukCiz(int no)
    {
        Harita harita = gm.Mac.Harita;
        Color renk = no == 1 ? oyuncu1Rengi : oyuncu2Rengi;
        Color soluk = renk;
        soluk.a = kuyrukAlanSaydamligi;

        IReadOnlyList<Hamle> hamleler = gm.KuyrukGetir(no).Hamleler;
        var kalintilar = new HashSet<Koordinat>(gm.Mac.Kalintilar);
        for (int i = 0; i < hamleler.Count; i++)
        {
            Hamle h = hamleler[i];
            if (h.Tip == HamleTipi.Yetenek)
            {
                if (h.Yetenek == AktifYetenek.KozmikGirdap)
                    foreach (Koordinat k in Yetenekler.GirdapAlani(h.Hedef))
                        if (harita.OyunAlaninda(k)) KareCiz(k, soluk, 0.005f);
                string yad = Yetenekler.Ad(h.Yetenek);
                if (h.Yetenek == AktifYetenek.Sicrayis)
                {
                    foreach (Koordinat k in Yetenekler.SicrayisAlani(harita, h.Hedef, h.Secenek == 0)) KareCiz(k, soluk, 0.005f);
                    yad += h.Secenek == 0 ? " (balta)" : " (kalkan)";
                }
                EtiketCiz(h.Hedef, $"{i + 1}: {yad}", renk, no);
                continue;
            }
            if (h.Tip != HamleTipi.Kart) continue;
            if (Atis(h.Kart))
            {
                // Atışta hedef kare ve merminin yolu soluk lazerle
                KareCiz(h.Hedef, soluk, 0.005f);
                AtisYolu iz = HedefKurallari.AtisIzi(harita, h.Kart, h.Baslangic, h.Hedef,
                    HedefKurallari.HaritaAtisEngeli(harita, DeliciKalir(no, i)));
                Color cizgi = renk;
                cizgi.a = 0.45f;
                CizgiCiz(iz.Noktalar, cizgi, nisanLazeriKalinligi * 0.7f);
            }
            else if (h.DoneDoneMi)
                foreach (Koordinat k in Mac.DoneDoneAlani(harita, h.Baslangic, gm.Mac.Ayarlar)) KareCiz(k, soluk, 0.005f);
            else
                foreach (Koordinat k in HedefKurallari.EtkiAlani(harita, h.Kart, h.Baslangic, h.Hedef, h.Yonelim, kalintilar))
                    KareCiz(k, soluk, 0.005f);
            string etiket = h.DoneDoneMi ? $"{i + 1}: {CardManager.KartAdi(h.Kart)} (son tick)" : $"{i + 1}: {CardManager.KartAdi(h.Kart)}";
            EtiketCiz(h.Hedef, etiket, renk, no);
        }
    }

    // ---------- Büyü kalıntıları ----------

    // Kalıntılar oyun boyu kalır: her iki aşamada da mor kare
    private void KalintilariCiz()
    {
        KalintiSayisi = 0;
        foreach (Koordinat k in gm.Mac.Kalintilar)
        {
            KareCiz(k, kalintiRengi, 0.003f);
            KalintiSayisi++;
        }
    }

    public int KalintiSayisi { get; private set; }

    // Kuyruğun ilk "adet" hamlesinden sonra oynanacak atış delici mi:
    // oyuncunun kalan Delici hakkı + kuyruktaki Delici Mühimmat kartları, önceki atışlar düşülür
    private bool DeliciKalir(int no, int adet)
    {
        int hak = gm.OyuncuGetir(no).DeliciHak;
        IReadOnlyList<Hamle> hamleler = gm.KuyrukGetir(no).Hamleler;
        for (int i = 0; i < adet && i < hamleler.Count; i++)
        {
            CardData k = hamleler[i].Tip == HamleTipi.Kart ? hamleler[i].Kart : null;
            if (k == null) continue;
            if (k.ozelEtki == OzelEtki.DeliciMuhimmat) hak += gm.Mac.Ayarlar.deliciAtisSayisi;
            else if (Atis(k) && hak > 0) hak--;
        }
        return hak > 0;
    }

    // Mermi / lazer atışı: yol kareleri değil, lazer çizgisi gösterilir
    private static bool Atis(CardData kart) =>
        kart != null && (kart.alanSekli == AlanSekli.MermiCizgisi || kart.alanSekli == AlanSekli.SekenLazer);

    // Haritanın her yerine oynanabilen kart: sarı kare doldurmak bilgi vermez
    private static bool SinirsizKare(CardData kart) =>
        kart != null && kart.hedefTipi == HedefTipi.Kare && kart.menzil <= 0;

    // ---------- Silüet ----------

    private void SiluetGuncelle(int no, bool hazirlik)
    {
        GridMovement piyon = gm != null ? gm.PiyonGetir(no) : null;
        bool goster = false;
        Koordinat son = default;
        if (hazirlik && piyon != null)
        {
            OyuncuKuyrugu kuyruk = gm.KuyrukGetir(no);
            son = kuyruk.SanalKonum;
            goster = kuyruk.Sayi > 0 && son != kuyruk.Oyuncu.Konum;
        }

        GameObject siluet = siluetler[no - 1];
        if (!goster)
        {
            if (siluet != null) siluet.SetActive(false);
            return;
        }

        if (siluet == null)
        {
            siluet = SiluetYap(no, piyon);
            siluetler[no - 1] = siluet;
        }
        siluet.SetActive(true);
        siluet.transform.position = piyon.KareMerkezi(son);
    }

    private GameObject SiluetYap(int no, GridMovement piyon)
    {
        GameObject kaynak = null;
        if (hayaletler != null)
        {
            GhostController prefab = no == 1 ? hayaletler.hayaletOyuncu1 : hayaletler.hayaletOyuncu2;
            if (prefab != null) kaynak = prefab.gameObject;
        }

        GameObject siluet = kaynak != null
            ? Instantiate(kaynak)
            : Instantiate(piyon.GetComponentInChildren<MeshFilter>().gameObject);
        siluet.name = $"SonKonumSilueti_Oyuncu{no}";
        foreach (GhostController g in siluet.GetComponentsInChildren<GhostController>()) DestroyImmediate(g);
        foreach (GridMovement g in siluet.GetComponentsInChildren<GridMovement>()) DestroyImmediate(g);
        foreach (Collider c in siluet.GetComponentsInChildren<Collider>()) DestroyImmediate(c);
        siluet.transform.localScale = piyon.transform.localScale;

        Color renk = no == 1 ? oyuncu1Rengi : oyuncu2Rengi;
        renk.a = siluetSaydamligi;
        foreach (Renderer r in siluet.GetComponentsInChildren<Renderer>())
        {
            var pb = new MaterialPropertyBlock();
            r.GetPropertyBlock(pb);
            pb.SetColor("_BaseColor", renk);
            r.SetPropertyBlock(pb);
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        return siluet;
    }

    // ---------- Seçili piyon ----------

    private void NabzaUygula(GridMovement secili)
    {
        if (nabizdakiPiyon != null && nabizdakiPiyon != secili)
        {
            foreach (Renderer r in nabizdakiPiyon.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(null);
        }
        nabizdakiPiyon = secili;
        if (secili == null) return;

        float t = (Mathf.Sin(Time.time * nabizHizi) + 1f) * 0.5f * nabizGucu;
        foreach (Renderer r in secili.GetComponentsInChildren<Renderer>())
        {
            Color temel = r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor")
                ? r.sharedMaterial.GetColor("_BaseColor") : Color.white;
            r.GetPropertyBlock(blok);
            blok.SetColor("_BaseColor", Color.Lerp(temel, Color.white, t));
            r.SetPropertyBlock(blok);
        }
    }

    private void HalkalariGuncelle(GridMovement secili)
    {
        bool var = secili != null;
        secimHalkasi.gameObject.SetActive(var);
        siluetHalkasi.gameObject.SetActive(false);
        if (!var) return;

        Color renk = secili.oyuncuNo == 1 ? oyuncu1Rengi : oyuncu2Rengi;
        float olcek = 0.95f + Mathf.Sin(Time.time * nabizHizi) * 0.06f;
        Vector3 p = secili.transform.position;
        secimHalkasi.position = new Vector3(p.x, zeminUstu + 0.012f, p.z);
        secimHalkasi.localScale = new Vector3(olcek, 0.005f, olcek);
        RenkVer(secimHalkasi, renk);

        if (SiluetGorunuyor(secili.oyuncuNo))
        {
            Vector3 s = SiluetKonumu(secili.oyuncuNo);
            siluetHalkasi.gameObject.SetActive(true);
            siluetHalkasi.position = new Vector3(s.x, zeminUstu + 0.012f, s.z);
            Color soluk = renk;
            soluk.a = 0.6f;
            RenkVer(siluetHalkasi, soluk);
        }
    }

    private Transform HalkaYap(string ad, float boyut)
    {
        GameObject halka = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        halka.name = ad;
        Destroy(halka.GetComponent<Collider>());
        halka.transform.SetParent(transform, false);
        halka.transform.localScale = new Vector3(boyut, 0.005f, boyut);
        Renderer r = halka.GetComponent<Renderer>();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.sharedMaterial = Malzeme(Color.white);
        halka.SetActive(false);
        return halka.transform;
    }

    private void RenkVer(Transform t, Color renk)
    {
        Renderer r = t.GetComponent<Renderer>();
        r.sharedMaterial = Malzeme(renk);
    }

    // ---------- Çizim yardımcıları ----------

    private void KareCiz(Koordinat k, Color renk, float ekYukseklik)
    {
        if (kullanilanKare >= kareler.Count)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "KareVurgusu";
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(transform, false);
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            float boy = GridManager.instance.kareBoyutu * 0.92f;
            q.transform.localScale = new Vector3(boy, boy, 1f);
            Renderer r = q.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            kareler.Add(r);
        }
        Renderer kare = kareler[kullanilanKare++];
        kare.gameObject.SetActive(true);
        Vector3 p = GridManager.instance.DunyaKonumu(k);
        kare.transform.position = new Vector3(p.x, zeminUstu + 0.01f + ekYukseklik, p.z);
        kare.sharedMaterial = Malzeme(renk);
    }

    private void CizgiCiz(List<Nokta> noktalar, Color renk, float kalinlik)
    {
        if (noktalar == null || noktalar.Count < 2) return;
        if (kullanilanCizgi >= cizgiler.Count) cizgiler.Add(AtisCizimi.CizgiYap(transform, "NisanLazeri"));
        LineRenderer lr = cizgiler[kullanilanCizgi++];
        lr.gameObject.SetActive(true);
        List<Vector3> d = AtisCizimi.Dunya(noktalar, zeminUstu + 0.5f);
        lr.positionCount = d.Count;
        lr.SetPositions(d.ToArray());
        lr.widthMultiplier = kalinlik;
        lr.startColor = lr.endColor = renk;
    }

    private void EtiketCiz(Koordinat k, string metin, Color renk, int no)
    {
        if (kullanilanEtiket >= etiketler.Count)
        {
            var go = new GameObject("KuyrukEtiketi");
            go.transform.SetParent(transform, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.fontSize = 2.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(3f, 0.6f);
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = new Color32(0, 0, 0, 255);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.isOverlay = true; // engellerin arkasında kalmasın
            etiketler.Add(tmp);
        }
        TextMeshPro e = etiketler[kullanilanEtiket++];
        e.gameObject.SetActive(true);
        e.text = metin;
        e.color = Color.Lerp(renk, Color.white, 0.35f);
        Vector3 p = GridManager.instance.DunyaKonumu(k);
        // Aynı karede iki oyuncunun etiketi üst üste binmesin
        e.transform.position = new Vector3(p.x, zeminUstu + 0.9f + (no - 1) * 0.35f, p.z);
        if (Camera.main != null) e.transform.rotation = Camera.main.transform.rotation;
    }

    private Material Malzeme(Color renk)
    {
        if (malzemeler.TryGetValue(renk, out Material m) && m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetColor("_BaseColor", renk);
        malzemeler[renk] = m;
        return m;
    }

    // Farenin üstünde olduğu kare (arayüz üstündeyse yok)
    private Koordinat? FareKaresi()
    {
        if (ZorlaFareKaresi.HasValue) return ZorlaFareKaresi;
        if (Mouse.current == null || Camera.main == null || mc == null) return null;
        Vector2 ekran = Mouse.current.position.ReadValue();
        if (mc.TiklanabilirArayuzUzerinde(ekran)) return null;
        Ray ray = Camera.main.ScreenPointToRay(ekran);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f, mc.gridLayer))
            return GridManager.instance.DunyadanKoordinat(hit.point);
        return null;
    }
}
