using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class GhostController : MonoBehaviour
{
    public float hareketHizi = 5f;
    public float beklemeSuresi = 1.5f; // Başa sarmadan önce ne kadar bekleyecek
    
    public Vector3 baslangicNoktasi;
    public List<Vector3> rotalar = new List<Vector3>();
    
    private int mevcutHedef = 0;
    private bool bekliyorMu = false; // Bekleme sürecinde hareketi kilitler

    void Update()
    {
        // Rota boşsa veya hayalet bekleme (nefes alma) modundaysa yürütme
        if (rotalar.Count == 0 || bekliyorMu) return;

        Vector3 hedef = rotalar[mevcutHedef];
        
        transform.position = Vector3.MoveTowards(transform.position, hedef, hareketHizi * Time.deltaTime);

        // Hedefe ulaştıysa
        if (Vector3.Distance(transform.position, hedef) < 0.01f)
        {
            mevcutHedef++;
            
            // Eğer çizilen rotanın sonuna geldiyse, anında ışınlanmak yerine bekle
            if (mevcutHedef >= rotalar.Count)
            {
                StartCoroutine(BasaSarmaGecikmesi());
            }
        }
    }

    IEnumerator BasaSarmaGecikmesi()
    {
        bekliyorMu = true; // Yürümeyi durdur

        // Estetik detay: Beklerken hayaleti görünmez yap (daha şık bir hissiyat verir)
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;

        // Belirlenen süre kadar (örn: 1.5 saniye) durakla
        yield return new WaitForSeconds(beklemeSuresi);

        // Tekrar görünür yap, başa ışınla ve rotayı sıfırdan başlat
        if (mr != null) mr.enabled = true;
        transform.position = baslangicNoktasi;
        mevcutHedef = 0;
        
        bekliyorMu = false; // Kilidi aç
    }

    public void RotayaEkle(Vector3 yeniHedef)
    {
        rotalar.Add(yeniHedef);
    }
}