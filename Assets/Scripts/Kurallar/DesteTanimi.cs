using System;
using System.Collections.Generic;
using UnityEngine;

// Bir karakterin destesi: hangi karttan kaç tane (GDD 3.3).
// Şimdilik Unity'deki "Deste Düzenleyici" panelinden kurulur; ileride maç öncesi menüden.
[CreateAssetMenu(fileName = "YeniDeste", menuName = "Forecasters/Deste")]
public class DesteTanimi : ScriptableObject
{
    [Serializable]
    public class Girdi
    {
        public CardData kart;
        public int adet = 1;
    }

    public string desteAdi = "Yeni Deste";
    public CardData.KarakterSinifi karakter = CardData.KarakterSinifi.Buyucu;
    public List<Girdi> kartlar = new List<Girdi>();

    public int Adet(CardData kart)
    {
        foreach (Girdi g in kartlar) if (g.kart == kart) return g.adet;
        return 0;
    }

    public void AdetAyarla(CardData kart, int adet)
    {
        Girdi bulunan = kartlar.Find(g => g.kart == kart);
        if (adet <= 0)
        {
            if (bulunan != null) kartlar.Remove(bulunan);
            return;
        }
        if (bulunan == null) kartlar.Add(new Girdi { kart = kart, adet = adet });
        else bulunan.adet = adet;
    }

    // Her kart adedi kadar tekrarlanmış liste (desteyi kurmak için)
    public List<CardData> KartListesi()
    {
        var liste = new List<CardData>();
        foreach (Girdi g in kartlar)
            if (g.kart != null)
                for (int i = 0; i < g.adet; i++) liste.Add(g.kart);
        return liste;
    }

    public int Toplam
    {
        get
        {
            int t = 0;
            foreach (Girdi g in kartlar) if (g.kart != null) t += g.adet;
            return t;
        }
    }
}
