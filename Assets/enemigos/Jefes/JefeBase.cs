using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class JefeBase : MonoBehaviour
{
    public enum Estado { Cayendo, Activo, Derrotado }

    [Header("Caída")]
    [SerializeField] private float duracionCaida = 1.5f;
    [SerializeField] private float margenSobrePantalla = 2f;

    [Header("Empuje")]
    [SerializeField] private float masa = 8f;                    // más alto = cuesta más moverlo
    [SerializeField] private float rozamiento = 1f;              // lo que tarda en frenarse solo
    [SerializeField] private float velocidadMaximaEmpuje = 10f;

    [Header("Derrota")]
    [SerializeField] private float radio = 1.1f;                 // tamaño visible: sale cuando ha salido entero
    [SerializeField] private int puntosEspeciales = 1;

    [Header("Visual")]
    [SerializeField] private float giroVisual = 20f;             // grados por segundo

    public Estado EstadoActual { get; private set; } = Estado.Cayendo;

    private Rigidbody2D rb;
    private Camera cam;
    private Transform jugador;
    private Vector2 origen, destino, velocidadEmpuje;
    private float tiempoCaida;
    private int disparos;
    private readonly List<BalaEnemiga> balas = new List<BalaEnemiga>();

    protected Transform Jugador
    {
        get
        {
            if (jugador == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) jugador = p.transform;
            }
            return jugador;
        }
    }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
    }

    // La llama el gestor justo después de crearlo
    public void Iniciar()
    {
        cam = Camera.main;
        destino = cam.transform.position;
        origen = new Vector2(destino.x, destino.y + cam.orthographicSize + radio + margenSobrePantalla);
        transform.position = origen;
        EstadoActual = Estado.Cayendo;
    }

    protected virtual void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || cam == null) return;

        transform.Rotate(0f, 0f, giroVisual * dt);

        if (EstadoActual == Estado.Cayendo)
        {
            tiempoCaida += dt;
            float t = Mathf.Clamp01(tiempoCaida / duracionCaida);
            transform.position = Vector2.Lerp(origen, destino, t * t);   // acelera como si cayera
            if (t >= 1f)
            {
                EstadoActual = Estado.Activo;
                AlAterrizar();
            }
        }
        else if (EstadoActual == Estado.Activo)
        {
            velocidadEmpuje *= Mathf.Exp(-rozamiento * dt);
            transform.position += (Vector3)(velocidadEmpuje * dt);

            ActualizarActivo(dt);

            if (FueraDePantalla()) Derrotar();
        }
    }

    // Lo llaman las balas del jugador
    public void Empujar(Vector2 impulso)
    {
        if (EstadoActual != Estado.Activo) return;
        velocidadEmpuje = Vector2.ClampMagnitude(
            velocidadEmpuje + impulso / Mathf.Max(0.01f, masa), velocidadMaximaEmpuje);
    }

    private bool FueraDePantalla()
    {
        Vector2 min, max;
        if (LimitesCamara.Instancia != null)
        {
            min = LimitesCamara.Instancia.Min;
            max = LimitesCamara.Instancia.Max;
        }
        else
        {
            float alto = cam.orthographicSize, ancho = alto * cam.aspect;
            Vector2 c = cam.transform.position;
            min = c - new Vector2(ancho, alto);
            max = c + new Vector2(ancho, alto);
        }

        Vector2 p = transform.position;
        return p.x < min.x - radio || p.x > max.x + radio || p.y < min.y - radio || p.y > max.y + radio;
    }

    private void Derrotar()
    {
        if (EstadoActual == Estado.Derrotado) return;
        EstadoActual = Estado.Derrotado;

        StopAllCoroutines();
        foreach (BalaEnemiga b in balas)
            if (b != null) b.Destruir();
        balas.Clear();

        AlDerrotarse();

        if (Puntuacion.Instancia != null) Puntuacion.Instancia.SumarEspecial(puntosEspeciales);
        if (GestorJefes.Instancia != null) GestorJefes.Instancia.NotificarDerrota();

        Destroy(gameObject);
    }

    // Dispara una bala enemiga y la apunta para borrarla al derrotar al jefe
    protected BalaEnemiga Disparar(GameObject prefab, Vector2 posicion, Vector2 direccion, float velocidad,
                                   float dano, float escala = 1f, bool destructible = true)
    {
        if (prefab == null) return null;

        GameObject obj = Instantiate(prefab, posicion, Quaternion.identity);
        BalaEnemiga b = obj.GetComponent<BalaEnemiga>();
        if (b == null)
        {
            Debug.LogError("JefeBase: el prefab de la bala no tiene el script BalaEnemiga.");
            Destroy(obj);
            return null;
        }

        b.Configurar(direccion, velocidad, dano, escala, destructible);
        balas.Add(b);
        if (++disparos % 64 == 0) balas.RemoveAll(x => x == null);
        return b;
    }

    // Ganchos para las variantes
    protected virtual void AlAterrizar() { }
    protected abstract void ActualizarActivo(float dt);
    protected virtual void AlDerrotarse() { }
}