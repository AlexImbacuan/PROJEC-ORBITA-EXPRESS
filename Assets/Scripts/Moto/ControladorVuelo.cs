using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moto en el vacío: sin gravedad y sin suelo.
/// Avanza sola a velocidad de crucero. Flechas (o WASD): arriba/abajo suben y bajan la nariz,
/// izquierda/derecha giran. Shift es turbo. El ratón queda libre para apuntar y disparar.
/// (Con "avanceAutomatico" apagado vuelve al control anterior: W/S empujan y el ratón cabecea.)
/// Va en la misma moto que ControladorMoto y lo apaga, para que los resortes
/// del suelo no peleen con el vuelo. Solo se usa en el nivel de espacio.
/// </summary>
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Rigidbody))]
public class ControladorVuelo : MonoBehaviour
{
    [Header("Avance automático")]
    [Tooltip("La moto avanza sola; las flechas solo la dirigen.")]
    [SerializeField] private bool avanceAutomatico = true;
    [SerializeField] private float velocidadCrucero = 12f;
    [Tooltip("Qué tan rápido sube o baja la nariz con las flechas (grados por segundo).")]
    [SerializeField] private float velocidadCabeceo = 90f;

    [Header("Empuje")]
    [SerializeField] private float aceleracion = 18f;
    [SerializeField] private float velocidadMaxima = 12f;
    [SerializeField] private float velocidadMaximaReversa = 4f;
    [SerializeField] private float multiplicadorTurbo = 1.5f;
    [Tooltip("Frena el avance al soltar el acelerador. En el espacio no hay rozamiento del suelo.")]
    [SerializeField] private float frenadoSuave = 0.6f;
    [Tooltip("Qué tanto se anula el derrape lateral. Alto = la moto va hacia donde apunta.")]
    [SerializeField] private float agarreLateral = 3f;

    [Header("Giro")]
    [SerializeField] private float velocidadGiro = 70f;
    [SerializeField] private float cabeceoMaximo = 35f;
    [SerializeField] private float sensibilidadRaton = 0.08f;
    [SerializeField] private float sensibilidadStick = 40f;
    [Tooltip("Inclinación lateral al girar, en grados.")]
    [SerializeField] private float alabeoMaximo = 18f;
    [SerializeField] private float respuestaAlabeo = 4f;

    private Rigidbody rb;
    private ControladorMoto flotado;
    private InputAction accionMover;
    private InputAction accionTurbo;
    private InputAction accionMirar;

    private Vector2 entrada;
    private Vector2 mirar;
    private bool turbo;
    private float yaw;
    private float pitch;
    private float roll;
    private Vector3 ultimaPosicion;
    private bool listo;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        flotado = GetComponent<ControladorMoto>();
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        accionMover = InputSystem.actions.FindAction("Player/Move");
        accionTurbo = InputSystem.actions.FindAction("Player/Sprint");
        accionMirar = InputSystem.actions.FindAction("Player/Look");

        if (GetComponent<DisparosVuelo>() == null)
            gameObject.AddComponent<DisparosVuelo>();
    }

    private void Start()
    {
        // El gestor ya montó al repartidor y encendió el flotado. Aquí se apaga.
        if (flotado != null) flotado.enabled = false;

        // En el espacio no se puede bajar de la moto con E.
        var conductor = FindAnyObjectByType<ConductorMoto>();
        if (conductor != null) conductor.EntradaBloqueada = true;
        rb.useGravity = false;

        Vector3 euler = rb.rotation.eulerAngles;
        yaw = euler.y;
        pitch = 0f;
        roll = 0f;
        ultimaPosicion = rb.position;
        listo = true;
    }

    private void Update()
    {
        bool activo = flotado == null || flotado.ControlActivo;
        entrada = activo && accionMover != null ? accionMover.ReadValue<Vector2>() : Vector2.zero;
        turbo = activo && accionTurbo != null && accionTurbo.IsPressed();
        mirar = activo && accionMirar != null ? accionMirar.ReadValue<Vector2>() : Vector2.zero;

        if (avanceAutomatico)
        {
            // Arriba sube la nariz, abajo la baja; al soltar se endereza sola.
            float objetivo = -entrada.y * cabeceoMaximo;
            pitch = Mathf.MoveTowards(pitch, objetivo, velocidadCabeceo * Time.deltaTime);
            return;
        }

        // El delta del ratón es por frame: se aplica aquí, no en FixedUpdate.
        bool esRaton = accionMirar != null && accionMirar.activeControl != null
                       && accionMirar.activeControl.device is Pointer;
        float deltaCabeceo = esRaton ? mirar.y * sensibilidadRaton : mirar.y * sensibilidadStick * Time.deltaTime;
        // Rotar en X positivo baja el morro. El ratón hacia arriba lo sube.
        pitch = Mathf.Clamp(pitch - deltaCabeceo, -cabeceoMaximo, cabeceoMaximo);
    }

    private void FixedUpdate()
    {
        if (!listo) return;

        rb.useGravity = false;
        if (flotado != null && flotado.enabled) flotado.enabled = false;

        // Un teletransporte (punto de control) es un salto grande: se endereza la moto.
        if ((rb.position - ultimaPosicion).sqrMagnitude > 64f)
        {
            yaw = rb.rotation.eulerAngles.y;
            pitch = 0f;
            roll = 0f;
            rb.angularVelocity = Vector3.zero;
        }

        float dt = Time.fixedDeltaTime;
        yaw += entrada.x * velocidadGiro * dt;

        float alabeoDeseado = -entrada.x * alabeoMaximo;
        roll = Mathf.Lerp(roll, alabeoDeseado, 1f - Mathf.Exp(-respuestaAlabeo * dt));

        rb.MoveRotation(Quaternion.Euler(pitch, yaw, roll));
        rb.angularVelocity = Vector3.zero;

        Vector3 adelante = rb.rotation * Vector3.forward;
        float velocidadAdelante = Vector3.Dot(rb.linearVelocity, adelante);

        if (avanceAutomatico)
        {
            // Crucero: acelera hasta la velocidad fija (más con turbo). Sin control, se detiene.
            bool activo = flotado == null || flotado.ControlActivo;
            float deseada = activo ? velocidadCrucero * (turbo ? multiplicadorTurbo : 1f) : 0f;
            float cambio = Mathf.Clamp(deseada - velocidadAdelante, -aceleracion * dt, aceleracion * dt);
            rb.AddForce(adelante * (cambio / dt), ForceMode.Acceleration);

            Vector3 deriva = Vector3.ProjectOnPlane(rb.linearVelocity, adelante);
            rb.AddForce(-deriva * agarreLateral, ForceMode.Acceleration);
            ultimaPosicion = rb.position;
            return;
        }
        float maxima = entrada.y >= 0f
            ? velocidadMaxima * (turbo ? multiplicadorTurbo : 1f)
            : velocidadMaximaReversa;

        bool empujar = entrada.y > 0.01f && velocidadAdelante < maxima;
        bool frenarAtras = entrada.y < -0.01f && velocidadAdelante > -maxima;
        if (empujar || frenarAtras)
            rb.AddForce(adelante * (entrada.y * aceleracion), ForceMode.Acceleration);
        else if (Mathf.Abs(entrada.y) <= 0.01f)
            rb.AddForce(-adelante * (velocidadAdelante * frenadoSuave), ForceMode.Acceleration);

        Vector3 lateral = Vector3.ProjectOnPlane(rb.linearVelocity, adelante);
        rb.AddForce(-lateral * agarreLateral, ForceMode.Acceleration);

        ultimaPosicion = rb.position;
    }
}
