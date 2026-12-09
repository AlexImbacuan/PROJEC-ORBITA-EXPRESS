using System.Collections;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Inicio de un nivel de entregas: el jefe escribe por el celular (subtítulo con su miniatura)
/// cuántos pedidos hay y que primero hay que recogerlos en la tienda, llamando al repartidor por su nombre.
/// Después deja un aviso de cómo subirse a la moto.
/// Va en la escena junto al GestorEntregas; usa el SubtituloMensaje de la cinemática de la pizzería.
/// </summary>
public class IntroEntregas : MonoBehaviour
{
    [SerializeField] private SubtituloMensaje subtitulo;
    [SerializeField] private string remitente = "Jefe";
    [Tooltip("{nombre} = nombre del repartidor, {n} = cantidad de pedidos.")]
    [TextArea(2, 4)]
    [SerializeField] private string mensaje = "¡{nombre}! Tienes {n} pedidos en la Luna. Primero recógelos en la tienda de Órbita Express. ¡Que no se enfríen!";
    [Tooltip("Segundo mensaje opcional (un consejo del nivel). Vacío = no se muestra.")]
    [TextArea(2, 4)]
    [SerializeField] private string mensajeExtra = "";
    [Tooltip("Si no escribieron nombre en el menú.")]
    [SerializeField] private string nombrePorDefecto = "repartidor";
    [SerializeField] private float esperaInicial = 1f;
    [SerializeField] private float tiempoEscribiendo = 1.2f;
    [Tooltip("Segundos que queda el mensaje en pantalla después de escribirse.")]
    [SerializeField] private float tiempoLectura = 3.5f;
    [Tooltip("Aviso al terminar el mensaje del jefe.")]
    [SerializeField] private string avisoDespues = "Acércate a la moto y presiona E para subirte";

    private IEnumerator Start()
    {
        if (subtitulo == null || GestorEntregas.Instancia == null) yield break;

        subtitulo.UsarBoton();
        yield return new WaitForSeconds(esperaInicial);
        bool hayExtra = !string.IsNullOrEmpty(mensajeExtra);

        AudioJuego.Aviso();
        yield return subtitulo.Mostrar(remitente, Texto(mensaje), tiempoEscribiendo);
        yield return subtitulo.EsperarSiguiente(hayExtra ? "SIGUIENTE" : "¡A TRABAJAR!");

        if (hayExtra)
        {
            AudioJuego.Aviso();
            yield return subtitulo.Mostrar(remitente, Texto(mensajeExtra), tiempoEscribiendo * 0.5f);
            yield return subtitulo.EsperarSiguiente("¡A TRABAJAR!");
        }
        yield return subtitulo.Ocultar(0.3f);

        var repartidor = FindAnyObjectByType<ConductorMoto>();
        bool aPie = repartidor != null && !repartidor.Montado;
        if (aPie && !string.IsNullOrEmpty(avisoDespues)) GestorEntregas.Instancia.Mostrar(avisoDespues);
    }

    private string Texto(string plantilla)
    {
        string nombre = DatosJugador.Nombre;
        nombre = string.IsNullOrEmpty(nombre)
            ? nombrePorDefecto
            : CultureInfo.CurrentCulture.TextInfo.ToTitleCase(nombre.Trim().ToLowerInvariant());
        return plantilla.Replace("{nombre}", nombre).Replace("{n}", GestorEntregas.Instancia.TotalEntregas.ToString());
    }
}
