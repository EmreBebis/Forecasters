using System.Collections.Generic;
using UnityEngine;

// Hazırlıkta bir oyuncunun planladığı rotayı döngüde oynatan hayalet (hologram).
public class GhostController : MonoBehaviour
{
    public float hareketHizi = 5f;
    public float beklemeSuresi = 1.5f; // Rotanın sonunda başa sarmadan önce bekleme

    private Vector3 baslangicNoktasi;
    private readonly List<Vector3> rota = new List<Vector3>();
    private int mevcutHedef;
    private float beklemeBitis = -1f;
    private MeshRenderer mr;

    void Awake()
    {
        mr = GetComponent<MeshRenderer>();
    }

    // Rota her değiştiğinde baştan kurulur (ekleme, geri alma, piyon değişimi)
    public void RotayiKur(Vector3 baslangic, IList<Vector3> noktalar)
    {
        baslangicNoktasi = baslangic;
        rota.Clear();
        rota.AddRange(noktalar);
        BastanBasla();
    }

    void Update()
    {
        if (rota.Count == 0) return;

        if (beklemeBitis >= 0f)
        {
            if (Time.time < beklemeBitis) return;
            BastanBasla();
            return;
        }

        Vector3 hedef = rota[mevcutHedef];
        transform.position = Vector3.MoveTowards(transform.position, hedef, hareketHizi * Time.deltaTime);

        if (Vector3.Distance(transform.position, hedef) < 0.01f)
        {
            mevcutHedef++;
            if (mevcutHedef >= rota.Count)
            {
                // Rotanın sonunda kısa süre görünmez bekle, sonra başa dön
                beklemeBitis = Time.time + beklemeSuresi;
                if (mr != null) mr.enabled = false;
            }
        }
    }

    private void BastanBasla()
    {
        beklemeBitis = -1f;
        mevcutHedef = 0;
        transform.position = baslangicNoktasi;
        if (mr != null) mr.enabled = true;
    }
}
