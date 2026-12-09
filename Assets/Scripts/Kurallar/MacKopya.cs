using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    // Maçın bağımsız tam kopyası (simülasyon botları ileriye bakarken kullanır).
    // Yeni bir durum alanı eklenirse buraya da eklenmeli; KopyaTestleri eksikleri yakalar.
    public partial class Mac
    {
        public Mac Kopya() => new Mac(this);

        private Mac(Mac m)
        {
            Harita = m.Harita.Kopya();
            Ayarlar = m.Ayarlar;
            Faz = m.Faz;
            TurNo = m.TurNo;
            ToplamTick = m.ToplamTick;
            Bitti = m.Bitti;
            Kazanan = m.Kazanan;

            oyuncular = new[] { m.oyuncular[0].Kopya(), m.oyuncular[1].Kopya() };
            kuyruklar = new[] { m.kuyruklar[0].Kopya(oyuncular[0]), m.kuyruklar[1].Kopya(oyuncular[1]) };
            for (int i = 0; i < OyuncuSayisi; i++)
            {
                zaman[i].AddRange(m.zaman[i]);
                planSayisi[i] = m.planSayisi[i];
                konumDegisti[i] = m.konumDegisti[i];
                sonHamle[i] = m.sonHamle[i];
                sonTickSersem[i] = m.sonTickSersem[i];
                cekilecek[i] = m.cekilecek[i];
            }
            kalintilar.UnionWith(m.kalintilar);

            SonEtkiler = new List<EtkiOlayi>(m.SonEtkiler);
            foreach (AlanEtkisi a in m.alanlar) alanlar.Add(a.Kopya());
            foreach (Tuzak t in m.tuzaklar) tuzaklar.Add(new Tuzak { SahipNo = t.SahipNo, Kart = t.Kart, Kare = t.Kare });
            foreach (Girdap g in m.girdaplar)
                girdaplar.Add(new Girdap
                {
                    SahipNo = g.SahipNo, Merkez = g.Merkez, Kareler = new HashSet<Koordinat>(g.Kareler),
                    KurulduguTick = g.KurulduguTick, Isaretli = g.Isaretli
                });
            gecikmeliler.AddRange(m.gecikmeliler);

            KopanHalka = m.KopanHalka;
            SonrakiKopmaTuru = m.SonrakiKopmaTuru;
            HasarsizTur = m.HasarsizTur;
            turdaHasarVar = m.turdaHasarVar;
        }
    }
}
