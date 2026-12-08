using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Forecasters.Kurallar;

// Mermi / lazer çizgileri için ortak yardımcılar (hazırlıktaki nişan lazeri ve aksiyondaki atış ışını)
public static class AtisCizimi
{
    private static Material malzeme;

    // Kural katmanının kare düzlemindeki noktalarını dünya konumuna çevirir
    public static Vector3 Dunya(Nokta n, float y)
    {
        float kb = GridManager.instance != null ? GridManager.instance.kareBoyutu : 1f;
        return new Vector3((float)n.X * kb, y, (float)n.Z * kb);
    }

    public static List<Vector3> Dunya(IList<Nokta> noktalar, float y)
    {
        var sonuc = new List<Vector3>();
        if (noktalar == null) return sonuc;
        foreach (Nokta n in noktalar) sonuc.Add(Dunya(n, y));
        return sonuc;
    }

    public static LineRenderer CizgiYap(Transform ebeveyn, string ad)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(ebeveyn, false);
        var lr = go.AddComponent<LineRenderer>();
        // URP Unlit köşe rengini yok sayar; Sprites/Default rengi ve saydamlığı uygular
        if (malzeme == null) malzeme = new Material(Shader.Find("Sprites/Default"));
        lr.sharedMaterial = malzeme;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.numCapVertices = 3;
        lr.numCornerVertices = 2;
        lr.useWorldSpace = true;
        return lr;
    }

    // Çizginin baştan itibaren 'oran' kadarı (0-1). Mermi yolu ilerliyormuş gibi göstermek için.
    public static List<Vector3> Kismi(List<Vector3> tam, float oran)
    {
        if (oran >= 1f || tam.Count < 2) return tam;
        float toplam = 0f;
        for (int i = 1; i < tam.Count; i++) toplam += Vector3.Distance(tam[i - 1], tam[i]);
        float kalan = toplam * Mathf.Clamp01(oran);
        var sonuc = new List<Vector3> { tam[0] };
        for (int i = 1; i < tam.Count; i++)
        {
            float d = Vector3.Distance(tam[i - 1], tam[i]);
            if (kalan >= d)
            {
                sonuc.Add(tam[i]);
                kalan -= d;
                continue;
            }
            sonuc.Add(Vector3.Lerp(tam[i - 1], tam[i], d < 1e-5f ? 1f : kalan / d));
            break;
        }
        return sonuc;
    }
}
