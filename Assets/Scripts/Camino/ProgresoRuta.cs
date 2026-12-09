using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dos paneles más para el HUD del camino (se arman por código dentro del Canvas del HUD):
/// - RUTA DE ENTREGA (arriba a la derecha): una pista con la moto avanzando hacia la casa del cliente,
///   los puntos de control que se van encendiendo y los metros que faltan.
/// - VELOCIDAD (abajo a la derecha): km/h y una barra por segmentos; con turbo se pone azul.
/// La ruta se arma sola: inicio del GestorCamino → puntos de control (en orden de cercanía) → meta.
/// Va en el objeto del HUD, junto a HUDCamino.
/// </summary>
public class ProgresoRuta : MonoBehaviour
{
    [Tooltip("Panel del HUD del que se copia el fondo (sprite y color), para que todo combine.")]
    [SerializeField] private Image panelDeReferencia;
    [Tooltip("Velocidad (m/s) que llena la barra (velocidad máxima con turbo).")]
    [SerializeField] private float velocidadReferencia = 22f;

    private static readonly Color Naranja = new Color(1f, 0.55f, 0.12f);
    private static readonly Color Crema = new Color(1f, 0.94f, 0.8f);
    private static readonly Color Azul = new Color(0.35f, 0.7f, 1f);
    private static readonly Color Apagado = new Color(1f, 1f, 1f, 0.15f);

    private GestorCamino gestor;
    private ControladorMoto moto;
    private Rigidbody rbMoto;
    private ConductorMoto repartidor;

    // Ruta en el plano XZ.
    private readonly List<Vector3> puntos = new List<Vector3>();
    private readonly List<float> acumulado = new List<float>();
    private float largo;
    private float progreso, progresoMostrado;

    // Interfaz.
    private RectTransform pista;
    private Image relleno;
    private RectTransform marcador;
    private readonly List<Image> controles = new List<Image>();
    private readonly List<float> fraccionControles = new List<float>();
    private TextMeshProUGUI textoDistancia;
    private TextMeshProUGUI textoControles;
    private TextMeshProUGUI textoVelocidad;
    private readonly List<Image> segmentosVelocidad = new List<Image>();
    private float velocidadMostrada;

    private static Sprite spriteCirculo, spriteRombo, spriteCasa;

    private void Start()
    {
        gestor = GestorCamino.Instancia;
        moto = FindAnyObjectByType<ControladorMoto>();
        rbMoto = moto != null ? moto.GetComponent<Rigidbody>() : null;
        repartidor = FindAnyObjectByType<ConductorMoto>();
        if (gestor == null || moto == null) { enabled = false; return; }

        ArmarRuta();
        ConstruirPanelRuta();
        ConstruirPanelVelocidad();
    }

    // ------------------------------------------------------------------ ruta

    private void ArmarRuta()
    {
        Vector3 inicio = gestor.PuntoInicio != null ? gestor.PuntoInicio.position : moto.transform.position;
        Vector3 meta = inicio;
        var pendientes = new List<Vector3>();
        foreach (ZonaCamino z in FindObjectsByType<ZonaCamino>())
        {
            if (z.EsMeta) meta = z.transform.position;
            else pendientes.Add(z.transform.position);
        }

        puntos.Add(Plano(inicio));
        Vector3 actual = inicio;
        while (pendientes.Count > 0)
        {
            int cerca = 0;
            for (int i = 1; i < pendientes.Count; i++)
                if (Plano(pendientes[i] - actual).sqrMagnitude < Plano(pendientes[cerca] - actual).sqrMagnitude) cerca = i;
            actual = pendientes[cerca];
            pendientes.RemoveAt(cerca);
            puntos.Add(Plano(actual));
        }
        puntos.Add(Plano(meta));

        acumulado.Add(0f);
        for (int i = 1; i < puntos.Count; i++)
            acumulado.Add(acumulado[i - 1] + Vector3.Distance(puntos[i - 1], puntos[i]));
        largo = Mathf.Max(1f, acumulado[acumulado.Count - 1]);

        for (int i = 1; i < puntos.Count - 1; i++) fraccionControles.Add(acumulado[i] / largo);
    }

    private static Vector3 Plano(Vector3 v) => new Vector3(v.x, 0f, v.z);

    /// <summary>Distancia recorrida a lo largo de la ruta (proyección sobre el tramo más cercano).</summary>
    private float Recorrido(Vector3 pos)
    {
        pos = Plano(pos);
        float mejor = float.MaxValue, resultado = 0f;
        for (int i = 1; i < puntos.Count; i++)
        {
            Vector3 a = puntos[i - 1], b = puntos[i];
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(pos - a, ab) / ab.sqrMagnitude) : 0f;
            float d = (pos - (a + ab * t)).sqrMagnitude;
            if (d < mejor) { mejor = d; resultado = acumulado[i - 1] + ab.magnitude * t; }
        }
        return resultado;
    }

    private void Update()
    {
        bool aPie = repartidor != null && !repartidor.Montado;
        Vector3 pos = aPie ? repartidor.transform.position : moto.transform.position;
        progreso = Recorrido(pos);
        if (gestor.EstadoActual == GestorCamino.Estado.Ganado) progreso = largo;
        progresoMostrado = Mathf.Lerp(progresoMostrado, progreso, 1f - Mathf.Exp(-6f * Time.deltaTime));

        float f = progresoMostrado / largo;
        relleno.fillAmount = f;
        marcador.anchoredPosition = new Vector2(f * pista.sizeDelta.x, 0f);
        marcador.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.time * 6f));

        int pasados = 0;
        for (int i = 0; i < controles.Count; i++)
        {
            bool pasado = progreso / largo >= fraccionControles[i] - 0.005f;
            if (pasado) pasados++;
            controles[i].color = pasado ? Naranja : new Color(1f, 1f, 1f, 0.35f);
        }

        int metros = Mathf.Max(0, Mathf.RoundToInt(largo - progreso));
        textoDistancia.text = metros > 0 ? $"{metros} m" : "¡LLEGASTE!";
        textoControles.text = $"CONTROLES {pasados}/{controles.Count}";

        // Velocidad.
        Vector3 v = aPie ? Vector3.zero : (rbMoto != null ? rbMoto.linearVelocity : Vector3.zero);
        float rapidez = Plano(v).magnitude;
        velocidadMostrada = Mathf.Lerp(velocidadMostrada, rapidez, 1f - Mathf.Exp(-8f * Time.deltaTime));
        textoVelocidad.text = Mathf.RoundToInt(velocidadMostrada * 3.6f).ToString();
        float lleno = Mathf.Clamp01(velocidadMostrada / velocidadReferencia) * segmentosVelocidad.Count;
        bool turbo = velocidadMostrada > velocidadReferencia * 0.68f;
        for (int i = 0; i < segmentosVelocidad.Count; i++)
        {
            float a = Mathf.Clamp01(lleno - i);
            Color c = turbo ? Azul : Naranja;
            segmentosVelocidad[i].color = Color.Lerp(Apagado, c, a);
        }
    }

    // ------------------------------------------------------------------ interfaz

    private void ConstruirPanelRuta()
    {
        RectTransform panel = Panel("PanelRuta", new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(460f, 150f));
        Texto(panel, "Etiqueta", new Vector2(0f, 1f), new Vector2(26f, -10f), new Vector2(260f, 34f), 26f, Crema,
              FontStyles.Bold, TextAlignmentOptions.TopLeft, "RUTA DE ENTREGA");
        textoDistancia = Texto(panel, "Distancia", new Vector2(1f, 1f), new Vector2(-22f, -6f), new Vector2(180f, 40f), 32f,
                               Color.white, FontStyles.Bold, TextAlignmentOptions.TopRight, "");
        textoControles = Texto(panel, "Controles", new Vector2(0f, 0f), new Vector2(26f, 12f), new Vector2(300f, 26f), 19f,
                               new Color(1f, 1f, 1f, 0.6f), FontStyles.Normal, TextAlignmentOptions.BottomLeft, "");

        // Pista
        const float ancho = 360f;
        var fondo = Imagen(panel, "Pista", new Vector2(0f, 1f), new Vector2(34f, -80f), new Vector2(ancho, 10f), Apagado, null);
        fondo.rectTransform.pivot = new Vector2(0f, 0.5f);
        pista = fondo.rectTransform;
        relleno = Imagen(pista, "Relleno", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(ancho, 10f), Naranja, CrearSprite(Texture2D.whiteTexture));
        relleno.rectTransform.pivot = new Vector2(0f, 0.5f);
        relleno.type = Image.Type.Filled;
        relleno.fillMethod = Image.FillMethod.Horizontal;

        if (spriteRombo == null) spriteRombo = CrearForma(Rombo);
        if (spriteCirculo == null) spriteCirculo = CrearForma(Circulo);
        if (spriteCasa == null) spriteCasa = CrearForma(Casa);

        foreach (float f in fraccionControles)
        {
            var c = Imagen(pista, "Control", new Vector2(0f, 0.5f), new Vector2(f * ancho, 0f), new Vector2(22f, 22f), Color.white, spriteRombo);
            controles.Add(c);
        }

        // Casa del cliente al final, con brillo naranja.
        Imagen(pista, "Meta_Brillo", new Vector2(0f, 0.5f), new Vector2(ancho, 2f), new Vector2(58f, 58f), new Color(1f, 0.6f, 0.15f, 0.35f), spriteCirculo);
        Imagen(pista, "Meta", new Vector2(0f, 0.5f), new Vector2(ancho, 2f), new Vector2(36f, 36f), Crema, spriteCasa);

        // Marcador del jugador: círculo naranja con borde blanco.
        var borde = Imagen(pista, "Jugador", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(30f, 30f), Color.white, spriteCirculo);
        Imagen(borde.rectTransform, "Centro", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 20f), Naranja, spriteCirculo);
        marcador = borde.rectTransform;
    }

    private void ConstruirPanelVelocidad()
    {
        RectTransform panel = Panel("PanelVelocidad", new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(300f, 130f));
        Texto(panel, "Etiqueta", new Vector2(0f, 1f), new Vector2(26f, -10f), new Vector2(200f, 30f), 22f, Crema,
              FontStyles.Bold, TextAlignmentOptions.TopLeft, "VELOCIDAD");
        textoVelocidad = Texto(panel, "Valor", new Vector2(0f, 1f), new Vector2(26f, -36f), new Vector2(150f, 60f), 54f,
                               Color.white, FontStyles.Bold, TextAlignmentOptions.TopLeft, "0");
        Texto(panel, "Unidad", new Vector2(0f, 1f), new Vector2(150f, -62f), new Vector2(100f, 30f), 22f,
              new Color(1f, 1f, 1f, 0.6f), FontStyles.Bold, TextAlignmentOptions.TopLeft, "km/h");

        for (int i = 0; i < 12; i++)
        {
            float alto = 8f + i * 2.2f;
            var s = Imagen(panel, "Segmento", new Vector2(0f, 0f), new Vector2(26f + i * 21f, 16f), new Vector2(15f, alto), Apagado, null);
            s.rectTransform.pivot = new Vector2(0f, 0f);
            segmentosVelocidad.Add(s);
        }
    }

    private RectTransform Panel(string nombre, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        var img = Imagen(transform, nombre, ancla, pos, tam, new Color(0.05f, 0.05f, 0.18f, 0.82f), null);
        img.rectTransform.pivot = ancla;
        if (panelDeReferencia != null)
        {
            img.sprite = panelDeReferencia.sprite;
            img.type = panelDeReferencia.type;
            img.color = panelDeReferencia.color;
        }
        // Franja de acento a la derecha (el panel de energía la tiene a la izquierda).
        var acento = Imagen(img.rectTransform, "Acento", new Vector2(1f, 0.5f), Vector2.zero, new Vector2(8f, tam.y), Naranja, null);
        acento.rectTransform.pivot = new Vector2(1f, 0.5f);
        return img.rectTransform;
    }

    private static Image Imagen(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, Color color, Sprite sprite)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = ancla;
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static TextMeshProUGUI Texto(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, float tamano,
                                         Color color, FontStyles estilo, TextAlignmentOptions alineacion, string contenido)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = r.pivot = ancla;
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = contenido;
        t.fontSize = tamano;
        t.fontStyle = estilo;
        t.color = color;
        t.alignment = alineacion;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    // ------------------------------------------------------------------ íconos dibujados por código

    private delegate bool Forma(Vector2 p); // p en [-1, 1]

    private static bool Circulo(Vector2 p) => p.sqrMagnitude <= 1f;
    private static bool Rombo(Vector2 p) => Mathf.Abs(p.x) + Mathf.Abs(p.y) <= 0.95f;

    private static bool Casa(Vector2 p)
    {
        bool cuerpo = p.x >= -0.62f && p.x <= 0.62f && p.y >= -0.85f && p.y <= 0.1f;
        bool techo = p.y > 0.05f && p.y <= 0.9f && Mathf.Abs(p.x) <= (0.9f - p.y) * 1.05f;
        bool puerta = p.x >= -0.16f && p.x <= 0.16f && p.y >= -0.85f && p.y <= -0.3f;
        return (cuerpo || techo) && !puerta;
    }

    private static Sprite CrearForma(Forma forma)
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int dentro = 0;
                for (int sy = 0; sy < 3; sy++)
                    for (int sx = 0; sx < 3; sx++)
                    {
                        var p = new Vector2((x + (sx + 0.5f) / 3f) / n * 2f - 1f, (y + (sy + 0.5f) / 3f) / n * 2f - 1f);
                        if (forma(p)) dentro++;
                    }
                px[y * n + x] = new Color32(255, 255, 255, (byte)(dentro * 255 / 9));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return CrearSprite(tex);
    }

    private static Sprite CrearSprite(Texture2D tex) =>
        Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
}
