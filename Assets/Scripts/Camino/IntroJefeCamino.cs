using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Inicio de un nivel de camino/espacio con mensajes del jefe por chat (subtítulo con su miniatura),
/// llamando al repartidor por su nombre. Cada mensaje se pasa con el botón "Siguiente" (o Enter);
/// el último dice "¡Despegar!" y arranca el nivel (GestorCamino con "esperarInicio").
/// Reemplaza a la TarjetaInicio.
/// </summary>
public class IntroJefeCamino : MonoBehaviour
{
    [SerializeField] private SubtituloMensaje subtitulo;
    [SerializeField] private string remitente = "Jefe";
    [Tooltip("Mensajes en orden. {nombre} = nombre del repartidor.")]
    [TextArea(2, 4)]
    [SerializeField] private string[] mensajes =
    {
        "¡{nombre}! Esta pizza va para la estación espacial. Esquiva los asteroides y las naves, y no te salgas de la ruta.",
        "La moto avanza sola: con las flechas subes, bajas y giras. Apunta con el ratón y haz clic para disparar."
    };
    [SerializeField] private string nombrePorDefecto = "repartidor";
    [SerializeField] private string avisoEmpezar = "Presiona Enter para despegar";
    [SerializeField] private float esperaInicial = 0.6f;
    [SerializeField] private float tiempoEscribiendo = 0.9f;
    [SerializeField] private float tiempoLectura = 2.5f;

    private HUDCamino hud;
    private bool empezado;
    private Coroutine mensajesEnCurso;

    private void Start()
    {
        hud = FindAnyObjectByType<HUDCamino>();
        if (subtitulo != null) subtitulo.UsarBoton();
        mensajesEnCurso = StartCoroutine(Mensajes());
    }

    private void Update()
    {
        // Sin subtítulo (no debería pasar), Enter empieza directamente.
        if (empezado || subtitulo != null) return;
        Keyboard teclado = Keyboard.current;
        if (teclado != null && teclado.enterKey.wasPressedThisFrame) Empezar();
    }

    private IEnumerator Mensajes()
    {
        yield return new WaitForSeconds(esperaInicial);
        if (subtitulo == null) { if (hud != null) hud.FijarAviso(avisoEmpezar); yield break; }

        for (int i = 0; i < mensajes.Length; i++)
        {
            bool ultimo = i == mensajes.Length - 1;
            AudioJuego.Aviso();
            yield return subtitulo.Mostrar(remitente, Texto(mensajes[i]), i == 0 ? tiempoEscribiendo : tiempoEscribiendo * 0.5f);
            yield return subtitulo.EsperarSiguiente(ultimo ? "¡DESPEGAR!" : "SIGUIENTE");
        }
        mensajesEnCurso = null;
        Empezar();
    }

    /// <summary>Cierra los mensajes y arranca el nivel (también lo usa el botón de ir al final).</summary>
    public void Empezar()
    {
        if (empezado) return;
        empezado = true;
        if (mensajesEnCurso != null) StopCoroutine(mensajesEnCurso);
        if (subtitulo != null) StartCoroutine(subtitulo.Ocultar(0.3f));
        if (hud != null) hud.FijarAviso(null);
        if (GestorCamino.Instancia != null) GestorCamino.Instancia.Comenzar();
    }

    private string Texto(string plantilla)
    {
        string nombre = DatosJugador.Nombre;
        nombre = string.IsNullOrEmpty(nombre)
            ? nombrePorDefecto
            : CultureInfo.CurrentCulture.TextInfo.ToTitleCase(nombre.Trim().ToLowerInvariant());
        return plantilla.Replace("{nombre}", nombre);
    }
}
