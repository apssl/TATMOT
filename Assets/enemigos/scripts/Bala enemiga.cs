using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BalaEnemiga : MonoBehaviour
{
    [SerializeField] private float tiempoVida = 8f;
    [SerializeField] private float margenFuera = 4f;   // se borra al alejarse tanto de la pantalla

    private Rigidbody2D rb;
    private float dano = 80f;
    private bool destruida;

    // Si es false, las balas del jugador la atraviesan sin destruirla
    public bool Destructible { get; private set; } = true;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.linearDamping = 0f;
    }

    public void Configurar(Vector2 direccion, float velocidad, float dano, float escala = 1f, bool destructible = true)
    {
        this.dano = dano;
        Destructible = destructible;
        transform.localScale *= escala;
        rb.linearVelocity = direccion.normalized * velocidad;

        float angulo = Mathf.Atan2(direccion.y, direccion.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angulo);

        Ajustes.Tintar(gameObject, Ajustes.PaletaActual.enemigos);
        Destroy(gameObject, tiempoVida);
    }

    private void Update()
    {
        LimitesCamara lim = LimitesCamara.Instancia;
        if (lim == null) return;

        Vector2 p = transform.position;
        Vector2 min = lim.Min - Vector2.one * margenFuera;
        Vector2 max = lim.Max + Vector2.one * margenFuera;
        if (p.x < min.x || p.x > max.x || p.y < min.y || p.y > max.y) Destruir();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (destruida) return;

        SaludJugador salud = other.GetComponentInParent<SaludJugador>();
        if (salud == null) return;

        if (salud.Invulnerable) return;   // invulnerable: la bala pasa de largo

        salud.RecibirGolpe(dano);
        Destruir();
    }

    // Devuelve true solo la primera vez
    public bool Destruir()
    {
        if (destruida) return false;
        destruida = true;
        Destroy(gameObject);
        return true;
    }
}