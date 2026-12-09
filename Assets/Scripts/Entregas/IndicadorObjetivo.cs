using UnityEngine;

/// <summary>
/// Marca un lugar al que hay que ir (recoger o entregar pedidos) para que se entienda de un vistazo:
/// - Un anillo brillante en el suelo que late: "párate aquí".
/// - Un ícono flotante que gira: una pila de cajas de pizza (recoger) o una pizza (entregar).
/// - Un haz de luz suave hacia el cielo para encontrarlo de lejos.
/// Se arma por código al empezar. Para mostrarlo u ocultarlo basta con activar/desactivar el objeto.
/// </summary>
public class IndicadorObjetivo : MonoBehaviour
{
    public enum Icono { CajasDePizza, Pizza }

    [SerializeField] private Icono icono = Icono.Pizza;
    [SerializeField] private Color color = new Color(1f, 0.55f, 0.1f);
    [Tooltip("Radio del anillo del suelo (más o menos el tamaño de la zona).")]
    [SerializeField] private float radio = 2.2f;
    [Tooltip("Altura del ícono sobre el suelo.")]
    [SerializeField] private float alturaIcono = 4.5f;
    [SerializeField] private float tamanoIcono = 1.6f;
    [SerializeField] private bool hazDeLuz = true;
    [SerializeField] private float alturaHaz = 40f;
    [Tooltip("Material aditivo (brilla). Su textura se reemplaza por un anillo dibujado por código.")]
    [SerializeField] private Material materialBrillo;

    private Transform anillo;
    private Transform iconoRaiz;
    private Transform giro;
    private Material matAnillo, matHaz;
    private float suelo;
    private bool armado;

    private static Texture2D texturaAnillo, texturaHaz;

    private void Start() => Armar();

    private void Armar()
    {
        if (armado) return;
        armado = true;

        // Busca el suelo bajo el marcador (ignorando zonas trigger).
        suelo = transform.position.y;
        if (Physics.Raycast(transform.position + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore))
            suelo = hit.point.y;

        if (texturaAnillo == null) texturaAnillo = CrearAnillo();
        if (texturaHaz == null) texturaHaz = CrearHaz();

        // Anillo
        matAnillo = materialBrillo != null ? new Material(materialBrillo) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        matAnillo.SetTexture("_BaseMap", texturaAnillo);
        matAnillo.SetColor("_BaseColor", color);
        anillo = Plano("Anillo", matAnillo).transform;
        anillo.position = new Vector3(transform.position.x, suelo + 0.08f, transform.position.z);
        anillo.rotation = Quaternion.Euler(90f, 0f, 0f);
        anillo.localScale = Vector3.one * radio * 2f;

        // Haz de luz: dos planos cruzados con un degradado que se desvanece hacia arriba.
        if (hazDeLuz)
        {
            matHaz = new Material(matAnillo);
            matHaz.SetTexture("_BaseMap", texturaHaz);
            matHaz.SetColor("_BaseColor", new Color(color.r, color.g, color.b, 0.22f));
            for (int i = 0; i < 2; i++)
            {
                var haz = Plano("Haz", matHaz).transform;
                haz.position = new Vector3(transform.position.x, suelo + alturaHaz * 0.5f, transform.position.z);
                haz.rotation = Quaternion.Euler(0f, i * 90f, 0f);
                haz.localScale = new Vector3(radio * 0.9f, alturaHaz, 1f);
            }
        }

        // Ícono flotante
        iconoRaiz = new GameObject("Icono").transform;
        iconoRaiz.SetParent(transform, false);
        iconoRaiz.position = new Vector3(transform.position.x, suelo + alturaIcono, transform.position.z);
        giro = new GameObject("Giro").transform;
        giro.SetParent(iconoRaiz, false);

        if (icono == Icono.Pizza)
        {
            // Inclinada para que se le vea la cara desde cualquier lado mientras gira.
            var inclinada = new GameObject("Inclinada").transform;
            inclinada.SetParent(giro, false);
            inclinada.localRotation = Quaternion.Euler(-50f, 0f, 0f);
            EfectosEntrega.CrearPizza(inclinada, tamanoIcono);
        }
        else
        {
            CrearCajas(giro);
        }

        var luz = new GameObject("Luz").AddComponent<Light>();
        luz.transform.SetParent(iconoRaiz, false);
        luz.transform.localPosition = Vector3.down * 1.2f;
        luz.type = LightType.Point;
        luz.color = color;
        luz.range = 9f;
        luz.intensity = 4f;
        luz.shadows = LightShadows.None;
    }

    private void Update()
    {
        if (!armado) return;
        float t = Time.time;

        // El anillo late: crece un poco y vuelve.
        anillo.localScale = Vector3.one * radio * 2f * (1f + 0.12f * Mathf.Sin(t * 4f));
        matAnillo.SetColor("_BaseColor", new Color(color.r, color.g, color.b, 0.75f + 0.25f * Mathf.Sin(t * 4f)));

        iconoRaiz.position = new Vector3(transform.position.x, suelo + alturaIcono + Mathf.Sin(t * 1.8f) * 0.3f, transform.position.z);
        giro.localRotation = Quaternion.Euler(0f, t * 70f, 0f);
    }

    private void CrearCajas(Transform padre)
    {
        var carton = Mat(new Color(0.82f, 0.62f, 0.38f), Color.black);
        var franja = Mat(color, color * 1.2f);
        float s = tamanoIcono;
        for (int i = 0; i < 3; i++)
        {
            var caja = Cubo("Caja", padre, new Vector3(0f, i * s * 0.2f, 0f), new Vector3(s, s * 0.17f, s), carton);
            caja.localRotation = Quaternion.Euler(0f, i * 12f - 12f, 0f);
            // Franja naranja de Órbita Express en la tapa
            Cubo("Franja", caja, new Vector3(0f, 0.52f, 0f), new Vector3(1.01f, 0.08f, 0.25f), franja);
        }
    }

    // ------------------------------------------------------------------ ayudas

    private GameObject Plano(string nombre, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = nombre;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, true);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go;
    }

    private static Transform Cubo(string nombre, Transform padre, Vector3 pos, Vector3 escala, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    private static Material Mat(Color c, Color emision)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        if (emision.maxColorComponent > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emision);
        }
        return m;
    }

    /// <summary>Anillo blanco con bordes suaves y un relleno tenue (se tiñe con el color del material).</summary>
    private static Texture2D CrearAnillo()
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).magnitude / (n / 2f);
                float borde = Mathf.Exp(-Mathf.Pow((d - 0.86f) / 0.06f, 2f));
                float interior = d < 0.86f ? 0.12f + 0.1f * Mathf.Exp(-Mathf.Pow((d - 0.55f) / 0.04f, 2f)) : 0f;
                float a = Mathf.Clamp01(borde + interior) * (d < 1f ? 1f : 0f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    /// <summary>Degradado vertical (fuerte abajo, se apaga arriba) y suave a los lados.</summary>
    private static Texture2D CrearHaz()
    {
        const int w = 32, h = 128;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float lado = 1f - Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                float alto = Mathf.Pow(1f - (float)y / h, 1.6f);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(lado * lado * alto) * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }
}
