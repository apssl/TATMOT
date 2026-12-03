using UnityEngine;

public class SpawnerEnemigos : MonoBehaviour
{
    public static SpawnerEnemigos Instancia { get; private set; }

    [Header("Tipos de enemigo")]
    [SerializeField] private TipoEnemigo[] tipos;
    [SerializeField] private int maxEnemigosVivos = 80;

    [Header("Posición (justo fuera de la cámara)")]
    [SerializeField] private float margenMinimo = 1.5f;
    [SerializeField] private float margenMaximo = 4f;

    private Camera cam;
    private int enemigosVivos;
    private int nukesUsadas;

    private float[] intervaloActual;
    private float[] temporizador;
    private bool[] iniciado;

    public int NukesUsadas => nukesUsadas;

    // true si la PRÓXIMA nuke desbloquea algún tipo de enemigo
    public bool HayMasTipos
    {
        get
        {
            if (tipos == null) return false;
            foreach (TipoEnemigo t in tipos)
                if (t.nukeRequerida == nukesUsadas + 1) return true;
            return false;
        }
    }

    private void Awake()
    {
        Instancia = this;
    }

    private void Start()
    {
        cam = Camera.main;

        int n = tipos != null ? tipos.Length : 0;
        intervaloActual = new float[n];
        temporizador = new float[n];
        iniciado = new bool[n];

        for (int i = 0; i < n; i++)
            intervaloActual[i] = tipos[i].intervaloInicial;
    }

    private void Update()
    {
        if (cam == null || tipos == null) return;
        if (GestorJefes.HayJefeActivo) return;   // con un jefe vivo no salen enemigos normales

        for (int i = 0; i < tipos.Length; i++)
        {
            TipoEnemigo t = tipos[i];
            if (t.prefab == null || nukesUsadas < t.nukeRequerida) continue;

            // Al desbloquearse, su primer spawn llega tras un intervalo completo
            if (!iniciado[i])
            {
                iniciado[i] = true;
                temporizador[i] = intervaloActual[i];
            }

            temporizador[i] -= Time.deltaTime;
            if (temporizador[i] <= 0f)
            {
                if (enemigosVivos < maxEnemigosVivos) Spawnear(i);
                temporizador[i] = intervaloActual[i];
            }
        }
    }

    private void Spawnear(int indice)
    {
        TipoEnemigo tipo = tipos[indice];

        float mitadAlto = cam.orthographicSize;
        float mitadAncho = mitadAlto * cam.aspect;

        float a = Random.Range(0f, Mathf.PI * 2f);
        Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        float tx = Mathf.Abs(dir.x) > 0.0001f ? mitadAncho / Mathf.Abs(dir.x) : float.MaxValue;
        float ty = Mathf.Abs(dir.y) > 0.0001f ? mitadAlto / Mathf.Abs(dir.y) : float.MaxValue;
        float distanciaBorde = Mathf.Min(tx, ty);

        Vector2 posicion = (Vector2)cam.transform.position
                         + dir * (distanciaBorde + Random.Range(margenMinimo, margenMaximo));

        GameObject enemigo = Instantiate(tipo.prefab, posicion, Quaternion.identity);
        Ajustes.Tintar(enemigo, Ajustes.PaletaActual.enemigos);
        if (tipo.sombra) enemigo.AddComponent<SombraProyectada>();
        enemigo.AddComponent<AvisoMuerteEnemigo>().Iniciar(this);
        enemigosVivos++;

        if (Puntuacion.Instancia != null) Puntuacion.Instancia.Sumar(tipo.puntos);

        // Cada tipo acelera su propio ritmo
        intervaloActual[indice] = Mathf.Max(tipo.intervaloMinimo,
                                            intervaloActual[indice] - tipo.reduccionPorSpawn);
    }

    public void EnemigoEliminado()
    {
        enemigosVivos = Mathf.Max(0, enemigosVivos - 1);
    }

    // La llama la nuke
    public void RegistrarNuke()
    {
        nukesUsadas++;
    }
}

public class AvisoMuerteEnemigo : MonoBehaviour
{
    private SpawnerEnemigos spawner;

    public void Iniciar(SpawnerEnemigos s) { spawner = s; }

    private void OnDestroy()
    {
        if (spawner != null) spawner.EnemigoEliminado();
    }
}

// Va al final del archivo para que SpawnerEnemigos sea la primera clase
[System.Serializable]
public class TipoEnemigo
{
    [Tooltip("Si está activo, el enemigo proyecta sombra en el fondo")]
    public bool sombra = true;
    public string nombre = "Enemigo";
    public GameObject prefab;
    public int puntos = 1;

    [Tooltip("0 = desde el inicio, 1 = tras la 1ª nuke, 2 = tras la 2ª...")]
    public int nukeRequerida = 0;

    [Header("Ritmo de spawn")]
    public float intervaloInicial = 2f;
    public float intervaloMinimo = 0.5f;
    public float reduccionPorSpawn = 0.02f;
}