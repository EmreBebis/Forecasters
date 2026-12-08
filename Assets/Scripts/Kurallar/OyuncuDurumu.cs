using System;

namespace Forecasters.Kurallar
{
    // Bir oyuncunun kural durumu (HP, AP). Unity'ye bağımlı değil; testlerden ve ileride ağ host'undan kullanılır.
    public class OyuncuDurumu
    {
        public int OyuncuNo { get; }
        public int MaxHp { get; }
        public int Hp { get; private set; }

        // Piyonun haritadaki gerçek konumu (aksiyonda güncellenir)
        public Koordinat Konum { get; set; }

        // Oyuncunun karakteri; Tumu = sınıf kısıtı yok (karakter seçilmemiş)
        public CardData.KarakterSinifi Karakter { get; set; } = CardData.KarakterSinifi.Tumu;

        public int Ap { get; private set; }
        public int ApTavani { get; }
        public int TurBasiAp { get; }

        // Bir sonraki tur başında +3'e ek olarak verilecek AP (Stun iadesi, Sifon kazancı vb.)
        public int SonrakiTurEkAp { get; private set; }

        public OyuncuDurumu(int oyuncuNo, int maxHp, int baslangicAp, int turBasiAp, int apTavani)
        {
            if (apTavani < 1) throw new ArgumentOutOfRangeException(nameof(apTavani));
            OyuncuNo = oyuncuNo;
            MaxHp = maxHp;
            Hp = maxHp;
            ApTavani = apTavani;
            TurBasiAp = Math.Max(0, turBasiAp);
            Ap = Math.Clamp(baslangicAp, 0, apTavani);
        }

        public bool Karsilayabilir(int maliyet)
        {
            return maliyet >= 0 && maliyet <= Ap;
        }

        // Hamle kuyruğa eklendiği an çağrılır. AP yetmiyorsa hiçbir şey düşmez ve false döner.
        public bool ApHarca(int maliyet)
        {
            if (!Karsilayabilir(maliyet)) return false;
            Ap -= maliyet;
            return true;
        }

        // Hazırlıkta bir hamle geri alınınca AP anında havuza döner.
        public void ApIadeEt(int miktar)
        {
            if (miktar <= 0) return;
            Ap = Math.Min(ApTavani, Ap + miktar);
        }

        public void SonrakiTuraApEkle(int miktar)
        {
            if (miktar <= 0) return;
            SonrakiTurEkAp += miktar;
        }

        // Her yeni hazırlık aşamasının başında (ilk tur hariç) çağrılır. Tavanı aşan kısım kaybolur.
        public void TurBasiYenile()
        {
            Ap = Math.Min(ApTavani, Ap + TurBasiAp + SonrakiTurEkAp);
            SonrakiTurEkAp = 0;
        }
    }
}
