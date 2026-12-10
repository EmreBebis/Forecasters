using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Forecasters.Kurallar;
using UnityEditor;
using UnityEngine;

namespace Forecasters.Simulasyon
{
    // Forecasters > Simülasyon: öğrenen botları eğitir, denge raporu yazar. Editörü kilitlemeden
    // her karede birkaç maç oynatır. Öğrenilenler ve raporlar proje kökündeki SimulasyonVerisi klasörüne yazılır.
    public class SimulasyonPenceresi : EditorWindow
    {
        public const string Klasor = "SimulasyonVerisi";
        private static string ModelYolu => Path.Combine(Klasor, "ogrenilen.json");

        private enum Is { Yok, Egitim, Degerlendirme }

        private int egitimMaci = 3000;
        private int egriAraligi = 500;
        private int egriMaci = 60;
        private int degerlendirmeMaci = 100;
        private int adayPlan = 16;
        private int rakipTahmini = 6;
        private float sicaklik = 0.04f;
        private bool rastgeleDeste = true;
        // Deney ayarları: oyundan çıkarılmış sayılan kartlar (virgülle) ve Muhafız Tehdit pasifi
        private string haricKartlar = "";
        private bool tehditKapali;

        private Simulator sim;
        private Is calisan = Is.Yok;
        private int hedef, yapilan;
        private Degerlendirme degerlendirme;
        private List<(SimKarakter a, SimKarakter b)> eslesmeSirasi;
        private System.Random rng;
        private DateTime baslangic;
        private string durum = "";
        private Vector2 kaydirma;
        private bool sessiz;
        private bool sonraDegerlendir;

        [MenuItem("Forecasters/Simülasyon")]
        public static void Ac() => GetWindow<SimulasyonPenceresi>("Simülasyon");

        private Simulator Sim()
        {
            if (sim != null) return sim;
            sim = new Simulator { Ayar = AssetDatabase.LoadAssetAtPath<OyunAyarlari>("Assets/Ayarlar/OyunAyarlari.asset") };
            if (sim.Ayar == null) sim.Ayar = CreateInstance<OyunAyarlari>();
            var haric = new HashSet<string>(haricKartlar.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0));
            if (tehditKapali)
            {
                // Asıl ayar dosyasına dokunmadan kopyası değiştirilir
                sim.Ayar = Instantiate(sim.Ayar);
                sim.Ayar.hideFlags = HideFlags.HideAndDontSave;
                sim.Ayar.etki.tehditHasari = 0;
                sim.Notlar.Add("Muhafız Tehdit Alanı pasifi KAPALI");
            }
            if (haric.Count > 0) sim.Notlar.Add("Oyundan çıkarılan kartlar: " + string.Join(", ", haric));
            foreach (string yol in AssetDatabase.FindAssets("t:DesteTanimi", new[] { "Assets/Veri/Desteler" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var d = AssetDatabase.LoadAssetAtPath<DesteTanimi>(yol);
                // Her karakterin hazır başlangıç destesi ("<Karakter> Destesi")
                if (d == null || d.karakter == CardData.KarakterSinifi.Tumu || d.desteAdi != Karakterler.Ad(d.karakter) + " Destesi") continue;
                sim.Karakterler.Add(new SimKarakter { Sinif = d.karakter, Deste = d.KartListesi().Where(c => c != null && !haric.Contains(c.kartAdi)).ToList() });
            }
            sim.Yukle(File.Exists(ModelYolu) ? File.ReadAllText(ModelYolu) : null);
            KartKatalogu katalog = AssetDatabase.LoadAssetAtPath<KartKatalogu>("Assets/Veri/KartKatalogu.asset");
            sim.Katalog = rastgeleDeste && katalog != null ? katalog.kartlar.Where(c => c != null && !haric.Contains(c.kartAdi)).ToList() : null;
            return sim;
        }

        private void OnGUI()
        {
            Simulator s = Sim();
            EditorGUILayout.LabelField("Karakterler", string.Join(", ", s.Karakterler.Select(k => k.Ad)));
            EditorGUILayout.LabelField("Şimdiye kadar eğitim maçı", s.Bilgi.egitimMaci.ToString());
            EditorGUILayout.Space();

            using (new EditorGUI.DisabledScope(calisan != Is.Yok))
            {
                EditorGUILayout.LabelField("Bot", EditorStyles.boldLabel);
                adayPlan = EditorGUILayout.IntSlider("Aday plan", adayPlan, 4, 64);
                rakipTahmini = EditorGUILayout.IntSlider("Rakip tahmini", rakipTahmini, 1, 20);
                sicaklik = EditorGUILayout.Slider("Rastgelelik (sıcaklık)", sicaklik, 0f, 0.3f);
                bool rd = EditorGUILayout.Toggle(new GUIContent("Rastgele desteler", "Her maçta kurala uygun rastgele deste: bütün kartlar ve kombinasyonlar denenir. Kapalıysa hazır desteler."), rastgeleDeste);
                if (rd != rastgeleDeste) { rastgeleDeste = rd; sim = null; }
                string hk = EditorGUILayout.TextField(new GUIContent("Oyundan çıkar", "Virgülle kart adları: hiçbir desteye girmez"), haricKartlar);
                if (hk != haricKartlar) { haricKartlar = hk; sim = null; }
                bool tk = EditorGUILayout.Toggle(new GUIContent("Muhafız pasifi kapalı", "Tehdit Alanı bu simülasyonda işlemez (asıl ayarlar değişmez)"), tehditKapali);
                if (tk != tehditKapali) { tehditKapali = tk; sim = null; }

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Eğitim (self-play)", EditorStyles.boldLabel);
                egitimMaci = EditorGUILayout.IntField("Maç sayısı", egitimMaci);
                egriAraligi = EditorGUILayout.IntField("Öğrenme ölçümü her", egriAraligi);
                egriMaci = EditorGUILayout.IntField("Ölçüm maçı", egriMaci);
                if (GUILayout.Button("Eğit")) EgitimBaslat();

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Denge raporu", EditorStyles.boldLabel);
                degerlendirmeMaci = EditorGUILayout.IntField("Eşleşme başına maç", degerlendirmeMaci);
                if (GUILayout.Button("Değerlendir ve rapor yaz")) DegerlendirmeBaslat();

                EditorGUILayout.Space();
                if (GUILayout.Button("Öğrenileni sıfırla") &&
                    EditorUtility.DisplayDialog("Simülasyon", "Botların öğrendiği her şey silinsin mi?", "Sil", "Vazgeç"))
                {
                    s.Bilgi = new OgrenilmisBilgi();
                    Kaydet();
                }
            }

            if (calisan != Is.Yok)
            {
                EditorGUILayout.Space();
                Rect r = EditorGUILayout.GetControlRect(false, 20);
                EditorGUI.ProgressBar(r, hedef > 0 ? yapilan / (float)hedef : 0, $"{(calisan == Is.Egitim ? "Eğitim" : "Değerlendirme")} {yapilan}/{hedef}");
                if (GUILayout.Button("Durdur")) Bitir(true);
            }

            EditorGUILayout.Space();
            kaydirma = EditorGUILayout.BeginScrollView(kaydirma);
            EditorGUILayout.HelpBox(durum.Length > 0 ? durum : "Eğit ile botlar kendine karşı oynayarak öğrenir; rapor dengeyi ölçer.", MessageType.None);
            EditorGUILayout.EndScrollView();
        }

        private void BotuAyarla()
        {
            Simulator s = Sim();
            s.Bot.AdayPlan = adayPlan;
            s.Bot.RakipTahmini = rakipTahmini;
            s.Bot.Sicaklik = sicaklik;
        }

        public void EgitimBaslat()
        {
            BotuAyarla();
            calisan = Is.Egitim;
            hedef = Mathf.Max(1, egitimMaci);
            yapilan = 0;
            baslangic = DateTime.Now;
            durum = "Eğitim başladı...";
            EditorApplication.update -= Guncelle;
            EditorApplication.update += Guncelle;
        }

        public void DegerlendirmeBaslat()
        {
            BotuAyarla();
            Simulator s = Sim();
            degerlendirme = new Degerlendirme();
            eslesmeSirasi = new List<(SimKarakter, SimKarakter)>();
            for (int n = 0; n < degerlendirmeMaci; n++)
                foreach (SimKarakter a in s.Karakterler)
                    foreach (SimKarakter b in s.Karakterler)
                        eslesmeSirasi.Add((a, b)); // her sıralı çift: iki taraf da denenir
            rng = new System.Random(12345);
            calisan = Is.Degerlendirme;
            hedef = eslesmeSirasi.Count;
            yapilan = 0;
            baslangic = DateTime.Now;
            durum = "Değerlendirme başladı...";
            EditorApplication.update -= Guncelle;
            EditorApplication.update += Guncelle;
        }

        // Her karede ~60 ms maç oynatır
        private void Guncelle()
        {
            Simulator s = Sim();
            var sure = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                while (calisan != Is.Yok && yapilan < hedef && sure.ElapsedMilliseconds < 60)
                {
                    if (calisan == Is.Egitim)
                    {
                        s.EgitimMaci();
                        yapilan++;
                        if (egriAraligi > 0 && (yapilan % egriAraligi == 0 || yapilan == hedef))
                        {
                            EgriNoktasi n = s.EgriOlc(egriMaci);
                            durum = $"{s.Bilgi.egitimMaci} maç: rastgeleye karşı %{n.rastgeleyeKarsi * 100:0}, eğitimsize karşı %{n.egitimsizeKarsi * 100:0}";
                            Kaydet();
                            break;
                        }
                    }
                    else
                    {
                        var (a, b) = eslesmeSirasi[yapilan];
                        Dictionary<CardData, int> da = s.RastgeleDeste(a, rng), db = s.RastgeleDeste(b, rng);
                        degerlendirme.Ekle(a, b, s.DegerlendirmeMaci(a, b, rng.Next(), da, db), da, db);
                        yapilan++;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                durum = "Hata: " + e.Message;
                Bitir(false);
                return;
            }
            if (yapilan >= hedef) Bitir(false);
            Repaint();
        }

        private void Bitir(bool durduruldu)
        {
            EditorApplication.update -= Guncelle;
            double dk = (DateTime.Now - baslangic).TotalMinutes;
            if (calisan == Is.Egitim)
            {
                Kaydet();
                durum = $"Eğitim {(durduruldu ? "durduruldu" : "bitti")}: {yapilan} maç, {dk:0.0} dk. Toplam {Sim().Bilgi.egitimMaci} eğitim maçı.\n" + durum;
            }
            else if (calisan == Is.Degerlendirme && yapilan > 0)
            {
                string yol = RaporYaz();
                durum = $"Rapor yazıldı ({yapilan} maç, {dk:0.0} dk): {yol}";
                if (!sessiz) EditorUtility.RevealInFinder(yol);
            }
            bool egitimdi = calisan == Is.Egitim;
            calisan = Is.Yok;
            if (egitimdi && !durduruldu && sonraDegerlendir)
            {
                sonraDegerlendir = false;
                DegerlendirmeBaslat();
                return;
            }
            File.WriteAllText(Path.Combine(Klasor, "durum.txt"), durum);
            Repaint();
        }

        private void Kaydet()
        {
            Directory.CreateDirectory(Klasor);
            File.WriteAllText(ModelYolu, Sim().Kaydet());
        }

        private string RaporYaz()
        {
            Directory.CreateDirectory(Klasor);
            var katalog = AssetDatabase.FindAssets("t:KartKatalogu").Select(g => AssetDatabase.LoadAssetAtPath<KartKatalogu>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault();
            string metin = degerlendirme.Rapor(Sim(), katalog != null ? katalog.kartlar : new List<CardData>());
            string yol = Path.Combine(Klasor, $"Rapor_{DateTime.Now:yyyyMMdd_HHmm}.md");
            File.WriteAllText(yol, metin);
            File.WriteAllText(Path.Combine(Klasor, "SonRapor.md"), metin);
            return yol;
        }

        // Betik için: pencere açmadan arka planda eğitim (ilerleme ogrenilen.json dosyasına yazılır), ardından istenirse rapor
        public static void ArkaPlanda(int egitim, int egriAraligi, int egriMaci, int degerlendirme, string haric = "", bool tehditKapali = false)
        {
            var p = CreateInstance<SimulasyonPenceresi>();
            p.haricKartlar = haric;
            p.tehditKapali = tehditKapali;
            p.hideFlags = HideFlags.HideAndDontSave;
            p.sessiz = true;
            p.egitimMaci = egitim;
            p.egriAraligi = egriAraligi;
            p.egriMaci = egriMaci;
            p.degerlendirmeMaci = degerlendirme;
            p.sonraDegerlendir = degerlendirme > 0;
            if (egitim > 0) p.EgitimBaslat();
            else p.DegerlendirmeBaslat();
        }

        // Komut satırı / betik için: pencere açmadan eğitim ve rapor (senkron)
        public static string Calistir(int egitim, int egriAraligi, int egriMaci, int degerlendirme, int adayPlan = 16, int rakipTahmini = 6)
        {
            var p = CreateInstance<SimulasyonPenceresi>();
            p.sessiz = true;
            p.adayPlan = adayPlan;
            p.rakipTahmini = rakipTahmini;
            p.egitimMaci = egitim;
            p.egriAraligi = egriAraligi;
            p.egriMaci = egriMaci;
            p.degerlendirmeMaci = degerlendirme;
            string sonuc = "";
            if (egitim > 0)
            {
                p.EgitimBaslat();
                EditorApplication.update -= p.Guncelle;
                while (p.calisan != Is.Yok) p.Guncelle();
                sonuc += p.durum + "\n";
            }
            if (degerlendirme > 0)
            {
                p.DegerlendirmeBaslat();
                EditorApplication.update -= p.Guncelle;
                while (p.calisan != Is.Yok) p.Guncelle();
                sonuc += p.durum;
            }
            DestroyImmediate(p);
            return sonuc;
        }
    }
}
