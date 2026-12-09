using UnityEngine;

/// <summary>Apaga poco a poco la luz del objeto (destello de un estallido).</summary>
public class DestelloLuz : MonoBehaviour
{
    [SerializeField] private float intensidad = 12f;
    [SerializeField] private float duracion = 0.8f;

    private Light luz;
    private float t;

    private void Awake() => luz = GetComponent<Light>();

    private void Update()
    {
        if (luz == null) return;
        t += Time.deltaTime;
        luz.intensity = intensidad * Mathf.Clamp01(1f - t / duracion);
    }
}
