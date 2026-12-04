using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pantalla de fin de nivel: estrellas, puntos y mensaje del Jefe, con opción de pasar al nivel
/// siguiente, repetir o volver al menú. La crea ArranqueJuego en cada nivel de la lista de
/// ConfiguracionJuego; se adapta sola al tipo de nivel:
/// - Niveles de entregas (GestorEntregas): sale al completar la ruta.
/// - Niveles de camino/espacio (GestorCamino): sale al llegar a la meta o al perder.
/// La interfaz se arma por código, así no depende de ningún objeto de la escena.
/// Controles: Enter = continuar, R = repetir, Esc = menú (también mando: A, X, Start).
/// </summary>
public class PantallaFinNivel : MonoBehaviour
{
    [Tooltip("Segundos (reales) entre el final del nivel y la aparición de la pantalla.")]
    [SerializeField] private float retrasoMostrar = 1.8f;
    [Tooltip("Segundos que se ignora el teclado al aparecer, para no saltarla sin querer.")]
    [SerializeField] private float esperaAntesDeActuar = 0.6f;

    private static readonly string[] MensajesJefe =
    {
        "Esa pizza la vas a pagar tú.",               // 1 estrella
        "Los clientes se quejaron. Mejora esas entregas.",
        "Pasable... la pizza llegó tibia.",
        "Nada mal, novato. Sigue así.",
        "¡Por fin alguien competente!"                // 5 estrellas
    };

    private GestorEntregas entregas;
    private GestorCamino camino;
    private readonly List<int> estrellasEntregas = new List<int>();

    private string escena;
    private string siguiente;
    private bool gano;
    private bool mostrando;
    private bool listo;
    private bool cargando;
    private bool congelado;
    private float mostradoDesde;

    private static Sprite spriteEstrella;

    private void Start()
    {
        escena = SceneManager.GetActiveScene().name;

        entregas = GestorEntregas.Instancia;
        camino = GestorCamino.Instancia;

        if (entregas != null)
        {
            entregas.PedidoEntregado += AlEntregar;
            entregas.RutaCompletada += AlCompletarRuta;
        }
        if (camino != null) camino.NivelTerminado += AlTerminarCamino;
    }

    private void OnDestroy()
    {
        if (entregas != null)
        {
            entregas.PedidoEntregado -= AlEntregar;
            entregas.RutaCompletada -= AlCompletarRuta;
        }
        if (camino != null) camino.NivelTerminado -= AlTerminarCamino;
        if (congelado) Time.timeScale = 1f;
    }

    // ------------------------------------------------------------------ eventos de los niveles

    private void AlEntregar(ResultadoEntrega resultado) => estrellasEntregas.Add(resultado.estrellas);

    private void AlCompletarRuta()
    {
        float promedio = 3f;
        if (estrellasEntregas.Count > 0)
        {
            float suma = 0f;
            foreach (int e in estrellasEntregas) suma += e;
            promedio = suma / estrellasEntregas.Count;
        }

        int estrellas = Mathf.Clamp(Mathf.RoundToInt(promedio), 1, 5);
        string detalle = $"Entregas: {estrellasEntregas.Count}/{entregas.TotalEntregas}\n" +
                         $"Estado de la caja: {entregas.Integridad:0}%";
        StartCoroutine(Mostrar(true, estrellas, entregas.PuntosTotales, detalle));
    }

    private void AlTerminarCamino(bool victoria)
    {
        if (!victoria)
        {
            StartCoroutine(Mostrar(false, 0, 0, "La pizza no llegó a su destino."));
            return;
        }

        float tiempo = camino.TiempoTotal > 0f ? camino.TiempoRestante / camino.TiempoTotal : 0f;
        float energia = camino.CeldasMaximas > 0 ? (float)camino.Celdas / camino.CeldasMaximas : 0f;
        float calidad = Mathf.Clamp01(tiempo * 0.5f + energia * 0.5f);

        int estrellas = 1 + Mathf.RoundToInt(calidad * 4f);
        int puntos = 100 + Mathf.RoundToInt(50f * calidad);
        int seg = Mathf.CeilToInt(camino.TiempoRestante);
        string detalle = $"Tiempo sobrante: {seg / 60:00}:{seg % 60:00}\n" +
                         $"Energía: {camino.Celdas}/{camino.CeldasMaximas}";
        StartCoroutine(Mostrar(true, estrellas, puntos, detalle));
    }

    // ------------------------------------------------------------------ mostrar

    private IEnumerator Mostrar(bool victoria, int estrellas, int puntos, string detalle)
    {
        if (mostrando) yield break;
        mostrando = true;
        gano = victoria;

        if (victoria) ProgresoJuego.Registrar(escena, estrellas, puntos);

        // Un momento para ver el último aviso del HUD antes de tapar la pantalla.
        yield return new WaitForSecondsRealtime(retrasoMostrar);

        siguiente = ProgresoJuego.SiguienteNivel(escena);
        Construir(victoria, estrellas, puntos, detalle);

        Time.timeScale = 0f;
        congelado = true;
        mostradoDesde = Time.unscaledTime;
        listo = true;

        if (victoria) AudioJuego.Victoria();
        else AudioJuego.Explosion();
    }

    private void Update()
    {
        if (!listo || cargando || Time.unscaledTime - mostradoDesde < esperaAntesDeActuar) return;

        Keyboard teclado = Keyboard.current;
        Gamepad mando = Gamepad.current;

        bool aceptar = (teclado != null && (teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame))
                       || (mando != null && mando.buttonSouth.wasPressedThisFrame);
        bool repetir = (teclado != null && teclado.rKey.wasPressedThisFrame)
                       || (mando != null && mando.buttonWest.wasPressedThisFrame);
        bool menu = (teclado != null && teclado.escapeKey.wasPressedThisFrame)
                    || (mando != null && mando.startButton.wasPressedThisFrame);

        if (aceptar)
        {
            if (!gano) Cargar(escena);
            else Cargar(siguiente);
        }
        else if (repetir) Cargar(escena);
        else if (menu) Cargar(null);
    }

    /// <summary>Carga una escena; null = menú principal.</summary>
    private void Cargar(string nombre)
    {
        if (cargando) return;
        cargando = true;
        congelado = false;
        Time.timeScale = 1f;

        if (string.IsNullOrEmpty(nombre))
            nombre = ConfiguracionJuego.Actual != null ? ConfiguracionJuego.Actual.EscenaMenu : "MenuPrincipal";
        SceneManager.LoadScene(nombre);
    }

    // ------------------------------------------------------------------ interfaz (por código)

    private void Construir(bool victoria, int estrellas, int puntos, string detalle)
    {
        bool esFinal = victoria && siguiente == null;

        string titulo;
        string pie;
        int estrellasMostradas = estrellas;
        string resumen = detalle;
        string mensajeJefe;

        if (!victoria)
        {
            titulo = "¡Pedido perdido!";
            pie = "Enter / R: reintentar      Esc: menú";
            mensajeJefe = "Jefe: " + MensajesJefe[0];
        }
        else if (esFinal)
        {
            string nombre = DatosJugador.Nombre;
            titulo = string.IsNullOrEmpty(nombre) ? "¡Turno completado!" : $"¡Turno completado, {nombre}!";
            estrellasMostradas = Mathf.Clamp(Mathf.RoundToInt(ProgresoJuego.EstrellasPromedio), 1, 5);
            resumen = $"Puntos totales: {ProgresoJuego.PuntosTotales}\n" +
                      $"Estrellas promedio: {ProgresoJuego.EstrellasPromedio:0.0}/5";
            pie = "Enter: volver al menú      R: repetir este nivel";
            mensajeJefe = "Jefe: " + MensajesJefe[estrellasMostradas - 1];
        }
        else
        {
            titulo = "¡Ruta completada!";
            resumen = $"{detalle}\nPuntos: {puntos}      Total: {ProgresoJuego.PuntosTotales}";
            pie = "Enter: siguiente nivel      R: repetir      Esc: menú";
            mensajeJefe = "Jefe: " + MensajesJefe[estrellas - 1];
        }

        int indice = ProgresoJuego.IndiceDe(escena);
        string subtitulo = indice >= 0
            ? $"Nivel {indice + 1} de {ProgresoJuego.TotalNiveles}: {ProgresoJuego.TituloDe(escena)}"
            : escena;

        // Canvas
        var raiz = new GameObject("PantallaFin", typeof(RectTransform));
        raiz.transform.SetParent(transform, false);
        var canvas = raiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var escalador = raiz.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;

        Imagen(raiz.transform, "Fondo", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.65f), true, null);
        Transform panel = Imagen(raiz.transform, "Panel", Vector2.zero, new Vector2(1100f, 660f),
                                 new Color(0.06f, 0.08f, 0.14f, 0.96f), false, null).transform;

        Color naranja = new Color(0.98f, 0.62f, 0.12f);
        Texto(panel, "Titulo", new Vector2(0f, 255f), new Vector2(1000f, 90f), 62f, victoria ? naranja : new Color(0.95f, 0.35f, 0.3f), FontStyles.Bold, titulo);
        Texto(panel, "Subtitulo", new Vector2(0f, 190f), new Vector2(1000f, 50f), 34f, new Color(0.75f, 0.8f, 0.9f), FontStyles.Normal, subtitulo);

        if (victoria)
        {
            if (spriteEstrella == null) spriteEstrella = CrearEstrella();
            for (int i = 0; i < 5; i++)
            {
                Color color = i < estrellasMostradas ? new Color(1f, 0.82f, 0.2f) : new Color(0.28f, 0.3f, 0.38f);
                Imagen(panel, "Estrella" + (i + 1), new Vector2((i - 2) * 115f, 95f), new Vector2(100f, 100f), color, false, spriteEstrella);
            }
        }

        Texto(panel, "Resumen", new Vector2(0f, -35f), new Vector2(1000f, 150f), 36f, Color.white, FontStyles.Normal, resumen);
        Texto(panel, "Jefe", new Vector2(0f, -160f), new Vector2(950f, 90f), 32f, new Color(1f, 0.85f, 0.6f), FontStyles.Italic, mensajeJefe);
        Texto(panel, "Controles", new Vector2(0f, -265f), new Vector2(1000f, 50f), 28f, new Color(0.65f, 0.7f, 0.8f), FontStyles.Normal, pie);
    }

    private static Image Imagen(Transform padre, string nombre, Vector2 pos, Vector2 tam, Color color, bool estirar, Sprite sprite)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform));
        objeto.transform.SetParent(padre, false);
        var rect = (RectTransform)objeto.transform;
        if (estirar)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        else
        {
            rect.anchoredPosition = pos;
            rect.sizeDelta = tam;
        }

        var imagen = objeto.AddComponent<Image>();
        imagen.color = color;
        imagen.sprite = sprite;
        imagen.raycastTarget = false;
        return imagen;
    }

    private static TextMeshProUGUI Texto(Transform padre, string nombre, Vector2 pos, Vector2 tam, float tamanio,
                                         Color color, FontStyles estilo, string contenido)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform));
        objeto.transform.SetParent(padre, false);
        var rect = (RectTransform)objeto.transform;
        rect.anchoredPosition = pos;
        rect.sizeDelta = tam;

        var texto = objeto.AddComponent<TextMeshProUGUI>();
        texto.text = contenido;
        texto.fontSize = tamanio;
        texto.fontStyle = estilo;
        texto.color = color;
        texto.alignment = TextAlignmentOptions.Center;
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.raycastTarget = false;
        return texto;
    }

    /// <summary>Estrella de 5 puntas dibujada por código (la fuente de texto no trae el símbolo).</summary>
    private static Sprite CrearEstrella()
    {
        const int n = 128;
        var textura = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };

        var puntos = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float angulo = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float radio = i % 2 == 0 ? 60f : 25f;
            puntos[i] = new Vector2(64f + Mathf.Cos(angulo) * radio, 64f + Mathf.Sin(angulo) * radio);
        }

        var pixeles = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                int dentro = 0;
                for (int sy = 0; sy < 2; sy++)
                    for (int sx = 0; sx < 2; sx++)
                        if (DentroDelPoligono(new Vector2(x + (sx + 0.5f) / 2f, y + (sy + 0.5f) / 2f), puntos)) dentro++;
                pixeles[y * n + x] = new Color32(255, 255, 255, (byte)(dentro * 255 / 4));
            }
        }

        textura.SetPixels32(pixeles);
        textura.Apply();
        return Sprite.Create(textura, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    private static bool DentroDelPoligono(Vector2 p, Vector2[] poligono)
    {
        bool dentro = false;
        for (int i = 0, j = poligono.Length - 1; i < poligono.Length; j = i++)
        {
            bool cruza = (poligono[i].y > p.y) != (poligono[j].y > p.y);
            if (cruza && p.x < (poligono[j].x - poligono[i].x) * (p.y - poligono[i].y) / (poligono[j].y - poligono[i].y) + poligono[i].x)
                dentro = !dentro;
        }
        return dentro;
    }
}
