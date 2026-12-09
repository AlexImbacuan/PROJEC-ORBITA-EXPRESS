using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cartel sobre la moto cuando el repartidor va a pie, para que se entienda cómo subirse:
/// - Lejos: "Tu moto" con una flechita.
/// - Al alcance: una tecla [E] y "Subir a la moto", latiendo.
/// Se dibuja en el Canvas del HUD (va en el objeto del HUD) siguiendo la posición de la moto en pantalla.
/// </summary>
public class AvisoSubirMoto : MonoBehaviour
{
    [Tooltip("Distancia (m) hasta la que se ve el cartel.")]
    [SerializeField] private float distanciaVisible = 25f;
    [Tooltip("Altura sobre la moto donde va el cartel.")]
    [SerializeField] private float altura = 2.2f;

    private static readonly Color Naranja = new Color(1f, 0.55f, 0.12f);

    private ConductorMoto repartidor;
    private ControladorMoto moto;
    private Collider colliderMoto;
    private Camera camara;
    private RectTransform lienzo;

    private RectTransform cartel;
    private CanvasGroup grupo;
    private GameObject tecla;
    private TextMeshProUGUI texto;
    private float alfa;

    private void Start()
    {
        repartidor = FindAnyObjectByType<ConductorMoto>();
        moto = FindAnyObjectByType<ControladorMoto>();
        colliderMoto = moto != null ? moto.GetComponent<Collider>() : null;
        camara = Camera.main;
        lienzo = (RectTransform)transform;
        if (repartidor == null || moto == null) { enabled = false; return; }
        Construir();
    }

    private void LateUpdate()
    {
        bool aPie = !repartidor.Montado && !repartidor.EntradaBloqueada;
        Vector3 pie = repartidor.transform.position;
        float distancia = colliderMoto != null
            ? Vector3.Distance(colliderMoto.ClosestPoint(pie), pie)
            : Vector3.Distance(moto.transform.position, pie);
        bool alAlcance = distancia <= repartidor.RadioDeteccion * 0.95f;

        Vector3 punto = moto.transform.position + Vector3.up * altura;
        Vector3 pantalla = camara != null ? camara.WorldToScreenPoint(punto) : Vector3.back;
        bool visible = aPie && distancia < distanciaVisible && pantalla.z > 0f;

        alfa = Mathf.MoveTowards(alfa, visible ? 1f : 0f, Time.deltaTime * 5f);
        grupo.alpha = alfa;
        if (alfa <= 0f) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(lienzo, pantalla, null, out Vector2 local);
        cartel.anchoredPosition = local + Vector2.up * (8f * Mathf.Sin(Time.time * 3f));

        tecla.SetActive(alAlcance);
        texto.text = alAlcance ? "Subir a la moto" : "Tu moto";
        cartel.localScale = Vector3.one * (alAlcance ? 1f + 0.06f * Mathf.Sin(Time.time * 6f) : 0.85f);
    }

    private void Construir()
    {
        var go = new GameObject("Aviso_SubirMoto", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(transform, false);
        cartel = (RectTransform)go.transform;
        cartel.anchorMin = cartel.anchorMax = new Vector2(0.5f, 0.5f);
        cartel.sizeDelta = new Vector2(330f, 64f);
        grupo = go.GetComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.blocksRaycasts = false;

        var fondo = go.AddComponent<Image>();
        fondo.color = new Color(0.05f, 0.05f, 0.18f, 0.85f);
        fondo.raycastTarget = false;
        var layout = go.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(14, 20, 8, 8);
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var ajuste = go.AddComponent<ContentSizeFitter>();
        ajuste.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Tecla E
        tecla = new GameObject("Tecla", typeof(RectTransform));
        tecla.transform.SetParent(go.transform, false);
        var imgTecla = tecla.AddComponent<Image>();
        imgTecla.color = Naranja;
        imgTecla.raycastTarget = false;
        var le = tecla.AddComponent<LayoutElement>();
        le.preferredWidth = 48f;
        le.preferredHeight = 48f;
        var letra = new GameObject("Letra", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        letra.transform.SetParent(tecla.transform, false);
        var rl = letra.rectTransform;
        rl.anchorMin = Vector2.zero; rl.anchorMax = Vector2.one; rl.offsetMin = rl.offsetMax = Vector2.zero;
        letra.text = "E";
        letra.fontSize = 34f;
        letra.fontStyle = FontStyles.Bold;
        letra.color = new Color(0.08f, 0.07f, 0.1f);
        letra.alignment = TextAlignmentOptions.Center;
        letra.raycastTarget = false;

        texto = new GameObject("Texto", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        texto.transform.SetParent(go.transform, false);
        texto.fontSize = 30f;
        texto.fontStyle = FontStyles.Bold;
        texto.color = Color.white;
        texto.alignment = TextAlignmentOptions.Center;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.raycastTarget = false;
    }
}
