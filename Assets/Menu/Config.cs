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