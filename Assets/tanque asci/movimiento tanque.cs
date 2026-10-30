using UnityEngine;
using UnityEngine.InputSystem;

public class movimientotanque : MonoBehaviour
{

    [Header("Movimiento")]
    [SerializeField] private float velocidadMaxima = 5f;
    [SerializeField] private float aceleracion = 20f;
    [SerializeField] private float frenado = 15f;

    [Header("Disparo")]
    public GameObject bulletPrefab;
    [SerializeField] private float disparosPorSegundo = 3f;
    [SerializeField] private float escalaBala = 1f;
    [SerializeField] private int perforacionExtra = 0;
    [SerializeField] private float empujeExtra = 0f;
    [SerializeField] private float alcanceExtra = 0f;

    [Header("Rotación")]
    [SerializeField] private float offsetRotacion = 0f; // pon -90 solo si tu sprite sigue sin estar en un hijo girado

    [Header("Sonido disparo")]
    [SerializeField] private AudioClip[] sonidosDisparo;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private Vector2 rangoPitch = new Vector2(0.95f, 1.05f);
    [SerializeField, Range(0f, 1f)] private float volumenDisparo = 0.8f;

    [Header("Límites")]
    [SerializeField] private float margenBordes = 0.5f;

    private Rigidbody2D rb;
    private Vector2 movimiento;
    private float proximoDisparo;
    private Bala BalaBase => bulletPrefab != null ? bulletPrefab.GetComponent<Bala>() : null;

    public float VelocidadMaxima => velocidadMaxima;
    public float Aceleracion => aceleracion;
    public float DisparosPorSegundo => disparosPorSegundo;
    public float EscalaBala => escalaBala;
    public int PerforacionTotal => (BalaBase != null ? BalaBase.MaxEnemigosBase : 0) + perforacionExtra;
    public float EmpujeTotal => (BalaBase != null ? BalaBase.FuerzaEmpujeBase : 0f) + empujeExtra;
    public float AlcanceTotal => (BalaBase != null ? BalaBase.AlcanceBase : 0f) + alcanceExtra;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    public void OnMove(InputValue value)
    {
        movimiento = value.Get<Vector2>().normalized;
    }

    private void Update()
    {
        // Con la tienda abierta (juego pausado) no se apunta ni se dispara
        if (Time.timeScale == 0f) return;

        Vector3 posicionMouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 direccion = posicionMouse - transform.position;
        float angulo = Mathf.Atan2(direccion.y, direccion.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angulo + offsetRotacion);

        if (Mouse.current.leftButton.isPressed && Time.time >= proximoDisparo)
        {
            Disparar();
            proximoDisparo = Time.time + 1f / disparosPorSegundo;
        }
    }

    private void Disparar()
    {
        GameObject obj = Instantiate(bulletPrefab, rb.position, transform.rotation);
        Bala bala = obj.GetComponent<Bala>();
        if (bala != null) bala.Configurar(escalaBala, perforacionExtra, empujeExtra, alcanceExtra);
        ReproducirSonidoDisparo();
    }

    private void FixedUpdate()
    {
        Vector2 velocidadObjetivo = movimiento * velocidadMaxima;
        float velocidadCambio = movimiento.magnitude > 0 ? aceleracion : frenado;

        rb.linearVelocity = Vector2.MoveTowards(
            rb.linearVelocity, velocidadObjetivo, velocidadCambio * Time.fixedDeltaTime);

        if (LimitesCamara.Instancia != null)
        {
            Vector2 pos = rb.position;
            Vector2 limitada = LimitesCamara.Instancia.Limitar(pos, new Vector2(margenBordes, margenBordes));

            if (limitada != pos)
            {
                Vector2 vel = rb.linearVelocity;
                if (!Mathf.Approximately(limitada.x, pos.x)) vel.x = 0f;
                if (!Mathf.Approximately(limitada.y, pos.y)) vel.y = 0f;
                rb.linearVelocity = vel;
                rb.position = limitada;
            }
        }
    }

    private void ReproducirSonidoDisparo()
    {
        if (sonidosDisparo == null || sonidosDisparo.Length == 0 || audioSource == null) return;
        AudioClip clip = sonidosDisparo[Random.Range(0, sonidosDisparo.Length)];
        audioSource.pitch = Random.Range(rangoPitch.x, rangoPitch.y);
        audioSource.PlayOneShot(clip, volumenDisparo * Ajustes.VolumenEfectos);
    }
    private void Start()
    {
        gameObject.AddComponent<SombraProyectada>();
        Ajustes.Tintar(gameObject, Ajustes.PaletaActual.tanque);
    }

    // ---- Mejoras (las llama la tienda) ----
    public void MejorarVelocidad(float cantidad) { velocidadMaxima += cantidad; }
    public void MejorarAceleracion(float cantidad) { aceleracion += cantidad; frenado += cantidad * 0.75f; }
    public void MejorarPerforacion(int cantidad) { perforacionExtra += cantidad; }
    public void MejorarTamanoBalas(float factor) { escalaBala *= factor; }
    public void MejorarCadencia(float cantidad) { disparosPorSegundo += cantidad; }
    public void MejorarEmpuje(float cantidad) { empujeExtra += cantidad; }
    public void MejorarAlcance(float cantidad) { alcanceExtra += cantidad; }
}