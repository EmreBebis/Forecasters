using System;
using System.Collections.Generic;

namespace Forecasters.Kurallar
{
    // Bir oyuncunun kartları: çekilecekler, el, kuyruğa konmuş (bekleyen) kartlar ve ıskarta.
    // Deste biterse ıskarta karıştırılıp yeni deste olur.
    public class Deste<T> where T : class
    {
        public const int VarsayilanElBoyutu = 5;

        private readonly List<T> cekilecek;
        private readonly List<T> el = new List<T>();
        private readonly List<T> bekleyen = new List<T>();
        private readonly List<T> iskarta = new List<T>();
        private readonly Random rastgele;

        public IReadOnlyList<T> El => el;
        public IReadOnlyList<T> Bekleyen => bekleyen;
        public IReadOnlyList<T> Iskarta => iskarta;
        public int CekilecekSayisi => cekilecek.Count;

        public Deste(IEnumerable<T> kartlar, int tohum)
        {
            cekilecek = new List<T>(kartlar);
            rastgele = new Random(tohum);
            Karistir(cekilecek);
        }

        // En fazla 'miktar' kart çeker, çekilen sayıyı döndürür
        public int Cek(int miktar)
        {
            int cekilen = 0;
            for (int i = 0; i < miktar; i++)
            {
                if (cekilecek.Count == 0)
                {
                    if (iskarta.Count == 0) break;
                    cekilecek.AddRange(iskarta);
                    iskarta.Clear();
                    Karistir(cekilecek);
                }

                int son = cekilecek.Count - 1;
                el.Add(cekilecek[son]);
                cekilecek.RemoveAt(son);
                cekilen++;
            }
            return cekilen;
        }

        // Eli verilen boyuta tamamlar
        public int EliDoldur(int elBoyutu = VarsayilanElBoyutu)
        {
            return Cek(Math.Max(0, elBoyutu - el.Count));
        }

        // Kart elden çıkıp kuyrukta bekler
        public bool Oyna(T kart)
        {
            if (!el.Remove(kart)) return false;
            bekleyen.Add(kart);
            return true;
        }

        // Kuyruktan geri alınan kart ele döner
        public bool GeriAl(T kart)
        {
            int i = bekleyen.LastIndexOf(kart);
            if (i < 0) return false;
            bekleyen.RemoveAt(i);
            el.Add(kart);
            return true;
        }

        // Aksiyon bitince oynanan kartlar ıskartaya gider
        public void BekleyenleriIskartayaAt()
        {
            iskarta.AddRange(bekleyen);
            bekleyen.Clear();
        }

        private void Karistir(List<T> liste)
        {
            for (int i = liste.Count - 1; i > 0; i--)
            {
                int j = rastgele.Next(i + 1);
                T gecici = liste[i];
                liste[i] = liste[j];
                liste[j] = gecici;
            }
        }
    }
}
