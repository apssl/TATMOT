using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Punto único de entrada para el mando: qué dispositivo se está usando y qué botones corresponden a cada acción.
//
//   Mover ............ stick izquierdo / cruceta   (ya lo hace el PlayerInput)
//   Apuntar .......... stick derecho
//   Disparar ......... gatillo derecho (RT) o RB
//   Especial ......... A, gatillo izquierdo (LT) o LB
//   Abrir/cerrar tienda ... Start o Y   (B también la cierra)
//   Estadísticas ..... Select / View
//   Menús ............ stick o cruceta para moverte, A para aceptar, B para volver
public static class EntradaJuego
{
    private const float ZonaMuerta = 0.25f;

    // true cuando lo último que has tocado ha sido el mando; false si ha sido el ratón o el teclado
    public static bool UsandoMando { get; set; }

    public static Vector2 ApuntadoMando
    {
        get
        {
            Gamepad p = Gamepad.current;
            if (p == null) return Vector2.zero;
            Vector2 v = p.rightStick.ReadValue();
            return v.magnitude > ZonaMuerta ? v : Vector2.zero;
        }
    }

    public static bool DisparoMando
    {
        get
        {
            Gamepad p = Gamepad.current;
            return p != null && (p.rightTrigger.ReadValue() > 0.3f || p.rightShoulder.isPressed);
        }
    }

    public static bool EspecialMando
    {
        get
        {
            Gamepad p = Gamepad.current;
            return p != null && (p.buttonSouth.isPressed || p.leftTrigger.ReadValue() > 0.5f || p.leftShoulder.isPressed);
        }
    }

    public static bool DisparoRaton => Mouse.current != null && Mouse.current.leftButton.isPressed;
    public static bool EspecialRaton => Mouse.current != null && Mouse.current.rightButton.isPressed;
    public static bool EspecialTeclado => Keyboard.current != null && Keyboard.current.shiftKey.isPressed;

    public static bool TiendaPulsada
    {
        get
        {
            Gamepad p = Gamepad.current;
            return p != null && (p.startButton.wasPressedThisFrame || p.buttonNorth.wasPressedThisFrame);
        }
    }

    public static bool CerrarPulsado => Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
    public static bool EstadisticasPulsado => Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame;

    // Textos de ayuda que cambian según el dispositivo
    public static string TextoEspecial => UsandoMando ? "A / LT" : "SHIFT o clic derecho";
    public static string TextoAyudaTienda => UsandoMando
        ? "START o B para cerrar  ·  SELECT para estadísticas"
        : "ESPACIO para cerrar  ·  TAB para estadísticas";

    // Con mando siempre debe haber un botón seleccionado para poder navegar. Si no lo hay (o está desactivado), selecciona el indicado.
    public static void AsegurarSeleccion(GameObject porDefecto)
    {
        if (!UsandoMando || porDefecto == null) return;

        EventSystem es = EventSystem.current;
        if (es == null) return;

        GameObject actual = es.currentSelectedGameObject;
        bool valido = actual != null && actual.activeInHierarchy;
        if (valido)
        {
            Selectable s = actual.GetComponent<Selectable>();
            if (s != null && !s.IsInteractable()) valido = false;
        }

        if (!valido) es.SetSelectedGameObject(porDefecto);
    }

    public static void Deseleccionar()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
}

// Detecta cuál fue el último dispositivo usado. Se crea solo al arrancar el juego y sobrevive a los cambios de escena.
public class MonitorEntrada : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        EntradaJuego.UsandoMando = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Crear()
    {
        if (FindFirstObjectByType<MonitorEntrada>() != null) return;

        GameObject go = new GameObject("MonitorEntrada");
        DontDestroyOnLoad(go);
        go.AddComponent<MonitorEntrada>();
    }

    private void Update()
    {
        Gamepad pad = Gamepad.current;
        if (pad != null && HayActividad(pad)) Cambiar(true);

        Mouse raton = Mouse.current;
        if (raton != null && (raton.delta.ReadValue().sqrMagnitude > 9f ||
                              raton.leftButton.wasPressedThisFrame || raton.rightButton.wasPressedThisFrame))
            Cambiar(false);

        Keyboard teclado = Keyboard.current;
        if (teclado != null && teclado.anyKey.wasPressedThisFrame) Cambiar(false);
    }

    private static bool HayActividad(Gamepad p)
    {
        return p.leftStick.ReadValue().sqrMagnitude > 0.16f
            || p.rightStick.ReadValue().sqrMagnitude > 0.16f
            || p.dpad.ReadValue().sqrMagnitude > 0.1f
            || p.leftTrigger.ReadValue() > 0.4f
            || p.rightTrigger.ReadValue() > 0.4f
            || p.buttonSouth.wasPressedThisFrame || p.buttonEast.wasPressedThisFrame
            || p.buttonWest.wasPressedThisFrame || p.buttonNorth.wasPressedThisFrame
            || p.startButton.wasPressedThisFrame || p.selectButton.wasPressedThisFrame
            || p.leftShoulder.wasPressedThisFrame || p.rightShoulder.wasPressedThisFrame;
    }

    private static void Cambiar(bool mando)
    {
        if (EntradaJuego.UsandoMando == mando) return;
        EntradaJuego.UsandoMando = mando;
        Cursor.visible = !mando;   // con mando se oculta el cursor del ratón
    }
}
