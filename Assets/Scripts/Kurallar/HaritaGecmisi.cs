using System;
using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    // Geçmişteki bir harita: oynandığı maçın özeti ve haritanın kendisi
    [Serializable]
    public class GecmisKaydi
    {
        public string id = "";
        public string ad = "";
        public long zaman;            // son oynanma (DateTime.Ticks)
        public bool favori;
        public int oynanma;           // bu haritada kaç maç başladı
        public string karakter1 = "", karakter2 = "";
        public int kazanan = -1;      // -1 bitmedi, 0 berabere, 1/2 kazanan
        public HaritaVerisi harita;
    }

    // Harita geçmişi: aynı harita tekrar oynanırsa yeni kayıt açılmaz, mevcut kayıt öne gelir.
    // Favoriler hiç silinmez; favori olmayanlardan en yeni N tanesi kalır.
    [Serializable]
    public class HaritaGecmisi
    {
        public const int VarsayilanSinir = 20;

        public List<GecmisKaydi> kayitlar = new List<GecmisKaydi>();
        public int favoriOlmayanSiniri = VarsayilanSinir;
        public HaritaVerisi sonSahneHaritasi;   // en son eklenen elle kurulmuş harita (silinirse geri gelmesin)

        // En yeni önce, favoriler ayrıca işaretli (sıra değişmez)
        public List<GecmisKaydi> Sirali()
        {
            var l = new List<GecmisKaydi>(kayitlar);
            l.Sort((a, b) => b.zaman.CompareTo(a.zaman));
            return l;
        }

        public GecmisKaydi Bul(string id) => kayitlar.Find(k => k.id == id);

        public GecmisKaydi HaritaIleBul(HaritaVerisi h) => h == null ? null : kayitlar.Find(k => k.harita != null && k.harita.AyniMi(h));

        // Maç başladı: harita geçmişe eklenir (varsa öne alınır). Kaydın id'si döner.
        public GecmisKaydi MacBasladi(HaritaVerisi h, string karakter1, string karakter2, long zaman)
        {
            GecmisKaydi k = HaritaIleBul(h);
            if (k == null)
            {
                k = new GecmisKaydi { id = Guid.NewGuid().ToString("N"), harita = h.Kopya(), ad = "Harita" };
                kayitlar.Add(k);
            }
            k.zaman = zaman;
            k.oynanma++;
            k.karakter1 = karakter1 ?? "";
            k.karakter2 = karakter2 ?? "";
            k.kazanan = -1;
            Kirp();
            return k;
        }

        public void MacBitti(string id, int kazanan)
        {
            GecmisKaydi k = Bul(id);
            if (k != null) k.kazanan = kazanan;
        }

        public bool FavoriDegistir(string id)
        {
            GecmisKaydi k = Bul(id);
            if (k == null) return false;
            k.favori = !k.favori;
            Kirp();
            return k.favori;
        }

        public void FavoriYap(string id, bool favori)
        {
            GecmisKaydi k = Bul(id);
            if (k == null) return;
            k.favori = favori;
            Kirp();
        }

        public bool Sil(string id) => kayitlar.RemoveAll(k => k.id == id) > 0;

        // Elle kurulmuş haritayı adıyla favori olarak ekler. Aynı sahne haritası bir kez eklenir:
        // kullanıcı silerse geri gelmez, sahne elle değiştirilince yenisi eklenir.
        public GecmisKaydi SabitHaritaEkle(HaritaVerisi h, string ad, long zaman)
        {
            if (h == null || !h.GecerliMi) return null;
            if (sonSahneHaritasi != null && sonSahneHaritasi.GecerliMi && sonSahneHaritasi.AyniMi(h)) return HaritaIleBul(h);
            sonSahneHaritasi = h.Kopya();
            GecmisKaydi k = HaritaIleBul(h);
            if (k != null) return k;
            k = new GecmisKaydi { id = Guid.NewGuid().ToString("N"), harita = h.Kopya(), ad = ad, favori = true, zaman = zaman };
            kayitlar.Add(k);
            return k;
        }

        // Favori olmayanlardan en eskiler sınırı aşınca silinir
        public void Kirp()
        {
            var favoriOlmayan = kayitlar.FindAll(k => !k.favori);
            if (favoriOlmayan.Count <= favoriOlmayanSiniri) return;
            favoriOlmayan.Sort((a, b) => a.zaman.CompareTo(b.zaman));
            int fazla = favoriOlmayan.Count - favoriOlmayanSiniri;
            for (int i = 0; i < fazla; i++) kayitlar.Remove(favoriOlmayan[i]);
        }
    }
}
