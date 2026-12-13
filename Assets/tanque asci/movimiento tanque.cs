using UnityEngine;
using UnityEngine.InputSystem;

public class movimientotanque : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float velocidadMaxima = 5f;
    [SerializeField] private float aceleracion = 20f;
    [SerializeField] private float frenado = 15f;

    [Header("Disparo (tanque)")]
    public GameObject bulletPrefab;
    [SerializeField] private float disparosPorSegundo = 3f;
    [SerializeField] private float escalaBala = 1f;
    [SerializeField] private int perforacionExtra = 0;
    [SerializeField] private float empujeExtra = 0f;
    [SerializeField] private float alcanceExtra = 0f;

    [Header("Escopetero (si se elige en el menú)")]
    [SerializeField] private int perdigones = 7;
    [SerializeField] private float anguloDispersion = 38f;
    [SerializeField] private float disparosPorSegundoEscopeta = 1.1f;
    [SerializeField] private float alcanceEscopeta = 2.6f;
    [SerializeField] private float escalaPerdigon = 0.65f;
    [SerializeField] private float empujeBaseEscopeta = 4f;
    [SerializeField] private Sprite spriteEscopetero;   // opcional

    [Header("Rotación")]
    [SerializeField] private float offsetRotacion = 0f;

    [Header("Especial del tanque: Dash")]
    [SerializeField] private float velocidadDash = 22f;
    [SerializeField] private float duracionDash = 0.18f;
    [SerializeField] private float invulnerabilidadDash = 0.3f;
    [SerializeField] private float recargaDash = 1.2f;

    [Header("Especial del escopetero: Onda")]
    [SerializeField] private float radioOnda = 6f;
    [SerializeField] private float duracionOnda = 0.4f;
    [SerializeField] private float fuerzaOnda = 14f;
    [SerializeField] private float recargaOnda = 6f;

    [Header("Sonido disparo")]
    [SerializeField] private AudioClip[] sonidosDisparo;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private Vector2 rangoPitch = new Vector2(0.95f, 1.05f);
    [SerializeField, Range(0f, 1f)] private float volumenDisparo = 0.8f;

    [Header("Límites")]
    [SerializeField] private float margenBordes = 0.5f;

    private Rigidbody2D rb;
    private SaludJugador salud;
    private Vector2 movimiento;
    private Vector2 direccionApuntado = Vector2.right;
    private float proximoDisparo, proximoEspecial, ajusteAlcance;
    private bool shiftAnterior, derechoAnterior, mandoAnterior;

    private bool dashActivo;
    private float finDash;
    private Vector2 direccionDash;

    private Bala BalaBase => bulletPrefab != null ? bulletPrefab.GetComponent<Bala>() : null;

    public bool EsEscopetero { get; private set; }
    public bool EspecialDesbloqueado { get; private set; }
    public string NombreEspecial => EsEscopetero ? "Onda" : "Dash";
    public string DescripcionEspecial => EsEscopetero
        ? "Una onda empuja a todos los enemigos que te rodean."
        : "Embestida rápida durante la que eres invulnerable.";
    public float RecargaEspecialRestante => Mathf.Max(0f, proximoEspecial - Time.time);

    // Lectura para las estadísticas de la tienda
    public float VelocidadMaxima => velocidadMaxima;
    public float Aceleracion => aceleracion;
    public float DisparosPorSegundo => disparosPorSegundo;
    public float EscalaBala => escalaBala;
    public int PerforacionTotal => (BalaBase != null ? BalaBase.MaxEnemigosBase : 0) + perforacionExtra;
    public float EmpujeTotal => (BalaBase != null ? BalaBase.FuerzaEmpujeBase : 0f) + empujeExtra;
    public float AlcanceTotal => Mathf.Max(0.3f, (BalaBase != null ? BalaBase.AlcanceBase : 0f) + alcanceExtra + ajusteAlcance);

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        salud = GetComponent<SaludJugador>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();

        EsEscopetero = Ajustes.PersonajeElegido == 1;
        EspecialDesbloqueado = !Ajustes.JefesActivados;   // sin jefes, el especial viene de serie
        if (EsEscopetero)
        {
            disparosPorSegundo = disparosPorSegundoEscopeta;
            escalaBala = escalaPerdigon;
            empujeExtra += empujeBaseEscopeta;
            if (BalaBase != null) ajusteAlcance = alcanceEscopeta - BalaBase.AlcanceBase;
        }
    }

    private void Start()
    {
        if (EsEscopetero && spriteEscopetero != null)
        {
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.sprite = spriteEscopetero;
        }

        Ajustes.Tintar(gameObject, Ajustes.PaletaActual.tanque);
        gameObject.AddComponent<SombraProyectada>();

    }

    public void OnMove(InputValue value)
    {
        movimiento = value.Get<Vector2>().normalized;
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        // Apuntado: stick derecho si lo último que tocaste fue el mando, ratón en caso contrario
        Vector2 direccion;
        if (EntradaJuego.UsandoMando || Mouse.current == null)
        {
            Vector2 stick = EntradaJuego.ApuntadoMando;
            if (stick.sqrMagnitude > 0.0001f) direccionApuntado = stick.normalized;
            direccion = direccionApuntado;   // al soltar el stick se mantiene la última dirección
        }
        else
        {
            Vector3 posicionMouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            direccion = posicionMouse - transform.position;
            if (direccion.sqrMagnitude > 0.0001f) direccionApuntado = direccion.normalized;
        }

        float angulo = Mathf.Atan2(direccion.y, direccion.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angulo + offsetRotacion);

        // Especial: Shift o clic derecho (flanco detectado a mano: no depende del modo de actualización del Input System)
        bool shiftAhora = EntradaJuego.EspecialTeclado;
        bool derechoAhora = EntradaJuego.EspecialRaton;
        bool mandoAhora = EntradaJuego.EspecialMando;   // A, LT o LB
        bool pulsado = (shiftAhora && !shiftAnterior) || (derechoAhora && !derechoAnterior) || (mandoAhora && !mandoAnterior);
        shiftAnterior = shiftAhora;
        derechoAnterior = derechoAhora;
        mandoAnterior = mandoAhora;

        if (pulsado)
        {
            if (!EspecialDesbloqueado)
                Debug.Log("Especial: BLOQUEADO (jefes activados = " + Ajustes.JefesActivados + "). Cómpralo en la tienda con un punto especial.");
            else if (Time.time < proximoEspecial)
                Debug.Log("Especial: en recarga, quedan " + RecargaEspecialRestante.ToString("0.0") + " s");
            else
            {
                Debug.Log("Especial activado: " + NombreEspecial);
                ActivarEspecial();
            }
        }

        if ((EntradaJuego.DisparoRaton || EntradaJuego.DisparoMando) && Time.time >= proximoDisparo)
        {
            Disparar();
            proximoDisparo = Time.time + 1f / disparosPorSegundo;
        }
    }

    private void ActivarEspecial()
    {
        if (EsEscopetero)
        {
            OndaEmpuje.Lanzar(transform, radioOnda, duracionOnda, fuerzaOnda, Ajustes.PaletaActual.tanque);
            proximoEspecial = Time.time + recargaOnda;
        }
        else
        {
            direccionDash = movimiento.sqrMagnitude > 0.01f ? movimiento : direccionApuntado;
            dashActivo = true;
            finDash = Time.time + duracionDash;
            proximoEspecial = Time.time + recargaDash;
            if (salud != null) salud.HacerInvulnerable(invulnerabilidadDash);
        }
    }

    private void Disparar()
    {
        int n = EsEscopetero ? Mathf.Max(1, perdigones) : 1;

        for (int i = 0; i < n; i++)
        {
            float desvio = 0f;
            float alcanceAjuste = alcanceExtra + ajusteAlcance;

            if (n > 1)
            {
                desvio = Mathf.Lerp(-anguloDispersion / 2f, anguloDispersion / 2f, i / (n - 1f))
                         + Random.Range(-2.5f, 2.5f);
                alcanceAjuste += Random.Range(-0.35f, 0.35f);   // los perdigones no llegan todos igual de lejos
            }

            GameObject obj = Instantiate(bulletPrefab, rb.position,
                                         transform.rotation * Quaternion.Euler(0f, 0f, desvio));
            Bala bala = obj.GetComponent<Bala>();
            if (bala != null) bala.Configurar(escalaBala, perforacionExtra, empujeExtra, alcanceAjuste);
        }

        ReproducirSonidoDisparo();
    }

    private void FixedUpdate()
    {
        if (dashActivo)
        {
            if (Time.time < finDash)
            {
                rb.linearVelocity = direccionDash * velocidadDash;
            }
            else
            {
                dashActivo = false;
                rb.linearVelocity = Vector2.ClampMagnitude(rb.linearVelocity, velocidadMaxima);
            }
        }
        else
        {
            Vector2 velocidadObjetivo = movimiento * velocidadMaxima;
            float velocidadCambio = movimiento.magnitude > 0 ? aceleracion : frenado;

            rb.linearVelocity = Vector2.MoveTowards(
                rb.linearVelocity, velocidadObjetivo, velocidadCambio * Time.fixedDeltaTime);
        }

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

    // ---- Mejoras (las llama la tienda) ----
    public void MejorarVelocidad(float cantidad) { velocidadMaxima += cantidad; }
    public void MejorarAceleracion(float cantidad) { aceleracion += cantidad; frenado += cantidad * 0.75f; }
    public void MejorarPerforacion(int cantidad) { perforacionExtra += cantidad; }
    public void MejorarTamanoBalas(float factor) { escalaBala *= factor; }
    public void MejorarCadencia(float cantidad) { disparosPorSegundo += cantidad; }
    public void MejorarEmpuje(float cantidad) { empujeExtra += cantidad; }
    public void MejorarAlcance(float cantidad) { alcanceExtra += cantidad; }
    public void DesbloquearEspecial() { EspecialDesbloqueado = true; }
}