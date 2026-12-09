using UnityEngine;

/// <summary>Avisa cuando algo entra a este trigger (lo usa LlegadaNave para la compuerta).</summary>
public class AvisoZona : MonoBehaviour
{
    public System.Action<Collider> alEntrar;
    private void OnTriggerEnter(Collider otro) => alEntrar?.Invoke(otro);
    private void OnTriggerStay(Collider otro) => alEntrar?.Invoke(otro);
}
