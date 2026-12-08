using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Forecasters.Kurallar;

// Forecasters > Kartları Güncelle: Assets/Veri/Kartlar.csv tablosundan kart varlıklarını kurar/günceller,
// Assets/Cards içindeki aynı adlı PNG'yi bağlar ve kart kataloğunu yeniler.
public static class KartIceAktarici
{
    public const string TabloYolu = "Assets/Veri/Kartlar.csv";
    public const string KartKlasoru = "Assets/Veri/Kartlar";
    public const string GorselKlasoru = "Assets/Cards";
    public const string KatalogYolu = "Assets/Veri/KartKatalogu.asset";

    public class Rapor
    {
        public readonly List<string> Hatalar = new List<string>();
        public readonly List<string> Uyarilar = new List<string>();
        public int Yeni, Guncellenen;

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.Append($"Kartlar güncellendi: {Yeni} yeni, {Guncellenen} güncellendi.");
            foreach (string u in Uyarilar) sb.Append("\nUyarı: " + u);
            foreach (string h in Hatalar) sb.Append("\nHata: " + h);
            return sb.ToString();
        }
    }

    [MenuItem("Forecasters/Kartları Güncelle", priority = 1)]
    public static void MenudenGuncelle()
    {
        Rapor rapor = Guncelle();
        if (rapor.Hatalar.Count > 0) Debug.LogError(rapor.ToString());
        else if (rapor.Uyarilar.Count > 0) Debug.LogWarning(rapor.ToString());
        else Debug.Log(rapor.ToString());
        EditorUtility.DisplayDialog("Kartları Güncelle", rapor.ToString(), "Tamam");
    }

    public static Rapor Guncelle()
    {
        var rapor = new Rapor();
        if (!File.Exists(TabloYolu))
        {
            rapor.Hatalar.Add($"{TabloYolu} bulunamadı.");
            return rapor;
        }

        List<KartSatiri> satirlar = KartTablosu.Ayristir(File.ReadAllText(TabloYolu, Encoding.UTF8), rapor.Hatalar);
        KlasorHazirla(KartKlasoru);

        // Projedeki mevcut kartlar (ada göre)
        var mevcut = new Dictionary<string, CardData>();
        foreach (string guid in AssetDatabase.FindAssets("t:CardData"))
        {
            var k = AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(guid));
            if (k == null) continue;
            string anahtar = KartTablosu.Normal(string.IsNullOrEmpty(k.kartAdi) ? k.name : k.kartAdi);
            if (!mevcut.ContainsKey(anahtar)) mevcut[anahtar] = k;
        }

        var katalogKartlari = new List<CardData>();
        foreach (KartSatiri s in satirlar)
        {
            string anahtar = KartTablosu.Normal(s.Ad);
            if (!mevcut.TryGetValue(anahtar, out CardData kart))
            {
                kart = ScriptableObject.CreateInstance<CardData>();
                AssetDatabase.CreateAsset(kart, AssetDatabase.GenerateUniqueAssetPath($"{KartKlasoru}/{DosyaAdi(s.Ad)}.asset"));
                rapor.Yeni++;
            }
            else rapor.Guncellenen++;

            s.Uygula(kart);

            Sprite gorsel = GorselBul(s.GorselAdi);
            if (gorsel != null) kart.kartGorseli = gorsel;
            else if (kart.kartGorseli == null) rapor.Uyarilar.Add($"{s.Ad}: görsel yok ({GorselKlasoru}/{s.GorselAdi}.png), otomatik şablon kullanılacak");

            EditorUtility.SetDirty(kart);
            katalogKartlari.Add(kart);
            mevcut.Remove(anahtar);
        }

        foreach (var kalan in mevcut.Values)
            rapor.Uyarilar.Add($"{kalan.kartAdi} ({AssetDatabase.GetAssetPath(kalan)}) tabloda yok; katalog dışı bırakıldı");

        KartKatalogu katalog = AssetDatabase.LoadAssetAtPath<KartKatalogu>(KatalogYolu);
        if (katalog == null)
        {
            katalog = ScriptableObject.CreateInstance<KartKatalogu>();
            AssetDatabase.CreateAsset(katalog, KatalogYolu);
        }
        katalog.kartlar = katalogKartlari;
        EditorUtility.SetDirty(katalog);

        AssetDatabase.SaveAssets();
        return rapor;
    }

    public static KartKatalogu KataloguYukle() => AssetDatabase.LoadAssetAtPath<KartKatalogu>(KatalogYolu);

    private static Sprite GorselBul(string ad)
    {
        string yol = $"{GorselKlasoru}/{ad}.png";
        if (!File.Exists(yol))
        {
            // Türkçe karakter / büyük-küçük harf farkıyla ara
            string aranan = KartTablosu.Normal(ad);
            yol = null;
            if (Directory.Exists(GorselKlasoru))
                foreach (string dosya in Directory.GetFiles(GorselKlasoru, "*.png"))
                    if (KartTablosu.Normal(Path.GetFileNameWithoutExtension(dosya)) == aranan)
                    {
                        yol = dosya.Replace('\\', '/');
                        break;
                    }
            if (yol == null) return null;
        }

        var importer = AssetImporter.GetAtPath(yol) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(yol).OfType<Sprite>().FirstOrDefault();
    }

    private static string DosyaAdi(string ad)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) ad = ad.Replace(c, '_');
        return ad;
    }

    public static void KlasorHazirla(string yol)
    {
        if (AssetDatabase.IsValidFolder(yol)) return;
        string ust = Path.GetDirectoryName(yol).Replace('\\', '/');
        KlasorHazirla(ust);
        AssetDatabase.CreateFolder(ust, Path.GetFileName(yol));
    }
}
