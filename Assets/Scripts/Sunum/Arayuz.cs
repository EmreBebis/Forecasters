using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Koddan uGUI kurmak için küçük yardımcılar (menü ve oyun içi paneller)
public static class Arayuz
{
    public static readonly Color Arkaplan = new Color(0.08f, 0.09f, 0.12f, 1f);
    public static readonly Color PanelRengi = new Color(0.14f, 0.16f, 0.2f, 0.96f);
    public static readonly Color SatirRengi = new Color(0.19f, 0.21f, 0.26f, 1f);
    public static readonly Color Ana = new Color(0.22f, 0.45f, 0.78f, 1f);
    public static readonly Color Ikincil = new Color(0.3f, 0.33f, 0.4f, 1f);
    public static readonly Color Tehlike = new Color(0.72f, 0.24f, 0.24f, 1f);
    public static readonly Color Basari = new Color(0.25f, 0.6f, 0.35f, 1f);
    public static readonly Color Secili = new Color(0.95f, 0.72f, 0.2f, 1f);
    public static readonly Color Uyari = new Color(1f, 0.45f, 0.4f, 1f);
    public static readonly Color Soluk = new Color(0.7f, 0.73f, 0.8f, 1f);

    public static RectTransform Nesne(string ad, Transform ebeveyn)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(ebeveyn, false);
        return (RectTransform)go.transform;
    }

    public static void Doldur(RectTransform rt, float sol = 0, float sag = 0, float ust = 0, float alt = 0)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(sol, alt);
        rt.offsetMax = new Vector2(-sag, -ust);
    }

    public static Image Panel(Transform ebeveyn, Color renk, string ad = "Panel")
    {
        RectTransform rt = Nesne(ad, ebeveyn);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = renk;
        return img;
    }

    public static TextMeshProUGUI Yazi(Transform ebeveyn, string metin, float boyut,
        TextAlignmentOptions hiza = TextAlignmentOptions.MidlineLeft, Color? renk = null)
    {
        RectTransform rt = Nesne("Yazi", ebeveyn);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = metin;
        t.fontSize = boyut;
        t.alignment = hiza;
        t.color = renk ?? Color.white;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    public static Button Buton(Transform ebeveyn, string metin, UnityAction tik, Color? renk = null,
        float yukseklik = 54, float genislik = -1, float yaziBoyutu = 24)
    {
        RectTransform rt = Nesne("Buton_" + metin, ebeveyn);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = renk ?? Ana;
        var b = rt.gameObject.AddComponent<Button>();
        var renkler = b.colors;
        renkler.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        renkler.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        renkler.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        b.colors = renkler;
        if (tik != null) b.onClick.AddListener(tik);
        Boyut(rt, yukseklik, genislik);

        TextMeshProUGUI t = Yazi(rt, metin, yaziBoyutu, TextAlignmentOptions.Center);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        Doldur(t.rectTransform, 10, 10, 0, 0);
        return b;
    }

    public static void ButonYazisi(Button b, string metin) => b.GetComponentInChildren<TextMeshProUGUI>().text = metin;
    public static void ButonRengi(Button b, Color renk) => b.GetComponent<Image>().color = renk;

    public static LayoutElement Boyut(Component c, float yukseklik = -1, float genislik = -1, float esnekGenislik = -1, float esnekYukseklik = -1)
    {
        var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
        if (yukseklik >= 0) { le.preferredHeight = yukseklik; le.minHeight = yukseklik; }
        if (genislik >= 0) { le.preferredWidth = genislik; le.minWidth = genislik; }
        if (esnekGenislik >= 0) le.flexibleWidth = esnekGenislik;
        if (esnekYukseklik >= 0) le.flexibleHeight = esnekYukseklik;
        return le;
    }

    public static RectTransform Dikey(Transform ebeveyn, float aralik = 10, int dolgu = 0, string ad = "Dikey")
    {
        RectTransform rt = Nesne(ad, ebeveyn);
        var g = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        g.spacing = aralik;
        g.padding = new RectOffset(dolgu, dolgu, dolgu, dolgu);
        g.childControlWidth = g.childControlHeight = true;
        g.childForceExpandWidth = true;
        g.childForceExpandHeight = false;
        return rt;
    }

    public static RectTransform Yatay(Transform ebeveyn, float aralik = 10, int dolgu = 0, string ad = "Yatay")
    {
        RectTransform rt = Nesne(ad, ebeveyn);
        var g = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        g.spacing = aralik;
        g.padding = new RectOffset(dolgu, dolgu, dolgu, dolgu);
        g.childControlWidth = g.childControlHeight = true;
        g.childForceExpandWidth = false;
        g.childForceExpandHeight = false;
        g.childAlignment = TextAnchor.MiddleLeft;
        return rt;
    }

    // Yatay düzende öğeleri sağa iten esnek boşluk
    public static void Bosluk(Transform ebeveyn, float esnek = 1)
    {
        RectTransform rt = Nesne("Bosluk", ebeveyn);
        Boyut(rt, -1, -1, esnek);
    }

    // Dikey kaydırmalı liste: dönen içerik, satırların ekleneceği yer
    public static RectTransform Kaydirma(Transform ebeveyn, out ScrollRect kaydirma, float aralik = 8)
    {
        Image arka = Panel(ebeveyn, new Color(0f, 0f, 0f, 0.2f), "Kaydirma");
        kaydirma = arka.gameObject.AddComponent<ScrollRect>();
        kaydirma.horizontal = false;
        kaydirma.scrollSensitivity = 40f;
        kaydirma.movementType = ScrollRect.MovementType.Clamped;

        RectTransform gorunum = Nesne("Gorunum", arka.transform);
        Doldur(gorunum, 6, 6, 6, 6);
        gorunum.gameObject.AddComponent<RectMask2D>();

        RectTransform icerik = Dikey(gorunum, aralik, 0, "Icerik");
        icerik.anchorMin = new Vector2(0, 1);
        icerik.anchorMax = new Vector2(1, 1);
        icerik.pivot = new Vector2(0.5f, 1);
        icerik.offsetMin = icerik.offsetMax = Vector2.zero;
        var fit = icerik.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        kaydirma.viewport = gorunum;
        kaydirma.content = icerik;
        return icerik;
    }

    public static TMP_InputField Giris(Transform ebeveyn, string deger, Action<string> bitti, float yukseklik = 50, float yaziBoyutu = 24)
    {
        Image arka = Panel(ebeveyn, new Color(0.06f, 0.07f, 0.09f, 1f), "Giris");
        Boyut(arka, yukseklik);
        RectTransform alan = Nesne("Alan", arka.transform);
        Doldur(alan, 12, 12, 4, 4);
        alan.gameObject.AddComponent<RectMask2D>();

        TextMeshProUGUI yazi = Yazi(alan, "", yaziBoyutu);
        yazi.textWrappingMode = TextWrappingModes.NoWrap;
        Doldur(yazi.rectTransform);
        TextMeshProUGUI ipucu = Yazi(alan, "Ad yaz...", yaziBoyutu, TextAlignmentOptions.MidlineLeft, Soluk);
        Doldur(ipucu.rectTransform);

        var g = arka.gameObject.AddComponent<TMP_InputField>();
        g.textViewport = alan;
        g.textComponent = yazi;
        g.placeholder = ipucu;
        g.text = deger;
        g.characterLimit = 40;
        if (bitti != null) g.onEndEdit.AddListener(s => bitti(s));
        return g;
    }
}
