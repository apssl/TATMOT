using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum TipoMejora
{
    VelocidadMaxima, Aceleracion, Perforacion, VidaMaxima,
    Regeneracion, TamanoBalas, Cadencia, TamanoPantalla,
    Empuje, Alcance
}

[System.Serializable]
public class DatosMejora
{
    public TipoMejora tipo;
    public string nombre;
    public string descripcion;            // {0} se sustituye por el valor
    public float valor;                   // cantidad que da cada nivel
    public int costeBase = 10;
    public float multiplicadorCoste = 1.4f;
    public int nivelMaximo = 8;           // 0 = sin límite

    [System.NonSerialized] public int nivel;

    public DatosMejora() { }

    public DatosMejora(TipoMejora tipo, string nombre, string descripcion, float valor,
                       int costeBase, float multiplicadorCoste, int nivelMaximo)
    {
        this.tipo = tipo;
        this.nombre = nombre;
        this.descripcion = descripcion;
        this.valor = valor;
        this.costeBase = costeBase;
        this.multiplicadorCoste = multiplicadorCoste;
        this.nivelMaximo = nivelMaximo;
    }

    [System.NonSerialized] public bool ilimitada;   // lo rellena la tienda

    public bool EnMaximo => !ilimitada && nivelMaximo > 0 && nivel >= nivelMaximo;
    public bool MuestraMaximo => !ilimitada && nivelMaximo > 0;

    public int Coste
    {
        get
        {
            // Con niveles ilimitados el precio crece sin freno; se limita para no desbordar el int
            double c = costeBase * System.Math.Pow(multiplicadorCoste, nivel);
            return (int)System.Math.Min(System.Math.Round(c), 1000000000d);
        }
    }
    public string Texto => string.Format(descripcion, valor);
}

public class TiendaMejoras : MonoBehaviour
{
    public static TiendaMejoras Instancia { get; private set; }

    [Header("Mejoras (si cambias estos valores en el código, haz Reset al componente)")]
    [SerializeField]
    private List<DatosMejora> mejoras = new List<DatosMejora>
    {
        new DatosMejora(TipoMejora.VelocidadMaxima, "Velocidad",     "Velocidad máxima +{0}",            0.6f, 10, 1.35f, 8),
        new DatosMejora(TipoMejora.Aceleracion,     "Aceleración",   "Aceleración +{0}",                 4f,   8,  1.3f,  8),
        new DatosMejora(TipoMejora.Perforacion,     "Perforación",   "Las balas atraviesan +{0} enemigo",1f,   20, 1.6f,  6),
        new DatosMejora(TipoMejora.VidaMaxima,      "Vida máxima",   "+{0} de vida máxima",              20f,  12, 1.4f,  10),
        new DatosMejora(TipoMejora.Regeneracion,    "Regeneración",  "+{0} de vida por segundo",         1.5f, 12, 1.4f,  8),
        new DatosMejora(TipoMejora.TamanoBalas,     "Balas grandes", "Tamaño de las balas +{0}%",        15f,  10, 1.4f,  8),
        new DatosMejora(TipoMejora.Cadencia,        "Cadencia",      "+{0} disparos por segundo",        0.75f,15, 1.4f,  8),
        new DatosMejora(TipoMejora.TamanoPantalla,  "Pantalla",      "Más área de juego (+{0})",         1.5f, 25, 1.5f,  6),
        new DatosMejora(TipoMejora.Empuje,  "Empuje",  "Empuje de las balas +{0}",   4f, 12, 1.4f, 8),
        new DatosMejora(TipoMejora.Alcance, "Alcance", "Alcance de las balas +{0}",  2f, 12, 1.4f, 8),
    };

    [Header("Tienda")]
    [Tooltip("Si está activo, las mejoras no tienen nivel máximo")]

    [SerializeField] private bool mejorasIlimitadas = false;
    [SerializeField] private int ranuras = 3;
    [SerializeField] private bool reponerAlComprar = false; // false: la ranura queda "COMPRADA" hasta el próximo reroll

    [Header("Reroll")]
    [SerializeField] private int costeRerollBase = 5;
    [SerializeField] private int incrementoReroll = 2;

    [Header("Nuke")]
    [SerializeField] private int costeNukeBase = 40;
    [SerializeField] private float multiplicadorNuke = 2f;   // coste = base * multiplicador ^ usos
    [SerializeField] private bool nukeSoloEnPantalla = true;
    [SerializeField] private string tagEnemigo = "Enemigo";

    [Header("Nuke y jefes")]
    [SerializeField] private bool permitirNukeConJefe = false;

    [Header("Mejora especial: Dash")]
    [SerializeField] private int costeDash = 1;   // en puntos especiales

    public event System.Action Cambio;
    public event System.Action<bool> AbiertaCambiada;

    private DatosMejora[] oferta;
    private bool[] vendida;
    private int usosReroll;
    private int usosNuke;

    private movimientotanque tanque;
    private SaludJugador salud;

    public bool Abierta { get; private set; }
    public int Ranuras => ranuras;
    public int CosteReroll => costeRerollBase + incrementoReroll * usosReroll;
    public int CosteNuke => Mathf.RoundToInt(costeNukeBase * Mathf.Pow(multiplicadorNuke, usosNuke));
    public int Puntos => Puntuacion.Instancia != null ? Puntuacion.Instancia.Puntos : 0;
    public bool PuedePagar(int coste) => Puntos >= coste;
    public int UsosReroll => usosReroll;
    public int UsosNuke => usosNuke;
    public bool DashComprado => tanque != null && tanque.EspecialDesbloqueado;
    public int CosteDash => costeDash;
    public int PuntosEspeciales => Puntuacion.Instancia != null ? Puntuacion.Instancia.Especiales : 0;
    public bool NukeBloqueada => !permitirNukeConJefe && GestorJefes.HayJefeActivo;

    public void ComprarDash()
    {
        if (!Ajustes.JefesActivados || DashComprado || tanque == null || Puntuacion.Instancia == null) return;
        if (!Puntuacion.Instancia.GastarEspecial(costeDash)) return;

        tanque.DesbloquearEspecial();
        Cambio?.Invoke();
    }
    public DatosMejora Buscar(TipoMejora tipo) => mejoras.Find(m => m.tipo == tipo);
    public DatosMejora Oferta(int i)
    {
        if (oferta == null || i < 0 || i >= oferta.Length) return null;
        return oferta[i];
    }

    public bool Vendida(int i) => vendida != null && i >= 0 && i < vendida.Length && vendida[i];

    private void Awake()
    {
        Instancia = this;
        foreach (DatosMejora m in mejoras) m.ilimitada = mejorasIlimitadas;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        tanque = FindFirstObjectByType<movimientotanque>();
        salud = FindFirstObjectByType<SaludJugador>();
        if (tanque == null) Debug.LogError("TiendaMejoras: no encuentro el script movimientotanque.");
        if (salud == null) Debug.LogError("TiendaMejoras: no encuentro SaludJugador.");

        oferta = new DatosMejora[ranuras];
        vendida = new bool[ranuras];
        GenerarOfertas();
    }

    private void Update()
    {
        bool alternar = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        if (EntradaJuego.TiendaPulsada) alternar = true;                      // mando: Start o Y
        if (Abierta && EntradaJuego.CerrarPulsado) alternar = true;           // mando: B cierra la tienda
        if (alternar) Establecer(!Abierta);
    }

    private void OnDestroy()
    {
        if (Instancia == this)
        {
            Instancia = null;
            Time.timeScale = 1f;
        }
    }

    private void Establecer(bool abrir)
    {
        if (abrir && salud != null && salud.EstaMuerto) return;

        Abierta = abrir;
        Time.timeScale = abrir ? 0f : 1f;
        AbiertaCambiada?.Invoke(abrir);
        Cambio?.Invoke();
    }

    // Ofertas -------------------------------------------------------------

    private void GenerarOfertas()
    {
        List<DatosMejora> disponibles = mejoras.FindAll(m => !m.EnMaximo);

        for (int i = 0; i < ranuras; i++)
        {
            vendida[i] = false;
            if (disponibles.Count == 0) { oferta[i] = null; continue; }

            int k = Random.Range(0, disponibles.Count);
            oferta[i] = disponibles[k];
            disponibles.RemoveAt(k);
        }
    }

    private void ReponerRanura(int i)
    {
        List<DatosMejora> candidatos = mejoras.FindAll(
            m => !m.EnMaximo && System.Array.IndexOf(oferta, m) < 0);

        oferta[i] = candidatos.Count > 0 ? candidatos[Random.Range(0, candidatos.Count)] : null;
        vendida[i] = false;
    }

    // Acciones ------------------------------------------------------------

    public void Comprar(int i)
    {
        DatosMejora m = Oferta(i);
        if (m == null || Vendida(i) || m.EnMaximo) return;
        if (tanque == null || salud == null || Puntuacion.Instancia == null) return;
        if (!Puntuacion.Instancia.Gastar(m.Coste)) return;

        Aplicar(m);
        m.nivel++;

        if (reponerAlComprar) ReponerRanura(i);
        else vendida[i] = true;

        Cambio?.Invoke();
    }

    public void Reroll()
    {
        if (Puntuacion.Instancia == null || !Puntuacion.Instancia.Gastar(CosteReroll)) return;
        usosReroll++;
        GenerarOfertas();
        Cambio?.Invoke();
    }

    public void Nuke()
    {
        if (NukeBloqueada) return;
        if (Puntuacion.Instancia == null || !Puntuacion.Instancia.Gastar(CosteNuke)) return;
        usosNuke++;

        BorrarEnemigos();
        if (SpawnerEnemigos.Instancia != null) SpawnerEnemigos.Instancia.RegistrarNuke();
        if (GestorJefes.Instancia != null) GestorJefes.Instancia.InvocarJefe(usosNuke);

        Cambio?.Invoke();
    }

    private void BorrarEnemigos()
    {
        foreach (GameObject e in GameObject.FindGameObjectsWithTag(tagEnemigo))
        {
            if (nukeSoloEnPantalla && LimitesCamara.Instancia != null)
            {
                Vector2 p = e.transform.position;
                Vector2 min = LimitesCamara.Instancia.Min;
                Vector2 max = LimitesCamara.Instancia.Max;
                if (p.x < min.x || p.x > max.x || p.y < min.y || p.y > max.y) continue;
            }
            Destroy(e);
        }
    }

    private void Aplicar(DatosMejora m)
    {
        switch (m.tipo)
        {
            case TipoMejora.VelocidadMaxima: tanque.MejorarVelocidad(m.valor); break;
            case TipoMejora.Aceleracion: tanque.MejorarAceleracion(m.valor); break;
            case TipoMejora.Perforacion: tanque.MejorarPerforacion(Mathf.RoundToInt(m.valor)); break;
            case TipoMejora.VidaMaxima: salud.MejorarVidaMaxima(m.valor); break;
            case TipoMejora.Regeneracion: salud.MejorarRegeneracion(m.valor); break;
            case TipoMejora.TamanoBalas: tanque.MejorarTamanoBalas(1f + m.valor / 100f); break;
            case TipoMejora.Cadencia: tanque.MejorarCadencia(m.valor); break;
            case TipoMejora.Empuje: tanque.MejorarEmpuje(m.valor); break;
            case TipoMejora.Alcance: tanque.MejorarAlcance(m.valor); break;
            case TipoMejora.TamanoPantalla:
                if (LimitesCamara.Instancia != null) LimitesCamara.Instancia.Ampliar(m.valor);
                break;
        }
    }
}