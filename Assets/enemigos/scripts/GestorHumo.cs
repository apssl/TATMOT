using System.Collections.Generic;
using UnityEngine;

public class GestorHumo : MonoBehaviour
{
    private static GestorHumo instancia;
    public static bool HayInstancia => instancia != null;

    public static GestorHumo Instancia
    {
        get
        {
            if (instancia == null)
            {
                instancia = FindFirstObjectByType<GestorHumo>();
                if (instancia == null)
                    instancia = new GameObject("GestorHumo").AddComponent<GestorHumo>();
            }
            return instancia;
        }
    }

    [Header("Capas (de la más lejana a la más cercana)")]
    [SerializeField]
    private CapaHumo[] capas =
    {
        new CapaHumo { nombre = "Lejana",  profundidad = 0.25f, escalaMin = 4f,   escalaMax = 6.5f, crecimiento = 1.6f, alfaMax = 0.30f, deriva = 0.5f, brillo = 0.5f,  orden = 500, peso = 3f },
        new CapaHumo { nombre = "Media",   profundidad = 0.60f, escalaMin = 3f,   escalaMax = 5.5f, crecimiento = 1.5f, alfaMax = 0.34f, deriva = 1.0f, brillo = 0.75f, orden = 501, peso = 3f },
        new CapaHumo { nombre = "Cercana", profundidad = 1.00f, escalaMin = 2.5f, escalaMax = 4.5f, crecimiento = 1.4f, alfaMax = 0.28f, deriva = 1.6f, brillo = 1f,    orden = 502, peso = 2f },
    };

    [Header("Humo")]
    [SerializeField] private bool usarColorOscuroDelFondo = true;
    [SerializeField] private Color colorHumo = new Color(0.2f, 0.26f, 0.3f, 1f);
    [SerializeField] private int maxBocanadas = 160;                     // tope global (todos los enemigos de humo)
    [SerializeField] private Vector2 vida = new Vector2(7f, 11f);        // segundos
    [SerializeField] private float turbulencia = 0.8f;
    [SerializeField] private float rozamiento = 1.2f;                    // lo que tarda en frenarse un empujón

    [Header("Paralaje (profundidad al moverte)")]
    [SerializeField] private float paralaje = 0.35f;
    [SerializeField] private float suavizadoParalaje = 5f;

    [Header("Dispersión por balas")]
    [SerializeField] private float fuerzaDispersion = 22f;               // cuánto empuja a un lado
    [SerializeField] private float limpieza = 5f;                        // cuánto adelgaza el humo por segundo
    [SerializeField] private float arrastreBala = 0.35f;                 // cuánto lo arrastra en su dirección
    [SerializeField, Range(0.1f, 0.6f)] private float radioRelativoBocanada = 0.35f;

    private class Bocanada
    {
        public Transform t;
        public SpriteRenderer sr;
        public CapaHumo capa;
        public Vector2 pos, deriva, extra;
        public float edad, vida, escalaIni, escalaFin, escala, densidad, giro, semilla;
        public bool disipar;
    }

    private readonly List<Bocanada> activas = new List<Bocanada>();
    private readonly Stack<Bocanada> libres = new Stack<Bocanada>();

    private readonly Vector2[] balaPos = new Vector2[128];
    private readonly Vector2[] balaVel = new Vector2[128];
    private readonly float[] balaRadio = new float[128];

    private Texture2D textura;
    private Sprite sprite;
    private Transform jugador;
    private Camera cam;
    private Vector2 paralajeActual;

    private void Awake()
    {
        if (instancia != null && instancia != this) { Destroy(gameObject); return; }
        instancia = this;
        CrearSprite();
    }

    private void Start()
    {
        cam = Camera.main;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) jugador = p.transform;
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
        if (sprite != null) Destroy(sprite);
        if (textura != null) Destroy(textura);
    }

    // ---------------------------------------------------------------- API

    public void Emitir(Vector2 origen, Vector2 direccion, float velocidad)
    {
        if (activas.Count >= maxBocanadas || capas == null || capas.Length == 0) return;

        CapaHumo capa = ElegirCapa();
        Bocanada b = libres.Count > 0 ? libres.Pop() : CrearBocanada();

        b.capa = capa;
        b.pos = origen;
        b.deriva = direccion.normalized * velocidad * capa.deriva * Random.Range(0.6f, 1.2f);
        b.extra = Vector2.zero;
        b.edad = 0f;
        b.vida = Random.Range(vida.x, vida.y);
        b.escalaIni = Random.Range(capa.escalaMin, capa.escalaMax);
        b.escalaFin = b.escalaIni * capa.crecimiento;
        b.escala = b.escalaIni;
        b.densidad = 1f;
        b.disipar = false;
        b.giro = Random.Range(-12f, 12f);
        b.semilla = Random.Range(0f, 100f);

        b.sr.sortingOrder = capa.orden;
        b.sr.color = Color.clear;
        b.t.position = new Vector3(origen.x, origen.y, 0f);
        b.t.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        b.t.gameObject.SetActive(true);
        activas.Add(b);
    }

    // Hace desaparecer todo el humo actual (la nuke lo usa)
    public void Disipar()
    {
        foreach (Bocanada b in activas) b.disipar = true;
    }

    // ------------------------------------------------------------- Bucle

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || activas.Count == 0) return;

        if (cam == null) cam = Camera.main;
        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }

        ActualizarParalaje(dt);
        int nBalas = LeerBalas();
        float freno = Mathf.Exp(-rozamiento * dt);

        for (int i = activas.Count - 1; i >= 0; i--)
        {
            Bocanada b = activas[i];
            b.edad += dt;

            // Movimiento: deriva + empujones + algo de turbulencia
            Vector2 turb = new Vector2(
                Mathf.PerlinNoise(b.semilla, b.edad * 0.35f) - 0.5f,
                Mathf.PerlinNoise(b.semilla + 37.1f, b.edad * 0.35f) - 0.5f) * turbulencia;
            b.pos += (b.deriva + turb + b.extra) * dt;
            b.extra *= freno;

            float t = b.edad / b.vida;
            b.escala = Mathf.Lerp(b.escalaIni, b.escalaFin, Mathf.Sqrt(Mathf.Clamp01(t)));

            // Posición visible = posición real + desplazamiento por paralaje de su capa
            Vector2 visual = b.pos + paralajeActual * b.capa.profundidad;
            float radio = b.escala * radioRelativoBocanada;

            // Las balas apartan y adelgazan el humo
            for (int k = 0; k < nBalas; k++)
            {
                Vector2 d = visual - balaPos[k];
                float alcance = balaRadio[k] + radio;
                float sq = d.sqrMagnitude;
                if (sq >= alcance * alcance) continue;

                float dist = Mathf.Sqrt(sq);
                float f = 1f - dist / alcance;   // 1 en el centro de la bala, 0 en el borde
                Vector2 dir = dist > 0.001f ? d / dist : new Vector2(-balaVel[k].y, balaVel[k].x).normalized;

                b.extra += dir * (fuerzaDispersion * f * dt) + balaVel[k] * (arrastreBala * f * dt);
                b.densidad -= limpieza * f * dt;
            }

            if (b.disipar) b.densidad -= 1.2f * dt;

            if (t >= 1f || b.densidad <= 0.03f) { Reciclar(i); continue; }

            // Aspecto: aparece, se mantiene y se desvanece
            float entrada = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.15f));
            float salida = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - t) / 0.35f));

            Color c = usarColorOscuroDelFondo ? Ajustes.ColorOscuroFondo : colorHumo * b.capa.brillo;
            c.a = b.capa.alfaMax * Mathf.Clamp01(b.densidad) * entrada * salida;
            b.sr.color = c;

            b.t.position = new Vector3(visual.x, visual.y, 0f);
            b.t.localScale = new Vector3(b.escala, b.escala, 1f);
            b.t.Rotate(0f, 0f, b.giro * dt);
        }
    }

    private void ActualizarParalaje(float dt)
    {
        Vector2 objetivo = Vector2.zero;
        if (jugador != null && cam != null)
            objetivo = -((Vector2)jugador.position - (Vector2)cam.transform.position) * paralaje;

        paralajeActual = Vector2.Lerp(paralajeActual, objetivo, 1f - Mathf.Exp(-suavizadoParalaje * dt));
    }

    private int LeerBalas()
    {
        int n = Mathf.Min(Bala.Activas.Count, balaPos.Length);
        for (int i = 0; i < n; i++)
        {
            Bala b = Bala.Activas[i];
            balaPos[i] = b.transform.position;
            balaVel[i] = b.Velocidad;
            balaRadio[i] = b.RadioDispersion;
        }
        return n;
    }

    // ------------------------------------------------------------ Utilidades

    private CapaHumo ElegirCapa()
    {
        float total = 0f;
        foreach (CapaHumo c in capas) total += Mathf.Max(0f, c.peso);

        float r = Random.value * total;
        foreach (CapaHumo c in capas)
        {
            r -= Mathf.Max(0f, c.peso);
            if (r <= 0f) return c;
        }
        return capas[capas.Length - 1];
    }

    private Bocanada CrearBocanada()
    {
        GameObject go = new GameObject("Humo");
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        return new Bocanada { t = go.transform, sr = sr };
    }

    private void Reciclar(int indice)
    {
        Bocanada b = activas[indice];
        b.t.gameObject.SetActive(false);
        libres.Push(b);

        // Se intercambia con la última para no desplazar toda la lista
        activas[indice] = activas[activas.Count - 1];
        activas.RemoveAt(activas.Count - 1);
    }

    // Textura de humo generada por código: borde irregular y sombreado de esfera
    private void CrearSprite()
    {
        const int tam = 128;
        textura = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        textura.wrapMode = TextureWrapMode.Clamp;
        textura.filterMode = FilterMode.Bilinear;

        Vector3 luz = new Vector3(-0.4f, 0.6f, 0.7f).normalized;   // luz desde arriba a la izquierda
        float off = Random.Range(0f, 50f);
        Color32[] px = new Color32[tam * tam];

        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float nx = (x + 0.5f) / tam * 2f - 1f;
                float ny = (y + 0.5f) / tam * 2f - 1f;

                float r1 = Mathf.PerlinNoise(off + x * 0.045f, off + y * 0.045f);
                float r2 = Mathf.PerlinNoise(off + 17f + x * 0.11f, off + 9f + y * 0.11f);
                float ruido = r1 * 0.65f + r2 * 0.35f;

                // Forma: círculo de radio 0,8 con el borde deformado por el ruido
                float d = Mathf.Sqrt(nx * nx + ny * ny) / 0.8f + (ruido - 0.5f) * 0.4f;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                a *= Mathf.Lerp(0.6f, 1f, ruido);

                // Volumen: sombreado como una esfera
                float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx - ny * ny));
                float sombra = Mathf.Clamp01(Vector3.Dot(new Vector3(nx, ny, nz), luz) * 0.5f + 0.55f);
                sombra = Mathf.Lerp(0.92f, 1f, sombra);

                byte g = (byte)(sombra * 255f);
                px[y * tam + x] = new Color32(g, g, g, (byte)(Mathf.Clamp01(a) * 255f));
            }
        }

        textura.SetPixels32(px);
        textura.Apply();

        // pixelsPerUnit = tam  ->  el sprite mide 1 unidad; su escala es su tamaño en el mundo
        sprite = Sprite.Create(textura, new Rect(0f, 0f, tam, tam), new Vector2(0.5f, 0.5f), tam, 0, SpriteMeshType.FullRect);
    }
}

[System.Serializable]
public class CapaHumo
{
    public string nombre = "Capa";
    [Range(0f, 1.5f)] public float profundidad = 0.5f;   // 0 = lejos (se mueve poco con el paralaje), 1 = cerca
    public float escalaMin = 3f;                         // tamaño inicial de las bocanadas
    public float escalaMax = 5f;
    public float crecimiento = 1.5f;                     // cuánto se expanden hasta desaparecer
    [Range(0f, 1f)] public float alfaMax = 0.3f;         // opacidad máxima de cada bocanada
    public float deriva = 1f;                            // multiplicador de la velocidad de desplazamiento
    [Range(0f, 1f)] public float brillo = 0.8f;          // 1 = color del humo tal cual, menos = más oscuro
    public int orden = 500;                              // Order in Layer (mayor = más arriba)
    public float peso = 1f;                              // probabilidad relativa de salir en esta capa
}