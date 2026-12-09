using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Subtítulo de chat en la parte de abajo de la pantalla: muestra la miniatura de quien escribe,
/// un "escribiendo..." y luego el mensaje letra por letra, como si lo estuvieran tecleando.
/// La cinemática llama a <see cref="Mostrar"/> y <see cref="Ocultar"/>.
/// </summary>
public class SubtituloMensaje : MonoBehaviour
{
    [Header("Referencias de la interfaz")]
    [SerializeField] private CanvasGroup grupo;
    [Tooltip("Panel que sube desde abajo al aparecer.")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private Text textoRemitente;
    [SerializeField] private Text textoMensaje;
    [SerializeField] private Text textoEscribiendo;

    [Header("Ritmo")]
    [SerializeField] private float letrasPorSegundo = 22f;
    [Tooltip("Pausa extra tras una coma.")]
    [SerializeField] private float pausaComa = 0.2f;
    [Tooltip("Pausa extra tras . ! o ?")]
    [SerializeField] private float pausaPunto = 0.35f;
    [SerializeField] private float duracionAparecer = 0.35f;

    [Header("Sonido de tecleo")]
    [Tooltip("Si se deja vacío, se genera un clic corto por código.")]
    [SerializeField] private AudioClip sonidoTecla;
    [Range(0f, 1f)] [SerializeField] private float volumenTecla = 0.35f;

    private AudioSource fuente;
    private Vector2 posicionPanel;

    private GameObject boton;
    private Text textoBoton;
    private bool pulsado;

    private void Awake()
    {
        if (panel != null) posicionPanel = panel.anchoredPosition;
        if (grupo != null) grupo.alpha = 0f;

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        if (sonidoTecla == null) sonidoTecla = CrearClic();
    }

    /// <summary>Aparece, muestra "escribiendo..." y teclea el mensaje.</summary>
    public IEnumerator Mostrar(string remitente, string mensaje, float tiempoEscribiendo)
    {
        textoRemitente.text = remitente;
        textoMensaje.text = "";
        textoEscribiendo.gameObject.SetActive(true);

        // Sube y aparece.
        for (float t = 0f; t < duracionAparecer; t += Time.deltaTime)
        {
            float k = Suavizar(t / duracionAparecer);
            grupo.alpha = k;
            panel.anchoredPosition = posicionPanel + Vector2.down * (40f * (1f - k));
            yield return null;
        }
        grupo.alpha = 1f;
        panel.anchoredPosition = posicionPanel;

        // "escribiendo" con puntitos animados.
        for (float t = 0f; t < tiempoEscribiendo; t += Time.deltaTime)
        {
            int puntos = 1 + (int)(t * 3f) % 3;
            textoEscribiendo.text = "escribiendo" + new string('.', puntos);
            yield return null;
        }
        textoEscribiendo.gameObject.SetActive(false);

        // Tecleo letra por letra (Enter o clic lo completa de una vez).
        for (int i = 0; i < mensaje.Length; i++)
        {
            if (boton != null && QuiereAvanzar())
            {
                textoMensaje.text = mensaje;
                break;
            }
            char c = mensaje[i];
            textoMensaje.text = mensaje.Substring(0, i + 1);
            if (!char.IsWhiteSpace(c))
            {
                fuente.pitch = Random.Range(0.85f, 1.2f);
                fuente.PlayOneShot(sonidoTecla, volumenTecla);
            }

            float espera = 1f / letrasPorSegundo;
            if (c == ',') espera += pausaComa;
            else if (c == '.' || c == '!' || c == '?') espera += pausaPunto;
            yield return new WaitForSeconds(espera);
        }
    }

    /// <summary>
    /// Activa el modo con botón "Siguiente": deja espacio para el botón y permite completar
    /// el tecleo con Enter. Lo usan los mensajes del jefe al empezar los niveles.
    /// </summary>
    public void UsarBoton()
    {
        if (boton == null) CrearBoton();
    }

    /// <summary>
    /// Muestra el botón (con el texto indicado) y espera a que el jugador lo pulse:
    /// clic en el botón, Enter o el botón A del mando. Así cada mensaje se lee a su ritmo.
    /// </summary>
    public IEnumerator EsperarSiguiente(string texto = "SIGUIENTE")
    {
        if (boton == null) CrearBoton();
        textoBoton.text = texto + "   (Enter)";
        boton.SetActive(true);
        pulsado = false;
        yield return null; // que la misma pulsación que completó el texto no cuente
        while (!pulsado && !QuiereAvanzar())
        {
            // El botón late para que se note.
            boton.transform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Time.unscaledTime * 5f));
            yield return null;
        }
        boton.SetActive(false);
        fuente.pitch = 1.3f;
        fuente.PlayOneShot(sonidoTecla, volumenTecla * 1.5f);
    }

    private static bool QuiereAvanzar()
    {
        Keyboard teclado = Keyboard.current;
        Gamepad mando = Gamepad.current;
        return (teclado != null && (teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame))
               || (mando != null && mando.buttonSouth.wasPressedThisFrame);
    }

    /// <summary>Botón naranja abajo a la derecha del panel; agranda el panel para que no tape el texto.</summary>
    private void CrearBoton()
    {
        panel.sizeDelta += new Vector2(0f, 48f);
        posicionPanel += new Vector2(0f, 24f);
        panel.anchoredPosition = posicionPanel;

        boton = new GameObject("Boton_Siguiente", typeof(RectTransform));
        boton.transform.SetParent(panel, false);
        var rect = (RectTransform)boton.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-22f, 12f);
        rect.sizeDelta = new Vector2(300f, 46f);
        var fondo = boton.AddComponent<Image>();
        fondo.color = new Color(1f, 0.55f, 0.12f);
        var accion = boton.AddComponent<Button>();
        accion.targetGraphic = fondo;
        accion.onClick.AddListener(() => pulsado = true);

        textoBoton = new GameObject("Texto", typeof(RectTransform)).AddComponent<Text>();
        textoBoton.transform.SetParent(boton.transform, false);
        var rt = textoBoton.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        textoBoton.font = textoMensaje.font;
        textoBoton.fontSize = 24;
        textoBoton.fontStyle = FontStyle.Bold;
        textoBoton.alignment = TextAnchor.MiddleCenter;
        textoBoton.color = new Color(0.08f, 0.07f, 0.1f);
        textoBoton.raycastTarget = false;
        boton.SetActive(false);

        // Para poder hacer clic: el Canvas necesita un GraphicRaycaster y la escena un EventSystem.
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
        if (grupo != null) { grupo.interactable = true; grupo.blocksRaycasts = true; }
        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    /// <summary>Desvanece el subtítulo.</summary>
    public IEnumerator Ocultar(float duracion)
    {
        float inicio = grupo.alpha;
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            grupo.alpha = Mathf.Lerp(inicio, 0f, t / duracion);
            yield return null;
        }
        grupo.alpha = 0f;
    }

    private static float Suavizar(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    /// <summary>Clic de tecla sintético: ruido muy corto que se apaga rápido.</summary>
    private static AudioClip CrearClic()
    {
        const int frecuencia = 44100;
        int muestras = frecuencia / 40; // 25 ms
        var datos = new float[muestras];
        var azar = new System.Random(7);
        for (int i = 0; i < muestras; i++)
        {
            float caida = Mathf.Exp(-i / (frecuencia * 0.004f));
            datos[i] = ((float)azar.NextDouble() * 2f - 1f) * caida * 0.6f;
        }
        AudioClip clip = AudioClip.Create("Tecla", muestras, 1, frecuencia, false);
        clip.SetData(datos, 0);
        return clip;
    }
}
