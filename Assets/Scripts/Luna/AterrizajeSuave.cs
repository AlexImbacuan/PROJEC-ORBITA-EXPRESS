using UnityEngine;

/// <summary>
/// Va en la moto. Evalúa cómo aterriza después de un salto largo:
/// - Inclinación: ángulo entre la moto y la pendiente donde toca.
/// - Impacto: velocidad con la que baja contra esa superficie.
/// Si cae mal, daña la caja de pedidos con GestorEntregas.RegistrarGolpe.
/// Si cae limpio desde bastante altura, felicita al jugador.
/// Los saltitos y los baches no cuentan.
/// DetectorGolpes ignora los aterrizajes a propósito; este script es el que los califica.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(ControladorMoto))]
public class AterrizajeSuave : MonoBehaviour
{
    [Header("Qué cuenta como salto")]
    [Tooltip("Segundos mínimos en el aire para evaluar el aterrizaje.")]
    [SerializeField] private float tiempoMinimoEnAire = 0.5f;
    [Tooltip("Metros mínimos de caída desde el punto más alto del salto.")]
    [SerializeField] private float caidaMinima = 1f;
    [Tooltip("Caída mínima, en metros, para mostrar el aviso de aterrizaje perfecto.")]
    [SerializeField] private float caidaParaFelicitar = 2.5f;

    [Header("Aterrizaje perfecto")]
    [Tooltip("Grados de diferencia con el suelo hasta los que se considera perfecto.")]
    [SerializeField] private float inclinacionPerfecta = 10f;
    [Tooltip("Velocidad de impacto (m/s) hasta la que se considera perfecto.")]
    [SerializeField] private float impactoPerfecto = 6f;

    [Header("Daño a la caja")]
    [Tooltip("Grados de diferencia con el suelo a partir de los cuales hay daño.")]
    [SerializeField] private float inclinacionTolerada = 18f;
    [Tooltip("Velocidad de impacto (m/s) a partir de la cual hay daño.")]
    [SerializeField] private float impactoTolerado = 8f;
    [Tooltip("Puntos de integridad perdidos por cada grado por encima de lo tolerado.")]
    [SerializeField] private float danioPorGrado = 1.2f;
    [Tooltip("Puntos de integridad perdidos por cada m/s por encima de lo tolerado.")]
    [SerializeField] private float danioPorMetroPorSegundo = 4f;
    [SerializeField] private float danioMaximo = 60f;
    [Tooltip("Capas que cuentan como suelo para medir la pendiente.")]
    [SerializeField] private LayerMask capasSuelo = ~0;

    [Header("Depuración")]
    [SerializeField] private bool mostrarDepuracion = false;

    private Rigidbody rb;
    private ControladorMoto moto;

    private bool enAire;
    private float tiempoEnAire;
    private float alturaMaxima;
    private Vector3 velocidadEnAire;

    /// <summary>Se dispara tras cada aterrizaje evaluado: inclinación (°), impacto (m/s), daño aplicado.</summary>
    public static event System.Action<float, float, float> Aterrizo;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        moto = GetComponent<ControladorMoto>();
    }

    private void FixedUpdate()
    {
        if (!moto.EnSuelo)
        {
            if (!enAire)
            {
                enAire = true;
                tiempoEnAire = 0f;
                alturaMaxima = rb.position.y;
            }

            tiempoEnAire += Time.fixedDeltaTime;
            alturaMaxima = Mathf.Max(alturaMaxima, rb.position.y);
            velocidadEnAire = rb.linearVelocity; // la última antes de tocar suelo
            return;
        }

        if (!enAire) return;
        enAire = false;

        float caida = alturaMaxima - rb.position.y;
        if (tiempoEnAire >= tiempoMinimoEnAire && caida >= caidaMinima)
            Evaluar(caida);
    }

    private void Evaluar(float caida)
    {
        Vector3 normal = Vector3.up;
        Vector3 origen = rb.position + transform.up;
        if (Physics.Raycast(origen, Vector3.down, out RaycastHit golpe, 5f, capasSuelo, QueryTriggerInteraction.Ignore))
            normal = golpe.normal;

        float inclinacion = Vector3.Angle(transform.up, normal);
        float impacto = Mathf.Max(0f, -Vector3.Dot(velocidadEnAire, normal));

        float danio = Mathf.Max(0f, inclinacion - inclinacionTolerada) * danioPorGrado
                    + Mathf.Max(0f, impacto - impactoTolerado) * danioPorMetroPorSegundo;
        danio = Mathf.Min(danio, danioMaximo);

        if (mostrarDepuracion)
            Debug.Log($"[AterrizajeSuave] aire={tiempoEnAire:0.0}s caída={caida:0.0}m inclinación={inclinacion:0}° impacto={impacto:0.0}m/s daño={danio:0}");

        Aterrizo?.Invoke(inclinacion, impacto, danio);

        GestorEntregas gestor = GestorEntregas.Instancia;
        if (gestor == null || gestor.Estado != GestorEntregas.EstadoRuta.EnRuta) return;

        if (danio > 0.5f)
        {
            gestor.RegistrarGolpe(danio);
            AudioJuego.Golpe();
            gestor.Mostrar($"¡Aterrizaje brusco! Estado de la caja: {gestor.Integridad:0}%");
        }
        else if (inclinacion <= inclinacionPerfecta && impacto <= impactoPerfecto && caida >= caidaParaFelicitar)
        {
            gestor.Mostrar("¡Aterrizaje perfecto!");
        }
    }
}
