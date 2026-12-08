using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Forecasters.Kurallar;

public class DesteTestleri
{
    private static List<string> Kartlar(int adet) => Enumerable.Range(1, adet).Select(i => "K" + i).ToList();

    [Test]
    public void BaslangictaBesKartCekilir()
    {
        var deste = new Deste<string>(Kartlar(15), 1);
        Assert.AreEqual(5, deste.EliDoldur());
        Assert.AreEqual(5, deste.El.Count);
        Assert.AreEqual(10, deste.CekilecekSayisi);
    }

    [Test]
    public void KaristirmaKartKaybetmez()
    {
        var kartlar = Kartlar(15);
        var deste = new Deste<string>(kartlar, 42);
        deste.Cek(15);
        CollectionAssert.AreEquivalent(kartlar, deste.El);
        Assert.AreEqual(0, deste.CekilecekSayisi);
    }

    [Test]
    public void FarkliTohumFarkliSiraVerir()
    {
        var a = new Deste<string>(Kartlar(15), 1);
        var b = new Deste<string>(Kartlar(15), 2);
        a.Cek(15);
        b.Cek(15);
        CollectionAssert.AreNotEqual(a.El, b.El);
    }

    [Test]
    public void OynananKartElden_BekleyeneGecer()
    {
        var deste = new Deste<string>(Kartlar(15), 1);
        deste.EliDoldur();
        string kart = deste.El[0];
        Assert.IsTrue(deste.Oyna(kart));
        Assert.AreEqual(4, deste.El.Count);
        CollectionAssert.Contains(deste.Bekleyen, kart);
    }

    [Test]
    public void EldeOlmayanKartOynanamaz()
    {
        var deste = new Deste<string>(Kartlar(15), 1);
        deste.EliDoldur();
        Assert.IsFalse(deste.Oyna("YOK"));
        Assert.AreEqual(0, deste.Bekleyen.Count);
    }

    [Test]
    public void GeriAlinanKartEleDoner()
    {
        var deste = new Deste<string>(Kartlar(15), 1);
        deste.EliDoldur();
        string kart = deste.El[2];
        deste.Oyna(kart);
        Assert.IsTrue(deste.GeriAl(kart));
        Assert.AreEqual(5, deste.El.Count);
        Assert.AreEqual(0, deste.Bekleyen.Count);
        Assert.IsFalse(deste.GeriAl(kart));
    }

    [Test]
    public void AksiyonSonuBekleyenlerIskartayaGider_ElBeseTamamlanir()
    {
        var deste = new Deste<string>(Kartlar(15), 1);
        deste.EliDoldur();
        deste.Oyna(deste.El[0]);
        deste.Oyna(deste.El[0]);
        deste.BekleyenleriIskartayaAt();
        Assert.AreEqual(2, deste.Iskarta.Count);
        Assert.AreEqual(0, deste.Bekleyen.Count);
        Assert.AreEqual(2, deste.EliDoldur());
        Assert.AreEqual(5, deste.El.Count);
        Assert.AreEqual(8, deste.CekilecekSayisi);
    }

    [Test]
    public void DesteBitinceIskartaKaristirilipKullanilir()
    {
        var deste = new Deste<string>(Kartlar(6), 3);
        deste.EliDoldur();                 // 5 elde, 1 destede
        var oynanan = deste.El.Take(3).ToList();
        foreach (var k in oynanan) deste.Oyna(k);
        deste.BekleyenleriIskartayaAt();   // 3 ıskartada
        Assert.AreEqual(3, deste.EliDoldur()); // 1 desteden + 2 ıskartadan
        Assert.AreEqual(5, deste.El.Count);
        Assert.AreEqual(1, deste.CekilecekSayisi);
        Assert.AreEqual(0, deste.Iskarta.Count);
    }

    [Test]
    public void DesteVeIskartaBossaEksikCeker()
    {
        var deste = new Deste<string>(Kartlar(3), 1);
        Assert.AreEqual(3, deste.EliDoldur());
        Assert.AreEqual(3, deste.El.Count);
        Assert.AreEqual(0, deste.EliDoldur());
    }
}
