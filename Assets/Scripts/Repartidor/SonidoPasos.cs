using UnityEngine;

/// <summary>
/// Sonido de pasos del repartidor, sincronizado con la animación:
/// suena cuando un pie (hueso del Animator) baja hasta el suelo.
/// Solo suena a pie (no en la moto), tocando el suelo (no al saltar) y en movimiento.
/// Corriendo suena más fuerte que caminando.
/// Funciona igual si lo mueve el jugador, una cinemática por código o un Timeline.
/// </summary>
[RequireComponent(typeof(Animator))]
public class SonidoPasos : MonoBehaviour
{
    [Header("Sonidos")]
    [Tooltip("Variantes de pisada; se elige una distinta cada vez.")]
    [SerializeField] private AudioClip[] pisadas;
    [Range(0f, 1f)] [SerializeField] private float volumenCaminando = 0.35f;
    [Range(0f, 1f)] [SerializeField] private float volumenCorriendo = 0.75f;

    [Header("Cuándo suena")]
    [Tooltip("Por debajo de esta velocidad (m/s) no suenan pasos.")]
    [SerializeField] private float velocidadMinima = 0.6f;
    [Tooltip("Velocidad (m/s) a la que se considera que corre (volumen máximo).")]
    [SerializeField] private float velocidadCorrer = 4.5f;
    [Tooltip("Qué tan cerca de su punto más bajo debe estar el pie para contar como apoyado (metros).")]
    [SerializeField] private float margenApoyo = 0.04f;
    [Tooltip("Cuánto debe subir el pie para poder sonar de nuevo (evita pasos dobles).")]
    [SerializeField] private float alturaLevantar = 0.06f;
    [SerializeField] private float tiempoMinimoEntrePasos = 0.15f;
    [Tooltip("Segundos entre pasos caminando y corriendo, por si no se detecta el pie (juego lento, pocos FPS).")]
    [SerializeField] private Vector2 ritmoCaminarCorrer = new Vector2(0.5f, 0.3f);
    [SerializeField] private LayerMask capasSuelo = ~0;

    private Animator animator;
    private Transform pieIzquierdo, pieDerecho;
    private ConductorMoto conductor;
    private AudioSource fuente;

    private Vector3 posicionAnterior;
    private float velocidad;
    private float ultimoPaso = -10f;
    private int ultimaPisada = -1;

    // Por pie: si está levantado y la altura más baja observada (se calibra solo).
    private bool levantadoI = true, levantadoD = true;
    private float minimoI = float.MaxValue, minimoD = float.MaxValue;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        pieIzquierdo = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
        pieDerecho = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightFoot) : null;
        conductor = GetComponent<ConductorMoto>();

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0.7f;          // casi 3D: se oye más cerca de la cámara
        fuente.rolloffMode = AudioRolloffMode.Linear;
        fuente.minDistance = 2f;
        fuente.maxDistance = 30f;

        posicionAnterior = transform.position;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // Velocidad horizontal real (sirve para cualquier forma de moverlo).
        Vector3 delta = transform.position - posicionAnterior;
        delta.y = 0f;
        posicionAnterior = transform.position;
        float instantanea = delta.magnitude / dt;
        if (instantanea > 15f) instantanea = 0f; // fue un teletransporte, no un paso
        velocidad = Mathf.Lerp(velocidad, instantanea, 1f - Mathf.Exp(-12f * dt));

        if (pieIzquierdo != null && pieDerecho != null)
        {
            RevisarPie(pieIzquierdo, ref levantadoI, ref minimoI, dt);
            RevisarPie(pieDerecho, ref levantadoD, ref minimoD, dt);
        }

        // Respaldo: si se mueve y hace rato que no suena un paso (pocos FPS, o el modelo
        // no tiene huesos de pies), suena igual al ritmo que corresponde a su velocidad.
        if (velocidad >= velocidadMinima)
        {
            float corriendo = Mathf.InverseLerp(velocidadMinima, velocidadCorrer, velocidad);
            float ritmo = Mathf.Lerp(ritmoCaminarCorrer.x, ritmoCaminarCorrer.y, corriendo);
            if (Time.time - ultimoPaso > ritmo * 1.3f) Pisar();
        }
    }

    private void RevisarPie(Transform pie, ref bool levantado, ref float minimo, float dt)
    {
        float altura = pie.position.y - transform.position.y;

        // Calibración: recuerda lo más bajo que llega el pie, y se adapta poco a poco.
        minimo = Mathf.Min(minimo + 0.02f * dt, altura);

        if (levantado && altura <= minimo + margenApoyo)
        {
            levantado = false;
            Pisar();
        }
        else if (!levantado && altura > minimo + alturaLevantar)
        {
            levantado = true;
        }
    }

    private void Pisar()
    {
        if (pisadas == null || pisadas.Length == 0) return;
        if (conductor != null && conductor.Montado) return;          // va en la moto
        if (velocidad < velocidadMinima) return;                     // quieto o casi
        if (Time.time - ultimoPaso < tiempoMinimoEntrePasos) return;
        if (!TocaSuelo()) return;                                    // en el aire

        ultimoPaso = Time.time;

        int i = Random.Range(0, pisadas.Length);
        if (pisadas.Length > 1 && i == ultimaPisada) i = (i + 1) % pisadas.Length;
        ultimaPisada = i;

        float corriendo = Mathf.InverseLerp(velocidadMinima, velocidadCorrer, velocidad);
        fuente.pitch = Random.Range(0.9f, 1.08f) + corriendo * 0.06f;
        fuente.PlayOneShot(pisadas[i], Mathf.Lerp(volumenCaminando, volumenCorriendo, corriendo));
    }

    private bool TocaSuelo()
    {
        Vector3 origen = transform.position + Vector3.up * 0.3f;
        return Physics.Raycast(origen, Vector3.down, 0.6f, capasSuelo, QueryTriggerInteraction.Ignore);
    }
}
