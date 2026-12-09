using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Tarjeta de inicio con el mismo aspecto que el celular del jefe en CimaMontana:
/// marco oscuro, franja naranja de Órbita Express, burbuja clara y botón verde.
/// El nivel y el conteo esperan a Enter.
/// </summary>
[DefaultExecutionOrder(50)]
public class TarjetaInicio : MonoBehaviour
{
    [TextArea(3, 6)]
    [SerializeField] private string mensaje =
        "Esquiva los asteroides y las naves para entregar la pizza\n\n" +
        "No salgas del camino o golpearás con la lluvia de meteoritos\n\n" +
        "Usa el mouse para ir hacia arriba o abajo y para apuntar. Click o Espacio dispara";

    [SerializeField] private string pie = "Presiona Enter para iniciar";

    private CanvasGroup grupo;
    private Image boton;
    private bool cerrada;
    private static Sprite redondo;
    private static Font fuente;

    private void Awake()
    {
        var muestra = GetComponentInChildren<Image>(true);
        if (muestra != null) redondo = muestra.sprite;
        if (fuente == null)
        {
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
        Construir();
    }

    private void Start()
    {
        var gestor = GestorCamino.Instancia;
        if (gestor == null || !gestor.EnEspera)
        {
            if (grupo != null) Destroy(grupo.gameObject);
            enabled = false;
        }
    }

    private void Update()
    {
        if (cerrada || grupo == null) return;

        if (grupo.alpha < 1f)
            grupo.alpha = Mathf.MoveTowards(grupo.alpha, 1f, Time.deltaTime / 0.35f);

        if (boton != null)
        {
            float pulso = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
            boton.color = new Color(0.2f, 0.75f, 0.35f, pulso);
        }

        var teclado = Keyboard.current;
        if (teclado != null && (teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame))
            Cerrar();
    }

    private void Cerrar()
    {
        if (cerrada) return;
        cerrada = true;
        if (GestorCamino.Instancia != null) GestorCamino.Instancia.Comenzar();
        StartCoroutine(Fundir());
    }

    private IEnumerator Fundir()
    {
        grupo.blocksRaycasts = false;
        float inicio = grupo.alpha;
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            grupo.alpha = Mathf.Lerp(inicio, 0f, t / 0.3f);
            yield return null;
        }
        if (grupo != null) Destroy(grupo.gameObject);
    }

    private void Construir()
    {
        var raiz = new GameObject("Tarjeta_Inicio", typeof(RectTransform), typeof(CanvasGroup));
        raiz.transform.SetParent(transform, false);
        Estirar(raiz.GetComponent<RectTransform>());
        grupo = raiz.GetComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.interactable = false;
        grupo.blocksRaycasts = true;
        raiz.transform.SetAsLastSibling();

        var velo = Imagen(raiz.transform, "Velo", new Color(0f, 0f, 0f, 0.62f), false);
        Estirar(velo.rectTransform);

        var celular = Imagen(raiz.transform, "Celular", new Color(0.06f, 0.06f, 0.08f, 1f), true);
        var marco = celular.rectTransform;
        marco.anchorMin = marco.anchorMax = new Vector2(0.5f, 0.5f);
        marco.pivot = new Vector2(0.5f, 0.5f);
        marco.sizeDelta = new Vector2(520f, 800f);

        var pantalla = Imagen(celular.transform, "Pantalla", new Color(0.11f, 0.13f, 0.2f, 1f), true);
        Estirar(pantalla.rectTransform);
        pantalla.rectTransform.offsetMin = new Vector2(16f, 16f);
        pantalla.rectTransform.offsetMax = new Vector2(-16f, -16f);

        var layout = pantalla.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(24, 24, 22, 26);
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var encabezado = Imagen(pantalla.transform, "Encabezado", new Color(1f, 0.45f, 0.12f, 1f), true);
        encabezado.gameObject.AddComponent<LayoutElement>().preferredHeight = 90f;
        Texto(encabezado.transform, "ÓRBITA EXPRESS", 32, FontStyle.Bold, Color.white);

        var remitente = new GameObject("Remitente", typeof(RectTransform));
        remitente.transform.SetParent(pantalla.transform, false);
        remitente.AddComponent<LayoutElement>().preferredHeight = 36f;
        Texto(remitente.transform, "EL JEFE", 26, FontStyle.Bold, new Color(0.8f, 0.85f, 1f, 1f));

        var burbuja = Imagen(pantalla.transform, "Burbuja_Mensaje", new Color(0.95f, 0.95f, 0.97f, 1f), true);
        var alto = burbuja.gameObject.AddComponent<LayoutElement>();
        alto.flexibleHeight = 1f;
        alto.minHeight = 340f;
        var cuerpo = Texto(burbuja.transform, mensaje, 26, FontStyle.Bold, new Color(0.12f, 0.12f, 0.15f, 1f));
        cuerpo.rectTransform.offsetMin = new Vector2(28f, 24f);
        cuerpo.rectTransform.offsetMax = new Vector2(-28f, -24f);

        boton = Imagen(pantalla.transform, "Boton_Aceptar", new Color(0.2f, 0.75f, 0.35f, 1f), true);
        boton.gameObject.AddComponent<LayoutElement>().preferredHeight = 78f;
        Texto(boton.transform, pie, 24, FontStyle.Bold, Color.white);
    }

    private Image Imagen(Transform padre, string nombre, Color color, bool redondeada)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(padre, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        if (redondeada && redondo != null)
        {
            img.sprite = redondo;
            img.type = Image.Type.Sliced;
        }
        return img;
    }

    private static Text Texto(Transform padre, string valor, int tamano, FontStyle estilo, Color color)
    {
        var go = new GameObject("Texto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(padre, false);
        var texto = go.GetComponent<Text>();
        texto.font = fuente;
        texto.text = valor;
        texto.fontSize = tamano;
        texto.fontStyle = estilo;
        texto.color = color;
        texto.alignment = TextAnchor.MiddleCenter;
        texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        texto.verticalOverflow = VerticalWrapMode.Overflow;
        texto.raycastTarget = false;
        var rect = texto.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return texto;
    }

    private static void Estirar(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }
}
