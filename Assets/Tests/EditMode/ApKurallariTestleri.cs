using NUnit.Framework;
using Forecasters.Kurallar;

public class ApKurallariTestleri
{
    private static OyuncuDurumu YeniOyuncu(int baslangicAp = 5)
    {
        return new OyuncuDurumu(oyuncuNo: 1, maxHp: 15, baslangicAp: baslangicAp, turBasiAp: 3, apTavani: 10);
    }

    [Test]
    public void MacaBesApIleBaslanir()
    {
        Assert.AreEqual(5, YeniOyuncu().Ap);
    }

    [Test]
    public void HamleKuyrugaEklenenceApDuser_SekizdenBesHarcayanUcleKalir()
    {
        var o = YeniOyuncu(8);
        Assert.IsTrue(o.ApHarca(5));
        Assert.AreEqual(3, o.Ap);
    }

    [Test]
    public void ApYetmezseHamleEklenmezVeApDusmez()
    {
        var o = YeniOyuncu(2);
        Assert.IsFalse(o.ApHarca(3));
        Assert.AreEqual(2, o.Ap);
    }

    [Test]
    public void TurBasindaUcApEklenirVeKullanilmayanDevreder()
    {
        var o = YeniOyuncu(5);
        o.ApHarca(4);
        o.TurBasiYenile();
        Assert.AreEqual(4, o.Ap);
    }

    [Test]
    public void ApTavaniOnuGecmez()
    {
        var o = YeniOyuncu(9);
        o.TurBasiYenile();
        Assert.AreEqual(10, o.Ap);
    }

    [Test]
    public void SonrakiTurEkApTurBasindaEklenirVeSifirlanir()
    {
        var o = YeniOyuncu(5);
        o.ApHarca(5);
        o.SonrakiTuraApEkle(1);
        o.TurBasiYenile();
        Assert.AreEqual(4, o.Ap);
        Assert.AreEqual(0, o.SonrakiTurEkAp);
        o.TurBasiYenile();
        Assert.AreEqual(7, o.Ap);
    }

    [Test]
    public void GeriAlinanHamleninApsiAnindaDoner()
    {
        var o = YeniOyuncu(5);
        o.ApHarca(2);
        o.ApIadeEt(2);
        Assert.AreEqual(5, o.Ap);
    }

    [Test]
    public void BaslangicHpOnBes()
    {
        var o = YeniOyuncu();
        Assert.AreEqual(15, o.Hp);
        Assert.AreEqual(15, o.MaxHp);
    }
}
