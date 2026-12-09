using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    // Karakterlerin aktif yetenekleri (GDD 3.6).
    // Ortak kurallar: kuyruğa 1 tick'lik hamle olarak eklenir, AP harcamaz, turda en fazla bir kez.
    // Kullanıldığı turdan sonra EtkiAyarlari.yetenekBeklemesi tur kullanılamaz (2 → N'de kullanılırsa N+3'te hazır).
    // Hazır olup olmadığı iki oyuncuya da açıktır; hangi tick'te kullanılacağı gizlidir.
    public enum AktifYetenek
    {
        Yok,
        TaktikselPelerin, // Keskin Nişancı: işlendiği tick'ten aksiyon sonuna kadar konum değiştirdiği tick'lerde hasar almaz
        KozmikGirdap      // Büyücü: 3x3 alan; içinden geçen / içinde duran rakip aksiyon sonunda merkeze ışınlanır
    }

    public static class Yetenekler
    {
        public static AktifYetenek Karakterin(CardData.KarakterSinifi karakter)
        {
            switch (karakter)
            {
                case CardData.KarakterSinifi.KeskinNisanci: return AktifYetenek.TaktikselPelerin;
                case CardData.KarakterSinifi.Buyucu: return AktifYetenek.KozmikGirdap;
                default: return AktifYetenek.Yok;
            }
        }

        public static string Ad(AktifYetenek y)
        {
            switch (y)
            {
                case AktifYetenek.TaktikselPelerin: return "Taktiksel Pelerin";
                case AktifYetenek.KozmikGirdap: return "Kozmik Girdap";
                default: return "";
            }
        }

        public static string Aciklama(AktifYetenek y)
        {
            switch (y)
            {
                case AktifYetenek.TaktikselPelerin:
                    return "Kullanıldığı tick'ten aksiyon sonuna kadar, hareket ettiğin tick'lerde hasar almazsın ve Girdap'a yakalanmazsın.";
                case AktifYetenek.KozmikGirdap:
                    return "3x3 alan kur. Alandan geçen ya da içinde duran rakip, aksiyon bitince merkeze ışınlanır.";
                default: return "";
            }
        }

        // Kendine kullanılan yeteneklerde hedef seçilmez
        public static bool HedefGerekir(AktifYetenek y) => y == AktifYetenek.KozmikGirdap;

        public static List<Koordinat> GirdapAlani(Koordinat merkez)
        {
            var kareler = new List<Koordinat>(9);
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                    kareler.Add(new Koordinat(merkez.X + dx, merkez.Z + dz));
            return kareler;
        }

        // 3x3 alan haritaya tam sığmalı, merkez üzerinde durulabilen bir kare olmalı. Mesafe sınırı yok.
        public static bool GirdapHedefiGecerli(Harita harita, Koordinat merkez)
        {
            foreach (Koordinat k in GirdapAlani(merkez))
                if (!harita.OyunAlaninda(k)) return false;
            return harita.YurunebilirMi(merkez);
        }
    }

    // Aksiyon boyunca haritada duran Kozmik Girdap
    public class Girdap
    {
        public int SahipNo;
        public Koordinat Merkez;
        public HashSet<Koordinat> Kareler;
        public int KurulduguTick;
        public bool Isaretli; // rakip alana değdi: aksiyon sonunda merkeze ışınlanacak
    }
}
