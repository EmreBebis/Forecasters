using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Forecasters.Kurallar;

// Forecasters > Deste Düzenleyici: karakter seçip katalogdan kart ekleyerek deste kurar,
// deste kurallarını (GDD 3.3) denetler ve desteyi sahnedeki Oyuncu 1 / Oyuncu 2'ye atar.
// Geçici araç: ileride maç öncesi menüdeki deste ekranı bunun yerini alacak.
public class DesteDuzenleyici : EditorWindow
{
    public const string DesteKlasoru = "Assets/Veri/Desteler";

    private DesteTanimi deste;
    private Vector2 kaydirma;
    private readonly Dictionary<CardData, Texture2D> onizlemeler = new Dictionary<CardData, Texture2D>();

    [MenuItem("Forecasters/Deste Düzenleyici", priority = 2)]
    public static void Ac()
    {
        var w = GetWindow<DesteDuzenleyici>("Deste Düzenleyici");
        w.minSize = new Vector2(420, 500);
    }

    void OnGUI()
    {
        KartKatalogu katalog = KartIceAktarici.KataloguYukle();

        EditorGUILayout.Space(4);
        using (new EditorGUILayout.HorizontalScope())
        {
            deste = (DesteTanimi)EditorGUILayout.ObjectField("Deste", deste, typeof(DesteTanimi), false);
            if (GUILayout.Button("Yeni Deste", GUILayout.Width(90))) deste = YeniDeste();
        }

        if (katalog == null || katalog.kartlar.Count == 0)
        {
            EditorGUILayout.HelpBox("Kart kataloğu boş. Önce Forecasters > Kartları Güncelle.", MessageType.Warning);
            if (GUILayout.Button("Kartları Güncelle")) KartIceAktarici.MenudenGuncelle();
            return;
        }
        if (deste == null)
        {
            EditorGUILayout.HelpBox("Bir deste seç ya da 'Yeni Deste' ile oluştur.", MessageType.Info);
            AtamalariGoster();
            return;
        }

        EditorGUI.BeginChangeCheck();
        string ad = EditorGUILayout.TextField("Deste Adı", deste.desteAdi);
        var hepsi = Forecasters.Kurallar.Karakterler.Hepsi;
        int secim = EditorGUILayout.Popup("Karakter", System.Math.Max(0, System.Array.IndexOf(hepsi, deste.karakter)),
            System.Array.ConvertAll(hepsi, Forecasters.Kurallar.Karakterler.Ad));
        var karakter = hepsi[secim];
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(deste, "Deste");
            deste.desteAdi = ad;
            if (karakter != deste.karakter)
            {
                deste.karakter = karakter;
                // Başka karakterin kartlarını çıkar
                deste.kartlar.RemoveAll(g => g.kart == null || (g.kart.sinifKisitlamasi != CardData.KarakterSinifi.Tumu && g.kart.sinifKisitlamasi != karakter));
            }
            Kaydet();
        }

        // Kural özeti
        var ozet = DesteKurallari.Varsayilan.Denetle(deste.karakter,
            deste.kartlar.Select(g => new KeyValuePair<CardData, int>(g.kart, g.adet)), katalog.kartlar);
        var kural = DesteKurallari.Varsayilan;
        EditorGUILayout.LabelField($"Character {ozet.Character}/2   Special {ozet.Special}/{kural.SpecialToplam}   " +
                                   $"Standard {ozet.Standard} ({kural.StandardMin}-{kural.StandardMax})   Toplam {ozet.Toplam}", EditorStyles.boldLabel);
        if (ozet.Gecerli) EditorGUILayout.HelpBox("Deste kurallara uygun.", MessageType.Info);
        else EditorGUILayout.HelpBox(string.Join("\n", ozet.Hatalar), MessageType.Error);

        kaydirma = EditorGUILayout.BeginScrollView(kaydirma);
        KategoriCiz(katalog, CardData.KartKategorisi.CharacterCard, "Character Kartları", 1);
        KategoriCiz(katalog, CardData.KartKategorisi.SpecialCard, "Special Kartlar", kural.SpecialAyniKartMax);
        KategoriCiz(katalog, CardData.KartKategorisi.StandardCard, "Standard Kartlar", kural.StandardAyniKartMax);
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(6);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Oyuncu 1'e ata", GUILayout.Height(28))) Ata(1, deste);
            if (GUILayout.Button("Oyuncu 2'ye ata", GUILayout.Height(28))) Ata(2, deste);
        }
        AtamalariGoster();
    }

    private void KategoriCiz(KartKatalogu katalog, CardData.KartKategorisi kategori, string baslik, int ayniKartMax)
    {
        var kartlar = katalog.kartlar.Where(k => k != null && k.kategori == kategori &&
            (k.sinifKisitlamasi == CardData.KarakterSinifi.Tumu || k.sinifKisitlamasi == deste.karakter)).ToList();
        if (kartlar.Count == 0) return;

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField(baslik, EditorStyles.boldLabel);
        foreach (CardData kart in kartlar)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                Texture2D onizleme = Onizleme(kart);
                GUILayout.Label(onizleme != null ? onizleme : Texture2D.grayTexture, GUILayout.Width(36), GUILayout.Height(48));
                using (new EditorGUILayout.VerticalScope())
                {
                    EditorGUILayout.LabelField(kart.kartAdi, EditorStyles.boldLabel);
                    EditorGUILayout.LabelField($"{kart.apBedeli} AP  •  {kart.hasarEtkiYazisi}", EditorStyles.miniLabel);
                }
                int adet = deste.Adet(kart);
                GUI.enabled = adet > 0;
                if (GUILayout.Button("−", GUILayout.Width(26), GUILayout.Height(26))) AdetDegistir(kart, adet - 1);
                GUI.enabled = true;
                GUILayout.Label(adet.ToString(), EditorStyles.boldLabel, GUILayout.Width(18));
                GUI.enabled = adet < ayniKartMax;
                if (GUILayout.Button("+", GUILayout.Width(26), GUILayout.Height(26))) AdetDegistir(kart, adet + 1);
                GUI.enabled = true;
            }
        }
    }

    private void AdetDegistir(CardData kart, int adet)
    {
        Undo.RecordObject(deste, "Deste kartı");
        deste.AdetAyarla(kart, adet);
        Kaydet();
    }

    private void Kaydet()
    {
        EditorUtility.SetDirty(deste);
        AssetDatabase.SaveAssetIfDirty(deste);
    }

    private Texture2D Onizleme(CardData kart)
    {
        if (kart.kartGorseli == null) return null;
        if (!onizlemeler.TryGetValue(kart, out Texture2D t) || t == null)
        {
            t = AssetPreview.GetAssetPreview(kart.kartGorseli);
            if (t != null) onizlemeler[kart] = t;
            else Repaint();
        }
        return t;
    }

    private static DesteTanimi YeniDeste()
    {
        KartIceAktarici.KlasorHazirla(DesteKlasoru);
        var yeni = CreateInstance<DesteTanimi>();
        AssetDatabase.CreateAsset(yeni, AssetDatabase.GenerateUniqueAssetPath($"{DesteKlasoru}/Yeni Deste.asset"));
        AssetDatabase.SaveAssets();
        return yeni;
    }

    private static DeckManager SahnedekiDeckManager() => Object.FindAnyObjectByType<DeckManager>();

    public static void Ata(int oyuncuNo, DesteTanimi d)
    {
        DeckManager dm = SahnedekiDeckManager();
        if (dm == null)
        {
            Debug.LogWarning("Açık sahnede DeckManager yok.");
            return;
        }
        Undo.RecordObject(dm, "Deste ata");
        if (oyuncuNo == 1) dm.oyuncu1Destesi = d;
        else dm.oyuncu2Destesi = d;
        EditorUtility.SetDirty(dm);
        if (!Application.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(dm.gameObject.scene);
            EditorSceneManager.SaveScene(dm.gameObject.scene);
        }
    }

    private static void AtamalariGoster()
    {
        DeckManager dm = SahnedekiDeckManager();
        if (dm == null) return;
        EditorGUILayout.LabelField("Oyuncu 1: " + (dm.oyuncu1Destesi != null ? dm.oyuncu1Destesi.desteAdi : "—"));
        EditorGUILayout.LabelField("Oyuncu 2: " + (dm.oyuncu2Destesi != null ? dm.oyuncu2Destesi.desteAdi : "—"));
    }
}
