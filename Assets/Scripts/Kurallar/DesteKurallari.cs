using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    // Deste kuralları (GDD 3.3). Sayılar dengelemeye göre değişebilir, bu yüzden alan olarak tutulur.
    public class DesteKurallari
    {
        public int SpecialToplam = 6;
        public int SpecialAyniKartMax = 2;
        public int StandardMin = 16;
        public int StandardMax = 24;
        public int StandardAyniKartMax = 4;

        public static readonly DesteKurallari Varsayilan = new DesteKurallari();

        public class Ozet
        {
            public int Character, Special, Standard, Toplam;
            public readonly List<string> Hatalar = new List<string>();
            public bool Gecerli => Hatalar.Count == 0;
        }

        // katalog: karakterin zorunlu Character kartlarını bulmak için tüm kartlar
        public Ozet Denetle(CardData.KarakterSinifi karakter, IEnumerable<KeyValuePair<CardData, int>> girdiler, IEnumerable<CardData> katalog)
        {
            var ozet = new Ozet();
            var adetler = new Dictionary<CardData, int>();
            foreach (var g in girdiler)
            {
                if (g.Key == null || g.Value <= 0) continue;
                adetler.TryGetValue(g.Key, out int eski);
                adetler[g.Key] = eski + g.Value;
            }

            foreach (var g in adetler)
            {
                CardData kart = g.Key;
                int adet = g.Value;
                string ad = string.IsNullOrEmpty(kart.kartAdi) ? kart.name : kart.kartAdi;
                ozet.Toplam += adet;

                if (kart.sinifKisitlamasi != CardData.KarakterSinifi.Tumu && kart.sinifKisitlamasi != karakter)
                    ozet.Hatalar.Add($"{ad} bu karakterin kartı değil");

                switch (kart.kategori)
                {
                    case CardData.KartKategorisi.CharacterCard:
                        ozet.Character += adet;
                        if (adet != 1) ozet.Hatalar.Add($"{ad}: Character kartından tam 1 tane olmalı ({adet} var)");
                        break;
                    case CardData.KartKategorisi.SpecialCard:
                        ozet.Special += adet;
                        if (adet > SpecialAyniKartMax) ozet.Hatalar.Add($"{ad}: aynı Special karttan en fazla {SpecialAyniKartMax} ({adet} var)");
                        break;
                    case CardData.KartKategorisi.StandardCard:
                        ozet.Standard += adet;
                        if (adet > StandardAyniKartMax) ozet.Hatalar.Add($"{ad}: aynı Standard karttan en fazla {StandardAyniKartMax} ({adet} var)");
                        break;
                }
            }

            if (katalog != null)
                foreach (CardData kart in katalog)
                    if (kart != null && kart.kategori == CardData.KartKategorisi.CharacterCard && kart.sinifKisitlamasi == karakter && !adetler.ContainsKey(kart))
                        ozet.Hatalar.Add($"Eksik Character kartı: {kart.kartAdi}");

            if (ozet.Special != SpecialToplam) ozet.Hatalar.Add($"Special kart tam {SpecialToplam} olmalı ({ozet.Special} var)");
            if (ozet.Standard < StandardMin || ozet.Standard > StandardMax)
                ozet.Hatalar.Add($"Standard kart {StandardMin}-{StandardMax} arası olmalı ({ozet.Standard} var)");

            return ozet;
        }
    }
}
