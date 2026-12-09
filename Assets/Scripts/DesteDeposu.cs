using System;
using System.IO;
using UnityEngine;
using Forecasters.Kurallar;

// Kayıtlı desteleri bilgisayarda bir JSON dosyasında tutar. Dosya ilk kez oluşturulurken
// OyunVerisi'ndeki başlangıç desteleri kopyalanır.
public static class DesteDeposu
{
    public static string Yol => Path.Combine(Application.persistentDataPath, "desteler.json");

    private static DesteKoleksiyonu koleksiyon;

    public static DesteKoleksiyonu Koleksiyon
    {
        get
        {
            if (koleksiyon == null) koleksiyon = Yukle();
            return koleksiyon;
        }
    }

    private static DesteKoleksiyonu Yukle()
    {
        try
        {
            if (File.Exists(Yol))
            {
                var k = JsonUtility.FromJson<DesteKoleksiyonu>(File.ReadAllText(Yol));
                if (k != null && k.desteler != null)
                {
                    k.desteler.RemoveAll(d => d == null);
                    if (EksikKarakterleriTamamla(k)) { koleksiyon = k; Kaydet(); }
                    return k;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Desteler okunamadı, başlangıç desteleri kullanılıyor: {e.Message}");
        }

        DesteKoleksiyonu yeni = BaslangicDesteleri();
        koleksiyon = yeni;
        Kaydet();
        return yeni;
    }

    // Sonradan eklenen karakterler (ör. Muhafız) için hiç destesi olmayan karaktere başlangıç destesi eklenir
    private static bool EksikKarakterleriTamamla(DesteKoleksiyonu k)
    {
        OyunVerisi v = OyunVerisi.Yukle();
        if (v == null) return false;
        bool eklendi = false;
        foreach (DesteTanimi t in v.baslangicDesteleri)
        {
            if (t == null || k.KarakterDesteleri(t.karakter).Count > 0) continue;
            k.Ekle(Donustur(t));
            eklendi = true;
        }
        return eklendi;
    }

    public static DesteKoleksiyonu BaslangicDesteleri()
    {
        var k = new DesteKoleksiyonu();
        OyunVerisi v = OyunVerisi.Yukle();
        if (v == null) return k;
        foreach (DesteTanimi t in v.baslangicDesteleri)
            if (t != null) k.Ekle(Donustur(t));
        return k;
    }

    public static KayitliDeste Donustur(DesteTanimi t)
    {
        var d = new KayitliDeste { ad = t.desteAdi, karakter = t.karakter };
        foreach (DesteTanimi.Girdi g in t.kartlar)
            if (g.kart != null && g.adet > 0) d.AdetAyarla(g.kart.kartAdi, d.Adet(g.kart.kartAdi) + g.adet);
        return d;
    }

    public static void Kaydet()
    {
        if (koleksiyon == null) return;
        try
        {
            string gecici = Yol + ".tmp";
            File.WriteAllText(gecici, JsonUtility.ToJson(koleksiyon, true));
            if (File.Exists(Yol)) File.Delete(Yol);
            File.Move(gecici, Yol);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Desteler kaydedilemedi: {e.Message}");
        }
    }

    // Deste kurallarına göre denetim (menüde uyarı için)
    public static DesteKurallari.Ozet Denetle(KayitliDeste d)
    {
        OyunVerisi v = OyunVerisi.Yukle();
        var katalog = v != null && v.katalog != null ? v.katalog.kartlar : null;
        return DesteKurallari.Varsayilan.Denetle(d.karakter, d.Cozumle(OyunVerisi.KartBul), katalog);
    }
}
