using Forecasters.Kurallar;

// Menüden oyun sahnesine taşınan maç seçimleri (sahne değişince kaybolmasın diye statik).
// Boş bırakılan seçimler için oyun sahnesi varsayılanı kullanır.
public static class MacKurulumu
{
    // Oynanacak harita; null = her maçta yeni rastgele harita
    public static HaritaVerisi Harita;

    // Oyun sahnesinde elle kurulmuş haritanın kaydı (geçmişte "Sahne haritası" olarak durur)
    public static HaritaVerisi SahneHaritasi;

    public static void Temizle()
    {
        Harita = null;
    }
}
