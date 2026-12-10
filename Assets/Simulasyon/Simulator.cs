using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Forecasters.Kurallar;
using UnityEngine;
using Random = System.Random;

namespace Forecasters.Simulasyon
{
    public class SimKarakter
    {
        public CardData.KarakterSinifi Sinif;
        public List<CardData> Deste;          // hazır başlangıç destesi (rakibin tahmini de budur)
        public string Ad => Karakterler.Ad(Sinif);
    }

    // Kaydedilen öğrenilmiş bilgi (değer modeli + rakip modeli + öğrenme geçmişi)
    [Serializable]
    public class OgrenilmisBilgi
    {
        public DegerModeli deger = new DegerModeli();
        public RakipModeli rakip = new RakipModeli();
        public UslupModeli uslup = new UslupModeli();
        public KomboModeli kombo = new KomboModeli();
        public int egitimMaci;
        public List<EgriNoktasi> egri = new List<EgriNoktasi>();
    }

    [Serializable]
    public class EgriNoktasi
    {
        public int egitimMaci;
        public double rastgeleyeKarsi;    // kazanma oranı
        public double egitimsizeKarsi;
    }

    public class Simulator
    {
        public OgrenilmisBilgi Bilgi = new OgrenilmisBilgi();
        public OyunAyarlari Ayar;
        public List<SimKarakter> Karakterler = new List<SimKarakter>();
        public BotAyarlari Bot = new BotAyarlari();
        public int TurSiniri = 60;
        // Doluysa her maçta kurala uygun rastgele desteler kurulur (bütün kartlar denensin diye)
        public List<CardData> Katalog;
        public List<string> Notlar = new List<string>();   // rapora yazılan deney ayarları
        private readonly Random rng = new Random();

        public Dictionary<CardData, int> RastgeleDeste(SimKarakter k, Random r) =>
            Katalog != null ? DesteUretici.Uret(k.Sinif, Katalog, r) : null;

        private OgrenenBot YeniBot(string ad, bool ogren, OgrenilmisBilgi b = null)
        {
            b = b ?? Bilgi;
            return new OgrenenBot(ad, b.deger, b.rakip, b.uslup, b.kombo, new BotAyarlari
            {
                AdayPlan = Bot.AdayPlan, RakipTahmini = Bot.RakipTahmini, Sicaklik = Bot.Sicaklik, Temkin = Bot.Temkin, Ogren = ogren
            });
        }

        public MacSonucu Oyna(SimKarakter a, IBeyin ba, SimKarakter b, IBeyin bb, int tohum,
            Dictionary<CardData, int> desteA = null, Dictionary<CardData, int> desteB = null) =>
            MacKosucu.Oyna(HaritaUretici.Uret(tohum, Ayar.harita),
                new OyuncuKurulumu { Karakter = a.Sinif, Deste = desteA != null ? DesteUretici.Liste(desteA) : a.Deste, Bilinen = a.Deste, Beyin = ba },
                new OyuncuKurulumu { Karakter = b.Sinif, Deste = desteB != null ? DesteUretici.Liste(desteB) : b.Deste, Bilinen = b.Deste, Beyin = bb },
                Ayar, tohum, TurSiniri);

        // Self-play: iki öğrenen bot aynı modeli paylaşır, ikisi de öğrenir
        public MacSonucu EgitimMaci()
        {
            SimKarakter a = Karakterler[rng.Next(Karakterler.Count)], b = Karakterler[rng.Next(Karakterler.Count)];
            MacSonucu s = Oyna(a, YeniBot("E1", true), b, YeniBot("E2", true), rng.Next(), RastgeleDeste(a, rng), RastgeleDeste(b, rng));
            Bilgi.egitimMaci++;
            return s;
        }

        // Öğrenme eğrisi: eğitilmiş bot (öğrenmeden) rastgele bota ve hiç eğitilmemiş bota karşı
        public EgriNoktasi EgriOlc(int macSayisi)
        {
            var egitimsiz = new OgrenilmisBilgi();
            int rastgeleG = 0, egitimsizG = 0;
            for (int i = 0; i < macSayisi; i++)
            {
                SimKarakter a = Karakterler[i % Karakterler.Count], b = Karakterler[(i / Karakterler.Count) % Karakterler.Count];
                bool tersine = i % 2 == 1;
                int tohum = rng.Next();
                MacSonucu s1 = tersine ? Oyna(b, new RastgeleBot(), a, YeniBot("T", false), tohum) : Oyna(a, YeniBot("T", false), b, new RastgeleBot(), tohum);
                if (s1.Kazanan == (tersine ? 2 : 1)) rastgeleG++;
                MacSonucu s2 = tersine ? Oyna(b, YeniBot("Y", false, egitimsiz), a, YeniBot("T", false), tohum) : Oyna(a, YeniBot("T", false), b, YeniBot("Y", false, egitimsiz), tohum);
                if (s2.Kazanan == (tersine ? 2 : 1)) egitimsizG++;
            }
            var n = new EgriNoktasi
            {
                egitimMaci = Bilgi.egitimMaci, rastgeleyeKarsi = rastgeleG / (double)macSayisi, egitimsizeKarsi = egitimsizG / (double)macSayisi
            };
            Bilgi.egri.Add(n);
            return n;
        }

        // Denge değerlendirmesi için tek maç: iki taraf da eğitilmiş bot, öğrenme kapalı
        public MacSonucu DegerlendirmeMaci(SimKarakter a, SimKarakter b, int tohum, Dictionary<CardData, int> desteA = null, Dictionary<CardData, int> desteB = null) =>
            Oyna(a, YeniBot("D1", false), b, YeniBot("D2", false), tohum, desteA, desteB);

        public string Kaydet() => JsonUtility.ToJson(Bilgi, true);

        public void Yukle(string json)
        {
            Bilgi = string.IsNullOrEmpty(json) ? new OgrenilmisBilgi() : JsonUtility.FromJson<OgrenilmisBilgi>(json) ?? new OgrenilmisBilgi();
        }
    }

    // Değerlendirme maçlarının sonuçlarını toplar ve rapor yazar
    public class Degerlendirme
    {
        private class Eslesme { public int A, B, Berabere, Mac; }

        private readonly Dictionary<string, Eslesme> eslesmeler = new Dictionary<string, Eslesme>();
        private readonly Dictionary<string, KartIstatistigi> kartlar = new Dictionary<string, KartIstatistigi>();
        private int mac, toplamTur, daralma, turSiniri, birinciKazandi, ikinciKazandi;
        private readonly int[] verilenHasar = new int[2];

        private class DesteOrnegi
        {
            public CardData.KarakterSinifi Karakter;
            public Dictionary<CardData, int> Adet;
            public double Sonuc; // 1 galibiyet, 0,5 berabere, 0 kayıp
        }

        private readonly List<DesteOrnegi> ornekler = new List<DesteOrnegi>();

        public void Ekle(SimKarakter p1, SimKarakter p2, MacSonucu s, Dictionary<CardData, int> d1 = null, Dictionary<CardData, int> d2 = null)
        {
            if (d1 != null) ornekler.Add(new DesteOrnegi { Karakter = p1.Sinif, Adet = d1, Sonuc = s.Kazanan == 1 ? 1 : s.Kazanan == 0 ? 0.5 : 0 });
            if (d2 != null) ornekler.Add(new DesteOrnegi { Karakter = p2.Sinif, Adet = d2, Sonuc = s.Kazanan == 2 ? 1 : s.Kazanan == 0 ? 0.5 : 0 });
            mac++;
            toplamTur += s.TurSayisi;
            if (s.KopanHalka > 0) daralma++;
            if (s.TurSiniri) turSiniri++;
            if (s.Kazanan == 1) birinciKazandi++;
            if (s.Kazanan == 2) ikinciKazandi++;

            // Eşleşme anahtarı alfabetik; A = anahtardaki ilk karakter
            bool sirali = string.CompareOrdinal(p1.Ad, p2.Ad) <= 0;
            string anahtar = sirali ? $"{p1.Ad} - {p2.Ad}" : $"{p2.Ad} - {p1.Ad}";
            if (!eslesmeler.TryGetValue(anahtar, out Eslesme e)) eslesmeler[anahtar] = e = new Eslesme();
            e.Mac++;
            if (s.Kazanan == 0) e.Berabere++;
            else if ((s.Kazanan == 1) == sirali) e.A++;
            else e.B++;

            foreach (KartIstatistigi k in s.Kartlar.Values)
            {
                if (!kartlar.TryGetValue(k.Ad, out KartIstatistigi t)) kartlar[k.Ad] = t = new KartIstatistigi { Ad = k.Ad, Sahip = k.Sahip };
                t.Oynanma += k.Oynanma;
                t.Hasar += k.Hasar;
                t.ApToplam += k.ApToplam;
            }
        }

        // %95 Wilson güven aralığı
        private static (double alt, double ust) Wilson(int basari, int n)
        {
            if (n == 0) return (0, 1);
            double z = 1.96, p = basari / (double)n, z2 = z * z;
            double merkez = (p + z2 / (2 * n)) / (1 + z2 / n);
            double pay = z * Math.Sqrt(p * (1 - p) / n + z2 / (4.0 * n * n)) / (1 + z2 / n);
            return (merkez - pay, merkez + pay);
        }

        private static string Yuzde(double x) => $"%{x * 100:0}";

        // Kart destede "var" sayılır: Special en az 1 kopya, Standard en az 3 kopya (Standard hemen her destede bulunur)
        private static bool Var(DesteOrnegi o, CardData k) =>
            o.Adet.TryGetValue(k, out int a) && a >= (k.kategori == CardData.KartKategorisi.StandardCard ? 3 : 1);

        private static (double ort, int n) Ortalama(IEnumerable<DesteOrnegi> l)
        {
            double t = 0; int n = 0;
            foreach (DesteOrnegi o in l) { t += o.Sonuc; n++; }
            return (n > 0 ? t / n : 0, n);
        }

        private static string Puan(double x) => $"{x * 100:+0.0;-0.0;0.0}";

        private void DesteAnalizi(StringBuilder sb, Simulator sim, IEnumerable<CardData> tumKartlar)
        {
            sb.AppendLine("## Deste analizi");
            sb.AppendLine("Her maçta iki taraf da kurallara uygun rastgele desteyle oynadı. Kart etkisi: kart destedeyken ve değilken kazanma oranı farkı (puan).");
            sb.AppendLine("Special için \"var\" = en az 1 kopya; Standard için \"var\" = en az 3 kopya (Standard kartlar neredeyse her destede bulunduğundan).");
            sb.AppendLine("Fark ±aralığın dışındaysa ⚠ ile işaretlidir (%95 güven). Karakter kartları her destede olduğu için burada ölçülmez.");
            sb.AppendLine();
            foreach (SimKarakter kr in sim.Karakterler)
            {
                var benim = ornekler.Where(o => o.Karakter == kr.Sinif).ToList();
                if (benim.Count == 0) continue;
                var havuz = tumKartlar.Where(k => k != null && k.kategori != CardData.KartKategorisi.CharacterCard &&
                    (k.sinifKisitlamasi == kr.Sinif || k.sinifKisitlamasi == CardData.KarakterSinifi.Tumu)).ToList();
                var (genel, n) = Ortalama(benim);
                sb.AppendLine($"### {kr.Ad} ({n} deste, genel kazanma %{genel * 100:0})");
                sb.AppendLine();
                sb.AppendLine("| Kart | Destede var (n) | Yok (n) | Etki | ±%95 | 2 kopya / 4 kopya |");
                sb.AppendLine("|---|---|---|---|---|---|");
                var etkiler = new List<(CardData k, double etki, double pay, string satir)>();
                foreach (CardData k in havuz)
                {
                    var (v, nv) = Ortalama(benim.Where(o => Var(o, k)));
                    var (y, ny) = Ortalama(benim.Where(o => !Var(o, k)));
                    if (nv == 0 || ny == 0) continue;
                    double pay = 1.96 * Math.Sqrt(0.25 / nv + 0.25 / ny);
                    int tam = k.kategori == CardData.KartKategorisi.StandardCard ? 4 : 2;
                    var (t, nt) = Ortalama(benim.Where(o => o.Adet.TryGetValue(k, out int a) && a == tam));
                    string isaret = Math.Abs(v - y) > pay ? " ⚠" : "";
                    etkiler.Add((k, v - y, pay, $"| {k.kartAdi} | %{v * 100:0} ({nv}) | %{y * 100:0} ({ny}) | {Puan(v - y)}{isaret} | {pay * 100:0.0} | %{t * 100:0} ({nt}) |"));
                }
                foreach (var e in etkiler.OrderByDescending(e => e.etki)) sb.AppendLine(e.satir);
                sb.AppendLine();

                // İkili uyum: (ikisi - sadece A) - (sadece B - hiçbiri); 0 = etkiler bağımsız toplanıyor
                var uyum = new List<(string ad, double etki, double pay, int enAz)>();
                for (int i = 0; i < havuz.Count; i++)
                    for (int j = i + 1; j < havuz.Count; j++)
                    {
                        CardData a = havuz[i], b = havuz[j];
                        var (p11, n11) = Ortalama(benim.Where(o => Var(o, a) && Var(o, b)));
                        var (p10, n10) = Ortalama(benim.Where(o => Var(o, a) && !Var(o, b)));
                        var (p01, n01) = Ortalama(benim.Where(o => !Var(o, a) && Var(o, b)));
                        var (p00, n00) = Ortalama(benim.Where(o => !Var(o, a) && !Var(o, b)));
                        int enAz = Math.Min(Math.Min(n11, n10), Math.Min(n01, n00));
                        if (enAz < 30) continue;
                        double etki = (p11 - p10) - (p01 - p00);
                        double pay = 1.96 * Math.Sqrt(0.25 / n11 + 0.25 / n10 + 0.25 / n01 + 0.25 / n00);
                        uyum.Add(($"{a.kartAdi} + {b.kartAdi}", etki, pay, enAz));
                    }
                if (uyum.Count > 0)
                {
                    sb.AppendLine("İkili uyum (birlikte olmaları, ayrı etkilerinin toplamından ne kadar fazla/az kazandırıyor):");
                    sb.AppendLine();
                    sb.AppendLine("| Kart ikilisi | Uyum | ±%95 | En küçük grup |");
                    sb.AppendLine("|---|---|---|---|");
                    var sirali = uyum.OrderByDescending(u => u.etki).ToList();
                    var secilen = sirali.Take(5).Concat(sirali.Skip(Math.Max(5, sirali.Count - 5)));
                    foreach (var u in secilen)
                        sb.AppendLine($"| {u.ad} | {Puan(u.etki)}{(Math.Abs(u.etki) > u.pay ? " ⚠" : "")} | {u.pay * 100:0.0} | {u.enAz} |");
                    sb.AppendLine();
                }
            }
        }

        public string Rapor(Simulator sim, IEnumerable<CardData> tumKartlar)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# Simülasyon raporu ({DateTime.Now:yyyy-MM-dd HH:mm})");
            sb.AppendLine();
            sb.AppendLine($"Eğitim maçı: {sim.Bilgi.egitimMaci}. Değerlendirme maçı: {mac}. Bot: {sim.Bot.AdayPlan} aday plan, {sim.Bot.RakipTahmini} rakip tahmini, sıcaklık {sim.Bot.Sicaklik}.");
            sb.AppendLine();
            foreach (string n in sim.Notlar) sb.AppendLine($"**Deney ayarı:** {n}  ");
            if (sim.Notlar.Count > 0) sb.AppendLine();
            sb.AppendLine("Sonuçlar botların oyunundan çıkıyor; kesin hüküm değil, işaret olarak okunmalı.");
            sb.AppendLine();

            if (sim.Bilgi.egri.Count > 0)
            {
                sb.AppendLine("## Öğrenme eğrisi");
                sb.AppendLine("Eğitilmiş botun kazanma oranı (öğrenmeden). Yükseliyorsa bot öğreniyor.");
                sb.AppendLine();
                sb.AppendLine("| Eğitim maçı | Rastgele bota karşı | Eğitimsiz bota karşı |");
                sb.AppendLine("|---|---|---|");
                foreach (EgriNoktasi n in sim.Bilgi.egri) sb.AppendLine($"| {n.egitimMaci} | {Yuzde(n.rastgeleyeKarsi)} | {Yuzde(n.egitimsizeKarsi)} |");
                sb.AppendLine();
            }

            sb.AppendLine("## Karakter eşleşmeleri");
            sb.AppendLine("Aynı karakterin kendine karşı maçları taraf dengesini gösterir. Güven aralığı %50'yi içeriyorsa fark anlamlı değildir.");
            sb.AppendLine();
            sb.AppendLine("| Eşleşme | Maç | İlk karakter kazanır | %95 aralık | Berabere |");
            sb.AppendLine("|---|---|---|---|---|");
            foreach (var kv in eslesmeler.OrderBy(k => k.Key))
            {
                Eslesme e = kv.Value;
                int karar = e.A + e.B;
                double oran = karar > 0 ? e.A / (double)karar : 0.5;
                var (alt, ust) = Wilson(e.A, karar);
                string isaret = alt > 0.5 || ust < 0.5 ? " ⚠" : "";
                sb.AppendLine($"| {kv.Key} | {e.Mac} | {Yuzde(oran)}{isaret} | {Yuzde(alt)}-{Yuzde(ust)} | {e.Berabere} |");
            }
            sb.AppendLine();

            sb.AppendLine("## Maç akışı");
            int kararli = birinciKazandi + ikinciKazandi;
            sb.AppendLine($"- Ortalama maç süresi: {(mac > 0 ? toplamTur / (double)mac : 0):0.0} tur");
            sb.AppendLine($"- Daralmanın en az bir halka kopardığı maçlar: {Yuzde(mac > 0 ? daralma / (double)mac : 0)}");
            sb.AppendLine($"- Tur sınırına ({sim.TurSiniri}) takılan maçlar: {Yuzde(mac > 0 ? turSiniri / (double)mac : 0)}");
            var (ta, tu) = Wilson(birinciKazandi, kararli);
            sb.AppendLine($"- Doğma tarafı: 1. oyuncu kazanma oranı {Yuzde(kararli > 0 ? birinciKazandi / (double)kararli : 0.5)} (%95: {Yuzde(ta)}-{Yuzde(tu)})");
            sb.AppendLine();

            sb.AppendLine("## Kartlar");
            sb.AppendLine("Maç başına oynanma, oynanış başına rakibe geçen hasar (kalkanın emdiği dahil) ve AP başına hasar.");
            sb.AppendLine("Kendine oynanan kartların (kalkan, buff, hareket) hasarı 0 görünür; onlar için oynanma sıklığına bakın.");
            sb.AppendLine();
            sb.AppendLine("| Kart | Sahip | Maç başına oynanma | Oynanış başına hasar | AP başına hasar |");
            sb.AppendLine("|---|---|---|---|---|");
            foreach (CardData k in tumKartlar)
                if (k != null && !kartlar.ContainsKey(k.kartAdi))
                    kartlar[k.kartAdi] = new KartIstatistigi { Ad = k.kartAdi, Sahip = k.sinifKisitlamasi };
            var destedekiler = new HashSet<string>(sim.Karakterler.SelectMany(c => c.Deste).Where(c => c != null).Select(c => c.kartAdi));
            foreach (KartIstatistigi k in kartlar.Values.OrderBy(k => k.Sahip).ThenByDescending(k => k.Oynanma))
            {
                string sahip = k.Sahip == CardData.KarakterSinifi.Tumu ? "Standard" : Karakterler.Ad(k.Sahip);
                bool pasif = k.Ad.StartsWith(MacKosucu.YetenekPasifAdi);
                string oynanma = pasif ? "-" : $"{k.Oynanma / (double)Math.Max(1, mac):0.00}";
                string basina = pasif ? $"{k.Hasar / (double)Math.Max(1, mac):0.0} / maç" : k.Oynanma > 0 ? $"{k.Hasar / (double)k.Oynanma:0.0}" : "-";
                string apBasina = !pasif && k.ApToplam > 0 ? $"{k.Hasar / (double)k.ApToplam:0.00}" : "-";
                string not = pasif || k.Oynanma > 0 ? "" : destedekiler.Contains(k.Ad) ? " (hiç oynanmadı)" : " (başlangıç destelerinde yok)";
                sb.AppendLine($"| {k.Ad}{not} | {sahip} | {oynanma} | {basina} | {apBasina} |");
            }
            sb.AppendLine();

            if (ornekler.Count > 0) DesteAnalizi(sb, sim, tumKartlar);

            sb.AppendLine("## Öğrenilen kombolar");
            sb.AppendLine("Botun oynadıkça öğrendiği kart ikilileri: A kartı aynı turda B'den önce ya da bir önceki turda oynandığında, B'nin oynandığı turda botun durumu");
            sb.AppendLine("B'nin tek başına ortalamasından ne kadar daha iyi oldu (değer puanı ×100; +10 kabaca bir turda 1-2 can üstünlüğü). En az 40 gözlem.");
            sb.AppendLine();
            foreach (SimKarakter kr in sim.Karakterler)
            {
                var l = sim.Bilgi.kombo.Liste(kr.Sinif, 40);
                if (l.Count == 0) continue;
                sb.AppendLine($"### {kr.Ad}");
                sb.AppendLine();
                sb.AppendLine("| Kombo (önce > sonra) | Değer | Gözlem |");
                sb.AppendLine("|---|---|---|");
                var sirali = l.OrderByDescending(x => x.deger).ToList();
                foreach (var x in sirali.Take(10)) sb.AppendLine($"| {x.ikili} | {x.deger * 100:+0;-0;0} | {x.n} |");
                if (sirali.Count > 13)
                {
                    sb.AppendLine("| … en zayıflar: | | |");
                    foreach (var x in sirali.Skip(sirali.Count - 3)) sb.AppendLine($"| {x.ikili} | {x.deger * 100:+0;-0;0} | {x.n} |");
                }
                sb.AppendLine();
            }

            sb.AppendLine("## Öğrenilen oyun üslubu");
            sb.AppendLine("Her eşleşmede botun kazandıran üslubu (0-1; 0,5 başlangıç). Yaklaşma: 0 kaçar, 1 üstüne gider.");
            sb.AppendLine();
            sb.AppendLine("| Eşleşme | Yaklaşma | Saldırganlık | Hareketlilik | Erken bitirme | İsabet | Güncelleme |");
            sb.AppendLine("|---|---|---|---|---|---|---|");
            foreach (UslupModeli.Giris g in sim.Bilgi.uslup.girisler.OrderBy(g => g.anahtar))
                sb.AppendLine($"| {g.anahtar} | {g.ort[0]:0.00} | {g.ort[1]:0.00} | {g.ort[2]:0.00} | {g.ort[3]:0.00} | {g.ort[4]:0.00} | {g.guncelleme} |");
            sb.AppendLine();

            sb.AppendLine("## Botun öğrendikleri");
            sb.AppendLine("Değer modelinde en etkili özellikler (pozitif = bot bunu iyi sayıyor).");
            sb.AppendLine();
            foreach (DegerModeli.Giris g in sim.Bilgi.deger.girisler.OrderBy(g => g.anahtar))
            {
                var en = Enumerable.Range(1, g.w.Length - 1).OrderByDescending(i => Math.Abs(g.w[i])).Take(4)
                    .Select(i => $"{Ozellikler.Adlar[i]} {g.w[i]:+0.00;-0.00}");
                sb.AppendLine($"- **{g.anahtar}** ({g.macSayisi} maç): {string.Join(", ", en)}");
            }
            return sb.ToString();
        }
    }
}
