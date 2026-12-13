using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(TiendaMejoras))]
public class TiendaUI : MonoBehaviour
{
    [Header("Colores")]
    [SerializeField] private Color colorFondo = new Color(0.01f, 0.04f, 0.07f, 0.85f);
    [SerializeField] private Color colorPanel = new Color(0.03f, 0.09f, 0.13f, 0.95f);
    [SerializeField] private Color colorTarjeta = new Color(0.04f, 0.14f, 0.2f, 1f);
    [SerializeField] private Color colorNuke = new Color(0.4f, 0.08f, 0.08f, 1f);
    [SerializeField] private Color colorEspecial = new Color(0.26f, 0.13f, 0.38f, 1f);
    [SerializeField] private Color colorAcento = new Color(0.35f, 0.95f, 1f, 1f);
    [SerializeField] private Color colorPuntos = new Color(1f, 0.85f, 0.3f, 1f);
    [SerializeField] private Color colorSinFondos = new Color(1f, 0.4f, 0.4f, 1f);

    [Header("Distribución")]
    [SerializeField] private float desplazamientoX = 280f;

    [Header("Estadísticas")]
    [SerializeField] private bool visibleAlInicio = false;

    private class Tarjeta
    {
        public Button boton;
        public TMP_Text nombre, nivel, descripcion, coste;
    }

    private TiendaMejoras tienda;
    private movimientotanque tanque;
    private SaludJugador salud;

    private GameObject raiz, panelStats;
    private RectTransform contenido;
    private Tarjeta[] tarjetas;
    private TMP_Text textoPuntos, etiquetaReroll, etiquetaNuke, subtextoNuke, textoDash, textoCosteDash;
    private TMP_Text colNombres, colNiveles, colValores;
    private Button botonReroll, botonNuke, botonDash;
    private bool statsVisibles;
    private bool modoPrevio;
    private TMP_Text textoAyuda;
    private float proximoRefresco;

    private void Awake()
    {
        tienda = GetComponent<TiendaMejoras>();
        statsVisibles = visibleAlInicio;
        AsegurarEventSystem();
        ConstruirUI();
        raiz.SetActive(false);
    }

    private void OnEnable()
    {
        tienda.Cambio += Refrescar;
        tienda.AbiertaCambiada += Mostrar;
    }

    private void OnDisable()
    {
        tienda.Cambio -= Refrescar;
        tienda.AbiertaCambiada -= Mostrar;
    }

    private void Mostrar(bool abierta)
    {
        raiz.SetActive(abierta);
        if (!abierta) EntradaJuego.Deseleccionar();
    }

    private void Update()
    {
        if ((Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) || EntradaJuego.EstadisticasPulsado)
            AlternarEstadisticas();

        if (tienda.Abierta)
        {
            // Si cambias entre ratón y mando, se actualizan los textos de ayuda
            if (EntradaJuego.UsandoMando != modoPrevio)
            {
                modoPrevio = EntradaJuego.UsandoMando;
                Refrescar();
            }
            EntradaJuego.AsegurarSeleccion(PrimerBotonUtil());
        }

        if (statsVisibles && Time.unscaledTime >= proximoRefresco)
        {
            proximoRefresco = Time.unscaledTime + 0.2f;
            ActualizarEstadisticas();
        }
    }

    private void AlternarEstadisticas()
    {
        statsVisibles = !statsVisibles;
        panelStats.SetActive(statsVisibles);
        contenido.anchoredPosition = new Vector2(statsVisibles ? desplazamientoX : 0f, 0f);
        if (statsVisibles) ActualizarEstadisticas();
    }

    private void AsegurarEventSystem()
    {
        EventSystem es = FindFirstObjectByType<EventSystem>();
        if (es == null) es = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();

        foreach (BaseInputModule m in es.GetComponents<BaseInputModule>())
        {
            if (m is InputSystemUIInputModule) continue;
            m.enabled = false;
            Destroy(m);
        }

        if (es.GetComponent<InputSystemUIInputModule>() == null)
            es.gameObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    // Construcción -----------------------------------------------------------

    private void ConstruirUI()
    {
        GameObject canvasGO = new GameObject("CanvasTienda", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Image fondo = CrearImagen("Fondo", canvasGO.transform, colorFondo);
        Estirar(fondo.rectTransform);
        raiz = fondo.gameObject;

        ConstruirPanelEstadisticas(canvasGO.transform);

        contenido = Crear("Contenido", raiz.transform);
        Colocar(contenido, new Vector2(statsVisibles ? desplazamientoX : 0f, 0f), Vector2.zero);
        Transform c = contenido;

        TMP_Text titulo = CrearTexto("Titulo", c, "TIENDA", 64, colorAcento, new Vector2(0, 440), new Vector2(800, 90));
        titulo.fontStyle = FontStyles.Bold;
        textoPuntos = CrearTexto("Puntos", c, "", 40, colorPuntos, new Vector2(0, 370), new Vector2(1000, 60));
        textoAyuda = CrearTexto("Ayuda", c, "ESPACIO para cerrar  ·  TAB para estadísticas", 26,
                   new Color(0.55f, 0.65f, 0.7f), new Vector2(0, -515), new Vector2(1000, 40));

        tarjetas = new Tarjeta[tienda.Ranuras];
        float separacion = 420f;
        for (int i = 0; i < tarjetas.Length; i++)
        {
            float x = (i - (tarjetas.Length - 1) / 2f) * separacion;
            tarjetas[i] = CrearTarjeta(i, c, new Vector2(x, 60f));
        }

        // Mejora especial (dash)
        botonDash = CrearBoton("Dash", c, new Vector2(0, -262), new Vector2(1180, 110), colorEspecial);
        textoDash = CrearTexto("Texto", botonDash.transform,
            "<b>DASH</b>  <size=70%><color=#b9a6d6>" + EntradaJuego.TextoEspecial + "</color></size>\n" +
            "<size=65%>Embestida rápida con invulnerabilidad. Los puntos especiales se ganan derrotando jefes.</size>",
            38, Color.white, new Vector2(-130, 0), new Vector2(800, 100));
        textoDash.alignment = TextAlignmentOptions.Left;
        textoCosteDash = CrearTexto("Coste", botonDash.transform, "", 44, colorPuntos, new Vector2(430, 0), new Vector2(280, 90));
        textoCosteDash.fontStyle = FontStyles.Bold;
        botonDash.onClick.AddListener(() => tienda.ComprarDash());

        botonReroll = CrearBoton("Reroll", c, new Vector2(-260, -400), new Vector2(400, 90), colorTarjeta);
        etiquetaReroll = CrearTexto("Texto", botonReroll.transform, "", 38, Color.white, Vector2.zero, new Vector2(380, 80));
        botonReroll.onClick.AddListener(() => tienda.Reroll());

        botonNuke = CrearBoton("Nuke", c, new Vector2(260, -400), new Vector2(400, 90), colorNuke);
        etiquetaNuke = CrearTexto("Texto", botonNuke.transform, "", 38, Color.white, Vector2.zero, new Vector2(380, 80));
        botonNuke.onClick.AddListener(() => tienda.Nuke());
        subtextoNuke = CrearTexto("SubNuke", c, "", 24, new Color(0.75f, 0.6f, 0.6f), new Vector2(260, -465), new Vector2(640, 36));
    }

    private void ConstruirPanelEstadisticas(Transform padre)
    {
        Image panel = CrearImagen("PanelEstadisticas", padre, colorPanel);
        panelStats = panel.gameObject;
        panelStats.SetActive(statsVisibles);
        Colocar(panel.rectTransform, new Vector2(-660f, 0f), new Vector2(560f, 940f));

        Outline borde = panel.gameObject.AddComponent<Outline>();
        borde.effectColor = new Color(colorAcento.r, colorAcento.g, colorAcento.b, 0.45f);
        borde.effectDistance = new Vector2(2f, -2f);

        TMP_Text titulo = CrearTexto("TituloStats", panel.transform, "ESTADÍSTICAS", 38, colorAcento,
                                     new Vector2(0f, 410f), new Vector2(520f, 60f));
        titulo.fontStyle = FontStyles.Bold;

        colNombres = CrearColumna("Nombres", panel.transform, -150f, 230f, TextAlignmentOptions.TopLeft,
                                  new Color(0.78f, 0.88f, 0.92f));
        colNiveles = CrearColumna("Niveles", panel.transform, 20f, 110f, TextAlignmentOptions.Top,
                                  new Color(0.6f, 0.72f, 0.78f));
        colValores = CrearColumna("Valores", panel.transform, 172.5f, 195f, TextAlignmentOptions.TopRight,
                                  Color.white);
    }

    private TMP_Text CrearColumna(string nombre, Transform padre, float x, float ancho,
                                  TextAlignmentOptions alineacion, Color color)
    {
        TMP_Text t = CrearTexto(nombre, padre, "", 24, color, new Vector2(x, -40f), new Vector2(ancho, 800f));
        t.alignment = alineacion;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    private Tarjeta CrearTarjeta(int indice, Transform padre, Vector2 pos)
    {
        Tarjeta t = new Tarjeta();
        t.boton = CrearBoton("Tarjeta" + indice, padre, pos, new Vector2(380, 460), colorTarjeta);
        Transform p = t.boton.transform;

        t.nombre = CrearTexto("Nombre", p, "", 40, colorAcento, new Vector2(0, 170), new Vector2(340, 60));
        t.nombre.fontStyle = FontStyles.Bold;
        t.nivel = CrearTexto("Nivel", p, "", 26, new Color(0.6f, 0.7f, 0.75f), new Vector2(0, 120), new Vector2(340, 36));
        t.descripcion = CrearTexto("Descripcion", p, "", 32, Color.white, new Vector2(0, 10), new Vector2(330, 160));
        t.coste = CrearTexto("Coste", p, "", 46, colorPuntos, new Vector2(0, -180), new Vector2(340, 70));
        t.coste.fontStyle = FontStyles.Bold;

        int copia = indice;
        t.boton.onClick.AddListener(() => tienda.Comprar(copia));
        return t;
    }

    // Refresco ----------------------------------------------------------------

    // Primer botón de la tienda que se puede pulsar (donde empieza el cursor del mando)
    private GameObject PrimerBotonUtil()
    {
        foreach (Tarjeta t in tarjetas)
            if (t.boton.interactable) return t.boton.gameObject;

        if (botonDash.gameObject.activeSelf && botonDash.interactable) return botonDash.gameObject;
        if (botonReroll.interactable) return botonReroll.gameObject;
        if (botonNuke.interactable) return botonNuke.gameObject;
        return botonReroll.gameObject;
    }

    private void Refrescar()
    {
        if (!tienda.Abierta) return;

        if (textoAyuda != null) textoAyuda.text = EntradaJuego.TextoAyudaTienda;

        textoPuntos.text = "Puntos: " + tienda.Puntos +
    (Ajustes.JefesActivados ? "      Especiales: " + tienda.PuntosEspeciales : "");

        for (int i = 0; i < tarjetas.Length; i++) ActualizarTarjeta(i);
        ActualizarDash();

        int cr = tienda.CosteReroll;
        bool puedeReroll = tienda.PuedePagar(cr);
        etiquetaReroll.text = "REROLL  " + cr;
        etiquetaReroll.color = puedeReroll ? Color.white : colorSinFondos;
        botonReroll.interactable = puedeReroll;

        int cn = tienda.CosteNuke;
        bool bloqueada = tienda.NukeBloqueada;
        bool puedeNuke = tienda.PuedePagar(cn) && !bloqueada;
        etiquetaNuke.text = "NUKE  " + cn;
        etiquetaNuke.color = puedeNuke ? Color.white : colorSinFondos;
        botonNuke.interactable = puedeNuke;

        bool hayJefes = GestorJefes.Instancia != null && Ajustes.JefesActivados;
        bool desbloquea = SpawnerEnemigos.Instancia != null && SpawnerEnemigos.Instancia.HayMasTipos;
        if (bloqueada) subtextoNuke.text = "No disponible mientras haya un jefe";
        else if (hayJefes && desbloquea) subtextoNuke.text = "Invoca un jefe y desbloquea un enemigo";
        else if (hayJefes) subtextoNuke.text = "Borra los enemigos e invoca un jefe";
        else if (desbloquea) subtextoNuke.text = "Borra los enemigos y desbloquea uno nuevo";
        else subtextoNuke.text = "Borra todos los enemigos";

        if (statsVisibles) ActualizarEstadisticas();
    }

    private void ActualizarTarjeta(int i)
    {
        Tarjeta t = tarjetas[i];
        DatosMejora m = tienda.Oferta(i);

        if (m == null)
        {
            t.nombre.text = "-";
            t.nivel.text = "";
            t.descripcion.text = "Sin mejoras disponibles";
            t.coste.text = "";
            t.boton.interactable = false;
            return;
        }

        t.nombre.text = m.nombre.ToUpper();
        t.nivel.text = "Nivel " + m.nivel + (m.MuestraMaximo ? " / " + m.nivelMaximo : "");
        t.descripcion.text = m.Texto;

        int c = m.Coste;
        bool puede = tienda.PuedePagar(c);
        t.coste.text = c.ToString();
        t.coste.color = puede ? colorPuntos : colorSinFondos;
        t.boton.interactable = puede;
    }

    private void ActualizarDash()
    {
        // Sin jefes no hay puntos especiales: el especial viene de serie y el botón se oculta
        bool conJefes = Ajustes.JefesActivados;
        botonDash.gameObject.SetActive(conJefes);
        if (!conJefes) return;

        if (tanque == null) tanque = FindFirstObjectByType<movimientotanque>();
        string nombre = tanque != null ? tanque.NombreEspecial.ToUpper() : "ESPECIAL";
        string desc = tanque != null ? tanque.DescripcionEspecial : "";

        textoDash.text = "<b>" + nombre + "</b>  <size=70%><color=#b9a6d6>" + EntradaJuego.TextoEspecial + "</color></size>\n" +
                         "<size=65%>" + desc + " Los puntos especiales se ganan derrotando jefes.</size>";

        if (tienda.DashComprado)
        {
            textoCosteDash.text = "COMPRADO";
            textoCosteDash.fontSize = 34;
            textoCosteDash.color = colorAcento;
            botonDash.interactable = false;
            return;
        }

        bool puede = tienda.PuntosEspeciales >= tienda.CosteDash;
        textoCosteDash.fontSize = 44;
        textoCosteDash.text = tienda.CosteDash + " ESP";
        textoCosteDash.color = puede ? colorPuntos : colorSinFondos;
        botonDash.interactable = puede;
    }

    // Estadísticas ------------------------------------------------------------

    private void ActualizarEstadisticas()
    {
        if (tanque == null) tanque = FindFirstObjectByType<movimientotanque>();
        if (salud == null) salud = FindFirstObjectByType<SaludJugador>();

        StringBuilder n = new StringBuilder();
        StringBuilder l = new StringBuilder();
        StringBuilder v = new StringBuilder();
        string hex = ColorUtility.ToHtmlStringRGB(colorAcento);
        bool primero = true;

        void Seccion(string titulo)
        {
            if (!primero) { n.Append('\n'); l.Append('\n'); v.Append('\n'); }
            primero = false;
            n.Append("<b><color=#").Append(hex).Append('>').Append(titulo).Append("</color></b>\n");
            l.Append('\n');
            v.Append('\n');
        }

        void Fila(string nombre, string valor, TipoMejora? tipo = null)
        {
            n.Append(nombre).Append('\n');
            l.Append(tipo.HasValue ? TextoNivel(tienda.Buscar(tipo.Value)) : "").Append('\n');
            v.Append(valor).Append('\n');
        }

        if (tanque != null)
        {
            Seccion("MOVIMIENTO");
            Fila("Velocidad", tanque.VelocidadMaxima.ToString("0.0"), TipoMejora.VelocidadMaxima);
            Fila("Aceleración", tanque.Aceleracion.ToString("0.0"), TipoMejora.Aceleracion);

            Seccion("DISPARO");
            Fila("Cadencia", tanque.DisparosPorSegundo.ToString("0.00") + "/s", TipoMejora.Cadencia);
            Fila("Perforación", tanque.PerforacionTotal.ToString(), TipoMejora.Perforacion);
            Fila("Tamaño balas", Mathf.RoundToInt(tanque.EscalaBala * 100f) + "%", TipoMejora.TamanoBalas);
            Fila("Empuje", tanque.EmpujeTotal.ToString("0.0"), TipoMejora.Empuje);
            Fila("Alcance", tanque.AlcanceTotal.ToString("0.0") + " u", TipoMejora.Alcance);
        }

        if (salud != null)
        {
            Seccion("SUPERVIVENCIA");
            Fila("Vida", Mathf.CeilToInt(salud.VidaActual) + " / " + Mathf.CeilToInt(salud.VidaMaxima), TipoMejora.VidaMaxima);
            Fila("Regeneración", salud.Regeneracion.ToString("0.0") + "/s", TipoMejora.Regeneracion);
        }

        if (LimitesCamara.Instancia != null)
        {
            Vector2 area = LimitesCamara.Instancia.AreaObjetivo;
            Seccion("CÁMARA");
            Fila("Área de juego", area.x.ToString("0.0") + " × " + area.y.ToString("0.0"), TipoMejora.TamanoPantalla);
        }

        Seccion("ESPECIAL");
        Fila(tanque != null ? tanque.NombreEspecial : "Especial",
             tanque != null && tanque.EspecialDesbloqueado ? "Activo" : "Bloqueado");
        if (Ajustes.JefesActivados) Fila("Puntos especiales", tienda.PuntosEspeciales.ToString());

        Seccion("PARTIDA");
        Fila("Tiempo", Cronometro.Instancia != null ? Cronometro.Formatear(Cronometro.Instancia.Tiempo) : "-");
        Fila("Nukes usadas", tienda.UsosNuke.ToString());
        Fila("Rerolls usados", tienda.UsosReroll.ToString());

        colNombres.text = n.ToString();
        colNiveles.text = l.ToString();
        colValores.text = v.ToString();
    }

    private string TextoNivel(DatosMejora m)
    {
        if (m == null) return "-";
        if (m.EnMaximo) return "<color=#" + ColorUtility.ToHtmlStringRGB(colorPuntos) + ">MAX</color>";
        return "Nv " + m.nivel + (m.MuestraMaximo ? "/" + m.nivelMaximo : "");
    }

    // Utilidades de UI -------------------------------------------------------

    private static RectTransform Crear(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Colocar(RectTransform rt, Vector2 pos, Vector2 dim)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = dim;
    }

    private static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static Image CrearImagen(string nombre, Transform padre, Color color)
    {
        RectTransform rt = Crear(nombre, padre);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    private static TMP_Text CrearTexto(string nombre, Transform padre, string texto, float tam,
                                       Color color, Vector2 pos, Vector2 dim)
    {
        RectTransform rt = Crear(nombre, padre);
        Colocar(rt, pos, dim);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = texto;
        t.fontSize = tam;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    private Button CrearBoton(string nombre, Transform padre, Vector2 pos, Vector2 dim, Color color)
    {
        Image img = CrearImagen(nombre, padre, Color.white);
        Colocar(img.rectTransform, pos, dim);

        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;

        ColorBlock cb = b.colors;
        cb.normalColor = color;
        cb.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
        cb.pressedColor = Color.Lerp(color, Color.black, 0.25f);
        cb.selectedColor = Color.Lerp(color, Color.white, 0.18f);   // se ve qué botón tiene el cursor del mando
        cb.disabledColor = Color.Lerp(color, Color.black, 0.45f);
        cb.fadeDuration = 0.05f;
        b.colors = cb;

        Outline borde = img.gameObject.AddComponent<Outline>();
        borde.effectColor = new Color(colorAcento.r, colorAcento.g, colorAcento.b, 0.55f);
        borde.effectDistance = new Vector2(2f, -2f);

        return b;
    }
}