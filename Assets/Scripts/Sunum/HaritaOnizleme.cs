using UnityEngine;
using Forecasters.Kurallar;

// Harita geçmişi ve maç kurulumu için küçük kuşbakışı harita resmi
public static class HaritaOnizleme
{
    private static readonly Color32 Zemin1 = new Color32(70, 74, 84, 255);
    private static readonly Color32 Zemin2 = new Color32(58, 62, 71, 255);
    private static readonly Color32 Cukur = new Color32(15, 16, 20, 255);
    private static readonly Color32 Blok = new Color32(150, 45, 40, 255);
    private static readonly Color32 Duvar = new Color32(230, 150, 50, 255);
    private static readonly Color32 Oyuncu1 = new Color32(60, 120, 255, 255);
    private static readonly Color32 Oyuncu2 = new Color32(255, 70, 60, 255);

    // Her kare 'kare' piksel; z yukarı doğru (oyundaki varsayılan kamera bakışı)
    public static Texture2D Doku(HaritaVerisi v, int kare = 8)
    {
        if (v == null || !v.GecerliMi) return null;
        Harita h = v.HaritaKur();
        int w = h.Genislik * kare, u = h.Uzunluk * kare;
        var tex = new Texture2D(w, u, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var p = new Color32[w * u];

        for (int x = 0; x < h.Genislik; x++)
            for (int z = 0; z < h.Uzunluk; z++)
            {
                var k = new Koordinat(x, z);
                KareTipi t = h.KareTipiAl(k);
                Color32 c = t == KareTipi.TamBlok ? Blok : t == KareTipi.Cukur ? Cukur : ((x + z) % 2 == 0 ? Zemin1 : Zemin2);
                if (k == v.Dogma(1)) c = Oyuncu1;
                else if (k == v.Dogma(2)) c = Oyuncu2;
                for (int px = 0; px < kare; px++)
                    for (int pz = 0; pz < kare; pz++)
                    {
                        // Kareler arasında ince çizgi
                        bool kenar = px == 0 || pz == 0;
                        Color32 r = kenar && t == KareTipi.Normal ? new Color32((byte)(c.r * 0.8f), (byte)(c.g * 0.8f), (byte)(c.b * 0.8f), 255) : c;
                        p[(z * kare + pz) * w + x * kare + px] = r;
                    }

                Kenar d = h.DuvarlariAl(k);
                for (int i = 0; i < kare; i++)
                {
                    if ((d & Kenar.Kuzey) != 0) Boya(p, w, x * kare + i, z * kare + kare - 1);
                    if ((d & Kenar.Guney) != 0) Boya(p, w, x * kare + i, z * kare);
                    if ((d & Kenar.Dogu) != 0) Boya(p, w, x * kare + kare - 1, z * kare + i);
                    if ((d & Kenar.Bati) != 0) Boya(p, w, x * kare, z * kare + i);
                }
            }
        tex.SetPixels32(p);
        tex.Apply();
        return tex;
    }

    private static void Boya(Color32[] p, int w, int x, int y) => p[y * w + x] = Duvar;
}
