using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class PantallaMuerte : MonoBehaviour
{
    [Header("Escenas")]
    [SerializeField] private string escenaMenu = "Menu";

    [Header("Comportamiento")]
    [SerializeField] private bool congelarJuego = true;
    [SerializeField] private float retrasoAparicion = 0.6f;   // segundos de tiempo real entre la muerte y la pantalla
    [SerializeField] private float duracionFundido = 0.5f;

    [Header("Colores")]
    [SerializeField] private Color colorFondo = new Color(0.01f, 0.02f, 0.04f, 0.88f);
    [SerializeField] private Color colorPanel = new Color(0.03f, 0.09f, 0.13f, 0.96f);
    [SerializeField] private Color colorBoton = new Color(0.04f, 0.14f, 0.2f, 1f);
    [SerializeField] private Color colorAcento = new Color(0.35f, 0.95f, 1f, 1f);
    [SerializeField] private Color colorMuerte = new Color(1f, 0.38f, 0.38f, 1f);
    [SerializeField] private Color colorOro = new Color(1f, 0.85f, 0.3f, 1f);

    private SaludJugador salud;
    private CanvasGroup grupo;
    private GameObject raiz;
    private TMP_Text textoTiempo, textoMejor, textoRecord;
    private Button botonReiniciar;
    private float mejorAnterior;
    private bool muerto, mostrando;
    private float espera, fundido;

    private void Awake()
    {
        mejorAnterior = Ajustes.MejorTiempo;   // el récord que había al empezar esta run
        AsegurarEventSystem();
        ConstruirUI();
        raiz.SetActive(false);
    }

    private void Start()
    {
        salud = FindFirstObjectByType<SaludJugador>();
        if (salud != null) salud.Murio += AlMorir;
        else Debug.LogError("PantallaMuerte: no encuentro SaludJugador en la escena.");
    }

    private void OnDestroy()
    {
        if (salud != null) salud.Murio -= AlMorir;
        if (muerto && Time.timeScale == 0f) Time.timeScale = 1f;
    }

    private void Update()
    {
        if (!muerto) return;

        if (!mostrando)
        {
            espera -= Time.unscaledDeltaTime;
            if (espera <= 0f) Mostrar();
            return;
        }

        fundido += Time.unscaledDeltaTime;
        EntradaJuego.AsegurarSeleccion(botonReiniciar.gameObject);   // con mando, el cursor empieza en REINICIAR
        grupo.alpha = Mathf.Clamp01(fundido / Mathf.Max(0.01f, duracionFundido));
    }

    // Muerte --------------------------------------------------------------------

    private void AlMorir()
    {
        if (muerto) return;
        muerto = true;
        espera = retrasoAparicion;

        // Si había una onda en marcha, se corta para que no quede la distorsión congelada
        foreach (OndaEmpuje o in FindObjectsByType<OndaEmpuje>(FindObjectsSortMode.None))
            Destroy(o.gameObject);

        if (congelarJuego) Time.timeScale = 0f;
    }

    private void Mostrar()
    {
        float tiempo = Cronometro.Instancia != null ? Cronometro.Instancia.Tiempo : 0f;
        bool record = tiempo > 0f && tiempo > mejorAnterior + 0.01f;

        if (tiempo > Ajustes.MejorTiempo) Ajustes.MejorTiempo = tiempo;
        float mejor = Mathf.Max(Ajustes.MejorTiempo, tiempo);

        textoTiempo.text = Cronometro.Formatear(tiempo);
        textoMejor.text = Cronometro.Formatear(mejor);
        textoMejor.color = record ? colorOro : Color.white;
        textoRecord.gameObject.SetActive(record);

        mostrando = true;
        fundido = 0f;
        grupo.alpha = 0f;
        raiz.SetActive(true);
    }

    // Botones -------------------------------------------------------------------

    private void Reiniciar()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void IrAlMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(escenaMenu))
        {
            Debug.LogError("PantallaMuerte: la escena '" + escenaMenu + "' no existe o no está en Build Settings.");
            return;
        }
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaMenu);
    }

    // Construcción ----------------------------------------------------------------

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
        GameObject canvasGO = new GameObject("CanvasMuerte", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;   // por encima de la tienda (100) y del cronómetro

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Image fondo = CrearImagen("Fondo", canvasGO.transform, colorFondo);
        Estirar(fondo.rectTransform);
        raiz = fondo.gameObject;
        grupo = raiz.AddComponent<CanvasGroup>();

        Image panel = CrearImagen("Panel", raiz.transform, colorPanel);
        Colocar(panel.rectTransform, Vector2.zero, new Vector2(1040f, 780f));
        Outline bordePanel = panel.gameObject.AddComponent<Outline>();
        bordePanel.effectColor = new Color(colorMuerte.r, colorMuerte.g, colorMuerte.b, 0.5f);
        bordePanel.effectDistance = new Vector2(2f, -2f);
        Transform p = panel.transform;

        Color gris = new Color(0.55f, 0.65f, 0.7f);

        TMP_Text titulo = CrearTexto("Titulo", p, "HAS MUERTO", 92, colorMuerte, new Vector2(0f, 300f), new Vector2(960f, 120f));
        titulo.fontStyle = FontStyles.Bold;

        textoRecord = CrearTexto("Record", p, "¡NUEVO RÉCORD!", 42, colorOro, new Vector2(0f, 215f), new Vector2(800f, 60f));
        textoRecord.fontStyle = FontStyles.Bold;

        CrearTexto("LblTiempo", p, "TIEMPO DE ESTA RUN", 30, gris, new Vector2(0f, 140f), new Vector2(800f, 40f));
        textoTiempo = CrearTexto("Tiempo", p, "00:00", 104, Color.white, new Vector2(0f, 60f), new Vector2(800f, 130f));
        textoTiempo.fontStyle = FontStyles.Bold;

        CrearTexto("LblMejor", p, "MEJOR TIEMPO", 30, gris, new Vector2(0f, -50f), new Vector2(800f, 40f));
        textoMejor = CrearTexto("Mejor", p, "00:00", 68, Color.white, new Vector2(0f, -115f), new Vector2(800f, 90f));
        textoMejor.fontStyle = FontStyles.Bold;

        Button reiniciar = CrearBoton("Reiniciar", p, "REINICIAR", new Vector2(-235f, -270f), new Vector2(430f, 110f), 46);
        reiniciar.onClick.AddListener(Reiniciar);
        botonReiniciar = reiniciar;

        Button menu = CrearBoton("Menu", p, "MENÚ PRINCIPAL", new Vector2(235f, -270f), new Vector2(430f, 110f), 42);
        menu.onClick.AddListener(IrAlMenu);
    }

    // Utilidades de UI ----------------------------------------------------------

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

    private Button CrearBoton(string nombre, Transform padre, string texto, Vector2 pos, Vector2 dim, float tamTexto)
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
