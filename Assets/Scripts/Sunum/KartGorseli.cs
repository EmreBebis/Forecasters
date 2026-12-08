using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Kart görselini bir Image'a uygular. Kartın PNG'si yoksa tablodaki bilgilerle
// (ad, AP, hasar/etki, sınıf, açıklama) otomatik bir şablon çizer.
public static class KartGorseli
{
    private const string SablonAdi = "SablonYazi";
    private static readonly Color SablonZemin = new Color(0.36f, 0.27f, 0.29f, 1f);

    public static void Uygula(Image hedef, CardData kart)
    {
        if (hedef == null || kart == null) return;

        TextMeshProUGUI yazi = SablonYazisi(hedef, kart.kartGorseli == null);
        if (kart.kartGorseli != null)
        {
            hedef.sprite = kart.kartGorseli;
            hedef.color = Color.white;
            if (yazi != null) yazi.gameObject.SetActive(false);
            return;
        }

        hedef.sprite = null;
        hedef.color = SablonZemin;
        yazi.gameObject.SetActive(true);
        yazi.text = Metin(kart);
    }

    public static string Metin(CardData kart)
    {
        string ad = string.IsNullOrEmpty(kart.kartAdi) ? kart.name : kart.kartAdi;
        string hasar = string.IsNullOrEmpty(kart.hasarEtkiYazisi) ? (kart.hasar > 0 ? kart.hasar.ToString() : "X") : kart.hasarEtkiYazisi;
        string kategori = kart.kategori switch
        {
            CardData.KartKategorisi.CharacterCard => "Character",
            CardData.KartKategorisi.SpecialCard => "Special",
            _ => "Standard"
        };
        string sinif = kart.sinifKisitlamasi switch
        {
            CardData.KarakterSinifi.Buyucu => "Büyücü",
            CardData.KarakterSinifi.KeskinNisanci => "Keskin Nişancı",
            _ => "Tümü"
        };
        return $"<size=80%>{kategori} • {sinif}</size>\n<b>{ad}</b>\n<size=130%>{kart.apBedeli} AP</size>   Hasar: {hasar}\n\n<size=75%>{kart.aciklama}</size>";
    }

    private static TextMeshProUGUI SablonYazisi(Image hedef, bool gerekli)
    {
        Transform t = hedef.transform.Find(SablonAdi);
        if (t != null) return t.GetComponent<TextMeshProUGUI>();
        if (!gerekli) return null;

        var go = new GameObject(SablonAdi, typeof(RectTransform));
        go.transform.SetParent(hedef.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(8, 8);
        rt.offsetMax = new Vector2(-8, -8);
        var yazi = go.AddComponent<TextMeshProUGUI>();
        yazi.raycastTarget = false;
        yazi.enableAutoSizing = true;
        yazi.fontSizeMin = 6;
        yazi.fontSizeMax = 40;
        yazi.alignment = TextAlignmentOptions.Top;
        yazi.color = Color.white;
        return yazi;
    }
}
