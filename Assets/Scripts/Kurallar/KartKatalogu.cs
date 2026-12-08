using System.Collections.Generic;
using UnityEngine;

// Oyundaki tüm kartlar. "Forecasters → Kartları Güncelle" menüsü kart tablosundan (CSV) doldurur.
[CreateAssetMenu(fileName = "KartKatalogu", menuName = "Forecasters/Kart Kataloğu")]
public class KartKatalogu : ScriptableObject
{
    public List<CardData> kartlar = new List<CardData>();

    public CardData Bul(string kartAdi)
    {
        foreach (CardData k in kartlar)
            if (k != null && k.kartAdi == kartAdi) return k;
        return null;
    }
}
