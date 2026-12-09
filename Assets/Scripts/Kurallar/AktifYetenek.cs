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
        KozmikGirdap,     // Büyücü: 3x3 alan; içinden geçen / içinde duran rakip aksiyon sonunda merkeze ışınlanır
        Sicrayis          // Muhafız: menzil içindeki kareye zıplar; inişte balta (3x3, çok hasar) ya da kalkan (5x5, az hasar) + stun
    }

    public static class Yetenekler
    {
        public static AktifYetenek Karakterin(CardData.KarakterSinifi karakter)
        {
            switch (karakter)
            {
                case CardData.KarakterSinifi.KeskinNisanci: return AktifYetenek.TaktikselPelerin;
                case CardData.KarakterSinifi.Buyucu: return AktifYetenek.KozmikGirdap;
                case CardData.KarakterSinifi.Muhafiz: return AktifYetenek.Sicrayis;
                default: return AktifYetenek.Yok;
            }
        }

        public static string Ad(AktifYetenek y)
        {
            switch (y)
            {
                case AktifYetenek.TaktikselPelerin: return "Taktiksel Pelerin";
                case AktifYetenek.KozmikGirdap: return "Kozmik Girdap";
                case AktifYetenek.Sicrayis: return "Sıçrayış";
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
                case AktifYetenek.Sicrayis:
                    return "En fazla 3 kare öteye her şeyin üstünden zıpla. Balta: inişte 3x3 alana 5 hasar. Kalkan: 5x5 alana 2 hasar. İkisi de stunlar. Balta elinde değilse kalkanla vurursun.";
                default: return "";
            }
        }

        // Kendine kullanılan yeteneklerde hedef seçilmez
        public static bool HedefGerekir(AktifYetenek y) => y == AktifYetenek.KozmikGirdap || y == AktifYetenek.Sicrayis;

        // Sıçrayış: menzil içinde (karakterin karesi dahil), kendi karesi değil, üzerinde durulabilen kare.
        // Rakibin karesi seçilebilir (iki karakter aynı karede durabilir).
        public static bool SicrayisHedefiGecerli(Harita harita, Koordinat konum, Koordinat hedef, EtkiAyarlari a)
        {
            if (hedef == konum) return false;
            if (Koordinat.Chebyshev(konum, hedef) > a.sicrayisMenzili - 1) return false;
            return harita.YurunebilirMi(hedef);
        }

        // Sıçrayış vuruş alanı: balta 3x3, kalkan 5x5 (iniş karesi merkezli, oyun alanına kırpılır)
        public static List<Koordinat> SicrayisAlani(Harita harita, Koordinat merkez, bool balta)
        {
            int r = balta ? 1 : 2;
            var kareler = new List<Koordinat>();
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    var k = new Koordinat(merkez.X + dx, merkez.Z + dz);
                    if (harita.OyunAlaninda(k)) kareler.Add(k);
                }
            return kareler;
        }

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
