using UnityEngine;

// Geri alınan hamlenin karesinde beliren, yükselip küçülerek kaybolan kısa işaret.
public class GeriAlIsareti : MonoBehaviour
{
    public float sure = 0.7f;

    private float baslangic;
    private Vector3 ilkOlcek;
    private Vector3 ilkKonum;

    public static void Goster(Vector3 kareMerkezi, Color renk)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "GeriAlIsareti";
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.position = new Vector3(kareMerkezi.x, 0.12f, kareMerkezi.z);
        go.transform.localScale = new Vector3(0.85f, 0.04f, 0.85f);

        var r = go.GetComponent<MeshRenderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader != null)
        {
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", renk);
            r.material = mat;
        }
        else
        {
            r.material.color = renk;
        }

        go.AddComponent<GeriAlIsareti>();
    }

    void Start()
    {
        baslangic = Time.time;
        ilkOlcek = transform.localScale;
        ilkKonum = transform.position;
    }

    void Update()
    {
        float t = (Time.time - baslangic) / sure;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        float k = 1f - t;
        transform.localScale = new Vector3(ilkOlcek.x * k, ilkOlcek.y, ilkOlcek.z * k);
        transform.position = ilkKonum + Vector3.up * (0.3f * t);
    }

    void OnDestroy()
    {
        var r = GetComponent<MeshRenderer>();
        if (r != null && r.material != null) Destroy(r.material);
    }
}
