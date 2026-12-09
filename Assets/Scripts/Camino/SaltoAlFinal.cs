using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Solo para la escena de prueba NivelEspacio_Final (para mostrar el final en una presentación):
/// un botón "IR AL FINAL" (o la tecla F9) salta los mensajes del jefe, apaga las bolas de fuego
/// y deja la moto justo antes del portal de la meta, para ver el aterrizaje y la entrega.
/// La escena normal del recorrido (NivelEspacio) no lo tiene.
/// </summary>
public class SaltoAlFinal : MonoBehaviour
{
    [Tooltip("Distancia (m) antes de la meta donde aparece la moto.")]
    [SerializeField] private float distanciaAntesDeMeta = 12f;

    private GameObject boton;
    private bool usado;

    private void Start()
    {
        var hud = FindAnyObjectByType<HUDCamino>();
        if (hud != null) CrearBoton(hud.transform);
    }

    private void Update()
    {
        if (usado) return;
        var gestor = GestorCamino.Instancia;
        if (gestor != null && (gestor.EnLlegada || gestor.EstadoActual != GestorCamino.Estado.Jugando))
        {
            if (boton != null) boton.SetActive(false);
            return;
        }
        if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame) Saltar();
    }

    public void Saltar()
    {
        if (usado) return;
        usado = true;
        if (boton != null) boton.SetActive(false);
        StartCoroutine(SaltarAlFinal());
    }

    private IEnumerator SaltarAlFinal()
    {
        var gestor = GestorCamino.Instancia;
        if (gestor == null) yield break;

        // Cierra los mensajes del jefe y arranca, si todavía no había empezado.
        var intro = FindAnyObjectByType<IntroJefeCamino>();
        if (gestor.EnEspera)
        {
            if (intro != null) intro.Empezar();
            else gestor.Comenzar();
        }

        var lanzador = FindAnyObjectByType<LanzadorAsteroides>();
        if (lanzador != null) lanzador.enabled = false;

        // Si iba cayéndose de la moto, espera a que vuelva a estar montado.
        var repartidor = FindAnyObjectByType<ConductorMoto>();
        while (repartidor != null && !repartidor.Montado) yield return null;
        yield return null;

        // Meta y último punto de control.
        Transform meta = null, ultimoControl = null;
        foreach (ZonaCamino z in FindObjectsByType<ZonaCamino>())
        {
            if (z.EsMeta) meta = z.transform;
            else if (ultimoControl == null || z.transform.position.z > ultimoControl.position.z) ultimoControl = z.transform;
        }
        if (meta == null) yield break;
        if (ultimoControl != null) gestor.RegistrarPuntoControl(ultimoControl);

        var vuelo = FindAnyObjectByType<ControladorVuelo>();
        if (vuelo == null) yield break;
        var cuerpo = vuelo.GetComponent<Rigidbody>();
        Vector3 pos = new Vector3(AnilloOscilante.Desplazamiento, AnilloOscilante.DesplazamientoVertical,
                                  meta.position.z - distanciaAntesDeMeta);
        if (cuerpo != null)
        {
            cuerpo.linearVelocity = Vector3.zero;
            cuerpo.position = pos;
        }
        vuelo.transform.SetPositionAndRotation(pos, Quaternion.identity);

        var camara = FindAnyObjectByType<CamaraSeguimiento>();
        if (camara != null) camara.Colocar();
        gestor.Avisar("Saltaste al final: cruza el portal");
    }

    private void CrearBoton(Transform hud)
    {
        boton = new GameObject("Boton_IrAlFinal", typeof(RectTransform));
        boton.transform.SetParent(hud, false);
        var rect = (RectTransform)boton.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -215f);
        rect.sizeDelta = new Vector2(300f, 52f);
        var fondo = boton.AddComponent<Image>();
        fondo.color = new Color(0.05f, 0.05f, 0.18f, 0.85f);
        var accion = boton.AddComponent<Button>();
        accion.targetGraphic = fondo;
        accion.onClick.AddListener(Saltar);

        var borde = boton.AddComponent<Outline>();
        borde.effectColor = new Color(1f, 0.55f, 0.12f);
        borde.effectDistance = new Vector2(3f, -3f);

        var texto = new GameObject("Texto", typeof(RectTransform)).AddComponent<TMPro.TextMeshProUGUI>();
        texto.transform.SetParent(boton.transform, false);
        var rt = texto.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        texto.text = "IR AL FINAL  (F9)";
        texto.fontSize = 26f;
        texto.fontStyle = TMPro.FontStyles.Bold;
        texto.color = new Color(1f, 0.75f, 0.35f);
        texto.alignment = TMPro.TextAlignmentOptions.Center;
        texto.raycastTarget = false;

        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}
