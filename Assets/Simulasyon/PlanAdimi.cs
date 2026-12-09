using System.Collections.Generic;
using Forecasters.Kurallar;

namespace Forecasters.Simulasyon
{
    // Botun hazırlıkta kuyruğa koyduğu tek hamle. Herhangi bir maça (gerçek ya da kopya) uygulanabilir.
    public struct PlanAdimi
    {
        public HamleTipi Tip;
        public CardData Kart;
        public Koordinat Hedef;
        public Yonelim Yonelim;
        public int Secenek;

        public static PlanAdimi Hareket(Koordinat hedef) => new PlanAdimi { Tip = HamleTipi.Hareket, Hedef = hedef };
        public static PlanAdimi KartOyna(CardData kart, Koordinat hedef, Yonelim y) =>
            new PlanAdimi { Tip = HamleTipi.Kart, Kart = kart, Hedef = hedef, Yonelim = y };
        public static PlanAdimi Yetenek(Koordinat hedef, int secenek) =>
            new PlanAdimi { Tip = HamleTipi.Yetenek, Hedef = hedef, Secenek = secenek };

        public override string ToString() =>
            Tip == HamleTipi.Kart ? $"{Kart.kartAdi}->{Hedef}" : Tip == HamleTipi.Yetenek ? $"Yetenek->{Hedef}/{Secenek}" : $"Yürü->{Hedef}";
    }

    public static class Planlar
    {
        // Planı maçın kuyruğuna ekler; ilk geçersiz adımda durur. Eklenen adım sayısını döner.
        public static int Uygula(Mac mac, int no, IReadOnlyList<PlanAdimi> plan, int hareketAp)
        {
            OyuncuKuyrugu k = mac.Kuyruk(no);
            int n = 0;
            foreach (PlanAdimi a in plan)
            {
                EklemeSonucu s;
                switch (a.Tip)
                {
                    case HamleTipi.Hareket: s = k.HareketEkle(mac.Harita, a.Hedef, hareketAp); break;
                    case HamleTipi.Kart: s = k.KartEkle(mac.Harita, a.Kart, a.Hedef, a.Yonelim, mac.PlanlamaKalintilari(no)); break;
                    default: s = k.YetenekEkle(mac.Harita, a.Hedef, a.Secenek, mac.Ayarlar); break;
                }
                if (s != EklemeSonucu.Eklendi) break;
                n++;
            }
            return n;
        }

        // Hazırlıktaki maçın bir kopyasında iki planı oynatır, aksiyon sonundaki durumu döner
        public static Mac Oynat(Mac hazirlik, IReadOnlyList<PlanAdimi> p1, IReadOnlyList<PlanAdimi> p2, int hareketAp, List<EtkiOlayi> olaylar = null)
        {
            Mac m = hazirlik.Kopya();
            Uygula(m, 1, p1, hareketAp);
            Uygula(m, 2, p2, hareketAp);
            AksiyonuOyna(m, olaylar);
            return m;
        }

        // GameManager.AksiyonuOynat'ın ekransız karşılığı
        public static void AksiyonuOyna(Mac m, List<EtkiOlayi> olaylar = null)
        {
            int n = m.AksiyonBaslat();
            for (int t = 0; t < n && !m.Bitti; t++)
            {
                m.TickOynat(t);
                olaylar?.AddRange(m.SonEtkiler);
            }
            if (!m.Bitti)
            {
                var son = m.AksiyonSonu();
                olaylar?.AddRange(son);
            }
        }
    }
}
