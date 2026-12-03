using UnityEngine;

public class GestorJefes : MonoBehaviour
{
    public static GestorJefes Instancia { get; private set; }
    public static bool HayJefeActivo => Instancia != null && Instancia.jefeActual != null;

    [SerializeField] private VarianteJefe[] variantes;

    private JefeBase jefeActual;

    public int JefesDerrotados { get; private set; }

    private void Awake()
    {
        Instancia = this;
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    // La llama la nuke. numeroNuke = cuántas se han usado ya (1 en la primera)
    public bool InvocarJefe(int numeroNuke)
    {
        if (!Ajustes.JefesActivados) return false;
        if (jefeActual != null || variantes == null) return false;

        float total = 0f;
        VarianteJefe ultima = null;
        foreach (VarianteJefe v in variantes)
        {
            if (!Elegible(v, numeroNuke)) continue;
            total += Mathf.Max(0.01f, v.peso);
            ultima = v;
        }
        if (ultima == null) return false;

        float r = Random.value * total;
        VarianteJefe elegida = ultima;
        foreach (VarianteJefe v in variantes)
        {
            if (!Elegible(v, numeroNuke)) continue;
            r -= Mathf.Max(0.01f, v.peso);
            if (r <= 0f) { elegida = v; break; }
        }

        GameObject obj = Instantiate(elegida.prefab);
        JefeBase jefe = obj.GetComponent<JefeBase>();
        if (jefe == null)
        {
            Debug.LogError("GestorJefes: el prefab '" + elegida.nombre + "' no tiene ningún script que herede de JefeBase.");
            Destroy(obj);
            return false;
        }

        Ajustes.Tintar(obj, Ajustes.PaletaActual.enemigos);
        if (elegida.sombra) obj.AddComponent<SombraProyectada>();

        jefe.Iniciar();
        jefeActual = jefe;
        return true;
    }

    public void NotificarDerrota()
    {
        JefesDerrotados++;
    }

    private static bool Elegible(VarianteJefe v, int numeroNuke)
    {
        return v != null && v.prefab != null && numeroNuke >= v.nukeMinima;
    }
}

[System.Serializable]
public class VarianteJefe
{
    public string nombre = "Jefe";
    public GameObject prefab;

    [Tooltip("Primera nuke con la que puede aparecer (1 = desde la primera)")]
    public int nukeMinima = 1;

    [Tooltip("Probabilidad relativa si hay varias variantes disponibles")]
    public float peso = 1f;

    public bool sombra = true;
}