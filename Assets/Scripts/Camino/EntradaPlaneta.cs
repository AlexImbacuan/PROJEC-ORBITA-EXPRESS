using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Al entregar en el espacio, una esfera con la foto de Stagit hace de planeta
/// y el repartidor entra en ella. Solo existe en NivelEspacio.
/// </summary>
public class EntradaPlaneta : MonoBehaviour
{
    [SerializeField] private Texture2D textura;
    [SerializeField] private float distancia = 150f;
    [SerializeField] private float tamano = 240f;
    [SerializeField] private float duracion = 4.5f;

    private bool enCurso;

    private void Start()
    {
        var hud = FindFirstObjectByType<HUDCamino>();
        if (hud != null) hud.RetrasarFinal(duracion + 0.4f);

        if (GestorCamino.Instancia != null)
            GestorCamino.Instancia.NivelTerminado += AlTerminar;
    }

    private void OnDestroy()
    {
        if (GestorCamino.Instancia != null)
            GestorCamino.Instancia.NivelTerminado -= AlTerminar;
    }

    private void AlTerminar(bool gano)
    {
        if (!gano || enCurso) return;
        var vuelo = FindFirstObjectByType<ControladorVuelo>();
        if (vuelo == null) return;
        enCurso = true;
        StartCoroutine(Entrar(vuelo));
    }

    private IEnumerator Entrar(ControladorVuelo vuelo)
    {
        var cuerpo = vuelo.GetComponent<Rigidbody>();
        vuelo.enabled = false;
        var disparos = vuelo.GetComponent<DisparosVuelo>();
        if (disparos != null) disparos.enabled = false;

        if (cuerpo != null)
        {
            cuerpo.linearVelocity = Vector3.zero;
            cuerpo.angularVelocity = Vector3.zero;
            cuerpo.interpolation = RigidbodyInterpolation.None;
            cuerpo.isKinematic = true;
        }

        var seguimiento = FindFirstObjectByType<CamaraSeguimiento>();
        if (seguimiento != null) seguimiento.enabled = false;
        Camera camara = Camera.main;

        Vector3 inicio = vuelo.transform.position;
        Vector3 escala = vuelo.transform.localScale;
        Vector3 destino = inicio + Vector3.forward * distancia;
        Transform planeta = CrearPlaneta(destino);

        float t = 0f;
        while (t < duracion)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duracion);
            float avance = k * k;

            Vector3 pos = Vector3.Lerp(inicio, destino, avance);
            Quaternion rumbo = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            vuelo.transform.SetPositionAndRotation(pos, rumbo);
            if (cuerpo != null)
            {
                cuerpo.position = pos;
                cuerpo.rotation = rumbo;
            }

            float encoger = Mathf.SmoothStep(0.62f, 1f, k);
            vuelo.transform.localScale = escala * Mathf.Lerp(1f, 0.02f, encoger);

            if (camara != null)
            {
                float suavizado = 1f - Mathf.Exp(-2.4f * Time.deltaTime);
                Vector3 atras = pos - Vector3.forward * 14f + Vector3.up * 4.5f;
                camara.transform.position = Vector3.Lerp(camara.transform.position, atras, suavizado);
                Vector3 mira = Vector3.Lerp(pos + Vector3.up * 1f, destino, 0.62f);
                Quaternion rot = Quaternion.LookRotation(mira - camara.transform.position, Vector3.up);
                camara.transform.rotation = Quaternion.Slerp(camara.transform.rotation, rot, suavizado);
            }

            planeta.Rotate(0f, 4f * Time.deltaTime, 0f, Space.Self);
            yield return null;
        }

        vuelo.gameObject.SetActive(false);
    }

    private Transform CrearPlaneta(Vector3 centro)
    {
        var disco = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        disco.name = "Planeta";
        var choque = disco.GetComponent<Collider>();
        if (choque != null) Destroy(choque);

        disco.transform.SetPositionAndRotation(centro, Quaternion.identity);
        disco.transform.localScale = Vector3.one * tamano;

        var rend = disco.GetComponent<MeshRenderer>();
        rend.shadowCastingMode = ShadowCastingMode.Off;
        rend.receiveShadows = false;

        var shader = Shader.Find("Orbita/Planeta");
        if (shader != null && textura != null)
        {
            var material = new Material(shader);
            material.SetTexture("_BaseMap", textura);
            rend.sharedMaterial = material;
        }

        return disco.transform;
    }
}
