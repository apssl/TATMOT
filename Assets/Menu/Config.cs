using UnityEngine;

public class PaletaColores
{
    public string nombre;
    public Color fondoOscuro, fondoMedio, fondoBrillo, fondoAcento, tanque, enemigos;

    public PaletaColores(string nombre, string oscuro, string medio, string brillo,
                         string acento, string tanque, string enemigos)
    {
        this.nombre = nombre;
        fondoOscuro = H(oscuro);
        fondoMedio = H(medio);
        fondoBrillo = H(brillo);
        fondoAcento = H(acento);
        this.tanque = H(tanque);
        this.enemigos = H(enemigos);
    }

    private static Color H(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}

public static class Ajustes
{
    private const string ClavePaleta = "ajustes_paleta";
    private const string ClaveVolumen = "ajustes_volumen_efectos";

    public static readonly PaletaColores[] Paletas =
    {
        //                     nombre        oscuro     medio      brillo     acento     tanque     enemigos
        new PaletaColores("Aurora",     "#030A12", "#0A6E80", "#5AF2D8", "#1AE68C", "#8FFFE0", "#FF7A59"),
        new PaletaColores("Cian",       "#020810", "#0A4466", "#66F2FF", "#33CCFF", "#FFFFFF", "#FF4D6D"),
        new PaletaColores("Magma",      "#12040A", "#7A1E1E", "#FF8A3D", "#FFD23F", "#FFF1C9", "#4DD2FF"),
        new PaletaColores("Violeta",    "#08031A", "#3A1C71", "#C77DFF", "#FF5DA2", "#E8D5FF", "#7DFF9B"),
        new PaletaColores("Bosque",     "#020D06", "#1B5E3A", "#9BEA6B", "#E5F77D", "#F2FFE0", "#FF8FAB"),
        new PaletaColores("Monocromo",  "#050505", "#3A3A3A", "#E6E6E6", "#8C8C8C", "#FFFFFF", "#FF3B3B"),
        new PaletaColores("cielo de fresa", "#5BCEFA","#F5A9B8", "#FFFFFF","#5BCEFA", "#55CDFC","#F7A8B8"),
    };

    private static int indicePaleta = -1;
    private static float volumen = -1f;

    public static int IndicePaleta
    {
        get
        {
            if (indicePaleta < 0)
                indicePaleta = Mathf.Clamp(PlayerPrefs.GetInt(ClavePaleta, 0), 0, Paletas.Length - 1);
            return indicePaleta;
        }
        set
        {
            indicePaleta = Mathf.Clamp(value, 0, Paletas.Length - 1);
            PlayerPrefs.SetInt(ClavePaleta, indicePaleta);
            PlayerPrefs.Save();
        }
    }
    private const string ClaveJefes = "ajustes_jefes";
    private const string ClavePersonaje = "ajustes_personaje";
    private const string ClaveEscopetero = "desbloqueo_escopetero";
    private const string ClaveMejorTiempo = "mejor_tiempo";

    public const float TiempoDesbloqueoEscopetero = 540f;   // 9 minutos

    private static int jefes = -1;
    private static int escopetero = -1;

    public static bool JefesActivados
    {
        get
        {
            if (jefes < 0) jefes = PlayerPrefs.GetInt(ClaveJefes, 1);
            return jefes == 1;
        }
        set
        {
            jefes = value ? 1 : 0;
            PlayerPrefs.SetInt(ClaveJefes, jefes);
            PlayerPrefs.Save();
        }
    }

    public static bool EscopeteroDesbloqueado
    {
        get
        {
            if (escopetero < 0) escopetero = PlayerPrefs.GetInt(ClaveEscopetero, 0);
            return escopetero == 1;
        }
    }

    public static void DesbloquearEscopetero()
    {
        escopetero = 1;
        PlayerPrefs.SetInt(ClaveEscopetero, 1);
        PlayerPrefs.Save();
    }

    // 0 = tanque, 1 = escopetero (si no está desbloqueado, devuelve el tanque)
    public static int PersonajeElegido
    {
        get
        {
            int p = Mathf.Clamp(PlayerPrefs.GetInt(ClavePersonaje, 0), 0, 1);
            return (p == 1 && !EscopeteroDesbloqueado) ? 0 : p;
        }
        set
        {
            PlayerPrefs.SetInt(ClavePersonaje, Mathf.Clamp(value, 0, 1));
            PlayerPrefs.Save();
        }
    }

    public static float MejorTiempo
    {
        get => PlayerPrefs.GetFloat(ClaveMejorTiempo, 0f);
        set
        {
            PlayerPrefs.SetFloat(ClaveMejorTiempo, value);
            PlayerPrefs.Save();
        }
    }
    public static PaletaColores PaletaActual => Paletas[IndicePaleta];
    // Lo rellena FondoAbstracto cada frame con el color oscuro que está usando de verdad
    public static Color? FondoOscuroEnUso;

    public static Color ColorOscuroFondo => FondoOscuroEnUso ?? PaletaActual.fondoOscuro;
    public static float VolumenEfectos
    {
        get
        {
            if (volumen < 0f) volumen = Mathf.Clamp01(PlayerPrefs.GetFloat(ClaveVolumen, 1f));
            return volumen;
        }
        set
        {
            volumen = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(ClaveVolumen, volumen);
            PlayerPrefs.Save();
        }
    }

    // Cambia el color de todos los sprites del objeto y sus hijos, respetando la transparencia
    public static void Tintar(GameObject objeto, Color color)
    {
        foreach (SpriteRenderer s in objeto.GetComponentsInChildren<SpriteRenderer>())
            s.color = new Color(color.r, color.g, color.b, s.color.a);
    }
}