using UnityEngine;

using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemigoHumo : MonoBehaviour
{
    [Header("Posición (opuesta al jugador)")]
    [SerializeField] private float velocidadMaxima = 6f;
    [SerializeField] private float aceleracion = 12f;
    [SerializeField] private float ganancia = 2.5f;          // cuanto más alto, antes corrige su posición
    [SerializeField] private float margenBordes = 1.2f;

    [Header("Humo")]
    [SerializeField] private float bocanadasPorSegundo = 4f;
    [SerializeField] private float radioEmision = 0.6f;
    [SerializeField] private float velocidadHumo = 1.3f;
    [SerializeField, Range(0f, 1f)] private float sesgoHaciaCentro = 0.6f;   // 0 = en todas direcciones, 1 = todo hacia el centro
    [SerializeField] private float retrasoInicial = 0.5f;

    private Rigidbody2D rb;
    private Transform jugador;
    private Camera cam;
    private float acumulador;
    private float espera;
    private Color ultimoColor;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.linearDamping = 0f;
        rb.freezeRotation = true;
        espera = retrasoInicial;
    }

    private void Start()
    {
        cam = Camera.main;
        GameObject obj = GameObject.FindGameObjectWithTag("Player");
        if (obj != null) jugador = obj.transform;
    }

    private void FixedUpdate()
    {
        if (jugador == null || cam == null) return;

        // Punto simétrico del jugador respecto al centro de la cámara
        Vector2 centro = cam.transform.position;
        Vector2 objetivo = 2f * centro - (Vector2)jugador.position;

        float mitadAlto = cam.orthographicSize;
        float mitadAncho = mitadAlto * cam.aspect;
        objetivo.x = Mathf.Clamp(objetivo.x, centro.x - mitadAncho + margenBordes, centro.x + mitadAncho - margenBordes);
        objetivo.y = Mathf.Clamp(objetivo.y, centro.y - mitadAlto + margenBordes, centro.y + mitadAlto - margenBordes);

        // Va hacia el objetivo con inercia
        Vector2 deseada = Vector2.ClampMagnitude((objetivo - rb.position) * ganancia, velocidadMaxima);
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, deseada, aceleracion * Time.fixedDeltaTime);
    }

    private void Update()
    {
        Color oscuro = Ajustes.ColorOscuroFondo;
        if (oscuro != ultimoColor)
        {
            Ajustes.Tintar(gameObject, oscuro);
            ultimoColor = oscuro;
        }
        if (cam == null) return;

        if (espera > 0f) { espera -= Time.deltaTime; return; }

        acumulador += bocanadasPorSegundo * Time.deltaTime;
        while (acumulador >= 1f)
        {
            acumulador -= 1f;
            EmitirBocanada();
        }
    }

    private void EmitirBocanada()
    {
        Vector2 centro = cam.transform.position;
        Vector2 haciaCentro = (centro - rb.position).normalized;
        Vector2 aleatoria = Random.insideUnitCircle.normalized;

        Vector2 dir = Vector2.Lerp(aleatoria, haciaCentro, sesgoHaciaCentro);
        if (dir.sqrMagnitude < 0.0001f) dir = aleatoria;

        Vector2 origen = rb.position + Random.insideUnitCircle * radioEmision;
        GestorHumo.Instancia.Emitir(origen, dir, velocidadHumo);
    }
}