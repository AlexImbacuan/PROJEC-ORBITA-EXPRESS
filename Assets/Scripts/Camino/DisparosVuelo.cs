using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Quince disparos con la barra espaciadora. Solo en el nivel de espacio.
/// </summary>
public class DisparosVuelo : MonoBehaviour
{
    [SerializeField] private int disparos = 15;
    [SerializeField] private float velocidad = 48f;
    [SerializeField] private float separacion = 2.4f;

    private Rigidbody cuerpo;
    private ControladorMoto flotado;
    private Text texto;
    private Material material;
    private int restantes;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody>();
        flotado = GetComponent<ControladorMoto>();
        restantes = disparos;

        var shader = Shader.Find("Orbita/Proyectil");
        if (shader != null)
        {
            material = new Material(shader);
            material.SetColor("_BaseColor", new Color(1f, 0.82f, 0.25f, 1f));
        }
    }

    private void Start()
    {
        CrearContador();
        ActualizarTexto();
    }

    private void Update()
    {
        bool activo = (flotado == null || flotado.ControlActivo)
                      && (GestorCamino.Instancia == null || !GestorCamino.Instancia.EnEspera)
                      && (GestorCamino.Instancia == null || GestorCamino.Instancia.EstadoActual == GestorCamino.Estado.Jugando);

        var teclado = Keyboard.current;
        if (!activo || teclado == null || !teclado.spaceKey.wasPressedThisFrame) return;
        if (restantes <= 0) return;

        restantes--;
        ActualizarTexto();
        Disparar();
    }

    private void Disparar()
    {
        var bala = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bala.name = "Proyectil";
        bala.transform.localScale = Vector3.one * 0.45f;
        Vector3 adelante = cuerpo.rotation * Vector3.forward;
        bala.transform.SetPositionAndRotation(cuerpo.position + adelante * separacion + Vector3.up * 0.35f, cuerpo.rotation);

        if (material != null)
        {
            var rend = bala.GetComponent<MeshRenderer>();
            rend.sharedMaterial = material;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        var proyectil = bala.AddComponent<Proyectil>();
        proyectil.Lanzar(adelante * velocidad + cuerpo.linearVelocity, GetComponentsInChildren<Collider>());
    }

    private void CrearContador()
    {
        var hud = FindFirstObjectByType<HUDCamino>();
        if (hud == null) return;

        var go = new GameObject("Disparos", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(hud.transform, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(36f, -88f);
        rect.sizeDelta = new Vector2(280f, 36f);

        texto = go.GetComponent<Text>();
        texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (texto.font == null) texto.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        texto.fontSize = 26;
        texto.fontStyle = FontStyle.Bold;
        texto.alignment = TextAnchor.MiddleLeft;
        texto.color = new Color(1f, 0.82f, 0.25f, 1f);
        texto.raycastTarget = false;
    }

    private void ActualizarTexto()
    {
        if (texto == null) return;
        texto.text = "Disparos: " + restantes;
        texto.color = restantes > 0
            ? new Color(1f, 0.82f, 0.25f, 1f)
            : new Color(1f, 1f, 1f, 0.35f);
    }
}
