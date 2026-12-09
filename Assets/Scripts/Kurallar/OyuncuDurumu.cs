using System;

namespace Forecasters.Kurallar
{
    // Bir oyuncunun kural durumu (HP, AP, kalkanlar, işaretler). Unity'ye bağımlı değil; testlerden ve ileride ağ host'undan kullanılır.
    public class OyuncuDurumu
    {
        public int OyuncuNo { get; }
        public int MaxHp { get; }
        public int Hp { get; private set; }
        public bool Oldu => Hp <= 0;

        // Piyonun haritadaki gerçek konumu (aksiyonda güncellenir)
        public Koordinat Konum { get; set; }

        // Oyuncunun karakteri; Tumu = sınıf kısıtı yok (karakter seçilmemiş)
        public CardData.KarakterSinifi Karakter { get; set; } = CardData.KarakterSinifi.Tumu;

        // ---------- Aktif yetenek ----------

        public AktifYetenek Yetenek => Yetenekler.Karakterin(Karakter);

        // Yeteneğin yeniden hazır olmasına kalan tur (0 = hazır)
        public int YetenekBeklemesi { get; set; }
        public bool YetenekHazir => Yetenek != AktifYetenek.Yok && YetenekBeklemesi == 0;

        // Taktiksel Pelerin: aksiyon sonuna kadar konum değiştirdiği tick'lerde hasar almaz
        public bool PelerinAktif { get; set; }

        // ---------- Muhafız ----------

        // Balta elde mi; değilse yerde BaltaKaresi'nde durur (aksiyon sonunda kendiliğinden döner)
        public bool BaltaElde { get; set; } = true;
        public Koordinat BaltaKaresi { get; set; }
        public CardData BaltaKarti { get; set; } // baltayı fırlatan kart (dönüş hasarının kaynağı)

        // Kendi tick'inden aksiyon sonuna kadar
        public int MisillemeHasari { get; set; }   // 0 = kapalı; bir kez tetiklenir
        public int ZirhAzaltma { get; set; }        // bitişikten gelmeyen hasardan düşülür
        public bool Sarsilmaz { get; set; }         // stun almaz

        public int Ap { get; private set; }
        public int ApTavani { get; }
        public int TurBasiAp { get; }

        // Bir sonraki tur başında +3'e ek olarak verilecek AP (Stun iadesi, Sifon kazancı vb.)
        public int SonrakiTurEkAp { get; private set; }

        // Enerji Sifonu'nun bir sonraki tur başı kazancından çaldığı AP
        public int SonrakiTurApKesinti { get; private set; }

        // ---------- Savunma ve işaretler (GDD 3.8, 3.11) ----------

        // Katmanlı Kalkan: kalıcı; tavana (20) ulaşınca Ağır Kalkan
        public int Kalkan { get; private set; }
        public bool AgirKalkan { get; private set; }

        // Kendi tick'inden aksiyon sonuna kadar
        public bool YansiticiAktif { get; set; }
        public bool ManaKalkaniAktif { get; set; }

        // Delici Mühimmat: kalan delici atış sayısı (tur aşırı taşınır)
        public int DeliciHak { get; set; }

        // İzli Mermi: bu oyuncuya yapılacak sonraki atışa eklenecek hasar (aksiyon sonunda silinir)
        public int IzliBonus { get; set; }

        // Sonraki hazırlık aşamasında: rakibin elini göremez / ilk hamlesi rakibe görünür
        public bool KorEdildi { get; set; }
        public bool FisekIsaretli { get; set; }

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

        // EMP / Mana Kalkanı: havuzda ne kadar varsa o kadar düşer. Düşen miktarı döndürür.
        public int ApSil(int miktar)
        {
            int silinen = Math.Min(Math.Max(0, miktar), Ap);
            Ap -= silinen;
            return silinen;
        }

        public void SonrakiTuraApEkle(int miktar)
        {
            if (miktar <= 0) return;
            SonrakiTurEkAp += miktar;
        }

        // Enerji Sifonu: bir sonraki tur başında kazanılacak +3'ten çalar. Çalınan miktarı döndürür.
        public int SonrakiTurApCal(int miktar)
        {
            int calinan = Math.Min(Math.Max(0, miktar), Math.Max(0, TurBasiAp - SonrakiTurApKesinti));
            SonrakiTurApKesinti += calinan;
            return calinan;
        }

        // Her yeni hazırlık aşamasının başında (ilk tur hariç) çağrılır. Tavanı aşan kısım kaybolur.
        public void TurBasiYenile()
        {
            int kazanc = Math.Max(0, TurBasiAp - SonrakiTurApKesinti) + SonrakiTurEkAp;
            Ap = Math.Min(ApTavani, Ap + kazanc);
            SonrakiTurEkAp = 0;
            SonrakiTurApKesinti = 0;
        }

        // Bütün alanlar değer ya da paylaşılabilir (CardData) olduğu için yüzeysel kopya yeterli
        public OyuncuDurumu Kopya() => (OyuncuDurumu)MemberwiseClone();

        // ---------- Can ve kalkan ----------

        // Can üst sınırını aşmadan iyileştirir; gerçekten kazanılan HP döner
        public int Iyiles(int miktar)
        {
            if (miktar <= 0 || Oldu) return 0;
            int once = Hp;
            Hp = Math.Min(MaxHp, Hp + miktar);
            return Hp - once;
        }

        public void HpDus(int miktar)
        {
            if (miktar <= 0) return;
            Hp = Math.Max(0, Hp - miktar);
        }

        public void KalkanEkle(int miktar, EtkiAyarlari a)
        {
            if (miktar <= 0) return;
            Kalkan = Math.Min(a.kalkanTavani, Kalkan + miktar);
            if (Kalkan >= a.agirKalkanEsigi) AgirKalkan = true;
        }

        public void KalkanDus(int miktar)
        {
            Kalkan = Math.Max(0, Kalkan - Math.Max(0, miktar));
        }

        public void KalkanKir()
        {
            Kalkan = 0;
            AgirKalkan = false;
        }
    }
}
