using Forecasters.Kurallar;

// Menüden oyun sahnesine taşınan maç seçimleri (sahne değişince kaybolmasın diye statik).
// Boş bırakılan seçimler için oyun sahnesi varsayılanı kullanır.
public static class MacKurulumu
{
    public const string MenuSahnesi = "AnaMenu";
    public const string OyunSahnesi = "SampleScene";

    // Oynanacak harita; null = her maçta yeni rastgele harita
    public static HaritaVerisi Harita;

    // Oyun sahnesinde elle kurulmuş haritanın kaydı (geçmişte "Sahne haritası" olarak durur)
    public static HaritaVerisi SahneHaritasi;

    // Oyuncuların menüden seçtiği desteler; null = oyun sahnesindeki DeckManager destesi
    public static KayitliDeste Deste1, Deste2;

    public static KayitliDeste Deste(int oyuncuNo) => oyuncuNo == 1 ? Deste1 : Deste2;

    public static string KarakterAdi(CardData.KarakterSinifi k) =>
        k == CardData.KarakterSinifi.Buyucu ? "Büyücü" : k == CardData.KarakterSinifi.KeskinNisanci ? "Keskin Nişancı" : "";

    public static void Temizle()
    {
        Harita = null;
        Deste1 = Deste2 = null;
    }

    // Editörde alan yeniden yüklemesi kapalıysa statikler önceki Play'den kalmasın
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void PlayBasinda()
    {
        Temizle();
        SahneHaritasi = null;
    }
}
