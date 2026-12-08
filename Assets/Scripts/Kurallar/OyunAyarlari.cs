using UnityEngine;

namespace Forecasters.Kurallar
{
    // Oyunun ayarlanabilir sayıları. Inspector'dan değiştirilebilir; testlere göre oynanabilir.
    [CreateAssetMenu(fileName = "OyunAyarlari", menuName = "Forecasters/Oyun Ayarları")]
    public class OyunAyarlari : ScriptableObject
    {
        [Header("AP Ekonomisi")]
        [Min(0)] public int baslangicAp = 5;
        [Min(0)] public int turBasiAp = 3;
        [Min(1)] public int apTavani = 10;
        [Min(0)] public int temelHareketAp = 1;

        [Header("Karakter")]
        [Min(1)] public int baslangicHp = 15;

        [Header("Tur")]
        [Min(1f)] public float hazirlikSuresi = 45f;
        [Tooltip("Aksiyon aşamasında bir tick'in ekranda kaç saniye süreceği")]
        [Min(0.1f)] public float tickSuresi = 1f;

        [Header("Kart Etkileri (kalkan, yansıtma, mesafe bonusu...)")]
        public EtkiAyarlari etki = new EtkiAyarlari();

        [Header("Rastgele Harita (blok / çukur / duvar sayıları, denge sınırları)")]
        public HaritaUretimAyarlari harita = new HaritaUretimAyarlari();

        public OyuncuDurumu YeniOyuncu(int oyuncuNo)
        {
            return new OyuncuDurumu(oyuncuNo, baslangicHp, baslangicAp, turBasiAp, apTavani);
        }
    }
}
