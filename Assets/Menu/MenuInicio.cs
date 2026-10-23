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

    private GameObject panelPrincipal, panelAjustes;
    private TMP_Text textoPaleta, textoVolumen;
    private Image[] muestras;
    private Slider slider;
    private AudioSource audioSource;

    private void Awake()
    {
        Time.timeScale = 1f;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        AsegurarEventSystem();
        ConstruirUI();
        ActualizarPaleta();
        ActualizarVolumen();
        MostrarAjustes(false);
    }

    private void Update()
    {
        if (panelAjustes.activeSelf && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            MostrarAjustes(false);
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

    private void MostrarAjustes(bool mostrar)
    {
        panelPrincipal.SetActive(!mostrar);
        panelAjustes.SetActive(mostrar);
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

        // ---------- Pantalla principal ----------
        RectTransform rp = Crear("Principal", canvasGO.transform);
        Estirar(rp);
        panelPrincipal = rp.gameObject;

        TMP_Text tit = CrearTexto("Titulo", rp, titulo, 130, colorAcento, new Vector2(0f, 230f), new Vector2(1500f, 180f));
        tit.fontStyle = FontStyles.Bold;

        Button empezar = CrearBotonConTexto("Empezar", rp, "EMPEZAR", new Vector2(0f, -40f), new Vector2(520f, 110f), 48);
        empezar.onClick.AddListener(Empezar);

        Button ajustes = CrearBotonConTexto("Ajustes", rp, "AJUSTES", new Vector2(0f, -180f), new Vector2(520f, 110f), 48);
        ajustes.onClick.AddListener(() => MostrarAjustes(true));

        // ---------- Pantalla de ajustes ----------
        RectTransform ra = Crear("Ajustes", canvasGO.transform);
        Estirar(ra);
        panelAjustes = ra.gameObject;

        Image panel = CrearImagen("Panel", ra, colorPanel);
        Colocar(panel.rectTransform, Vector2.zero, new Vector2(1000f, 760f));
        Outline bordePanel = panel.gameObject.AddComponent<Outline>();
        bordePanel.effectColor = new Color(colorAcento.r, colorAcento.g, colorAcento.b, 0.45f);
        bordePanel.effectDistance = new Vector2(2f, -2f);
        Transform p = panel.transform;

        TMP_Text tAjustes = CrearTexto("TituloAjustes", p, "AJUSTES", 64, colorAcento, new Vector2(0f, 310f), new Vector2(800f, 90f));
        tAjustes.fontStyle = FontStyles.Bold;

        Color gris = new Color(0.55f, 0.65f, 0.7f);
        CrearTexto("LblPaleta", p, "PALETA DE COLORES", 30, gris, new Vector2(0f, 215f), new Vector2(800f, 40f));

        // Selector de paleta
        Button izq = CrearBotonConTexto("PaletaAnterior", p, "<", new Vector2(-330f, 140f), new Vector2(90f, 90f), 56);
        Button der = CrearBotonConTexto("PaletaSiguiente", p, ">", new Vector2(330f, 140f), new Vector2(90f, 90f), 56);
        izq.GetComponentInChildren<TMP_Text>().richText = false;   // para que "<" no se interprete como etiqueta
        der.GetComponentInChildren<TMP_Text>().richText = false;
        izq.onClick.AddListener(() => CambiarPaleta(-1));
        der.onClick.AddListener(() => CambiarPaleta(1));

        textoPaleta = CrearTexto("NombrePaleta", p, "", 52, Color.white, new Vector2(0f, 140f), new Vector2(520f, 110f));

        // Muestras: 4 de fondo, 1 de tanque, 1 de enemigos
        float[] xs = { -240f, -160f, -80f, 0f, 140f, 240f };
        muestras = new Image[6];
        for (int i = 0; i < muestras.Length; i++)
        {
            Image m = CrearImagen("Muestra" + i, p, Color.white);
            Colocar(m.rectTransform, new Vector2(xs[i], 50f), new Vector2(64f, 64f));
            Outline o = m.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(1f, 1f, 1f, 0.5f);
            o.effectDistance = new Vector2(2f, -2f);
            muestras[i] = m;
        }
        CrearTexto("LblFondo", p, "Fondo", 22, gris, new Vector2(-120f, 0f), new Vector2(160f, 30f));
        CrearTexto("LblTanque", p, "Tanque", 22, gris, new Vector2(140f, 0f), new Vector2(110f, 30f));
        CrearTexto("LblEnemigos", p, "Enemigos", 22, gris, new Vector2(240f, 0f), new Vector2(110f, 30f));

        // Volumen
        textoVolumen = CrearTexto("TextoVolumen", p, "", 34, Color.white, new Vector2(0f, -110f), new Vector2(800f, 50f));
        slider = CrearSlider(p, new Vector2(0f, -190f), new Vector2(640f, 60f));
        slider.onValueChanged.AddListener(AlCambiarVolumen);

        EventTrigger trigger = slider.gameObject.AddComponent<EventTrigger>();
        EventTrigger.Entry soltar = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        soltar.callback.AddListener(_ => ProbarSonido());
        trigger.triggers.Add(soltar);

        Button volver = CrearBotonConTexto("Volver", p, "VOLVER", new Vector2(0f, -300f), new Vector2(400f, 90f), 44);
        volver.onClick.AddListener(() => MostrarAjustes(false));
    }

    private Slider CrearSlider(Transform padre, Vector2 pos, Vector2 dim)
    {
        RectTransform raiz = Crear("SliderVolumen", padre);
        Colocar(raiz, pos, dim);

        // Imagen invisible para que se pueda hacer clic en toda la zona
        Image zona = raiz.gameObject.AddComponent<Image>();
        zona.color = new Color(0f, 0f, 0f, 0f);

        Slider s = raiz.gameObject.AddComponent<Slider>();

        // Barra de fondo (delgada)
        Image barra = CrearImagen("Barra", raiz, colorBoton);
        barra.rectTransform.anchorMin = new Vector2(0f, 0.35f);
        barra.rectTransform.anchorMax = new Vector2(1f, 0.65f);
        barra.rectTransform.offsetMin = barra.rectTransform.offsetMax = Vector2.zero;

        // Relleno
        RectTransform areaRelleno = Crear("AreaRelleno", raiz);
        areaRelleno.anchorMin = new Vector2(0f, 0.35f);
        areaRelleno.anchorMax = new Vector2(1f, 0.65f);
        areaRelleno.offsetMin = areaRelleno.offsetMax = Vector2.zero;

        Image relleno = CrearImagen("Relleno", areaRelleno, colorAcento);
        Estirar(relleno.rectTransform);

        // Tirador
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
        cb.selectedColor = colorBoton;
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