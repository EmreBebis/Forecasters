using System.Collections.Generic;
using UnityEngine;

// Menü ve oyun sahnesinin ortak kullandığı veriler. Resources/OyunVerisi'nden yüklenir,
// böylece iki sahnede ayrı ayrı bağlamak gerekmez.
[CreateAssetMenu(fileName = "OyunVerisi", menuName = "Forecasters/Oyun Verisi")]
public class OyunVerisi : ScriptableObject
{
    public KartKatalogu katalog;
    [Tooltip("Desteler dosyası ilk kez oluşturulurken kopyalanan başlangıç desteleri")]
    public List<DesteTanimi> baslangicDesteleri = new List<DesteTanimi>();

    private static OyunVerisi yuklu;

    public static OyunVerisi Yukle()
    {
        if (yuklu == null) yuklu = Resources.Load<OyunVerisi>("OyunVerisi");
        return yuklu;
    }

    public static CardData KartBul(string ad)
    {
        OyunVerisi v = Yukle();
        return v != null && v.katalog != null ? v.katalog.Bul(ad) : null;
    }
}
