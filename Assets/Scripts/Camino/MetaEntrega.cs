using System.Collections;
using UnityEngine;

/// <summary>
/// Hace que la meta (la casa del cliente) se reconozca de lejos y celebre la llegada:
/// - Una pizza gigante flota, gira y brilla sobre la casa.
/// - Al ganar el nivel salen fuegos artificiales con los colores de Órbita Express.
/// Va en el objeto raíz de la meta (Meta_Cliente).
/// </summary>
public class MetaEntrega : MonoBehaviour
{
    [Header("Pizza flotante")]
    [Tooltip("Posición de la pizza respecto a la meta.")]
    [SerializeField] private Vector3 posicionPizza = new Vector3(0f, 9.5f, 12f);
    [SerializeField] private float diametroPizza = 3.2f;
    [Tooltip("Inclinación hacia el camino, para que se vea la cara de la pizza al acercarse.")]
    [SerializeField] private float inclinacion = 55f;
    [SerializeField] private float velocidadGiro = 45f;
    [SerializeField] private float amplitudFlote = 0.35f;
    [SerializeField] private float intensidadBrillo = 6f;

    [Header("Fuegos artificiales")]
    [Tooltip("Material de partícula aditivo (brilla).")]
    [SerializeField] private Material materialChispa;
    [SerializeField] private int estallidos = 6;
    [SerializeField] private float duracionFuegos = 3f;
    [Tooltip("Sonido de cada estallido (opcional).")]
    [SerializeField] private AudioClip sonidoEstallido;

    private Transform pizza;
    private Transform pivoteGiro;
    private Light brillo;
    private AudioSource fuente;
    private bool celebrando;

    private void Start()
    {
        CrearPizza();

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0.5f;
        fuente.maxDistance = 80f;

        if (GestorCamino.Instancia != null) GestorCamino.Instancia.NivelTerminado += AlTerminar;
    }

    private void OnDestroy()
    {
        if (GestorCamino.Instancia != null) GestorCamino.Instancia.NivelTerminado -= AlTerminar;
    }

    private void Update()
    {
        if (pizza == null) return;
        float t = Time.time;
        pizza.localPosition = posicionPizza + Vector3.up * (Mathf.Sin(t * 1.6f) * amplitudFlote);
        pivoteGiro.localRotation = Quaternion.Euler(0f, t * velocidadGiro * (celebrando ? 4f : 1f), 0f);
        if (brillo != null) brillo.intensity = intensidadBrillo * (0.85f + 0.15f * Mathf.Sin(t * 3f));
    }

    private void AlTerminar(bool gano)
    {
        if (!gano) return;
        celebrando = true;
        StartCoroutine(Fuegos());
    }

    private IEnumerator Fuegos()
    {
        for (int i = 0; i < estallidos; i++)
        {
            Vector3 centro = transform.TransformPoint(posicionPizza) +
                             new Vector3(Random.Range(-7f, 7f), Random.Range(-1f, 3f), Random.Range(-2f, 3f));
            EfectosEntrega.Estallido(centro, EfectosEntrega.ColoresEmpresa[i % EfectosEntrega.ColoresEmpresa.Length], materialChispa);
            if (sonidoEstallido != null) fuente.PlayOneShot(sonidoEstallido, Random.Range(0.6f, 0.9f));
            yield return new WaitForSeconds(duracionFuegos / estallidos * Random.Range(0.6f, 1.3f));
        }
    }

    private void CrearPizza()
    {
        pizza = new GameObject("Pizza_Flotante").transform;
        pizza.SetParent(transform, false);
        pizza.localPosition = posicionPizza;

        // La pizza queda inclinada mirando al camino y gira sobre su propio centro,
        // así siempre se le ve la cara (con el queso y los peperonis).
        var inclinada = new GameObject("Inclinacion").transform;
        inclinada.SetParent(pizza, false);
        inclinada.localRotation = Quaternion.Euler(-inclinacion, 0f, 0f);

        pivoteGiro = new GameObject("Giro").transform;
        pivoteGiro.SetParent(inclinada, false);
        EfectosEntrega.CrearPizza(pivoteGiro, diametroPizza);

        // Brillo cálido que ilumina la casa y se ve de lejos entre la nieve.
        var luzGo = new GameObject("Brillo");
        luzGo.transform.SetParent(pizza, false);
        luzGo.transform.localPosition = new Vector3(0f, -0.5f, -1.5f);
        brillo = luzGo.AddComponent<Light>();
        brillo.type = LightType.Point;
        brillo.color = new Color(1f, 0.65f, 0.25f);
        brillo.range = 16f;
        brillo.intensity = intensidadBrillo;
        brillo.shadows = LightShadows.None;
    }
}
