using UnityEngine;

// Música por capas: todas las pistas suenan sincronizadas desde el principio, pero solo se oyen las
// capas desbloqueadas. Cada nuke activa la siguiente capa, con un fundido que empieza en el siguiente compás.
public class MusicaDinamica : MonoBehaviour
{
    public static MusicaDinamica Instancia { get; private set; }

    [Header("Capas (0 = base, siempre suena; cada nuke activa la siguiente)")]
    [SerializeField] private AudioClip[] capas;
    [SerializeField, Range(0f, 1f)] private float volumen = 0.6f;

    [Header("Transición")]
    [SerializeField] private float duracionFundido = 2f;
    [SerializeField] private bool entrarEnCompas = true;
    [Tooltip("Compases que dura cada pista antes de repetirse (4, 8, 16...)")]
    [SerializeField] private int compasesPorLoop = 8;

    [Header("Al morir")]
    [SerializeField, Range(0f, 1f)] private float volumenAlMorir = 0.2f;
    [SerializeField] private float fundidoMuerte = 1.5f;

    private AudioSource[] fuentes;
    private bool[] activada;
    private double[] inicioFundido;
    private double inicioDsp;
    private int nivel;
    private float maestro = 1f, maestroObjetivo = 1f;
    private SaludJugador salud;

    public int Nivel => nivel;
    public int NivelMaximo => capas != null ? Mathf.Max(0, capas.Length - 1) : 0;

    private void Awake()
    {
        Instancia = this;

        int n = capas != null ? capas.Length : 0;
        fuentes = new AudioSource[n];
        activada = new bool[n];
        inicioFundido = new double[n];

        for (int i = 0; i < n; i++)
        {
            if (capas[i] == null) continue;

            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.clip = capas[i];
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            fuentes[i] = s;
        }
    }

    private void Start()
    {
        // Todas las capas arrancan en el mismo instante exacto y se mantienen sincronizadas
        inicioDsp = AudioSettings.dspTime + 0.25;
        foreach (AudioSource s in fuentes)
            if (s != null) s.PlayScheduled(inicioDsp);

        if (fuentes.Length > 0)
        {
            activada[0] = true;
            inicioFundido[0] = inicioDsp - duracionFundido;   // la base suena entera desde el principio
        }

        salud = FindFirstObjectByType<SaludJugador>();
        if (salud != null) salud.Murio += AlMorir;
    }

    private void OnDestroy()
    {
        if (salud != null) salud.Murio -= AlMorir;
        if (Instancia == this) Instancia = null;
    }

    private void Update()
    {
        // Cada nuke usada sube un nivel (no hace falta tocar ningún otro script)
        if (SpawnerEnemigos.Instancia != null && SpawnerEnemigos.Instancia.NukesUsadas > nivel)
            SubirANivel(SpawnerEnemigos.Instancia.NukesUsadas);

        maestro = Mathf.MoveTowards(maestro, maestroObjetivo,
                                    Time.unscaledDeltaTime / Mathf.Max(0.01f, fundidoMuerte));

        double ahora = AudioSettings.dspTime;
        for (int i = 0; i < fuentes.Length; i++)
        {
            if (fuentes[i] == null) continue;

            float u = activada[i]
                ? Mathf.Clamp01((float)((ahora - inicioFundido[i]) / Mathf.Max(0.01f, duracionFundido)))
                : 0f;

            fuentes[i].volume = volumen * maestro * Mathf.SmoothStep(0f, 1f, u);
        }
    }

    // También puedes llamarlo tú (por ejemplo, para una capa extra con el jefe)
    public void SubirANivel(int nuevoNivel)
    {
        nuevoNivel = Mathf.Min(nuevoNivel, NivelMaximo);

        for (int i = nivel + 1; i <= nuevoNivel; i++)
        {
            activada[i] = true;
            inicioFundido[i] = ProximoCompas();
        }

        nivel = Mathf.Max(nivel, nuevoNivel);
    }

    private double ProximoCompas()
    {
        double ahora = AudioSettings.dspTime;
        if (!entrarEnCompas || capas.Length == 0 || capas[0] == null) return ahora;

        double duracionLoop = (double)capas[0].samples / capas[0].frequency;
        double compas = duracionLoop / Mathf.Max(1, compasesPorLoop);

        double transcurrido = ahora - inicioDsp;
        if (transcurrido < 0) return inicioDsp;

        return inicioDsp + System.Math.Ceiling(transcurrido / compas) * compas;
    }

    private void AlMorir()
    {
        maestroObjetivo = volumenAlMorir;
    }
}
