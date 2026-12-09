using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Efecto de los botones del menú: al pasar el ratón o seleccionarlo con teclado/mando
/// crece un poco y cambia de color, y suena. Si el botón no está disponible se ve apagado.
/// Va en el mismo objeto que el Button (se encarga él de los colores, no el Button).
/// </summary>
[RequireComponent(typeof(Button))]
public class BotonMenu : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerClickHandler, ISubmitHandler
{
    [Header("Partes")]
    [SerializeField] private Image fondo;
    [SerializeField] private TextMeshProUGUI texto;

    [Header("Colores")]
    [SerializeField] private Color colorFondo = new Color(0.08f, 0.09f, 0.22f, 0.95f);
    [SerializeField] private Color colorFondoResaltado = new Color(1f, 0.55f, 0.12f, 1f);
    [SerializeField] private Color colorTexto = new Color(1f, 0.94f, 0.8f, 1f);
    [SerializeField] private Color colorTextoResaltado = new Color(0.05f, 0.05f, 0.16f, 1f);
    [Tooltip("Cuánto se apagan los colores cuando el botón no se puede usar.")]
    [Range(0f, 1f)] [SerializeField] private float opacidadDesactivado = 0.35f;

    [Header("Movimiento")]
    [SerializeField] private float escalaResaltado = 1.05f;
    [SerializeField] private float velocidad = 14f;

    private Button boton;
    private Vector3 escalaBase;
    private bool resaltado;
    private float ultimoSonido = -1f;

    private void Awake()
    {
        boton = GetComponent<Button>();
        boton.transition = Selectable.Transition.None; // los colores los maneja este script
        if (fondo == null) fondo = GetComponent<Image>();
        if (texto == null) texto = GetComponentInChildren<TextMeshProUGUI>();
        escalaBase = transform.localScale;
        Aplicar(1f);
    }

    private void OnDisable()
    {
        resaltado = false;
        transform.localScale = escalaBase;
    }

    private void Update()
    {
        // Funciona aunque el tiempo del juego esté detenido.
        Aplicar(1f - Mathf.Exp(-velocidad * Time.unscaledDeltaTime));
    }

    private void Aplicar(float t)
    {
        bool activo = boton.IsInteractable();
        bool brillo = resaltado && activo;
        // Se apaga solo si el botón mismo está desactivado (por ejemplo Jugar sin nombre),
        // no cuando hay un panel encima que bloquea todo el menú.
        bool apagado = !boton.interactable;

        Vector3 escala = brillo ? escalaBase * escalaResaltado : escalaBase;
        transform.localScale = Vector3.Lerp(transform.localScale, escala, t);

        Color f = brillo ? colorFondoResaltado : colorFondo;
        Color x = brillo ? colorTextoResaltado : colorTexto;
        if (apagado) { f.a *= opacidadDesactivado; x.a *= opacidadDesactivado; }

        if (fondo != null) fondo.color = Color.Lerp(fondo.color, f, t);
        if (texto != null) texto.color = Color.Lerp(texto.color, x, t);
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (!boton.IsInteractable()) return;
        // Con el ratón encima, también queda seleccionado (así teclado y ratón no se pelean).
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        else Resaltar();
    }

    public void OnPointerExit(PointerEventData e) { }

    public void OnSelect(BaseEventData e) => Resaltar();

    public void OnDeselect(BaseEventData e) => resaltado = false;

    public void OnPointerClick(PointerEventData e) => SonarClic();

    public void OnSubmit(BaseEventData e) => SonarClic();

    private void Resaltar()
    {
        resaltado = true;
        // Evita que suene dos veces seguidas (al entrar con el ratón y al seleccionarse).
        if (Time.unscaledTime - ultimoSonido > 0.08f && boton.IsInteractable())
        {
            ultimoSonido = Time.unscaledTime;
            if (SonidosMenu.Instancia != null) SonidosMenu.Instancia.Resaltar();
        }
    }

    private void SonarClic()
    {
        if (boton.IsInteractable() && SonidosMenu.Instancia != null) SonidosMenu.Instancia.Clic();
    }
}
