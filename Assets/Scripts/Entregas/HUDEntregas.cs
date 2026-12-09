using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD de los niveles de entregas, con el mismo estilo que el del camino:
/// - ENERGÍA: el estado de la caja en celdas de batería (cada golpe la baja).
/// - LA PIZZA SE ENFRÍA EN: cuenta regresiva del pedido actual y barra de temperatura.
/// - Avisos temporales abajo (recogiste, entrega, golpes, "bájate de la moto").
/// La ruta, la flecha hacia el objetivo y la velocidad las muestra ProgresoRuta.
/// Si solo se asignan textoEstado y textoMensaje, funciona como antes (texto simple).
/// </summary>
public class HUDEntregas : MonoBehaviour
{
    [Header("Energía (estado de la caja)")]
    [SerializeField] private Image[] celdas;
    [SerializeField] private Color colorLlena = new Color(1f, 0.55f, 0.12f);
    [SerializeField] private Color colorUltima = new Color(1f, 0.2f, 0.15f);
    [SerializeField] private Color colorVacia = new Color(1f, 1f, 1f, 0.12f);

    [Header("Tiempo y temperatura")]
    [SerializeField] private TextMeshProUGUI etiquetaTiempo;
    [SerializeField] private TextMeshProUGUI textoTiempo;
    [SerializeField] private Image barraTiempo;
    [SerializeField] private float avisoTiempo = 30f;
    [SerializeField] private float urgenciaTiempo = 10f;

    [Header("Textos")]
    [Tooltip("Opcional: texto con todo el estado (el HUD antiguo).")]
    [SerializeField] private TextMeshProUGUI textoEstado;
    [Tooltip("Texto para avisos temporales (parte inferior).")]
    [SerializeField] private TextMeshProUGUI textoMensaje;
    [Tooltip("Segundos que se ve cada aviso.")]
    [SerializeField] private float duracionMensaje = 3f;

    private GestorEntregas gestor;
    private float mensajeHasta;
    private int celdasAntes = -1;

    private void Start()
    {
        gestor = GestorEntregas.Instancia;
        if (gestor == null)
        {
            Debug.LogWarning("No hay GestorEntregas en la escena; el HUD no mostrará nada.", this);
            enabled = false;
            return;
        }

        gestor.MensajeMostrado += MostrarMensaje;
        if (textoMensaje != null && Time.time > mensajeHasta) textoMensaje.text = "";
        if (textoTiempo != null) textoTiempo.textWrappingMode = TextWrappingModes.NoWrap;
        if (etiquetaTiempo != null) etiquetaTiempo.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private void OnDestroy()
    {
        if (gestor != null) gestor.MensajeMostrado -= MostrarMensaje;
    }

    private void Update()
    {
        if (textoEstado != null) textoEstado.text = ConstruirTextoEstado();
        ActualizarCeldas();
        ActualizarTiempo();

        if (textoMensaje != null && Time.time > mensajeHasta) textoMensaje.text = "";
    }

    private void MostrarMensaje(string mensaje)
    {
        if (textoMensaje == null) return;
        textoMensaje.text = mensaje;
        mensajeHasta = Time.time + duracionMensaje;
    }

    // ------------------------------------------------------------------ energía

    private void ActualizarCeldas()
    {
        if (celdas == null || celdas.Length == 0) return;
        int actuales = Mathf.CeilToInt(gestor.Integridad / 100f * celdas.Length - 0.001f);
        if (actuales == celdasAntes) return;

        for (int i = 0; i < celdas.Length; i++)
        {
            if (celdas[i] == null) continue;
            bool llena = i < actuales;
            celdas[i].color = !llena ? colorVacia : (actuales == 1 ? colorUltima : colorLlena);
        }
        if (celdasAntes > actuales && actuales >= 0 && actuales < celdas.Length && celdas[actuales] != null)
            StartCoroutine(Parpadear(celdas[actuales]));
        celdasAntes = actuales;
    }

    private IEnumerator Parpadear(Image celda)
    {
        Transform t = celda.transform;
        for (int i = 0; i < 4; i++)
        {
            celda.color = colorUltima;
            t.localScale = Vector3.one * 1.25f;
            yield return new WaitForSeconds(0.08f);
            celda.color = colorVacia;
            t.localScale = Vector3.one;
            yield return new WaitForSeconds(0.08f);
        }
    }

    // ------------------------------------------------------------------ tiempo

    private void ActualizarTiempo()
    {
        if (textoTiempo == null) return;

        // Una sola cuenta regresiva para toda la ruta: no se reinicia al entregar cada pedido.
        float t = gestor.TiempoRestanteRuta;
        float temperatura = gestor.TiempoTotalRuta > 0f ? t / gestor.TiempoTotalRuta : 0f;
        Color color = Color.white;
        float pulso = 1f;

        switch (gestor.Estado)
        {
            case GestorEntregas.EstadoRuta.SinRecoger:
                if (etiquetaTiempo != null) etiquetaTiempo.text = "PEDIDOS LISTOS";
                textoTiempo.text = "¡VE POR ELLOS!";
                textoTiempo.fontSize = 40f;
                temperatura = 1f;
                break;

            case GestorEntregas.EstadoRuta.Completada:
                if (etiquetaTiempo != null) etiquetaTiempo.text = "RUTA COMPLETADA";
                textoTiempo.text = "¡LISTO!";
                textoTiempo.fontSize = 56f;
                temperatura = 1f;
                break;

            default:
                if (etiquetaTiempo != null) etiquetaTiempo.text = "LA PIZZA SE ENFRÍA EN";
                int seg = Mathf.CeilToInt(t);
                textoTiempo.text = $"{seg / 60:00}:{seg % 60:00}";
                textoTiempo.fontSize = 68f;
                if (t <= urgenciaTiempo)
                {
                    color = Mathf.Repeat(Time.time, 0.6f) < 0.3f ? colorUltima : Color.white;
                    pulso = 1f + 0.08f * Mathf.Sin(Time.time * 12f);
                }
                else if (t <= avisoTiempo) color = colorLlena;
                break;
        }

        textoTiempo.color = color;
        textoTiempo.transform.localScale = Vector3.one * pulso;

        if (barraTiempo != null)
        {
            barraTiempo.fillAmount = temperatura;
            barraTiempo.color = temperatura > 0.35f ? colorLlena : colorUltima;
        }
    }

    private string ConstruirTextoEstado()
    {
        switch (gestor.Estado)
        {
            case GestorEntregas.EstadoRuta.SinRecoger:
                return "Recoge los pedidos en la pizzería";

            case GestorEntregas.EstadoRuta.Completada:
                return $"Ruta completada\nPuntos: {gestor.PuntosTotales}";

            default:
                DatosEntrega pedido = gestor.PedidoActual;
                float t = gestor.TiempoRestante;
                string tiempo = $"{(int)(t / 60f):00}:{(int)(t % 60f):00}";
                return $"Pedido {gestor.IndiceActual + 1}/{gestor.TotalEntregas}: {pedido.cliente}\n" +
                       $"Tiempo: {tiempo}   Temperatura: {gestor.TemperaturaActual:0}%\n" +
                       $"Caja: {gestor.Integridad:0}%   Puntos: {gestor.PuntosTotales}";
        }
    }
}
