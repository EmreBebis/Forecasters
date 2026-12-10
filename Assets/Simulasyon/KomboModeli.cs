using System;
using System.Collections.Generic;
using Forecasters.Kurallar;

namespace Forecasters.Simulasyon
{
    // Oynadıkça öğrenilen kart kombinasyonları. Bir kart (B) oynandığı turda botun durumu ne kadar iyileşti
    // (değer modelindeki artış) kaydedilir. A kartı aynı turda B'den önce ya da bir önceki turda oynanmışsa
    // bu kazanç "A > B" ikilisine de yazılır. Kombo değeri = ikiliyle kazanç - B'nin tek başına ortalama kazancı.
    // Plan üretici, elindeki kartlar arasından değerli kombonun ikinci kartını daha sık seçer.
    // Plan üretirken kombo bilgisi: model + karakter + önceki turda oynanan kartlar
    public class KomboBaglami
    {
        public KomboModeli Model;
        public CardData.KarakterSinifi Karakter;
        public IReadOnlyList<CardData> OncekiTur;
    }

    [Serializable]
    public class KomboModeli
    {
        [Serializable]
        public class Giris
        {
            public string anahtar;
            public double toplam;
            public int n;
        }

        public List<Giris> girisler = new List<Giris>();
        public double guc = 6;          // kombo değerinin seçim ağırlığına etkisi
        public int guvenSayisi = 20;    // az gözlemde değer bu kadar sıfıra çekilir
        [NonSerialized] private Dictionary<string, Giris> dizin;

        private Giris Al(string anahtar, bool olustur)
        {
            if (dizin == null || dizin.Count != girisler.Count)
            {
                dizin = new Dictionary<string, Giris>();
                foreach (Giris g in girisler) dizin[g.anahtar] = g;
            }
            if (dizin.TryGetValue(anahtar, out Giris v)) return v;
            if (!olustur) return null;
            v = new Giris { anahtar = anahtar };
            girisler.Add(v);
            dizin[anahtar] = v;
            return v;
        }

        public static string TekAnahtar(CardData.KarakterSinifi k, string b) => $"{Karakterler.Ad(k)}|{b}";
        public static string IkiliAnahtar(CardData.KarakterSinifi k, string a, string b) => $"{Karakterler.Ad(k)}|{a} > {b}";

        // Kombo değeri (güven ağırlıklı); bilinmiyorsa 0
        public double Sinerji(CardData.KarakterSinifi k, string a, string b)
        {
            Giris ikili = Al(IkiliAnahtar(k, a, b), false);
            Giris tek = Al(TekAnahtar(k, b), false);
            if (ikili == null || tek == null || ikili.n == 0 || tek.n == 0) return 0;
            double fark = ikili.toplam / ikili.n - tek.toplam / tek.n;
            return fark * ikili.n / (ikili.n + guvenSayisi);
        }

        // B kartını seçme ağırlığı çarpanı: önce oynanmış kartlarla en iyi kombosu
        public double Carpan(CardData.KarakterSinifi k, IReadOnlyList<CardData> oncekiler, CardData b)
        {
            if (oncekiler == null || oncekiler.Count == 0) return 1;
            double enIyi = 0;
            foreach (CardData a in oncekiler)
                if (a != null) enIyi = Math.Max(enIyi, Sinerji(k, a.kartAdi, b.kartAdi));
            return Math.Exp(Math.Min(1.5, enIyi * guc));
        }

        // Bir turda oynanan kartlar ve o turun kazancı
        public void Ogren(CardData.KarakterSinifi k, IReadOnlyList<CardData> oncekiTur, IReadOnlyList<CardData> buTur, double kazanc)
        {
            var yazilan = new HashSet<string>();
            for (int i = 0; i < buTur.Count; i++)
            {
                string b = buTur[i].kartAdi;
                Giris t = Al(TekAnahtar(k, b), true);
                t.toplam += kazanc; t.n++;
                yazilan.Clear();
                if (oncekiTur != null)
                    foreach (CardData a in oncekiTur) Yaz(k, a.kartAdi, b, kazanc, yazilan);
                for (int j = 0; j < i; j++) Yaz(k, buTur[j].kartAdi, b, kazanc, yazilan);
            }
        }

        private void Yaz(CardData.KarakterSinifi k, string a, string b, double kazanc, HashSet<string> yazilan)
        {
            string anahtar = IkiliAnahtar(k, a, b);
            if (!yazilan.Add(anahtar)) return;
            Giris g = Al(anahtar, true);
            g.toplam += kazanc; g.n++;
        }

        // Rapor için: karakterin en güçlü / en zayıf komboları
        public List<(string ikili, double deger, int n, double tekOrt)> Liste(CardData.KarakterSinifi k, int enAzN)
        {
            var l = new List<(string, double, int, double)>();
            string on = Karakterler.Ad(k) + "|";
            foreach (Giris g in girisler)
            {
                if (!g.anahtar.StartsWith(on) || !g.anahtar.Contains(" > ") || g.n < enAzN) continue;
                string ikili = g.anahtar.Substring(on.Length);
                string b = ikili.Substring(ikili.IndexOf(" > ", StringComparison.Ordinal) + 3);
                Giris tek = Al(TekAnahtar(k, b), false);
                if (tek == null || tek.n == 0) continue;
                l.Add((ikili, g.toplam / g.n - tek.toplam / tek.n, g.n, tek.toplam / tek.n));
            }
            return l;
        }
    }
}
