using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Cambia los aros de guía por manchas transparentes, en el mismo sitio.
/// No tienen choque: solo tapan la vista. El aro de la meta se queda.
/// </summary>
public class ManchaNebulosa : MonoBehaviour
{
    [SerializeField] private Material material;
    [SerializeField, Min(1)] private int capas = 6;

    private readonly System.Collections.Generic.List<Transform> manchas = new System.Collections.Generic.List<Transform>();
    private readonly System.Collections.Generic.List<Vector3> origenes = new System.Collections.Generic.List<Vector3>();
    private readonly System.Collections.Generic.List<float> fases = new System.Collections.Generic.List<float>();
    private readonly System.Collections.Generic.List<float> giros = new System.Collections.Generic.List<float>();
    private float reloj;

    private void Update()
    {
        bool enEspera = GestorCamino.Instancia != null && GestorCamino.Instancia.EnEspera;
        if (!enEspera) reloj += Time.deltaTime;

        float corredor = AnilloOscilante.Desplazamiento;
        float alto = AnilloOscilante.DesplazamientoVertical;
        for (int i = 0; i < manchas.Count; i++)
        {
            float localX = Mathf.Clamp(origenes[i].x + Mathf.Sin(reloj * 0.55f + fases[i]) * 5f, -10f, 10f);
            Vector3 origen = origenes[i];
            manchas[i].position = new Vector3(localX + corredor, origen.y + alto, origen.z);
            manchas[i].Rotate(0f, giros[i] * Time.deltaTime, 0f, Space.World);
        }
    }
    private static readonly Color[] Tintes =
    {
        new Color(0.62f, 0.28f, 1f, 0.42f),
        new Color(0.95f, 0.28f, 0.75f, 0.36f),
        new Color(0.3f, 0.75f, 1f, 0.28f),
        new Color(0.48f, 0.18f, 0.9f, 0.4f),
    };

    private void Awake()
    {
        if (material == null) return;

        var filtros = FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
        foreach (var filtro in filtros)
        {
            if (!filtro.name.StartsWith("Aro_") || filtro.name == "Aro_Meta") continue;
            var rend = filtro.GetComponent<MeshRenderer>();
            if (rend != null) rend.enabled = false;
            Crear(filtro.transform.position);
        }
    }

    private void Crear(Vector3 centro)
    {
        var azar = new System.Random(Mathf.RoundToInt(centro.z * 10f));
        var raiz = new GameObject("Mancha");
        raiz.transform.SetPositionAndRotation(centro, Quaternion.Euler(0f, (float)azar.NextDouble() * 360f, 0f));
        manchas.Add(raiz.transform);
        origenes.Add(centro);
        fases.Add(centro.z * 0.17f);
        giros.Add(4f + (float)azar.NextDouble() * 3f);

        for (int i = 0; i < capas; i++)
        {
            var velo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var choque = velo.GetComponent<Collider>();
            if (choque != null) DestroyImmediate(choque);

            velo.name = "Velo";
            velo.transform.SetParent(raiz.transform, false);
            velo.transform.localPosition = new Vector3(
                Rango(azar, -3.4f, 3.4f),
                Rango(azar, -3.4f, 3.4f),
                Rango(azar, -2.2f, 2.2f));
            velo.transform.localRotation = Quaternion.Euler(
                Rango(azar, -28f, 28f),
                i * (180f / capas) + Rango(azar, -14f, 14f),
                Rango(azar, -20f, 20f));

            float lado = Rango(azar, 22f, 32f);
            velo.transform.localScale = new Vector3(lado, lado * Rango(azar, 0.72f, 1.25f), 1f);

            var rend = velo.GetComponent<MeshRenderer>();
            rend.sharedMaterial = material;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;

            Color tinte = Tintes[i % Tintes.Length];
            tinte.a *= Rango(azar, 0.85f, 1.1f);
            var bloque = new MaterialPropertyBlock();
            bloque.SetColor("_BaseColor", tinte);
            rend.SetPropertyBlock(bloque);
        }
    }

    private static float Rango(System.Random azar, float minimo, float maximo)
    {
        return minimo + (float)azar.NextDouble() * (maximo - minimo);
    }
}
