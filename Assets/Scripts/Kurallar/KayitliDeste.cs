using System;
using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    [Serializable]
    public class DesteGirdisi
    {
        public string kart = "";   // kart adı (katalogdaki kartAdi)
        public int adet = 1;
    }

    // Oyuncunun kaydettiği deste. Kartlar adla tutulur ki dosyaya yazılabilsin ve kart tablosu
    // yeniden içe aktarılınca bozulmasın.
    [Serializable]
    public class KayitliDeste
    {
        public string id = "";
        public string ad = "Yeni Deste";
        public CardData.KarakterSinifi karakter = CardData.KarakterSinifi.Buyucu;
        public List<DesteGirdisi> kartlar = new List<DesteGirdisi>();

        public int Adet(string kart)
        {
            foreach (DesteGirdisi g in kartlar) if (g.kart == kart) return g.adet;
            return 0;
        }

        public void AdetAyarla(string kart, int adet)
        {
            DesteGirdisi g = kartlar.Find(x => x.kart == kart);
            if (adet <= 0)
            {
                if (g != null) kartlar.Remove(g);
                return;
            }
            if (g == null) kartlar.Add(new DesteGirdisi { kart = kart, adet = adet });
            else g.adet = adet;
        }

        public int Toplam
        {
            get
            {
                int t = 0;
                foreach (DesteGirdisi g in kartlar) t += Math.Max(0, g.adet);
                return t;
            }
        }

        // Kart adlarını katalogdaki kartlara çevirir; katalogda olmayan kart atlanır
        public List<KeyValuePair<CardData, int>> Cozumle(Func<string, CardData> bul, List<string> bulunamayan = null)
        {
            var sonuc = new List<KeyValuePair<CardData, int>>();
            foreach (DesteGirdisi g in kartlar)
            {
                if (g.adet <= 0) continue;
                CardData k = bul(g.kart);
                if (k == null) { bulunamayan?.Add(g.kart); continue; }
                sonuc.Add(new KeyValuePair<CardData, int>(k, g.adet));
            }
            return sonuc;
        }

        public List<CardData> KartListesi(Func<string, CardData> bul)
        {
            var l = new List<CardData>();
            foreach (var g in Cozumle(bul))
                for (int i = 0; i < g.Value; i++) l.Add(g.Key);
            return l;
        }

        public KayitliDeste Kopya()
        {
            var d = new KayitliDeste { id = id, ad = ad, karakter = karakter };
            foreach (DesteGirdisi g in kartlar) d.kartlar.Add(new DesteGirdisi { kart = g.kart, adet = g.adet });
            return d;
        }
    }

    // Bütün kayıtlı desteler ve her oyuncunun son seçtiği deste
    [Serializable]
    public class DesteKoleksiyonu
    {
        public List<KayitliDeste> desteler = new List<KayitliDeste>();
        public string secili1 = "", secili2 = "";

        public KayitliDeste Bul(string id) => string.IsNullOrEmpty(id) ? null : desteler.Find(d => d.id == id);

        public List<KayitliDeste> KarakterDesteleri(CardData.KarakterSinifi karakter) =>
            desteler.FindAll(d => d.karakter == karakter);

        public KayitliDeste Ekle(KayitliDeste d)
        {
            if (string.IsNullOrEmpty(d.id) || Bul(d.id) != null) d.id = Guid.NewGuid().ToString("N");
            desteler.Add(d);
            return d;
        }

        public KayitliDeste Yeni(CardData.KarakterSinifi karakter, string ad = null) =>
            Ekle(new KayitliDeste { karakter = karakter, ad = BenzersizAd(ad ?? "Yeni Deste") });

        public KayitliDeste Kopyala(string id)
        {
            KayitliDeste kaynak = Bul(id);
            if (kaynak == null) return null;
            KayitliDeste k = kaynak.Kopya();
            k.id = "";
            k.ad = BenzersizAd(kaynak.ad + " (kopya)");
            return Ekle(k);
        }

        public bool Sil(string id)
        {
            bool oldu = desteler.RemoveAll(d => d.id == id) > 0;
            if (secili1 == id) secili1 = "";
            if (secili2 == id) secili2 = "";
            return oldu;
        }

        public string BenzersizAd(string ad)
        {
            if (desteler.Find(d => d.ad == ad) == null) return ad;
            for (int i = 2; ; i++)
            {
                string aday = $"{ad} {i}";
                if (desteler.Find(d => d.ad == aday) == null) return aday;
            }
        }

        // Oyuncunun seçili destesi; yoksa ya da karakter uymuyorsa o karakterin ilk destesi
        public KayitliDeste Secili(int oyuncuNo, CardData.KarakterSinifi karakter)
        {
            KayitliDeste d = Bul(oyuncuNo == 1 ? secili1 : secili2);
            if (d != null && d.karakter == karakter) return d;
            List<KayitliDeste> l = KarakterDesteleri(karakter);
            return l.Count > 0 ? l[0] : null;
        }

        public void SeciliYap(int oyuncuNo, string id)
        {
            if (oyuncuNo == 1) secili1 = id;
            else secili2 = id;
        }
    }
}
