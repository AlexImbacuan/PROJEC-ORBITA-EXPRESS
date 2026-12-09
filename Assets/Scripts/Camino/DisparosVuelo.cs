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

    private static Texture2D mira;
    private static readonly RaycastHit[] golpes = new RaycastHit[24];

    private Rigidbody cuerpo;
    private ControladorMoto flotado;
    private Text texto;
    private TMPro.TextMeshProUGUI textoPanel;
    private readonly System.Collections.Generic.List<Image> balas = new System.Collections.Generic.List<Image>();
    private Material material;
    private int restantes;
    private bool miraPuesta;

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

        AplicarMira(activo);

        bool espacio = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        if (!activo || (!espacio && !click)) return;
        if (restantes <= 0) return;

        restantes--;
        ActualizarTexto();
        Disparar();
    }

    private void OnDisable()
    {
        AplicarMira(false);
    }

    private void Disparar()
    {
        var bala = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bala.name = "Proyectil";
        bala.transform.localScale = Vector3.one * 0.45f;
        Vector3 boca = cuerpo.position + Vector3.up * 0.35f;
        Vector3 direccion = DireccionDeApunte(boca);
        bala.transform.SetPositionAndRotation(boca + direccion * separacion, Quaternion.LookRotation(direccion));

        if (material != null)
        {
            var rend = bala.GetComponent<MeshRenderer>();
            rend.sharedMaterial = material;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        var proyectil = bala.AddComponent<Proyectil>();
        proyectil.Lanzar(direccion * velocidad + cuerpo.linearVelocity, GetComponentsInChildren<Collider>());
    }

    /// <summary>Hacia el punto del mundo que queda bajo el cursor. Si no hay nada, sigue el rayo de la cámara.</summary>
    private Vector3 DireccionDeApunte(Vector3 boca)
    {
        Vector3 alFrente = cuerpo.rotation * Vector3.forward;
        Camera camara = Camera.main;
        if (camara == null || Mouse.current == null) return alFrente;

        Ray rayo = camara.ScreenPointToRay(Mouse.current.position.ReadValue());
        int cantidad = Physics.RaycastNonAlloc(rayo, golpes, 400f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 1; i < cantidad; i++)
        {
            RaycastHit actual = golpes[i];
            int j = i;
            while (j > 0 && golpes[j - 1].distance > actual.distance)
            {
                golpes[j] = golpes[j - 1];
                j--;
            }
            golpes[j] = actual;
        }

        for (int i = 0; i < cantidad; i++)
        {
            Collider otro = golpes[i].collider;
            if (otro == null) continue;
            Transform raiz = otro.transform;
            if (raiz == transform || raiz.IsChildOf(transform) || transform.IsChildOf(raiz)) continue;

            Vector3 hacia = golpes[i].point - boca;
            if (hacia.sqrMagnitude < 1f) continue;
            return hacia.normalized;
        }

        Vector3 lejos = rayo.GetPoint(80f) - boca;
        return lejos.sqrMagnitude > 0.01f ? lejos.normalized : alFrente;
    }

    private void AplicarMira(bool poner)
    {
        if (poner == miraPuesta) return;
        miraPuesta = poner;
        if (!poner)
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            return;
        }

        if (mira == null) mira = CrearMira();
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.SetCursor(mira, new Vector2(mira.width * 0.5f, mira.height * 0.5f), CursorMode.Auto);
    }

    private static Texture2D CrearMira()
    {
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.name = "Mira";

        var px = new Color32[n * n];
        var tinta = new Color32(255, 210, 64, 255);
        var borde = new Color32(20, 12, 4, 230);
        int centro = n / 2;
        for (int i = 3; i < n - 3; i++)
        {
            if (Mathf.Abs(i - centro) < 3) continue;
            for (int o = -1; o <= 1; o++)
            {
                Pintar(px, n, i, centro + o, borde);
                Pintar(px, n, centro + o, i, borde);
            }
        }
        for (int i = 3; i < n - 3; i++)
        {
            if (Mathf.Abs(i - centro) < 3) continue;
            Pintar(px, n, i, centro, tinta);
            Pintar(px, n, centro, i, tinta);
        }
        Pintar(px, n, centro, centro, tinta);
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    private static void Pintar(Color32[] px, int n, int x, int y, Color32 color)
    {
        if ((uint)x >= (uint)n || (uint)y >= (uint)n) return;
        px[y * n + x] = color;
    }

    private void CrearContador()
    {
        var hud = FindAnyObjectByType<HUDCamino>();
        if (hud == null) return;

        // HUD con paneles (como el del camino): panel DISPAROS debajo del de energía.
        var energia = hud.transform.Find("PanelEnergia") as RectTransform;
        if (energia != null)
        {
            CrearPanel(hud.transform, energia);
            return;
        }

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

    /// <summary>Panel con el mismo estilo del de energía: etiqueta, una fila de balas y el número.</summary>
    private void CrearPanel(Transform hud, RectTransform energia)
    {
        var fondo = energia.GetComponent<Image>();
        var go = new GameObject("PanelDisparos", typeof(RectTransform));
        go.transform.SetParent(hud, false);
        go.transform.SetSiblingIndex(energia.GetSiblingIndex() + 1); // debajo de la tarjeta de inicio
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = energia.anchoredPosition + new Vector2(0f, -energia.sizeDelta.y - 16f);
        rect.sizeDelta = new Vector2(energia.sizeDelta.x, 96f);
        var img = go.AddComponent<Image>();
        img.sprite = fondo.sprite;
        img.type = fondo.type;
        img.color = fondo.color;
        img.raycastTarget = false;

        // Franja de acento como la del panel de energía.
        var acentoOriginal = energia.Find("Acento");
        if (acentoOriginal != null)
        {
            var acento = Instantiate(acentoOriginal.gameObject, go.transform, false);
            acento.name = "Acento";
        }

        var etiquetaOriginal = energia.Find("Etiqueta");
        if (etiquetaOriginal != null)
        {
            var etiqueta = Instantiate(etiquetaOriginal.gameObject, go.transform, false).GetComponent<TMPro.TextMeshProUGUI>();
            etiqueta.name = "Etiqueta";
            etiqueta.text = "DISPAROS";
        }

        // Una "bala" por disparo, en filas de hasta 20.
        int porFila = Mathf.Min(disparos, 20);
        int filas = Mathf.CeilToInt(disparos / (float)porFila);
        float ancho = Mathf.Min(18f, (energia.sizeDelta.x - 130f) / Mathf.Max(1, porFila) - 4f);
        float alto = filas > 1 ? 13f : 30f;
        for (int i = 0; i < disparos; i++)
        {
            var b = new GameObject("Bala", typeof(RectTransform)).AddComponent<Image>();
            b.transform.SetParent(go.transform, false);
            var rb = b.rectTransform;
            rb.anchorMin = rb.anchorMax = rb.pivot = new Vector2(0f, 1f);
            rb.anchoredPosition = new Vector2(26f + (i % porFila) * (ancho + 4f), -48f - (i / porFila) * (alto + 4f));
            rb.sizeDelta = new Vector2(ancho, alto);
            b.sprite = fondo.sprite;
            b.type = Image.Type.Sliced;
            b.raycastTarget = false;
            balas.Add(b);
        }

        textoPanel = new GameObject("Numero", typeof(RectTransform)).AddComponent<TMPro.TextMeshProUGUI>();
        textoPanel.transform.SetParent(go.transform, false);
        var rt = textoPanel.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-24f, -44f);
        rt.sizeDelta = new Vector2(90f, 40f);
        textoPanel.fontSize = 34f;
        textoPanel.fontStyle = TMPro.FontStyles.Bold;
        textoPanel.alignment = TMPro.TextAlignmentOptions.Right;
        textoPanel.color = Color.white;
        textoPanel.raycastTarget = false;
    }

    private void ActualizarTexto()
    {
        if (textoPanel != null)
        {
            textoPanel.text = restantes.ToString();
            textoPanel.color = restantes > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            for (int i = 0; i < balas.Count; i++)
                balas[i].color = i < restantes ? new Color(1f, 0.82f, 0.25f, 1f) : new Color(1f, 1f, 1f, 0.12f);
        }
        if (texto == null) return;
        texto.text = "Disparos: " + restantes;
        texto.color = restantes > 0
            ? new Color(1f, 0.82f, 0.25f, 1f)
            : new Color(1f, 1f, 1f, 0.35f);
    }
}
