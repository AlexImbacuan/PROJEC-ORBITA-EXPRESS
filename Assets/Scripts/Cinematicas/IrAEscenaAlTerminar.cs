using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

/// <summary>
/// Carga la escena siguiente cuando termina una cinemática, o antes si el jugador la salta.
/// Sirve para cinemáticas de Timeline (PlayableDirector) y para CinematicaSalidaPizzeria.
/// Asigna solo la que corresponda.
/// Opcional: precarga la escena siguiente en segundo plano (el cambio es inmediato)
/// y puede salir antes del final del Timeline (por ejemplo si al final solo queda pantalla negra).
/// </summary>
public class IrAEscenaAlTerminar : MonoBehaviour
{
    [Tooltip("Nombre exacto de la escena a cargar (debe estar en Build Profiles).")]
    [SerializeField] private string escenaSiguiente = "MenuPrincipal";

    [Header("Cinemática (asigna una)")]
    [Tooltip("Para cinemáticas hechas con Timeline.")]
    [SerializeField] private PlayableDirector director;
    [Tooltip("Para la cinemática de salida de la pizzería.")]
    [SerializeField] private CinematicaSalidaPizzeria cinematicaPizzeria;

    [Header("Salida")]
    [Tooltip("Segundo del Timeline en el que se cambia de escena. 0 = al terminar el Timeline.")]
    [SerializeField, Min(0f)] private float segundoDeSalida = 0f;
    [Tooltip("Carga la escena siguiente en segundo plano mientras corre la cinemática, para que el cambio no espere.")]
    [SerializeField] private bool precargar = true;
    [Tooltip("Segundos antes de salir en los que baja el sonido de la escena, para no cortarlo de golpe. 0 = sin fundido.")]
    [SerializeField, Min(0f)] private float fundidoAudio = 0.5f;

    [Header("Saltar")]
    [SerializeField] private bool permitirSaltar = true;
    [Tooltip("Segundos al inicio en los que no se puede saltar, para no saltarla sin querer.")]
    [SerializeField] private float esperaAntesDePermitirSaltar = 1f;

    private bool cargando;
    private bool bajandoAudio;
    private AsyncOperation precarga;

    private void OnEnable()
    {
        if (director != null) director.stopped += AlTerminarDirector;
    }

    private void OnDisable()
    {
        if (director != null) director.stopped -= AlTerminarDirector;
    }

    private void Start()
    {
        if (!precargar) return;
        precarga = SceneManager.LoadSceneAsync(escenaSiguiente);
        if (precarga != null) precarga.allowSceneActivation = false; // queda lista, esperando
    }

    private void Update()
    {
        if (cargando) return;

        // Con Wrap Mode "Hold" el Timeline no avisa con "stopped": se queda en el último cuadro.
        bool timelineEnFinal = false;
        if (director != null && director.duration > 0)
        {
            double fin = segundoDeSalida > 0f ? System.Math.Min(segundoDeSalida, director.duration) : director.duration;
            timelineEnFinal = director.time >= fin - 0.05;

            // Poco antes de salir, el sonido de la escena se apaga suave.
            if (!bajandoAudio && fundidoAudio > 0f && director.time >= fin - fundidoAudio)
            {
                bajandoAudio = true;
                StartCoroutine(BajarAudio((float)(fin - director.time)));
            }
        }
        bool pizzeriaTerminada = cinematicaPizzeria != null && cinematicaPizzeria.Terminada;

        if (timelineEnFinal || pizzeriaTerminada)
        {
            Cargar();
            return;
        }

        if (permitirSaltar && Time.timeSinceLevelLoad >= esperaAntesDePermitirSaltar && SePidioSaltar())
            Cargar();
    }

    private static bool SePidioSaltar()
    {
        bool tecla = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
        bool clic = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool boton = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
        return tecla || clic || boton;
    }

    private void AlTerminarDirector(PlayableDirector _) => Cargar();

    /// <summary>Baja el volumen de todas las fuentes de sonido de esta escena.</summary>
    private System.Collections.IEnumerator BajarAudio(float duracion)
    {
        var fuentes = new System.Collections.Generic.List<AudioSource>();
        var volumenes = new System.Collections.Generic.List<float>();
        foreach (GameObject raiz in gameObject.scene.GetRootGameObjects())
            foreach (AudioSource fuente in raiz.GetComponentsInChildren<AudioSource>())
            {
                fuentes.Add(fuente);
                volumenes.Add(fuente.volume);
            }

        duracion = Mathf.Max(0.05f, duracion);
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / duracion;
            for (int i = 0; i < fuentes.Count; i++)
                if (fuentes[i] != null) fuentes[i].volume = volumenes[i] * k;
            yield return null;
        }
        foreach (AudioSource fuente in fuentes)
            if (fuente != null) fuente.volume = 0f;
    }

    private void Cargar()
    {
        if (cargando) return;
        cargando = true;

        if (precarga != null) precarga.allowSceneActivation = true; // ya estaba cargada: cambia al instante
        else SceneManager.LoadScene(escenaSiguiente);
    }
}
