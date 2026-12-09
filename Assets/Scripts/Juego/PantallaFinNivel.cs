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

    private string escena;      // la escena cargada (para repetir)
    private string nivel;       // el nivel al que pertenece (una copia de prueba cuenta como el original)
    private string siguiente;
    private bool gano;
    private bool mostrando;
    private bool listo;
    private bool cargando;
    private bool congelado;
    private float mostradoDesde;

    private static Sprite spriteEstrella;

    /// <summary>
    /// Segundos extra antes de mostrar la pantalla al ganar, para que se vea una animación de llegada
    /// (por ejemplo el atraque en la estación del espacio). Lo fija esa animación al empezar el nivel.
    /// </summary>
    public static float RetrasoVictoria { get; set; }

    private void Start()
    {
        escena = SceneManager.GetActiveScene().name;
        nivel = ProgresoJuego.NivelDe(escena);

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
        RetrasoVictoria = 0f;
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
        var datos = new[]
        {
            new Dato("Entregas", $"{estrellasEntregas.Count}/{entregas.TotalEntregas}"),
            new Dato("Energía", $"{entregas.Integridad:0}%")
        };
        StartCoroutine(Mostrar(true, estrellas, entregas.PuntosTotales, datos));
    }

    private void AlTerminarCamino(bool victoria)
    {
        if (!victoria)
        {
            StartCoroutine(Mostrar(false, 0, 0, null));
            return;
        }

        float tiempo = camino.TiempoTotal > 0f ? camino.TiempoRestante / camino.TiempoTotal : 0f;
        float energia = camino.CeldasMaximas > 0 ? (float)camino.Celdas / camino.CeldasMaximas : 0f;
        float calidad = Mathf.Clamp01(tiempo * 0.5f + energia * 0.5f);

        int estrellas = 1 + Mathf.RoundToInt(calidad * 4f);
        int puntos = 100 + Mathf.RoundToInt(50f * calidad);
        int seg = Mathf.CeilToInt(camino.TiempoRestante);
        var datos = new[]
        {
            new Dato("Tiempo", $"{seg / 60:0}:{seg % 60:00}"),
            new Dato("Energía", $"{camino.Celdas}/{camino.CeldasMaximas}")
        };
        StartCoroutine(Mostrar(true, estrellas, puntos, datos));
    }

    /// <summary>Un dato del resumen: se muestra como tarjeta (valor grande, etiqueta pequeña).</summary>
    private struct Dato
    {
        public readonly string etiqueta;
        public readonly string valor;
        public Dato(string etiqueta, string valor) { this.etiqueta = etiqueta; this.valor = valor; }
    }

    // ------------------------------------------------------------------ mostrar

    private IEnumerator Mostrar(bool victoria, int estrellas, int puntos, Dato[] datos)
    {
        if (mostrando) yield break;
        mostrando = true;
        gano = victoria;

        if (victoria) ProgresoJuego.Registrar(nivel, estrellas, puntos);

        // Un momento para ver el último aviso del HUD antes de tapar la pantalla.
        yield return new WaitForSecondsRealtime(retrasoMostrar + (victoria ? RetrasoVictoria : 0f));

        siguiente = ProgresoJuego.SiguienteNivel(nivel);
        OcultarOtrasInterfaces();
        Construir(victoria, estrellas, puntos, datos);

        Time.timeScale = 0f;
        congelado = true;
        mostradoDesde = Time.unscaledTime;
        listo = true;

        if (victoria) AudioJuego.Victoria();
        else AudioJuego.Explosion();
    }

    private void Update()
    {
        if (!listo) return;

        // El botón principal "respira" para invitar a seguir.
        if (botonPrincipal != null)
        {
            float pulso = 1f + 0.035f * Mathf.Sin((Time.unscaledTime - mostradoDesde) * 4f);
            botonPrincipal.localScale = Vector3.one * pulso;
        }

        if (cargando || Time.unscaledTime - mostradoDesde < esperaAntesDeActuar) return;

        Keyboard teclado = Keyboard.current;
        Gamepad mando = Gamepad.current;

        bool aceptar = (teclado != null && (teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame))
                       || (mando != null && mando.buttonSouth.wasPressedThisFrame);
        bool repetir = (teclado != null && teclado.rKey.wasPressedThisFrame)
                       || (mando != null && mando.buttonWest.wasPressedThisFrame);
        bool menu = (teclado != null && teclado.escapeKey.wasPressedThisFrame)
                    || (mando != null && mando.startButton.wasPressedThisFrame);

        if (aceptar) Aceptar();
        else if (repetir) Cargar(escena);
        else if (menu) Cargar(null);
    }

    private void Aceptar()
    {
        if (!gano) Cargar(escena);
        else Cargar(siguiente);
    }

    /// <summary>Los botones también se pueden pulsar con el ratón (tras la misma espera que el teclado).</summary>
    private void AlPulsar(System.Action accion)
    {
        if (!listo || cargando || Time.unscaledTime - mostradoDesde < esperaAntesDeActuar) return;
        accion();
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

    /// <summary>Esconde el HUD del nivel (y su propio aviso final) para que no se encime con esta pantalla.</summary>
    private void OcultarOtrasInterfaces()
    {
        foreach (Canvas otro in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            if (otro.isRootCanvas && otro.renderMode == RenderMode.ScreenSpaceOverlay)
                otro.enabled = false;
    }

    // ------------------------------------------------------------------ interfaz (por código)

    private static readonly Color ColorPanel = new Color(0.06f, 0.08f, 0.14f, 1f);
    private static readonly Color ColorNaranja = new Color(1f, 0.58f, 0.1f);
    private static readonly Color ColorRojo = new Color(0.93f, 0.27f, 0.24f);
    private static readonly Color ColorOro = new Color(1f, 0.8f, 0.18f);
    private static readonly Color ColorApagado = new Color(1f, 1f, 1f, 0.1f);
    private static readonly Color ColorTextoSuave = new Color(0.68f, 0.74f, 0.86f);
    private static readonly Color ColorTextoOscuro = new Color(0.08f, 0.07f, 0.1f);

    private RectTransform botonPrincipal;
    private static Sprite spriteRedondeado;

    private void Construir(bool victoria, int estrellas, int puntos, Dato[] datos)
    {
        bool esFinal = victoria && siguiente == null;
        Color acento = victoria ? ColorNaranja : ColorRojo;

        string titulo;
        string textoBoton;
        int estrellasMostradas = estrellas;
        int puntosMostrados = puntos;
        string mensajeJefe;

        if (!victoria)
        {
            titulo = "¡PEDIDO PERDIDO!";
            textoBoton = "REINTENTAR";
            mensajeJefe = MensajesJefe[0];
            datos = null;
        }
        else if (esFinal)
        {
            titulo = "¡CORONASTE EL JUEGO!";
            textoBoton = "VOLVER AL MENÚ";
            estrellasMostradas = Mathf.Clamp(Mathf.RoundToInt(ProgresoJuego.EstrellasPromedio), 1, 5);
            puntosMostrados = ProgresoJuego.PuntosTotales;
            mensajeJefe = "¡Eres el mejor repartidor de la galaxia!";
            datos = new[] { new Dato("Estrellas", $"{ProgresoJuego.EstrellasPromedio:0.0}") };
        }
        else
        {
            titulo = "¡ENTREGA COMPLETADA!";
            textoBoton = "SIGUIENTE NIVEL";
            mensajeJefe = MensajesJefe[estrellas - 1];
        }

        mensajeJefe = ConNombre(mensajeJefe);

        int indice = ProgresoJuego.IndiceDe(nivel);
        string subtitulo = indice >= 0
            ? $"NIVEL {indice + 1}/{ProgresoJuego.TotalNiveles}  ·  {ProgresoJuego.TituloDe(nivel).ToUpperInvariant()}"
            : escena.ToUpperInvariant();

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
        raiz.AddComponent<GraphicRaycaster>();
        AsegurarEventSystem();
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        var fondo = Imagen(raiz.transform, "Fondo", Vector2.zero, Vector2.zero, new Color(0.01f, 0.02f, 0.05f, 0.8f), true, null);
        var grupoFondo = fondo.gameObject.AddComponent<CanvasGroup>();

        // Panel: borde del color de la empresa y cuerpo oscuro con esquinas redondeadas.
        var contenedor = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>();
        contenedor.SetParent(raiz.transform, false);
        contenedor.sizeDelta = new Vector2(960f, 700f);
        var grupoPanel = contenedor.gameObject.AddComponent<CanvasGroup>();

        float alto = datos != null ? 700f : 480f;
        float arriba = alto * 0.5f;
        Redondeado(contenedor, "Borde", Vector2.zero, new Vector2(968f, alto + 8f), acento, 40f);
        Redondeado(contenedor, "Cuerpo", Vector2.zero, new Vector2(960f, alto), ColorPanel, 36f);

        // Cinta del título, montada sobre el borde de arriba.
        Redondeado(contenedor, "Cinta", new Vector2(0f, arriba), new Vector2(780f, 100f), acento, 50f);
        Texto(contenedor, "Titulo", new Vector2(0f, arriba + 2f), new Vector2(760f, 100f), 48f, ColorTextoOscuro, FontStyles.Bold, titulo);
        Texto(contenedor, "Subtitulo", new Vector2(0f, arriba - 90f), new Vector2(900f, 40f), 24f, ColorTextoSuave, FontStyles.Normal, subtitulo)
            .characterSpacing = 6f;

        float y = arriba - 175f;
        var estrellasUI = new List<RectTransform>();
        if (victoria)
        {
            if (spriteEstrella == null) spriteEstrella = CrearEstrella();
            for (int i = 0; i < 5; i++)
            {
                bool ganada = i < estrellasMostradas;
                float tam = i == 2 ? 130f : 110f;            // la del centro, un poco más grande
                float alzado = i == 2 ? 14f : (i == 1 || i == 3 ? 6f : 0f);
                var e = Imagen(contenedor, "Estrella" + (i + 1), new Vector2((i - 2) * 128f, y + alzado), new Vector2(tam, tam),
                               ganada ? ColorOro : ColorApagado, false, spriteEstrella);
                if (ganada) { e.rectTransform.localScale = Vector3.zero; estrellasUI.Add(e.rectTransform); }
            }
            y -= 160f;
        }
        else
        {
            Texto(contenedor, "Motivo", new Vector2(0f, y + 20f), new Vector2(860f, 90f), 40f, Color.white, FontStyles.Bold,
                  "La pizza no llegó a su destino");
            y -= 90f;
        }

        // Tarjetas con los datos: el valor grande se lee de un vistazo.
        TextMeshProUGUI valorPuntos = null;
        if (datos != null)
        {
            int n = datos.Length + 1;
            float ancho = 250f, separacion = 24f;
            float x0 = -(n - 1) * (ancho + separacion) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                bool esPuntos = i == n - 1;
                string etiqueta = esPuntos ? (esFinal ? "Puntos totales" : "Puntos") : datos[i].etiqueta;
                string valor = esPuntos ? "0" : datos[i].valor;
                Vector2 pos = new Vector2(x0 + i * (ancho + separacion), y);
                Redondeado(contenedor, "Tarjeta_" + etiqueta, pos, new Vector2(ancho, 130f),
                           esPuntos ? new Color(acento.r, acento.g, acento.b, 0.16f) : new Color(1f, 1f, 1f, 0.06f), 20f);
                var v = Texto(contenedor, "Valor", pos + new Vector2(0f, 14f), new Vector2(ancho, 70f), 54f,
                              esPuntos ? ColorOro : Color.white, FontStyles.Bold, valor);
                Texto(contenedor, "Etiqueta", pos + new Vector2(0f, -40f), new Vector2(ancho, 30f), 20f, ColorTextoSuave,
                      FontStyles.Normal, etiqueta.ToUpperInvariant()).characterSpacing = 5f;
                if (esPuntos) valorPuntos = v;
            }
            y -= 120f;
        }

        // Mensaje del jefe, corto y en una línea.
        Texto(contenedor, "Jefe", new Vector2(0f, y), new Vector2(880f, 44f), 28f, new Color(1f, 0.84f, 0.6f), FontStyles.Italic,
              $"Jefe: \u201C{mensajeJefe}\u201D");
        y -= 90f;

        // Botones: uno grande para seguir y dos discretos.
        botonPrincipal = Boton(contenedor, "Boton_Principal", new Vector2(0f, y), new Vector2(470f, 88f), acento, ColorTextoOscuro,
                               textoBoton, "ENTER", 34f, () => AlPulsar(Aceptar));
        y -= 82f;
        if (victoria)
        {
            if (esFinal)
                Boton(contenedor, "Boton_Repetir", new Vector2(0f, y), new Vector2(250f, 56f), new Color(1f, 1f, 1f, 0.08f), ColorTextoSuave,
                      "REPETIR", "R", 22f, () => AlPulsar(() => Cargar(escena)));
            else
            {
                Boton(contenedor, "Boton_Repetir", new Vector2(-135f, y), new Vector2(250f, 56f), new Color(1f, 1f, 1f, 0.08f), ColorTextoSuave,
                      "REPETIR", "R", 22f, () => AlPulsar(() => Cargar(escena)));
                Boton(contenedor, "Boton_Menu", new Vector2(135f, y), new Vector2(250f, 56f), new Color(1f, 1f, 1f, 0.08f), ColorTextoSuave,
                      "MENÚ", "ESC", 22f, () => AlPulsar(() => Cargar(null)));
            }
        }
        else
        {
            Boton(contenedor, "Boton_Menu", new Vector2(0f, y), new Vector2(250f, 56f), new Color(1f, 1f, 1f, 0.08f), ColorTextoSuave,
                  "MENÚ", "ESC", 22f, () => AlPulsar(() => Cargar(null)));
        }

        // Centra verticalmente el contenido que quedó (los niveles perdidos tienen menos cosas).
        float abajo = y - 28f;
        contenedor.anchoredPosition = new Vector2(0f, -(arriba + 52f + abajo) * 0.5f + 0f);

        StartCoroutine(Aparecer(grupoFondo, grupoPanel, contenedor, estrellasUI, valorPuntos, puntosMostrados));
    }

    /// <summary>Entrada animada (en tiempo real, el juego está en pausa): el panel salta, las estrellas
    /// aparecen una a una y los puntos suben contando.</summary>
    private IEnumerator Aparecer(CanvasGroup fondo, CanvasGroup panel, RectTransform contenedor,
                                 List<RectTransform> estrellas, TextMeshProUGUI valorPuntos, int puntos)
    {
        Vector2 destino = contenedor.anchoredPosition;
        const float duracion = 0.45f;
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float k = t / duracion;
            fondo.alpha = Mathf.Clamp01(k * 2f);
            panel.alpha = Mathf.Clamp01(k * 2.5f);
            float s = SaltoSuave(k);
            contenedor.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, s);
            contenedor.anchoredPosition = destino + Vector2.down * (1f - s) * 40f;
            yield return null;
        }
        fondo.alpha = 1f;
        panel.alpha = 1f;
        contenedor.localScale = Vector3.one;
        contenedor.anchoredPosition = destino;

        for (int i = 0; i < estrellas.Count; i++)
            StartCoroutine(SaltarEstrella(estrellas[i], i * 0.14f));

        if (valorPuntos == null) yield break;
        const float contar = 0.9f;
        for (float t = 0f; t < contar; t += Time.unscaledDeltaTime)
        {
            float k = 1f - Mathf.Pow(1f - t / contar, 3f);
            valorPuntos.text = Mathf.RoundToInt(puntos * k).ToString();
            yield return null;
        }
        valorPuntos.text = puntos.ToString();
    }

    private static IEnumerator SaltarEstrella(RectTransform estrella, float espera)
    {
        for (float t = 0f; t < espera; t += Time.unscaledDeltaTime) yield return null;
        const float duracion = 0.35f;
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float k = t / duracion;
            estrella.localScale = Vector3.one * SaltoSuave(k) * 1f;
            estrella.localRotation = Quaternion.Euler(0f, 0f, (1f - k) * -35f);
            yield return null;
        }
        estrella.localScale = Vector3.one;
        estrella.localRotation = Quaternion.identity;
    }

    /// <summary>Curva que se pasa un poco y vuelve (ease-out-back).</summary>
    private static float SaltoSuave(float k)
    {
        const float c = 1.9f;
        float x = k - 1f;
        return 1f + (c + 1f) * x * x * x + c * x * x;
    }

    /// <summary>El jefe le habla al repartidor por su nombre (el que se escribió en el menú).</summary>
    private static string ConNombre(string mensaje)
    {
        string nombre = DatosJugador.Nombre;
        if (string.IsNullOrEmpty(nombre)) return mensaje;
        nombre = System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(nombre.Trim().ToLowerInvariant());
        int i = mensaje.StartsWith("¡") ? 1 : 0;
        string resto = mensaje.Substring(0, i) + char.ToLowerInvariant(mensaje[i]) + mensaje.Substring(i + 1);
        return $"{nombre}, {resto}";
    }

    private static void AsegurarEventSystem()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null) return;
        var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
    }

    private RectTransform Boton(Transform padre, string nombre, Vector2 pos, Vector2 tam, Color fondo, Color colorTexto,
                                string texto, string tecla, float tamTexto, UnityEngine.Events.UnityAction alPulsar)
    {
        Image imagen = Redondeado(padre, nombre, pos, tam, fondo, tam.y * 0.5f);
        imagen.raycastTarget = true;
        var boton = imagen.gameObject.AddComponent<Button>();
        var colores = boton.colors;
        colores.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colores.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colores.colorMultiplier = 1.2f;
        boton.colors = colores;
        boton.onClick.AddListener(alPulsar);

        // Texto a la izquierda y la tecla en una "pastilla" a la derecha.
        float anchoTecla = Mathf.Max(tam.y * 0.95f, tecla.Length * tamTexto * 0.5f + 22f);
        float hueco = 14f;
        var etiqueta = Texto(imagen.transform, "Texto", Vector2.zero, new Vector2(tam.x, tam.y), tamTexto, colorTexto, FontStyles.Bold, texto);
        etiqueta.ForceMeshUpdate();
        float anchoTexto = etiqueta.preferredWidth;
        float total = anchoTexto + hueco + anchoTecla;
        etiqueta.rectTransform.anchoredPosition = new Vector2(-total * 0.5f + anchoTexto * 0.5f, 0f);

        Color fondoTecla = new Color(colorTexto.r, colorTexto.g, colorTexto.b, 0.18f);
        var pastilla = Redondeado(imagen.transform, "Tecla", new Vector2(total * 0.5f - anchoTecla * 0.5f, 0f),
                                  new Vector2(anchoTecla, tam.y * 0.56f), fondoTecla, 10f);
        Texto(pastilla.transform, "Texto", Vector2.zero, new Vector2(anchoTecla, tam.y * 0.56f), Mathf.Max(17f, tamTexto * 0.55f), colorTexto,
              FontStyles.Bold, tecla);
        return imagen.rectTransform;
    }

    private static Image Redondeado(Transform padre, string nombre, Vector2 pos, Vector2 tam, Color color, float radio)
    {
        if (spriteRedondeado == null) spriteRedondeado = CrearRedondeado();
        Image imagen = Imagen(padre, nombre, pos, tam, color, false, spriteRedondeado);
        imagen.type = Image.Type.Sliced;
        imagen.pixelsPerUnitMultiplier = 32f / Mathf.Max(1f, radio);
        return imagen;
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
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.overflowMode = TextOverflowModes.Overflow;
        texto.raycastTarget = false;
        return texto;
    }

    /// <summary>Cuadrado blanco con esquinas redondeadas (radio 32 px), para usar en modo Sliced.</summary>
    private static Sprite CrearRedondeado()
    {
        const int n = 96;
        const float r = 32f;
        var textura = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var pixeles = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, n - r);
                float cy = Mathf.Clamp(y + 0.5f, r, n - r);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(r - d + 0.5f);
                pixeles[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        textura.SetPixels32(pixeles);
        textura.Apply();
        return Sprite.Create(textura, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                             new Vector4(r, r, r, r));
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
