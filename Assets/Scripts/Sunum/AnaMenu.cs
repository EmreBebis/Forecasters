using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Forecasters.Kurallar;

// Ana menü: Oyna (karakter + deste + harita seçimi), Desteler (kayıtlı desteleri düzenleme),
// Harita Geçmişi (favori, tekrar oyna, sil), Çıkış. Arayüz koddan kurulur.
public class AnaMenu : MonoBehaviour
{
    private RectTransform kok;
    private readonly List<Texture2D> dokular = new List<Texture2D>();

    // Oyna ekranının seçimleri
    private readonly CardData.KarakterSinifi[] karakter = { CardData.KarakterSinifi.Buyucu, CardData.KarakterSinifi.KeskinNisanci };
    private readonly string[] desteId = { "", "" };
    [System.NonSerialized] private GecmisKaydi secilenHarita; // null = rastgele

    // Desteler ekranı
    private CardData.KarakterSinifi duzenlenenKarakter = CardData.KarakterSinifi.Buyucu;
    private string duzenlenenDeste = "";

    // Testler / denetim için
    public string Ekran { get; private set; } = "";

    private static DesteKoleksiyonu Desteler => DesteDeposu.Koleksiyon;
    private static HaritaGecmisi Gecmis => HaritaGecmisiDeposu.Gecmis;

    void Start()
    {
        Time.timeScale = 1f;
        CanvasKur();
        DesteSecimleriniYukle();
        AnaEkran();
    }

    void OnDestroy()
    {
        foreach (Texture2D t in dokular) if (t != null) Destroy(t);
    }

    private void CanvasKur()
    {
        var go = new GameObject("MenuCanvas", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        Image arka = Arayuz.Panel(go.transform, Arayuz.Arkaplan, "Arkaplan");
        Arayuz.Doldur(arka.rectTransform);
        kok = Arayuz.Nesne("Ekran", go.transform);
        Arayuz.Doldur(kok, 60, 60, 40, 40);
    }

    private void Temizle()
    {
        for (int i = kok.childCount - 1; i >= 0; i--) Destroy(kok.GetChild(i).gameObject);
        foreach (Texture2D t in dokular) if (t != null) Destroy(t);
        dokular.Clear();
    }

    private RectTransform EkranKur(string ad, string baslik)
    {
        Temizle();
        Ekran = ad;
        RectTransform d = Arayuz.Dikey(kok, 16, 0, ad);
        Arayuz.Doldur(d);
        if (!string.IsNullOrEmpty(baslik))
        {
            TextMeshProUGUI b = Arayuz.Yazi(d, baslik, 46, TextAlignmentOptions.MidlineLeft);
            b.fontStyle = FontStyles.Bold;
            Arayuz.Boyut(b, 64);
        }
        return d;
    }

    // ---------- Ana ekran ----------

    public void AnaEkran()
    {
        Temizle();
        Ekran = "Ana";
        RectTransform d = Arayuz.Dikey(kok, 18, 0, "Ana");
        d.anchorMin = d.anchorMax = new Vector2(0.5f, 0.5f);
        d.sizeDelta = new Vector2(900, 600);
        d.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(190, 190, 0, 0);
        d.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

        TextMeshProUGUI baslik = Arayuz.Yazi(d, "FORECASTERS", 72, TextAlignmentOptions.Center);
        baslik.fontStyle = FontStyles.Bold;
        baslik.textWrappingMode = TextWrappingModes.NoWrap;
        Arayuz.Boyut(baslik, 110);
        Arayuz.Boyut(Arayuz.Yazi(d, "Proje Senkron", 28, TextAlignmentOptions.Center, Arayuz.Soluk), 40);

        Arayuz.Buton(d, "Oyna", OynaEkrani, Arayuz.Ana, 70, -1, 32);
        Arayuz.Buton(d, "Desteler", DestelerEkrani, Arayuz.Ikincil, 64, -1, 28);
        Arayuz.Buton(d, "Harita Geçmişi", () => GecmisEkrani(false), Arayuz.Ikincil, 64, -1, 28);
        Arayuz.Buton(d, "Çıkış", Cikis, Arayuz.Ikincil, 64, -1, 28);
    }

    private void Cikis()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- Oyna ----------

    private void DesteSecimleriniYukle()
    {
        for (int no = 1; no <= 2; no++)
        {
            KayitliDeste secili = Desteler.Bul(no == 1 ? Desteler.secili1 : Desteler.secili2);
            if (secili != null) karakter[no - 1] = secili.karakter;
            desteId[no - 1] = Desteler.Secili(no, karakter[no - 1])?.id ?? "";
        }
    }

    public void OynaEkrani()
    {
        RectTransform d = EkranKur("Oyna", "Maç kur");

        RectTransform sutunlar = Arayuz.Yatay(d, 24, 0, "Oyuncular");
        Arayuz.Boyut(sutunlar, -1, -1, 1, 1);
        sutunlar.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
        for (int no = 1; no <= 2; no++) OyuncuSutunu(sutunlar, no);

        // Harita
        Image hp = Arayuz.Panel(d, Arayuz.PanelRengi, "Harita");
        Arayuz.Boyut(hp, 150);
        RectTransform hs = Arayuz.Yatay(hp.transform, 18, 14);
        Arayuz.Doldur(hs);
        if (secilenHarita != null) Onizleme(hs, secilenHarita.harita, 120);
        RectTransform hy = Arayuz.Dikey(hs, 4);
        Arayuz.Boyut(hy, -1, -1, 1);
        Arayuz.Boyut(Arayuz.Yazi(hy, "Harita", 22, TextAlignmentOptions.MidlineLeft, Arayuz.Soluk), 30);
        Arayuz.Boyut(Arayuz.Yazi(hy, secilenHarita == null ? "Rastgele (her maçta yeni, dengeli)" : KayitBasligi(secilenHarita), 28), 40);
        Arayuz.Buton(hs, "Rastgele", () => { secilenHarita = null; OynaEkrani(); },
            secilenHarita == null ? Arayuz.Secili : Arayuz.Ikincil, 54, 180);
        Arayuz.Buton(hs, "Geçmişten seç", () => GecmisEkrani(true), Arayuz.Ikincil, 54, 240);

        RectTransform alt = Arayuz.Yatay(d, 16);
        Arayuz.Boyut(alt, 70);
        Arayuz.Buton(alt, "Geri", AnaEkran, Arayuz.Ikincil, 64, 200);
        Arayuz.Bosluk(alt);
        string engel = BaslatmaEngeli();
        if (engel != null) Arayuz.Boyut(Arayuz.Yazi(alt, engel, 22, TextAlignmentOptions.MidlineRight, Arayuz.Uyari), -1, 700);
        Button basla = Arayuz.Buton(alt, "Maçı başlat", MaciBaslat, Arayuz.Basari, 64, 300, 30);
        basla.interactable = engel == null;
    }

    private void OyuncuSutunu(Transform ebeveyn, int no)
    {
        Image p = Arayuz.Panel(ebeveyn, Arayuz.PanelRengi, $"Oyuncu{no}");
        Arayuz.Boyut(p, -1, -1, 1, 1);
        RectTransform d = Arayuz.Dikey(p.transform, 10, 18);
        Arayuz.Doldur(d);

        Color renk = no == 1 ? new Color(0.45f, 0.65f, 1f) : new Color(1f, 0.5f, 0.45f);
        TextMeshProUGUI b = Arayuz.Yazi(d, $"Oyuncu {no}", 34, TextAlignmentOptions.MidlineLeft, renk);
        b.fontStyle = FontStyles.Bold;
        Arayuz.Boyut(b, 46);

        RectTransform kr = Arayuz.Yatay(d, 10);
        Arayuz.Boyut(kr, 56);
        foreach (CardData.KarakterSinifi k in new[] { CardData.KarakterSinifi.Buyucu, CardData.KarakterSinifi.KeskinNisanci })
        {
            CardData.KarakterSinifi kk = k;
            Button kb = Arayuz.Buton(kr, MacKurulumu.KarakterAdi(k), () =>
            {
                karakter[no - 1] = kk;
                desteId[no - 1] = Desteler.Secili(no, kk)?.id ?? "";
                OynaEkrani();
            }, karakter[no - 1] == k ? Arayuz.Secili : Arayuz.Ikincil, 54, 240);
        }

        Arayuz.Boyut(Arayuz.Yazi(d, "Deste", 22, TextAlignmentOptions.MidlineLeft, Arayuz.Soluk), 30);
        RectTransform liste = Arayuz.Kaydirma(d, out _, 6);
        Arayuz.Boyut(liste.parent.parent.GetComponent<RectTransform>(), -1, -1, -1, 1);
        List<KayitliDeste> desteler = Desteler.KarakterDesteleri(karakter[no - 1]);
        if (desteler.Count == 0)
            Arayuz.Boyut(Arayuz.Yazi(liste, "Bu karakter için deste yok. Desteler'den oluştur.", 22, TextAlignmentOptions.MidlineLeft, Arayuz.Uyari), 40);
        foreach (KayitliDeste ds in desteler)
        {
            string id = ds.id;
            DesteKurallari.Ozet o = DesteDeposu.Denetle(ds);
            string metin = $"{ds.ad}  <size=70%>({ds.Toplam} kart{(o.Gecerli ? "" : ", <color=#FF8A80>kurala uymuyor</color>")})</size>";
            Button db = Arayuz.Buton(liste, metin, () => { desteId[no - 1] = id; OynaEkrani(); },
                desteId[no - 1] == id ? Arayuz.Secili : Arayuz.SatirRengi, 50, -1, 22);
            db.GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.MidlineLeft;
        }

        KayitliDeste secili = Desteler.Bul(desteId[no - 1]);
        if (secili != null)
        {
            DesteKurallari.Ozet o = DesteDeposu.Denetle(secili);
            if (!o.Gecerli)
                Arayuz.Boyut(Arayuz.Yazi(d, "Uyarı: " + o.Hatalar[0] + (o.Hatalar.Count > 1 ? $" (+{o.Hatalar.Count - 1})" : "") +
                    ". Yine de oynanabilir.", 20, TextAlignmentOptions.TopLeft, Arayuz.Uyari), 56);
        }
    }

    private string BaslatmaEngeli()
    {
        for (int no = 1; no <= 2; no++)
        {
            KayitliDeste d = Desteler.Bul(desteId[no - 1]);
            if (d == null || d.karakter != karakter[no - 1]) return $"Oyuncu {no} için deste seç";
            if (d.Toplam == 0) return $"Oyuncu {no}'in destesi boş";
        }
        return null;
    }

    public void MaciBaslat()
    {
        if (BaslatmaEngeli() != null) return;
        MacKurulumu.Deste1 = Desteler.Bul(desteId[0]).Kopya();
        MacKurulumu.Deste2 = Desteler.Bul(desteId[1]).Kopya();
        MacKurulumu.Harita = secilenHarita != null ? secilenHarita.harita.Kopya() : null;
        Desteler.SeciliYap(1, desteId[0]);
        Desteler.SeciliYap(2, desteId[1]);
        DesteDeposu.Kaydet();
        SceneManager.LoadScene(MacKurulumu.OyunSahnesi);
    }

    // ---------- Desteler ----------

    public void DestelerEkrani()
    {
        RectTransform d = EkranKur("Desteler", "Desteler");

        RectTransform sekmeler = Arayuz.Yatay(d, 10);
        Arayuz.Boyut(sekmeler, 56);
        foreach (CardData.KarakterSinifi k in new[] { CardData.KarakterSinifi.Buyucu, CardData.KarakterSinifi.KeskinNisanci })
        {
            CardData.KarakterSinifi kk = k;
            Arayuz.Buton(sekmeler, MacKurulumu.KarakterAdi(k), () => { duzenlenenKarakter = kk; duzenlenenDeste = ""; DestelerEkrani(); },
                duzenlenenKarakter == k ? Arayuz.Secili : Arayuz.Ikincil, 54, 260);
        }

        List<KayitliDeste> liste = Desteler.KarakterDesteleri(duzenlenenKarakter);
        KayitliDeste secili = Desteler.Bul(duzenlenenDeste);
        if (secili == null || secili.karakter != duzenlenenKarakter) secili = liste.Count > 0 ? liste[0] : null;
        duzenlenenDeste = secili?.id ?? "";

        RectTransform govde = Arayuz.Yatay(d, 20);
        Arayuz.Boyut(govde, -1, -1, 1, 1);
        govde.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;

        // Sol: deste listesi
        Image sol = Arayuz.Panel(govde, Arayuz.PanelRengi, "DesteListesi");
        Arayuz.Boyut(sol, -1, 420);
        RectTransform sd = Arayuz.Dikey(sol.transform, 10, 14);
        Arayuz.Doldur(sd);
        RectTransform icerik = Arayuz.Kaydirma(sd, out _, 6);
        Arayuz.Boyut(icerik.parent.parent.GetComponent<RectTransform>(), -1, -1, -1, 1);
        foreach (KayitliDeste ds in liste)
        {
            string id = ds.id;
            Button b = Arayuz.Buton(icerik, $"{ds.ad}  <size=70%>({ds.Toplam})</size>", () => { duzenlenenDeste = id; DestelerEkrani(); },
                id == duzenlenenDeste ? Arayuz.Secili : Arayuz.SatirRengi, 50, -1, 22);
            b.GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.MidlineLeft;
        }
        RectTransform sb = Arayuz.Yatay(sd, 8);
        Arayuz.Boyut(sb, 54);
        Arayuz.Buton(sb, "Yeni", () =>
        {
            duzenlenenDeste = Desteler.Yeni(duzenlenenKarakter).id;
            DesteDeposu.Kaydet();
            DestelerEkrani();
        }, Arayuz.Ana, 50, 120);
        Button kopya = Arayuz.Buton(sb, "Kopyala", () =>
        {
            KayitliDeste k = Desteler.Kopyala(duzenlenenDeste);
            if (k != null) duzenlenenDeste = k.id;
            DesteDeposu.Kaydet();
            DestelerEkrani();
        }, Arayuz.Ikincil, 50, 130);
        kopya.interactable = secili != null;
        Button sil = null;
        sil = Arayuz.Buton(sb, "Sil", () => OnayliSil(sil, () =>
        {
            Desteler.Sil(duzenlenenDeste);
            duzenlenenDeste = "";
            DesteDeposu.Kaydet();
            DestelerEkrani();
        }), Arayuz.Tehlike, 50, 120);
        sil.interactable = secili != null;

        // Sağ: seçili destenin kartları
        Image sag = Arayuz.Panel(govde, Arayuz.PanelRengi, "DesteIcerigi");
        Arayuz.Boyut(sag, -1, -1, 1, 1);
        RectTransform rd = Arayuz.Dikey(sag.transform, 10, 14);
        Arayuz.Doldur(rd);
        if (secili == null)
        {
            Arayuz.Boyut(Arayuz.Yazi(rd, "Bu karakter için deste yok. \"Yeni\" ile oluştur.", 26), 50);
        }
        else
        {
            DesteIcerigi(rd, secili);
        }

        RectTransform alt = Arayuz.Yatay(d, 16);
        Arayuz.Boyut(alt, 70);
        Arayuz.Buton(alt, "Geri", AnaEkran, Arayuz.Ikincil, 64, 200);
        Arayuz.Bosluk(alt);
        Arayuz.Boyut(Arayuz.Yazi(alt, "Değişiklikler kendiliğinden kaydedilir.", 22, TextAlignmentOptions.MidlineRight, Arayuz.Soluk), -1, 600);
    }

    private void DesteIcerigi(RectTransform rd, KayitliDeste deste)
    {
        RectTransform ust = Arayuz.Yatay(rd, 12);
        Arayuz.Boyut(ust, 52);
        Arayuz.Boyut(Arayuz.Yazi(ust, "Ad", 22, TextAlignmentOptions.MidlineLeft, Arayuz.Soluk), -1, 50);
        TMP_InputField ad = Arayuz.Giris(ust, deste.ad, s =>
        {
            s = s.Trim();
            if (s.Length == 0 || s == deste.ad) return;
            deste.ad = Desteler.BenzersizAd(s);
            DesteDeposu.Kaydet();
            DestelerEkrani();
        });
        Arayuz.Boyut(ad, 50, -1, 1);

        TextMeshProUGUI ozet = Arayuz.Yazi(rd, "", 22, TextAlignmentOptions.TopLeft);
        Arayuz.Boyut(ozet, 64);
        void OzetYaz()
        {
            DesteKurallari.Ozet o = DesteDeposu.Denetle(deste);
            DesteKurallari k = DesteKurallari.Varsayilan;
            string s = $"Toplam {o.Toplam} kart   Character {o.Character}   Special {o.Special}/{k.SpecialToplam}   Standard {o.Standard} ({k.StandardMin}-{k.StandardMax})";
            s += o.Gecerli ? "\n<color=#8BE28B>Deste kurallara uyuyor.</color>"
                : $"\n<color=#FF8A80>{o.Hatalar[0]}{(o.Hatalar.Count > 1 ? $" (+{o.Hatalar.Count - 1} uyarı daha)" : "")} — yine de oynanabilir.</color>";
            ozet.text = s;
        }
        OzetYaz();

        RectTransform liste = Arayuz.Kaydirma(rd, out _, 4);
        Arayuz.Boyut(liste.parent.parent.GetComponent<RectTransform>(), -1, -1, -1, 1);

        OyunVerisi v = OyunVerisi.Yukle();
        if (v == null || v.katalog == null)
        {
            Arayuz.Boyut(Arayuz.Yazi(liste, "Kart kataloğu bulunamadı (Resources/OyunVerisi).", 22, TextAlignmentOptions.MidlineLeft, Arayuz.Uyari), 40);
            return;
        }
        DesteKurallari kural = DesteKurallari.Varsayilan;
        var kategoriler = new[]
        {
            (CardData.KartKategorisi.CharacterCard, "Character kartları", 1),
            (CardData.KartKategorisi.SpecialCard, "Special kartlar", kural.SpecialAyniKartMax),
            (CardData.KartKategorisi.StandardCard, "Standard kartlar", kural.StandardAyniKartMax)
        };
        foreach (var (kategori, baslik, max) in kategoriler)
        {
            var kartlar = v.katalog.kartlar.FindAll(k => k != null && k.kategori == kategori &&
                (k.sinifKisitlamasi == CardData.KarakterSinifi.Tumu || k.sinifKisitlamasi == deste.karakter));
            if (kartlar.Count == 0) continue;
            TextMeshProUGUI kb = Arayuz.Yazi(liste, baslik, 24, TextAlignmentOptions.BottomLeft, Arayuz.Secili);
            Arayuz.Boyut(kb, 40);
            foreach (CardData kart in kartlar) KartSatiri(liste, deste, kart, max, OzetYaz);
        }
    }

    private void KartSatiri(Transform liste, KayitliDeste deste, CardData kart, int max, Action degisti)
    {
        Image satir = Arayuz.Panel(liste, Arayuz.SatirRengi, "Kart_" + kart.kartAdi);
        Arayuz.Boyut(satir, 48);
        RectTransform y = Arayuz.Yatay(satir.transform, 10, 6);
        Arayuz.Doldur(y, 8, 8, 0, 0);
        TextMeshProUGUI ad = Arayuz.Yazi(y, $"{kart.kartAdi}  <size=75%><color=#B0B5C0>{kart.apBedeli} AP</color></size>", 22);
        ad.textWrappingMode = TextWrappingModes.NoWrap;
        Arayuz.Boyut(ad, -1, -1, 1);
        TextMeshProUGUI adet = null;
        void Yaz() => adet.text = $"{deste.Adet(kart.kartAdi)} / {max}";
        Arayuz.Buton(y, "-", () =>
        {
            deste.AdetAyarla(kart.kartAdi, deste.Adet(kart.kartAdi) - 1);
            DesteDeposu.Kaydet();
            Yaz();
            degisti();
        }, Arayuz.Ikincil, 38, 48, 28);
        adet = Arayuz.Yazi(y, "", 22, TextAlignmentOptions.Center);
        Arayuz.Boyut(adet, -1, 80);
        Arayuz.Buton(y, "+", () =>
        {
            deste.AdetAyarla(kart.kartAdi, Mathf.Min(max, deste.Adet(kart.kartAdi) + 1));
            DesteDeposu.Kaydet();
            Yaz();
            degisti();
        }, Arayuz.Ana, 38, 48, 28);
        Yaz();
    }

    // ---------- Harita geçmişi ----------

    private bool sadeceFavoriler;

    public void GecmisEkrani(bool secimIcin)
    {
        RectTransform d = EkranKur("Gecmis", secimIcin ? "Harita seç" : "Harita geçmişi");

        RectTransform ust = Arayuz.Yatay(d, 12);
        Arayuz.Boyut(ust, 50);
        Arayuz.Buton(ust, sadeceFavoriler ? "Tümünü göster" : "Sadece favoriler", () =>
        {
            sadeceFavoriler = !sadeceFavoriler;
            GecmisEkrani(secimIcin);
        }, Arayuz.Ikincil, 48, 260, 22);
        Arayuz.Boyut(Arayuz.Yazi(ust, $"Favoriler kalıcıdır; diğerlerinden son {Gecmis.favoriOlmayanSiniri} harita tutulur.", 22,
            TextAlignmentOptions.MidlineLeft, Arayuz.Soluk), -1, -1, 1);

        RectTransform liste = Arayuz.Kaydirma(d, out _, 8);
        Arayuz.Boyut(liste.parent.parent.GetComponent<RectTransform>(), -1, -1, -1, 1);
        int adet = 0;
        foreach (GecmisKaydi k in Gecmis.Sirali())
        {
            if (sadeceFavoriler && !k.favori) continue;
            GecmisSatiri(liste, k, secimIcin);
            adet++;
        }
        if (adet == 0)
            Arayuz.Boyut(Arayuz.Yazi(liste, sadeceFavoriler ? "Favori harita yok." : "Henüz oynanmış harita yok.", 24, TextAlignmentOptions.MidlineLeft, Arayuz.Soluk), 50);

        RectTransform alt = Arayuz.Yatay(d, 16);
        Arayuz.Boyut(alt, 70);
        Arayuz.Buton(alt, "Geri", secimIcin ? (UnityEngine.Events.UnityAction)OynaEkrani : AnaEkran, Arayuz.Ikincil, 64, 200);
    }

    private void GecmisSatiri(Transform liste, GecmisKaydi k, bool secimIcin)
    {
        Image satir = Arayuz.Panel(liste, k.favori ? new Color(0.27f, 0.24f, 0.14f, 1f) : Arayuz.SatirRengi, "Kayit");
        Arayuz.Boyut(satir, 132);
        RectTransform y = Arayuz.Yatay(satir.transform, 18, 10);
        Arayuz.Doldur(y);
        Onizleme(y, k.harita, 112);

        RectTransform yazilar = Arayuz.Dikey(y, 2);
        Arayuz.Boyut(yazilar, -1, -1, 1);
        yazilar.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
        TextMeshProUGUI b = Arayuz.Yazi(yazilar, (k.favori ? "<color=#F2B833>Favori</color>  " : "") + KayitBasligi(k), 26);
        Arayuz.Boyut(b, 38);
        Arayuz.Boyut(Arayuz.Yazi(yazilar, KayitAyrintisi(k), 20, TextAlignmentOptions.MidlineLeft, Arayuz.Soluk), 30);

        string id = k.id;
        Arayuz.Buton(y, k.favori ? "Favoriden çıkar" : "Favorile", () =>
        {
            Gecmis.FavoriDegistir(id);
            HaritaGecmisiDeposu.Kaydet();
            GecmisEkrani(secimIcin);
        }, k.favori ? Arayuz.Ikincil : Arayuz.Secili, 52, 210, 22);
        Arayuz.Buton(y, secimIcin ? "Seç" : "Oyna", () =>
        {
            secilenHarita = Gecmis.Bul(id);
            OynaEkrani();
        }, Arayuz.Basari, 52, 130, 22);
        Button sil = null;
        sil = Arayuz.Buton(y, "Sil", () => OnayliSil(sil, () =>
        {
            if (secilenHarita != null && secilenHarita.id == id) secilenHarita = null;
            Gecmis.Sil(id);
            HaritaGecmisiDeposu.Kaydet();
            GecmisEkrani(secimIcin);
        }), Arayuz.Tehlike, 52, 150, 22);
    }

    private static string KayitBasligi(GecmisKaydi k)
    {
        string tarih = k.zaman > 0 ? new DateTime(k.zaman).ToString("dd.MM.yyyy HH:mm") : "";
        return string.IsNullOrEmpty(k.ad) || k.ad == "Harita" ? $"Harita · {tarih}" : $"{k.ad} · {tarih}";
    }

    private static string KayitAyrintisi(GecmisKaydi k)
    {
        if (k.oynanma == 0) return "Henüz oynanmadı";
        string kim = k.karakter1.Length > 0 || k.karakter2.Length > 0 ? $"{k.karakter1} - {k.karakter2}" : "";
        string sonuc = k.kazanan < 0 ? "yarıda kaldı" : k.kazanan == 0 ? "berabere" : $"Oyuncu {k.kazanan} kazandı";
        return $"{kim} · son maç: {sonuc} · {k.oynanma} kez oynandı";
    }

    // ---------- Yardımcılar ----------

    private void Onizleme(Transform ebeveyn, HaritaVerisi v, float boyut)
    {
        Texture2D tex = HaritaOnizleme.Doku(v);
        if (tex == null) return;
        dokular.Add(tex);
        RectTransform rt = Arayuz.Nesne("Onizleme", ebeveyn);
        var img = rt.gameObject.AddComponent<RawImage>();
        img.texture = tex;
        img.raycastTarget = false;
        Arayuz.Boyut(rt, boyut, boyut);
    }

    // İlk tıkta "Emin misin?" olur, ikinci tıkta siler
    private static void OnayliSil(Button b, Action sil)
    {
        TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
        if (t.text != "Emin misin?")
        {
            t.text = "Emin misin?";
            return;
        }
        sil();
    }
}
