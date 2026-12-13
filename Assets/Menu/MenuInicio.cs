using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MenuInicio : MonoBehaviour
{
    [Header("Escenas")]
    [SerializeField] private string escenaJuego = "Juego";

    [Header("Textos")]
    [SerializeField] private string titulo = "MI JUEGO";

    [Header("Sonido de prueba (opcional, suena al soltar el slider)")]
    [SerializeField] private AudioClip sonidoPrueba;

    [Header("Colores de la interfaz")]
    [SerializeField] private Color colorPanel = new Color(0.02f, 0.07f, 0.1f, 0.92f);
    [SerializeField] private Color colorBoton = new Color(0.04f, 0.14f, 0.2f, 1f);
    [SerializeField] private Color colorAcento = new Color(0.35f, 0.95f, 1f, 1f);
    [SerializeField] private Color colorOro = new Color(1f, 0.85f, 0.3f, 1f);

    private static readonly string[] NombresPj = { "TANQUE", "ESCOPETERO" };
    private static readonly string[] DescripcionesPj =
    {
        "Disparo continuo de largo alcance.\n<color=#5AF2D8>Especial: DASH</color>\nUna embestida rápida durante la que eres invulnerable.",
        "Escopeta de muy corto alcance: varios perdigones por disparo.\n<color=#5AF2D8>Especial: ONDA</color>\nEmpuja a todos los enemigos que te rodean.",
    };

    private GameObject panelPrincipal, panelAjustes, panelPersonajes;
    private TMP_Text textoPaleta, textoVolumen, textoJefes, textoDescJefes;
    private TMP_Text textoNombrePj, textoDescPj, textoEstadoPj, textoMejorTiempo;
    private Image[] muestras;
    private Slider slider;
    private Button botonEmpezar, botonPaletaIzq, botonPjIzq;
    private AudioSource audioSource;
    private int personajeVista;

    private void Awake()
    {
        Time.timeScale = 1f;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        personajeVista = Ajustes.PersonajeElegido;

        AsegurarEventSystem();
        ConstruirUI();
        ActualizarPaleta();
        ActualizarVolumen();
        ActualizarJefes();
        Mostrar(0);
    }

    private void Update()
    {
        bool atras = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) || EntradaJuego.CerrarPulsado;
        if (!panelPrincipal.activeSelf && atras) Mostrar(0);

        // Con mando siempre hay un botón seleccionado en el panel visible
        Button inicial = panelPrincipal.activeSelf ? botonEmpezar : (panelAjustes.activeSelf ? botonPaletaIzq : botonPjIzq);
        EntradaJuego.AsegurarSeleccion(inicial != null ? inicial.gameObject : null);
    }

    // Acciones ----------------------------------------------------------------

    private void Empezar()
    {
        if (!Application.CanStreamedLevelBeLoaded(escenaJuego))
        {
            Debug.LogError("MenuInicio: la escena '" + escenaJuego + "' no existe o no está en Build Settings.");
            return;
        }
        SceneManager.LoadScene(escenaJuego);
    }

    // 0 = principal, 1 = ajustes, 2 = personajes
    private void Mostrar(int panel)
    {
        panelPrincipal.SetActive(panel == 0);
        panelAjustes.SetActive(panel == 1);
        panelPersonajes.SetActive(panel == 2);
        if (panel == 2) ActualizarPersonaje();
    }

    private void CambiarPaleta(int delta)
    {
        int n = Ajustes.Paletas.Length;
        Ajustes.IndicePaleta = (Ajustes.IndicePaleta + delta + n) % n;
        ActualizarPaleta();
    }

    private void ActualizarPaleta()
    {
        PaletaColores p = Ajustes.PaletaActual;
        textoPaleta.text = p.nombre.ToUpper() +
            "\n<size=55%><color=#8aa0a8>" + (Ajustes.IndicePaleta + 1) + " / " + Ajustes.Paletas.Length + "</color></size>";

        muestras[0].color = p.fondoOscuro;
        muestras[1].color = p.fondoMedio;
        muestras[2].color = p.fondoBrillo;
        muestras[3].color = p.fondoAcento;
        muestras[4].color = p.tanque;
        muestras[5].color = p.enemigos;
    }

    private void AlCambiarVolumen(float v)
    {
        Ajustes.VolumenEfectos = v;
        ActualizarTextoVolumen();
    }

    private void ActualizarVolumen()
    {
        slider.SetValueWithoutNotify(Ajustes.VolumenEfectos);
        ActualizarTextoVolumen();
    }

    private void ActualizarTextoVolumen()
    {
        textoVolumen.text = "EFECTOS DE SONIDO: " + Mathf.RoundToInt(Ajustes.VolumenEfectos * 100f) + "%";
    }

    private void ProbarSonido()
    {
        if (sonidoPrueba != null) audioSource.PlayOneShot(sonidoPrueba, Ajustes.VolumenEfectos);
    }

    private void AlternarJefes()
    {
        Ajustes.JefesActivados = !Ajustes.JefesActivados;
        ActualizarJefes();
    }

    private void ActualizarJefes()
    {
        bool activos = Ajustes.JefesActivados;
        textoJefes.text = "JEFES: " + (activos ? "ACTIVADOS" : "DESACTIVADOS");
        textoDescJefes.text = activos
            ? "Los jefes aparecen con la nuke y dan puntos especiales"
            : "Sin jefes, el especial del personaje viene desbloqueado";
    }

    private void CambiarPersonaje(int delta)
    {
        int n = NombresPj.Length;
        personajeVista = (personajeVista + delta + n) % n;
        ActualizarPersonaje();
    }

    private void ActualizarPersonaje()
    {
        bool desbloqueado = personajeVista == 0 || Ajustes.EscopeteroDesbloqueado;
        if (desbloqueado) Ajustes.PersonajeElegido = personajeVista;   // al verlo, queda elegido

        textoNombrePj.text = NombresPj[personajeVista];
        textoNombrePj.color = desbloqueado ? Color.white : new Color(0.5f, 0.55f, 0.58f);
        textoDescPj.text = DescripcionesPj[personajeVista];

        if (desbloqueado)
        {
            textoEstadoPj.text = "ELEGIDO";
            textoEstadoPj.color = colorAcento;
        }
        else
        {
            textoEstadoPj.text = "BLOQUEADO\n<size=65%>Sobrevive " + Cronometro.Formatear(Ajustes.TiempoDesbloqueoEscopetero) +
                                 " en una partida para desbloquearlo</size>";
            textoEstadoPj.color = new Color(1f, 0.45f, 0.45f);
        }

        float mejor = Ajustes.MejorTiempo;
        textoMejorTiempo.text = "Mejor tiempo: " + (mejor > 0f ? Cronometro.Formatear(mejor) : "--:--");
    }

    // Construcción -------------------------------------------------------------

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

    private void ConstruirUI()
    {
        GameObject canvasGO = new GameObject("CanvasMenu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Color gris = new Color(0.55f, 0.65f, 0.7f);

        // ---------- Pantalla principal ----------
        RectTransform rp = Crear("Principal", canvasGO.transform);
        Estirar(rp);
        panelPrincipal = rp.gameObject;

        TMP_Text tit = CrearTexto("Titulo", rp, titulo, 130, colorAcento, new Vector2(0f, 250f), new Vector2(1500f, 180f));
        tit.fontStyle = FontStyles.Bold;

        Button empezar = CrearBotonConTexto("Empezar", rp, "EMPEZAR", new Vector2(0f, -10f), new Vector2(520f, 110f), 48);
        empezar.onClick.AddListener(Empezar);
        botonEmpezar = empezar;

        Button personaje = CrearBotonConTexto("Personaje", rp, "PERSONAJE", new Vector2(0f, -140f), new Vector2(520f, 110f), 48);
        personaje.onClick.AddListener(() => Mostrar(2));

        Button ajustes = CrearBotonConTexto("Ajustes", rp, "AJUSTES", new Vector2(0f, -270f), new Vector2(520f, 110f), 48);
        ajustes.onClick.AddListener(() => Mostrar(1));

        // ---------- Ajustes ----------
        RectTransform ra = Crear("Ajustes", canvasGO.transform);
        Estirar(ra);
        panelAjustes = ra.gameObject;

        Transform p = CrearPanel(ra, new Vector2(1000f, 900f));

        TMP_Text tAjustes = CrearTexto("TituloAjustes", p, "AJUSTES", 64, colorAcento, new Vector2(0f, 385f), new Vector2(800f, 90f));
        tAjustes.fontStyle = FontStyles.Bold;

        CrearTexto("LblPaleta", p, "PALETA DE COLORES", 30, gris, new Vector2(0f, 300f), new Vector2(800f, 40f));

        Button izq = CrearBotonConTexto("PaletaAnterior", p, "<", new Vector2(-330f, 225f), new Vector2(90f, 90f), 56);
        Button der = CrearBotonConTexto("PaletaSiguiente", p, ">", new Vector2(330f, 225f), new Vector2(90f, 90f), 56);
        izq.GetComponentInChildren<TMP_Text>().richText = false;
        der.GetComponentInChildren<TMP_Text>().richText = false;
        izq.onClick.AddListener(() => CambiarPaleta(-1));
        botonPaletaIzq = izq;
        der.onClick.AddListener(() => CambiarPaleta(1));

        textoPaleta = CrearTexto("NombrePaleta", p, "", 52, Color.white, new Vector2(0f, 225f), new Vector2(520f, 110f));

        float[] xs = { -240f, -160f, -80f, 0f, 140f, 240f };
        muestras = new Image[6];
        for (int i = 0; i < muestras.Length; i++)
        {
            Image m = CrearImagen("Muestra" + i, p, Color.white);
            Colocar(m.rectTransform, new Vector2(xs[i], 135f), new Vector2(64f, 64f));
            Outline o = m.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(1f, 1f, 1f, 0.5f);
            o.effectDistance = new Vector2(2f, -2f);
            muestras[i] = m;
        }
        CrearTexto("LblFondo", p, "Fondo", 22, gris, new Vector2(-120f, 85f), new Vector2(160f, 30f));
        CrearTexto("LblTanque", p, "Tanque", 22, gris, new Vector2(140f, 85f), new Vector2(110f, 30f));
        CrearTexto("LblEnemigos", p, "Enemigos", 22, gris, new Vector2(240f, 85f), new Vector2(110f, 30f));

        textoVolumen = CrearTexto("TextoVolumen", p, "", 34, Color.white, new Vector2(0f, 10f), new Vector2(800f, 50f));
        slider = CrearSlider(p, new Vector2(0f, -55f), new Vector2(640f, 60f));
        slider.onValueChanged.AddListener(AlCambiarVolumen);

        EventTrigger trigger = slider.gameObject.AddComponent<EventTrigger>();
        EventTrigger.Entry soltar = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        soltar.callback.AddListener(_ => ProbarSonido());
        trigger.triggers.Add(soltar);

        // Jefes
        Button jefes = CrearBotonConTexto("Jefes", p, "", new Vector2(0f, -170f), new Vector2(640f, 80f), 36);
        textoJefes = jefes.GetComponentInChildren<TMP_Text>();
        jefes.onClick.AddListener(AlternarJefes);
        textoDescJefes = CrearTexto("DescJefes", p, "", 24, gris, new Vector2(0f, -235f), new Vector2(900f, 40f));

        Button volver = CrearBotonConTexto("Volver", p, "VOLVER", new Vector2(0f, -340f), new Vector2(400f, 90f), 44);
        volver.onClick.AddListener(() => Mostrar(0));

        // ---------- Personajes ----------
        RectTransform rpj = Crear("Personajes", canvasGO.transform);
        Estirar(rpj);
        panelPersonajes = rpj.gameObject;

        Transform q = CrearPanel(rpj, new Vector2(1000f, 780f));

        TMP_Text tPj = CrearTexto("TituloPj", q, "PERSONAJE", 64, colorAcento, new Vector2(0f, 310f), new Vector2(800f, 90f));
        tPj.fontStyle = FontStyles.Bold;

        Button izqPj = CrearBotonConTexto("PjAnterior", q, "<", new Vector2(-330f, 190f), new Vector2(90f, 90f), 56);
        Button derPj = CrearBotonConTexto("PjSiguiente", q, ">", new Vector2(330f, 190f), new Vector2(90f, 90f), 56);
        izqPj.GetComponentInChildren<TMP_Text>().richText = false;
        derPj.GetComponentInChildren<TMP_Text>().richText = false;
        izqPj.onClick.AddListener(() => CambiarPersonaje(-1));
        botonPjIzq = izqPj;
        derPj.onClick.AddListener(() => CambiarPersonaje(1));

        textoNombrePj = CrearTexto("NombrePj", q, "", 64, Color.white, new Vector2(0f, 190f), new Vector2(520f, 100f));
        textoNombrePj.fontStyle = FontStyles.Bold;

        textoEstadoPj = CrearTexto("EstadoPj", q, "", 34, colorAcento, new Vector2(0f, 95f), new Vector2(900f, 100f));
        textoDescPj = CrearTexto("DescPj", q, "", 32, Color.white, new Vector2(0f, -55f), new Vector2(820f, 220f));
        textoMejorTiempo = CrearTexto("MejorTiempo", q, "", 30, colorOro, new Vector2(0f, -200f), new Vector2(800f, 40f));

        Button volverPj = CrearBotonConTexto("VolverPj", q, "VOLVER", new Vector2(0f, -300f), new Vector2(400f, 90f), 44);
        volverPj.onClick.AddListener(() => Mostrar(0));
    }

    private Transform CrearPanel(Transform padre, Vector2 tamano)
    {
        Image panel = CrearImagen("Panel", padre, colorPanel);
        Colocar(panel.rectTransform, Vector2.zero, tamano);
        Outline borde = panel.gameObject.AddComponent<Outline>();
        borde.effectColor = new Color(colorAcento.r, colorAcento.g, colorAcento.b, 0.45f);
        borde.effectDistance = new Vector2(2f, -2f);
        return panel.transform;
    }

    private Slider CrearSlider(Transform padre, Vector2 pos, Vector2 dim)
    {
        RectTransform raiz = Crear("SliderVolumen", padre);
        Colocar(raiz, pos, dim);

        Image zona = raiz.gameObject.AddComponent<Image>();
        zona.color = new Color(0f, 0f, 0f, 0f);

        Slider s = raiz.gameObject.AddComponent<Slider>();

        Image barra = CrearImagen("Barra", raiz, colorBoton);
        barra.rectTransform.anchorMin = new Vector2(0f, 0.35f);
        barra.rectTransform.anchorMax = new Vector2(1f, 0.65f);
        barra.rectTransform.offsetMin = barra.rectTransform.offsetMax = Vector2.zero;

        RectTransform areaRelleno = Crear("AreaRelleno", raiz);
        areaRelleno.anchorMin = new Vector2(0f, 0.35f);
        areaRelleno.anchorMax = new Vector2(1f, 0.65f);
        areaRelleno.offsetMin = areaRelleno.offsetMax = Vector2.zero;

        Image relleno = CrearImagen("Relleno", areaRelleno, colorAcento);
        Estirar(relleno.rectTransform);

        RectTransform areaHandle = Crear("AreaHandle", raiz);
        Estirar(areaHandle);
        areaHandle.offsetMin = new Vector2(18f, 0f);
        areaHandle.offsetMax = new Vector2(-18f, 0f);

        Image handle = CrearImagen("Handle", areaHandle, Color.white);
        RectTransform rh = handle.rectTransform;
        rh.anchorMin = new Vector2(0f, 0f);
        rh.anchorMax = new Vector2(0f, 1f);
        rh.pivot = new Vector2(0.5f, 0.5f);
        rh.sizeDelta = new Vector2(36f, 0f);
        rh.anchoredPosition = Vector2.zero;

        s.fillRect = relleno.rectTransform;
        s.handleRect = rh;
        s.targetGraphic = handle;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f;
        s.maxValue = 1f;
        s.wholeNumbers = false;

        // Que se vea cuándo el mando tiene seleccionado el slider
        ColorBlock cbs = s.colors;
        cbs.highlightedColor = colorAcento;
        cbs.selectedColor = colorAcento;
        s.colors = cbs;
        return s;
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

    private Button CrearBotonConTexto(string nombre, Transform padre, string texto, Vector2 pos, Vector2 dim, float tamTexto)
    {
        Image img = CrearImagen(nombre, padre, Color.white);
        Colocar(img.rectTransform, pos, dim);

        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;

        ColorBlock cb = b.colors;
        cb.normalColor = colorBoton;
        cb.highlightedColor = Color.Lerp(colorBoton, Color.white, 0.18f);
        cb.pressedColor = Color.Lerp(colorBoton, Color.black, 0.25f);
        cb.selectedColor = Color.Lerp(colorBoton, Color.white, 0.18f);
        cb.disabledColor = Color.Lerp(colorBoton, Color.black, 0.45f);
        cb.fadeDuration = 0.05f;
        b.colors = cb;

        Outline borde = img.gameObject.AddComponent<Outline>();
        borde.effectColor = new Color(colorAcento.r, colorAcento.g, colorAcento.b, 0.55f);
        borde.effectDistance = new Vector2(2f, -2f);

        CrearTexto("Texto", b.transform, texto, tamTexto, Color.white, Vector2.zero, dim - new Vector2(20f, 10f));
        return b;
    }
}