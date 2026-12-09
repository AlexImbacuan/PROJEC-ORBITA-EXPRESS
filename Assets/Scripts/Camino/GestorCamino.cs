using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Reglas del nivel del camino:
/// - La energía son celdas: cada golpe fuerte o cada caída a un hueco gasta una.
/// - La pizza tiene una cuenta regresiva: si llega a 0, se pierde.
/// - Al caer a un hueco (o salirse del corredor, en el espacio) se reaparece en el último punto de control.
/// - Se gana al llegar a la zona de entrega (Meta).
/// Hay uno por escena.
/// </summary>
public class GestorCamino : MonoBehaviour
{
    public enum Estado { Jugando, Ganado, Perdido }

    public static GestorCamino Instancia { get; private set; }

    [Header("Jugador")]
    [SerializeField] private ConductorMoto repartidor;
    [SerializeField] private ControladorMoto moto;
    [Tooltip("Dónde empieza (y primer punto de control). La flecha azul apunta hacia el camino.")]
    [SerializeField] private Transform puntoInicio;
    [SerializeField] private bool empezarEnMoto = true;

    [Header("Energía")]
    [SerializeField, Min(1)] private int celdasMaximas = 5;
    [Tooltip("Segundos sin perder otra celda después de un golpe.")]
    [SerializeField] private float invulnerableTrasGolpe = 1.2f;
    [Tooltip("Golpes contra el suelo (aterrizajes) no gastan celda si la normal apunta tanto hacia arriba.")]
    [Range(0f, 1f)] [SerializeField] private float umbralAterrizaje = 0.6f;

    [Header("Tiempo de entrega")]
    [SerializeField] private float segundosParaEntregar = 120f;

    [Header("Llegada")]
    [Tooltip("Al cruzar la meta no se gana todavía: empieza la llegada (aterrizar y entregar a pie). " +
             "La animación de llegada llama a Ganar() cuando se entrega la pizza. Se usa en el espacio.")]
    [SerializeField] private bool metaConLlegada;

    [Header("Choques")]
    [Tooltip("Al chocar, el repartidor sale despedido de la moto (con su animación de caída) y reaparece en el último punto de control. Se usa en el espacio.")]
    [SerializeField] private bool caerDeLaMotoAlChocar;
    [SerializeField] private float duracionCaida = 1.8f;

    [Header("Caídas")]
    [Tooltip("En la montaña, bajar de alturaCaida es caer a un hueco. En el espacio se desactiva: la salida la avisa SalidaDeRuta.")]
    [SerializeField] private bool usarAlturaComoCaida = true;
    [Tooltip("Si el jugador baja de esta altura, cayó a un hueco.")]
    [SerializeField] private float alturaCaida = -6f;
    [Tooltip("Texto al reaparecer por una caída o por salirse de la ruta.")]
    [SerializeField] private string mensajeCaida = "¡Caíste a un hueco!";
    [Tooltip("El tiempo y el control no arrancan hasta Comenzar. Lo usa la tarjeta de inicio del espacio. En la montaña queda apagado.")]
    [SerializeField] private bool esperarInicio;

    // Eventos para el HUD (o sonidos y efectos).
    public event Action<int, int> CeldasCambiaron;   // actuales, máximas
    public event Action<string> MensajeMostrado;
    public event Action<bool> NivelTerminado;         // true = ganó
    /// <summary>Cruzó la meta y empieza la llegada (solo con "metaConLlegada").</summary>
    public event Action LlegoAMeta;

    /// <summary>True desde que cruza la meta hasta entregar: el reloj se detiene y nada lo golpea.</summary>
    public bool EnLlegada { get; private set; }

    public Estado EstadoActual { get; private set; } = Estado.Jugando;
    /// <summary>True mientras la tarjeta de inicio tapa el nivel y aún no se pulsó Enter.</summary>
    public bool EnEspera { get; private set; }
    public int Celdas { get; private set; }
    public int CeldasMaximas => celdasMaximas;
    public float TiempoRestante { get; private set; }
    public float TiempoTotal => segundosParaEntregar;
    /// <summary>Dónde empieza el nivel (lo usa la barra de progreso de la ruta).</summary>
    public Transform PuntoInicio => puntoInicio;

    private Transform puntoControl;
    private float invulnerableHasta;
    private bool reapareciendo;

    private void Awake()
    {
        if (Instancia != null && Instancia != this) { enabled = false; return; }
        Instancia = this;
    }

    private void OnEnable() => DetectorGolpes.Golpe += AlGolpear;
    private void OnDisable() => DetectorGolpes.Golpe -= AlGolpear;

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    private void Start()
    {
        Celdas = celdasMaximas;
        TiempoRestante = segundosParaEntregar;
        puntoControl = puntoInicio;

        if (empezarEnMoto && repartidor != null && moto != null)
        {
            ColocarMoto(puntoInicio);
            moto.enabled = true;
            repartidor.SubirA(moto);
        }

        CeldasCambiaron?.Invoke(Celdas, celdasMaximas);

        if (esperarInicio)
        {
            EnEspera = true;
            if (moto != null) moto.ControlActivo = false;
            return;
        }

        Mostrar("¡Entrega la pizza antes de que se enfríe!");
    }

    /// <summary>Arranca el conteo y el control. Lo llama la tarjeta de inicio al pulsar Enter.</summary>
    public void Comenzar()
    {
        if (!EnEspera || EstadoActual != Estado.Jugando) return;
        EnEspera = false;
        if (moto != null) moto.ControlActivo = true;
        Mostrar("¡Entrega la pizza antes de que se enfríe!");
    }

    private void Update()
    {
        if (EstadoActual != Estado.Jugando)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        if (EnEspera || EnLlegada) return;

        TiempoRestante = Mathf.Max(0f, TiempoRestante - Time.deltaTime);
        if (TiempoRestante <= 0f)
        {
            Perder("¡Se acabó el tiempo! La pizza llegó fría");
            return;
        }

        if (usarAlturaComoCaida && !reapareciendo && AlturaJugador() < alturaCaida)
            StartCoroutine(CaidaAlHueco(mensajeCaida));
    }

    // ------------------------------------------------------------------ energía

    private void AlGolpear(float impacto, Vector3 normal)
    {
        if (EnEspera || EnLlegada || EstadoActual != Estado.Jugando || reapareciendo) return;
        if (normal.y > umbralAterrizaje) return; // aterrizaje, no choque
        if (caerDeLaMotoAlChocar) { StartCoroutine(Derribo("¡Chocaste y te caíste de la moto!", normal)); return; }
        PerderCelda("¡Golpe!");
    }

    /// <summary>Golpe que no pasa por DetectorGolpes, como un asteroide que se rompe.</summary>
    public void NotificarGolpe(string motivo = "¡Golpe!")
    {
        if (EnEspera || EnLlegada || EstadoActual != Estado.Jugando || reapareciendo) return;
        if (caerDeLaMotoAlChocar) { StartCoroutine(Derribo(motivo + " Te caíste de la moto", Vector3.zero)); return; }
        PerderCelda(motivo);
    }

    /// <summary>Muestra un aviso en el HUD (lo usan otros sistemas del nivel).</summary>
    public void Avisar(string mensaje) => Mostrar(mensaje);

    /// <summary>
    /// Choque fuerte: gasta una celda, el repartidor sale despedido de la moto girando con su animación
    /// de caída y, si aún tiene energía, reaparece montado en el último punto de control.
    /// </summary>
    private IEnumerator Derribo(string motivo, Vector3 normal)
    {
        if (Time.time < invulnerableHasta || repartidor == null || moto == null || !repartidor.Montado) yield break;
        reapareciendo = true;
        PerderCelda(motivo);

        repartidor.Derribar();
        Transform cuerpo = repartidor.transform;
        Vector3 lejos = normal.sqrMagnitude > 0.01f ? normal : UnityEngine.Random.onUnitSphere;
        Vector3 velocidad = -moto.transform.forward * 4f + Vector3.up * 3.5f + lejos * 3f;
        Vector3 giro = new Vector3(UnityEngine.Random.Range(-90f, 90f), UnityEngine.Random.Range(-120f, 120f), UnityEngine.Random.Range(-60f, 60f));

        for (float t = 0f; t < duracionCaida; t += Time.deltaTime)
        {
            cuerpo.position += velocidad * Time.deltaTime;
            cuerpo.Rotate(giro * Time.deltaTime, Space.World);
            velocidad *= 1f - 0.8f * Time.deltaTime;
            yield return null;
        }

        // Sin energía el nivel ya terminó: se queda flotando.
        if (EstadoActual != Estado.Jugando) { reapareciendo = false; yield break; }

        ColocarMoto(puntoControl);
        repartidor.SubirA(moto);
        var camara = FindAnyObjectByType<CamaraSeguimiento>();
        if (camara != null) camara.Colocar();

        invulnerableHasta = Time.time + invulnerableTrasGolpe;
        reapareciendo = false;
    }

    private void PerderCelda(string motivo)
    {
        if (Time.time < invulnerableHasta) return;
        invulnerableHasta = Time.time + invulnerableTrasGolpe;

        Celdas = Mathf.Max(0, Celdas - 1);
        CeldasCambiaron?.Invoke(Celdas, celdasMaximas);

        if (Celdas <= 0) Perder("¡Te quedaste sin energía! La pizza quedó destruida");
        else Mostrar($"{motivo} Energía: {Celdas}/{celdasMaximas}");
    }

    // ------------------------------------------------------------------ caídas y puntos de control

    private float AlturaJugador()
    {
        if (repartidor == null) return 0f;
        return repartidor.Montado && moto != null ? moto.transform.position.y : repartidor.transform.position.y;
    }

    /// <summary>Lo llama SalidaDeRuta cuando el jugador abandona el corredor de vuelo.</summary>
    public void NotificarSalida(string mensaje = null)
    {
        if (EnEspera || EnLlegada || EstadoActual != Estado.Jugando || reapareciendo) return;
        StartCoroutine(CaidaAlHueco(string.IsNullOrEmpty(mensaje) ? mensajeCaida : mensaje));
    }

    private IEnumerator CaidaAlHueco(string motivo)
    {
        reapareciendo = true;
        invulnerableHasta = 0f;
        PerderCelda(motivo);
        if (EstadoActual != Estado.Jugando) { reapareciendo = false; yield break; }

        yield return new WaitForSeconds(0.6f);

        // Reaparece montado en el último punto de control.
        ColocarMoto(puntoControl);
        if (repartidor != null && !repartidor.Montado)
        {
            var controller = repartidor.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            repartidor.SubirA(moto);
        }

        var camara = FindFirstObjectByType<CamaraSeguimiento>();
        if (camara != null) camara.Colocar();

        invulnerableHasta = Time.time + invulnerableTrasGolpe;
        reapareciendo = false;
    }

    /// <summary>Lo llama una ZonaCamino de tipo PuntoControl.</summary>
    public void RegistrarPuntoControl(Transform punto)
    {
        if (EnEspera || EstadoActual != Estado.Jugando || punto == puntoControl) return;
        puntoControl = punto;
        Mostrar("Punto de control");
    }

    private void ColocarMoto(Transform punto)
    {
        if (moto == null || punto == null) return;
        var rb = moto.GetComponent<Rigidbody>();
        Vector3 pos = punto.position + Vector3.up * 0.6f;
        Quaternion rot = Quaternion.Euler(0f, punto.eulerAngles.y, 0f);
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = pos;
            rb.rotation = rot;
        }
        moto.transform.SetPositionAndRotation(pos, rot);
    }

    // ------------------------------------------------------------------ final

    /// <summary>Lo llama la ZonaCamino de tipo Meta.</summary>
    public void LlegarAMeta()
    {
        if (EnEspera || EnLlegada || EstadoActual != Estado.Jugando) return;
        if (metaConLlegada && LlegoAMeta != null)
        {
            EnLlegada = true;
            if (moto != null) moto.ControlActivo = false;
            Mostrar("¡Llegaste a la nave del cliente!");
            LlegoAMeta.Invoke();
            return;
        }
        Ganar();
    }

    /// <summary>Gana el nivel (la pizza ya se entregó).</summary>
    public void Ganar()
    {
        if (EnEspera || EstadoActual != Estado.Jugando) return;
        EstadoActual = Estado.Ganado;
        if (moto != null) moto.ControlActivo = false;
        int seg = Mathf.CeilToInt(TiempoRestante);
        Mostrar($"¡Pizza entregada! Te sobraron {seg / 60:00}:{seg % 60:00} y {Celdas}/{celdasMaximas} celdas");
        NivelTerminado?.Invoke(true);
    }

    private void Perder(string motivo)
    {
        if (EstadoActual != Estado.Jugando) return;
        EstadoActual = Estado.Perdido;
        if (moto != null) moto.ControlActivo = false;
        Mostrar(motivo);
        NivelTerminado?.Invoke(false);
    }

    private void Mostrar(string mensaje) => MensajeMostrado?.Invoke(mensaje);
}
