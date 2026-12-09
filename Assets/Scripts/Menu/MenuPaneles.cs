using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Paneles secundarios del menú: Opciones (volumen general) y Controles.
/// También deja seleccionado el primer elemento al abrir el menú, para poder usarlo
/// con teclado o mando. Escape (o el botón "atrás" del mando) cierra el panel abierto.
/// </summary>
public class MenuPaneles : MonoBehaviour
{
    private const string ClaveVolumen = "VolumenGeneral";

    [Header("Menú principal")]
    [SerializeField] private CanvasGroup panelPrincipal;
    [Tooltip("Lo primero que queda seleccionado al abrir el menú.")]
    [SerializeField] private Selectable primerSeleccionado;

    [Header("Opciones")]
    [SerializeField] private CanvasGroup panelOpciones;
    [SerializeField] private Button botonOpciones;
    [SerializeField] private Button botonVolverOpciones;
    [SerializeField] private Slider sliderVolumen;
    [SerializeField] private TextMeshProUGUI textoVolumen;

    [Header("Controles")]
    [SerializeField] private CanvasGroup panelControles;
    [SerializeField] private Button botonControles;
    [SerializeField] private Button botonVolverControles;

    [SerializeField] private float duracionFundido = 0.2f;

    private CanvasGroup panelAbierto;
    private Selectable abiertoDesde;

    private void Start()
    {
        // Volumen guardado de la vez anterior.
        float volumen = PlayerPrefs.GetFloat(ClaveVolumen, 1f);
        AudioListener.volume = volumen;
        if (sliderVolumen != null)
        {
            sliderVolumen.minValue = 0f;
            sliderVolumen.maxValue = 1f;
            sliderVolumen.SetValueWithoutNotify(volumen);
            sliderVolumen.onValueChanged.AddListener(CambiarVolumen);
        }
        MostrarVolumen(volumen);

        if (botonOpciones != null) botonOpciones.onClick.AddListener(() => Abrir(panelOpciones, botonOpciones, sliderVolumen));
        if (botonControles != null) botonControles.onClick.AddListener(() => Abrir(panelControles, botonControles, botonVolverControles));
        if (botonVolverOpciones != null) botonVolverOpciones.onClick.AddListener(Cerrar);
        if (botonVolverControles != null) botonVolverControles.onClick.AddListener(Cerrar);

        Ocultar(panelOpciones);
        Ocultar(panelControles);
        Mostrar(panelPrincipal);

        if (primerSeleccionado != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(primerSeleccionado.gameObject);
    }

    private void Update()
    {
        if (panelAbierto == null) return;
        bool atras = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                     || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (atras) Cerrar();
    }

    private void Abrir(CanvasGroup panel, Selectable desde, Selectable seleccionar)
    {
        if (panel == null) return;
        panelAbierto = panel;
        abiertoDesde = desde;
        Bloquear(panelPrincipal);
        StartCoroutine(Fundir(panel, 1f));
        panel.interactable = true;
        panel.blocksRaycasts = true;
        if (seleccionar != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(seleccionar.gameObject);
    }

    private void Cerrar()
    {
        if (panelAbierto == null) return;
        CanvasGroup panel = panelAbierto;
        panelAbierto = null;
        panel.interactable = false;
        panel.blocksRaycasts = false;
        StartCoroutine(Fundir(panel, 0f));
        Mostrar(panelPrincipal);
        if (abiertoDesde != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(abiertoDesde.gameObject);
    }

    private void CambiarVolumen(float valor)
    {
        AudioListener.volume = valor;
        PlayerPrefs.SetFloat(ClaveVolumen, valor);
        MostrarVolumen(valor);
    }

    private void MostrarVolumen(float valor)
    {
        if (textoVolumen != null) textoVolumen.text = Mathf.RoundToInt(valor * 100f) + " %";
    }

    private static void Ocultar(CanvasGroup g)
    {
        if (g == null) return;
        g.alpha = 0f;
        g.interactable = false;
        g.blocksRaycasts = false;
    }

    private static void Mostrar(CanvasGroup g)
    {
        if (g == null) return;
        g.alpha = 1f;
        g.interactable = true;
        g.blocksRaycasts = true;
    }

    private static void Bloquear(CanvasGroup g)
    {
        if (g == null) return;
        g.interactable = false;
        g.blocksRaycasts = false;
    }

    private IEnumerator Fundir(CanvasGroup g, float hasta)
    {
        float desde = g.alpha;
        for (float t = 0f; t < duracionFundido; t += Time.unscaledDeltaTime)
        {
            g.alpha = Mathf.Lerp(desde, hasta, t / duracionFundido);
            yield return null;
        }
        g.alpha = hasta;
    }
}
