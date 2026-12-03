using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class JefePatronCircular : JefeBase
{
    [Header("Balas")]
    [SerializeField] private GameObject balaPrefab;               // prefab con el script BalaEnemiga
    [SerializeField] private float escalaBala = 0.6f;
    [SerializeField] private bool balasDestructibles = false;     // false: tus balas las atraviesan
    [SerializeField] private float radioSalida = 0.8f;

    [Header("Secuencia de patrones")]
    [SerializeField] private float retrasoTrasAterrizar = 0.8f;
    [SerializeField] private float pausaEntrePatrones = 1.2f;
    [SerializeField]
    private List<PatronBalas> patrones = new List<PatronBalas>
    {
        new PatronBalas { nombre = "Anillo", duracion = 6f, intervalo = 1f, balasPorAnillo = 20,
                          giroPorRafaga = 9f, velocidadBala = 4f, dano = 15f },
        new PatronBalas { nombre = "Espiral", duracion = 7f, intervalo = 0.14f, balasPorAnillo = 3,
                          giroPorRafaga = 21f, velocidadBala = 4.5f, dano = 15f },
        new PatronBalas { nombre = "Doble anillo", duracion = 6f, intervalo = 1.5f, balasPorAnillo = 24,
                          anillos = 2, retrasoEntreAnillos = 0.25f, velocidadExtraPorAnillo = 1.5f,
                          alternarDesfase = true, giroPorRafaga = 6f, velocidadBala = 3.2f, dano = 15f },
    };

    private int indice;
    private float tiempoPatron, siguienteRafaga, anguloAcumulado, espera;

    protected override void AlAterrizar()
    {
        espera = retrasoTrasAterrizar;
    }

    protected override void ActualizarActivo(float dt)
    {
        if (patrones == null || patrones.Count == 0) return;
        if (espera > 0f) { espera -= dt; return; }

        PatronBalas p = patrones[indice];
        tiempoPatron += dt;
        siguienteRafaga -= dt;

        if (siguienteRafaga <= 0f)
        {
            float baseAngulo = p.apuntarAlJugador ? AnguloHaciaJugador() : anguloAcumulado;
            StartCoroutine(Rafaga(p, baseAngulo));
            anguloAcumulado += p.giroPorRafaga;
            siguienteRafaga = Mathf.Max(0.02f, p.intervalo);
        }

        if (tiempoPatron >= p.duracion)
        {
            indice = (indice + 1) % patrones.Count;
            tiempoPatron = 0f;
            siguienteRafaga = 0f;
            espera = pausaEntrePatrones;
        }
    }

    private IEnumerator Rafaga(PatronBalas p, float anguloBase)
    {
        int anillos = Mathf.Max(1, p.anillos);
        int n = Mathf.Max(1, p.balasPorAnillo);

        for (int r = 0; r < anillos; r++)
        {
            if (EstadoActual != Estado.Activo) yield break;

            float velocidad = p.velocidadBala + r * p.velocidadExtraPorAnillo;
            float desfase = (p.alternarDesfase && r % 2 == 1) ? 180f / n : 0f;

            for (int i = 0; i < n; i++)
            {
                float a = (anguloBase + desfase + 360f * i / n) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Disparar(balaPrefab, (Vector2)transform.position + dir * radioSalida, dir,
                         velocidad, p.dano, escalaBala, balasDestructibles);
            }

            if (r < anillos - 1) yield return new WaitForSeconds(p.retrasoEntreAnillos);
        }
    }

    private float AnguloHaciaJugador()
    {
        if (Jugador == null) return anguloAcumulado;
        Vector2 d = (Vector2)Jugador.position - (Vector2)transform.position;
        return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
    }
}

[System.Serializable]
public class PatronBalas
{
    public string nombre = "Anillo";
    public float duracion = 6f;                  // segundos antes de pasar al siguiente patrón
    public float intervalo = 1f;                 // segundos entre ráfagas
    public int balasPorAnillo = 20;
    public int anillos = 1;                      // anillos por ráfaga
    public float retrasoEntreAnillos = 0.2f;
    public float giroPorRafaga = 9f;             // grados que gira cada ráfaga (da el efecto espiral)
    public float velocidadBala = 4f;
    public float velocidadExtraPorAnillo = 0f;   // cada anillo sucesivo va más rápido
    public bool alternarDesfase = false;         // los anillos pares se desplazan medio hueco
    public bool apuntarAlJugador = false;        // la ráfaga empieza apuntando al tanque
    public float dano = 15f;
}
