using NUnit.Framework;
using UnityEngine;
using Forecasters.Kurallar;

public class KuyrukTestleri
{
    private Harita harita;
    private OyuncuDurumu oyuncu;
    private OyuncuKuyrugu kuyruk;
    private CardData kart3Ap;

    private static Koordinat K(int x, int z) => new Koordinat(x, z);

    [SetUp]
    public void Kur()
    {
        harita = new Harita(10, 10);
        oyuncu = new OyuncuDurumu(1, 15, 5, 3, 10) { Konum = K(4, 4) };
        kuyruk = new OyuncuKuyrugu(oyuncu);
        kart3Ap = ScriptableObject.CreateInstance<CardData>();
        kart3Ap.kartAdi = "Test Kartı";
        kart3Ap.apBedeli = 3;
    }

    [TearDown]
    public void Temizle()
    {
        Object.DestroyImmediate(kart3Ap);
    }

    [Test]
    public void HareketEklenirVeApDuser()
    {
        Assert.AreEqual(EklemeSonucu.Eklendi, kuyruk.HareketEkle(harita, K(5, 4), 1));
        Assert.AreEqual(4, oyuncu.Ap);
        Assert.AreEqual(1, kuyruk.Sayi);
    }

    [Test]
    public void RotaSonHareketinHedefindenDevamEder()
    {
        kuyruk.HareketEkle(harita, K(5, 4), 1);
        Assert.AreEqual(K(5, 4), kuyruk.SanalKonum);
        Assert.AreEqual(EklemeSonucu.Eklendi, kuyruk.HareketEkle(harita, K(6, 4), 1));
        // Gerçek konumdan bitişik ama sanal konumdan uzak kare reddedilir
        Assert.AreEqual(EklemeSonucu.GecersizAdim, kuyruk.HareketEkle(harita, K(4, 5), 1));
    }

    [Test]
    public void GecersizAdimdaApDusmez()
    {
        harita.KareTipiAyarla(K(5, 4), KareTipi.TamBlok);
        Assert.AreEqual(EklemeSonucu.GecersizAdim, kuyruk.HareketEkle(harita, K(5, 4), 1));
        Assert.AreEqual(5, oyuncu.Ap);
        Assert.AreEqual(0, kuyruk.Sayi);
    }

    [Test]
    public void ApBitinceHareketEklenmez()
    {
        for (int i = 0; i < 5; i++)
        {
            Koordinat hedef = i % 2 == 0 ? K(5, 4) : K(4, 4);
            Assert.AreEqual(EklemeSonucu.Eklendi, kuyruk.HareketEkle(harita, hedef, 1));
        }
        // Son sanal konum (5,4); bitişik (6,4) geçerli bir adım ama AP kalmadı
        Assert.AreEqual(EklemeSonucu.YetersizAp, kuyruk.HareketEkle(harita, K(6, 4), 1));
        Assert.AreEqual(0, oyuncu.Ap);
    }

    [Test]
    public void KartEklenirKartinApsiDuserVeSanalKonumDegismez()
    {
        kuyruk.HareketEkle(harita, K(5, 4), 1);
        Assert.AreEqual(EklemeSonucu.Eklendi, kuyruk.KartEkle(harita, kart3Ap, K(9, 9)));
        Assert.AreEqual(1, oyuncu.Ap);
        Assert.AreEqual(K(5, 4), kuyruk.SanalKonum);
        Assert.AreEqual(HamleTipi.Kart, kuyruk.Hamleler[1].Tip);
        Assert.AreSame(kart3Ap, kuyruk.Hamleler[1].Kart);
    }

    [Test]
    public void KartEngelKaresiniDeHedefleyebilirAmaHaritaDisiniHedefleyemez()
    {
        harita.KareTipiAyarla(K(5, 5), KareTipi.TamBlok);
        Assert.AreEqual(EklemeSonucu.Eklendi, kuyruk.KartEkle(harita, kart3Ap, K(5, 5)));
        Assert.AreEqual(EklemeSonucu.HedefHaritaDisi, kuyruk.KartEkle(harita, kart3Ap, K(10, 0)));
    }

    [Test]
    public void ApYetmezseKartEklenmez()
    {
        kuyruk.HareketEkle(harita, K(5, 4), 1);
        kuyruk.HareketEkle(harita, K(6, 4), 1);
        kuyruk.HareketEkle(harita, K(7, 4), 1);
        Assert.AreEqual(EklemeSonucu.YetersizAp, kuyruk.KartEkle(harita, kart3Ap, K(0, 0)));
        Assert.AreEqual(2, oyuncu.Ap);
    }

    [Test]
    public void GeriAlmaSonHamleyiSilerApyiIadeEderRotayiGeriAlir()
    {
        kuyruk.HareketEkle(harita, K(5, 4), 1);
        kuyruk.HareketEkle(harita, K(6, 4), 1);
        Hamle silinen = kuyruk.SonuncuyuGeriAl();
        Assert.AreEqual(K(6, 4), silinen.Hedef);
        Assert.AreEqual(4, oyuncu.Ap);
        Assert.AreEqual(K(5, 4), kuyruk.SanalKonum);
    }

    [Test]
    public void BosKuyruktaGeriAlmaNullDoner()
    {
        Assert.IsNull(kuyruk.SonuncuyuGeriAl());
        Assert.AreEqual(5, oyuncu.Ap);
    }

    [Test]
    public void KuyrukBoskenSanalKonumGercekKonumdur()
    {
        Assert.AreEqual(K(4, 4), kuyruk.SanalKonum);
    }
}
