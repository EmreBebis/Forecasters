using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Forecasters.Kurallar;

// Kayıtlı desteler: karakter başına birden fazla deste, kopya, silme, seçili deste, JSON
public class KayitliDesteTestleri
{
    private readonly List<CardData> olusturulan = new List<CardData>();

    private CardData Kart(string ad)
    {
        var k = ScriptableObject.CreateInstance<CardData>();
        k.kartAdi = ad;
        olusturulan.Add(k);
        return k;
    }

    [TearDown]
    public void Temizle()
    {
        foreach (var k in olusturulan) Object.DestroyImmediate(k);
        olusturulan.Clear();
    }

    [Test]
    public void KarakterBasinaBirdenFazlaDeste_KopyaSilSecili()
    {
        var c = new DesteKoleksiyonu();
        var b1 = c.Yeni(CardData.KarakterSinifi.Buyucu, "Ateş");
        var b2 = c.Yeni(CardData.KarakterSinifi.Buyucu, "Ateş");
        var n1 = c.Yeni(CardData.KarakterSinifi.KeskinNisanci);
        Assert.AreEqual("Ateş 2", b2.ad);
        Assert.AreEqual(2, c.KarakterDesteleri(CardData.KarakterSinifi.Buyucu).Count);
        Assert.AreNotEqual(b1.id, b2.id);

        b1.AdetAyarla("Alev Dalgası", 1);
        var kopya = c.Kopyala(b1.id);
        Assert.AreEqual("Ateş (kopya)", kopya.ad);
        Assert.AreEqual(1, kopya.Adet("Alev Dalgası"));
        kopya.AdetAyarla("Alev Dalgası", 0);
        Assert.AreEqual(1, b1.Adet("Alev Dalgası")); // kopya bağımsız

        c.SeciliYap(1, b2.id);
        Assert.AreEqual(b2, c.Secili(1, CardData.KarakterSinifi.Buyucu));
        // Seçili deste başka karakterinse o karakterin ilk destesi
        Assert.AreEqual(n1, c.Secili(1, CardData.KarakterSinifi.KeskinNisanci));
        c.Sil(b2.id);
        Assert.AreEqual("", c.secili1);
        Assert.AreEqual(b1, c.Secili(1, CardData.KarakterSinifi.Buyucu));
    }

    [Test]
    public void KartlarAdlaCozulur_BilinmeyenAtlanir()
    {
        var alev = Kart("Alev Dalgası");
        var d = new KayitliDeste();
        d.AdetAyarla("Alev Dalgası", 2);
        d.AdetAyarla("Silinmiş Kart", 1);
        var bulunamayan = new List<string>();
        var cozum = d.Cozumle(ad => ad == "Alev Dalgası" ? alev : null, bulunamayan);
        Assert.AreEqual(1, cozum.Count);
        Assert.AreEqual(2, cozum[0].Value);
        CollectionAssert.AreEqual(new[] { "Silinmiş Kart" }, bulunamayan);
        Assert.AreEqual(2, d.KartListesi(ad => ad == "Alev Dalgası" ? alev : null).Count);
        Assert.AreEqual(3, d.Toplam);
    }

    [Test]
    public void Json_GeriDonusu()
    {
        var c = new DesteKoleksiyonu();
        var d = c.Yeni(CardData.KarakterSinifi.KeskinNisanci, "Uzak");
        d.AdetAyarla("Seken Lazer", 1);
        c.SeciliYap(2, d.id);
        var geri = JsonUtility.FromJson<DesteKoleksiyonu>(JsonUtility.ToJson(c));
        Assert.AreEqual(1, geri.desteler.Count);
        Assert.AreEqual(CardData.KarakterSinifi.KeskinNisanci, geri.desteler[0].karakter);
        Assert.AreEqual(1, geri.desteler[0].Adet("Seken Lazer"));
        Assert.AreEqual(d.id, geri.secili2);
    }
}
