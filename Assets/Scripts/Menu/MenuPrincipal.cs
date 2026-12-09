using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menú principal: pide el nombre del repartidor, y los botones Jugar y Salir.
/// Va en el Canvas del menú.
/// </summary>
public class MenuPrincipal : MonoBehaviour
{
    [Header("Interfaz")]
    [SerializeField] private TMP_InputField campoNombre;
    [SerializeField] private Button botonJugar;
    [SerializeField] private Button botonSalir;

    [Tooltip("Si está activado, el campo aparece con el último nombre usado. Desactivado: empieza vacío.")]
    [SerializeField] private bool recordarNombre = false;

    [Header("Escena")]
    [Tooltip("Nombre exacto de la escena que se carga al presionar Jugar (debe estar en Build Profiles).")]
    [SerializeField] private string escenaJugar = "PruebaEntregas";

    [Header("Transición (opcional)")]
    [Tooltip("Imagen negra a pantalla completa con CanvasGroup. Si está asignada, el menú aparece y se va con un fundido.")]
    [SerializeField] private CanvasGroup fundido;
    [SerializeField] private float duracionFundido = 0.8f;

    private bool cargando;

    private void Start()
    {
        if (fundido != null) StartCoroutine(Fundir(1f, 0f));

        if (campoNombre != null)
        {
            campoNombre.characterLimit = DatosJugador.LargoMaximoNombre;
            // Empieza vacío para que cada jugador escriba su nombre
            // (el nombre se guarda igual al presionar Jugar; lo usa el mensaje del jefe).
            campoNombre.text = recordarNombre ? DatosJugador.Nombre : "";
            campoNombre.onValueChanged.AddListener(_ => ActualizarBotonJugar());
            campoNombre.onSubmit.AddListener(_ => Jugar()); // Enter = Jugar
        }

        if (botonJugar != null) botonJugar.onClick.AddListener(Jugar);
        if (botonSalir != null) botonSalir.onClick.AddListener(Salir);

        ActualizarBotonJugar();
    }

    /// <summary>Jugar solo se puede presionar si hay un nombre escrito.</summary>
    private void ActualizarBotonJugar()
    {
        if (botonJugar == null || campoNombre == null) return;
        botonJugar.interactable = DatosJugador.Limpiar(campoNombre.text).Length > 0;
    }

    public void Jugar()
    {
        if (cargando) return;
        string nombre = campoNombre != null ? DatosJugador.Limpiar(campoNombre.text) : "";
        if (nombre.Length == 0) return;

        DatosJugador.Nombre = nombre;

        if (fundido == null)
        {
            SceneManager.LoadScene(escenaJugar);
            return;
        }

        cargando = true;
        if (SonidosMenu.Instancia != null) SonidosMenu.Instancia.Apagar(duracionFundido);
        StartCoroutine(FundirYCargar());
    }

    private IEnumerator FundirYCargar()
    {
        yield return Fundir(fundido.alpha, 1f);
        SceneManager.LoadScene(escenaJugar);
    }

    private IEnumerator Fundir(float desde, float hasta)
    {
        fundido.blocksRaycasts = true;
        for (float t = 0f; t < duracionFundido; t += Time.unscaledDeltaTime)
        {
            fundido.alpha = Mathf.Lerp(desde, hasta, t / duracionFundido);
            yield return null;
        }
        fundido.alpha = hasta;
        fundido.blocksRaycasts = hasta > 0.5f; // al terminar de aparecer el menú, deja hacer clic
    }

    public void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
