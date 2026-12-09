namespace Forecasters.Kurallar
{
    // Oynanabilir karakterler ve görünen adları (menüler, panel, kartlar tek yerden okur)
    public static class Karakterler
    {
        public static readonly CardData.KarakterSinifi[] Hepsi =
        {
            CardData.KarakterSinifi.Buyucu, CardData.KarakterSinifi.KeskinNisanci, CardData.KarakterSinifi.Muhafiz
        };

        public static string Ad(CardData.KarakterSinifi k)
        {
            switch (k)
            {
                case CardData.KarakterSinifi.Buyucu: return "Büyücü";
                case CardData.KarakterSinifi.KeskinNisanci: return "Keskin Nişancı";
                case CardData.KarakterSinifi.Muhafiz: return "Muhafız";
                default: return "";
            }
        }
    }
}
