using UnityEngine;
using TMPro;

public class Puntuacion : MonoBehaviour
{
    public static Puntuacion Instancia { get; private set; }

    [SerializeField] private TMP_Text texto;
    [SerializeField] private string prefijo = "Puntos: ";

    private int puntos;
    public int Puntos => puntos;

    private void Awake()
    {
        Instancia = this;
        Actualizar();
    }

    public void Sumar(int cantidad = 1)
    {
        puntos += cantidad;
        Actualizar();
    }

    // Devuelve false si no hay puntos suficientes
    public bool Gastar(int cantidad)
    {
        if (cantidad > puntos) return false;
        puntos -= cantidad;
        Actualizar();
        return true;
    }

    private void Actualizar()
    {
        if (texto != null) texto.text = prefijo + puntos;
    }
}