using System;
using System.IO;
using UnityEngine;
using Forecasters.Kurallar;

// Harita geçmişini bilgisayarda bir JSON dosyasında tutar (oyun kapanıp açılınca da durur).
public static class HaritaGecmisiDeposu
{
    public static string Yol => Path.Combine(Application.persistentDataPath, "harita_gecmisi.json");

    private static HaritaGecmisi gecmis;

    public static HaritaGecmisi Gecmis
    {
        get
        {
            if (gecmis == null) gecmis = Yukle();
            return gecmis;
        }
    }

    private static HaritaGecmisi Yukle()
    {
        try
        {
            if (File.Exists(Yol))
            {
                var g = JsonUtility.FromJson<HaritaGecmisi>(File.ReadAllText(Yol));
                if (g != null)
                {
                    if (g.kayitlar == null) g.kayitlar = new System.Collections.Generic.List<GecmisKaydi>();
                    g.kayitlar.RemoveAll(k => k == null || k.harita == null || !k.harita.GecerliMi);
                    if (g.favoriOlmayanSiniri <= 0) g.favoriOlmayanSiniri = HaritaGecmisi.VarsayilanSinir;
                    return g;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Harita geçmişi okunamadı, yeni geçmiş açılıyor: {e.Message}");
        }
        return new HaritaGecmisi();
    }

    public static void Kaydet()
    {
        try
        {
            string gecici = Yol + ".tmp";
            File.WriteAllText(gecici, JsonUtility.ToJson(Gecmis, true));
            if (File.Exists(Yol)) File.Delete(Yol);
            File.Move(gecici, Yol);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Harita geçmişi kaydedilemedi: {e.Message}");
        }
    }

    public static long Simdi => DateTime.Now.Ticks;
}
