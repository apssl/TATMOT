using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class OndaEmpuje : MonoBehaviour
{
    private const string TagEnemigo = "Enemigo";
    private static Sprite spriteAnillo;

    private Transform seguir;
    private float radioMax, duracion, fuerza;
    private float empujeJefe = 30f;
    private Color color;
    private float t;
    private SpriteRenderer sr;
    private Vector2 centro;
    private GameObject[] enemigos;
    private JefeBase[] jefes;
    private readonly HashSet<Object> empujados = new HashSet<Object>();

    // ---- Distorsión de pantalla (necesita el Full Screen Pass Renderer Feature con el shader DistorsionOnda) ----
    public static float IntensidadDistorsion = 0.05f;   // cuánto deforma la imagen
    public static float GrosorDistorsion = 1.1f;        // grosor del anillo, en unidades del mundo
    private const float AlfaAnillo = 0.25f;             // anillo visible de apoyo; ponlo a 0 para dejar solo la distorsión

    private static readonly int IdOndaA = Shader.PropertyToID("_OndaA");
    private static readonly int IdOndaB = Shader.PropertyToID("_OndaB");
    private Camera cam;

    public static OndaEmpuje Lanzar(Transform origen, float radio, float duracion, float fuerza, Color color)
    {
        GameObject go = new GameObject("OndaEmpuje");
        go.transform.position = origen.position;

        OndaEmpuje o = go.AddComponent<OndaEmpuje>();
        o.seguir = origen;
        o.radioMax = radio;
        o.duracion = Mathf.Max(0.05f, duracion);
        o.fuerza = fuerza;
        o.color = color;

        o.sr = go.AddComponent<SpriteRenderer>();
        o.sr.sprite = Anillo();
        o.sr.sortingOrder = 100;   // sobre los enemigos, bajo el humo (500+)
        o.cam = Camera.main;

        o.enemigos = GameObject.FindGameObjectsWithTag(TagEnemigo);
        o.jefes = FindObjectsByType<JefeBase>(FindObjectsSortMode.None);
        return o;
    }

    private void Update()
    {
        t += Time.deltaTime;
        float u = Mathf.Clamp01(t / duracion);
        float radio = radioMax * (1f - (1f - u) * (1f - u));   // arranca rápida y frena

        if (seguir != null) transform.position = seguir.position;
        centro = transform.position;

        transform.localScale = Vector3.one * (radio * 2f);
        Color c = color; c.a = (1f - u) * AlfaAnillo;
        sr.color = c;

        ActualizarDistorsion(radio, u);
        Empujar(radio);

        if (u >= 1f) Destroy(gameObject);
    }

    private void ActualizarDistorsion(float radio, float u)
    {
        if (cam == null) return;

        float alto = cam.orthographicSize * 2f;                  // alto visible en unidades del mundo
        Vector3 vp = cam.WorldToViewportPoint(transform.position);
        float intensidad = IntensidadDistorsion * Mathf.Pow(1f - u, 1.2f);

        Shader.SetGlobalVector(IdOndaA, new Vector4(vp.x, vp.y, radio / alto, GrosorDistorsion / alto));
        Shader.SetGlobalVector(IdOndaB, new Vector4(intensidad, cam.aspect, 0f, 0f));
    }

    private void OnDestroy()
    {
        Shader.SetGlobalVector(IdOndaB, Vector4.zero);   // apaga la distorsión
    }

    private void Empujar(float radio)
    {
        foreach (GameObject e in enemigos)
        {
            if (e == null || empujados.Contains(e)) continue;

            Vector2 d = (Vector2)e.transform.position - centro;
            float dist = d.magnitude;
            if (dist > radio) continue;

            empujados.Add(e);
            Vector2 dir = dist > 0.001f ? d / dist : Random.insideUnitCircle.normalized;
            float factor = Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(dist / radioMax));   // los cercanos salen disparados

            EnemigoDVD dvd = e.GetComponentInParent<EnemigoDVD>();
            if (dvd != null) dvd.CambiarDireccion(dir);
            else Empujable.Aplicar(e, dir * fuerza * factor);
        }

        foreach (JefeBase j in jefes)
        {
            if (j == null || empujados.Contains(j)) continue;

            Vector2 d = (Vector2)j.transform.position - centro;
            float dist = d.magnitude;
            if (dist - 1f > radio) continue;   // el jefe es grande: cuenta su radio

            empujados.Add(j);
            Vector2 dir = dist > 0.001f ? d / dist : Vector2.up;
            j.Empujar(dir * empujeJefe * Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(dist / radioMax)));
        }
    }

    // Anillo generado por código (1 unidad de diámetro)
    private static Sprite Anillo()
    {
        if (spriteAnillo != null) return spriteAnillo;

        const int n = 256;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color32[] px = new Color32[n * n];

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float nx = (x + 0.5f) / n * 2f - 1f, ny = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float borde = 1f - Mathf.SmoothStep(0.97f, 1f, r);
                float aro = Mathf.SmoothStep(0.84f, 0.97f, r) * borde;
                float relleno = 0.12f * r * r * borde;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(aro + relleno) * 255f));
            }
        }

        tex.SetPixels32(px);
        tex.Apply();
        spriteAnillo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return spriteAnillo;
    }
}