using System;
using System.Collections.Generic;
using System.Linq;
using Forecasters.Kurallar;

namespace Forecasters.Simulasyon
{
    // Deste kurallarına uyan rastgele desteler: Character kartları birer tane, Special tam 6 (aynıdan en fazla 2),
    // Standard 16..üst sınır (aynıdan en fazla 4). Her kart farklı desteler içinde denensin diye.
    public static class DesteUretici
    {
        public static Dictionary<CardData, int> Uret(CardData.KarakterSinifi karakter, IReadOnlyList<CardData> katalog, Random r,
            DesteKurallari kural = null)
        {
            kural = kural ?? DesteKurallari.Varsayilan;
            var adet = new Dictionary<CardData, int>();
            var karakterKartlari = katalog.Where(k => k != null && k.sinifKisitlamasi == karakter && k.kategori == CardData.KartKategorisi.CharacterCard).ToList();
            var specialler = katalog.Where(k => k != null && k.sinifKisitlamasi == karakter && k.kategori == CardData.KartKategorisi.SpecialCard).ToList();
            var standartlar = katalog.Where(k => k != null && k.kategori == CardData.KartKategorisi.StandardCard).ToList();

            foreach (CardData k in karakterKartlari) adet[k] = 1;
            Doldur(adet, specialler, kural.SpecialToplam, kural.SpecialAyniKartMax, r);
            int standardUst = Math.Min(kural.StandardMax, standartlar.Count * kural.StandardAyniKartMax);
            Doldur(adet, standartlar, r.Next(kural.StandardMin, standardUst + 1), kural.StandardAyniKartMax, r);
            return adet;
        }

        private static void Doldur(Dictionary<CardData, int> adet, List<CardData> havuz, int toplam, int enFazla, Random r)
        {
            for (int n = 0; n < toplam; n++)
            {
                var uygun = havuz.Where(k => !adet.TryGetValue(k, out int a) || a < enFazla).ToList();
                if (uygun.Count == 0) return;
                CardData k = uygun[r.Next(uygun.Count)];
                adet[k] = adet.TryGetValue(k, out int v) ? v + 1 : 1;
            }
        }

        public static List<CardData> Liste(Dictionary<CardData, int> adet)
        {
            var l = new List<CardData>();
            foreach (var kv in adet) for (int i = 0; i < kv.Value; i++) l.Add(kv.Key);
            return l;
        }
    }
}
