using UnityEngine;

/// <summary>
/// Cliente que espera su pizza en la puerta:
/// - Quieto mira a su alrededor (animación de espera).
/// - Cuando el repartidor se acerca, lo sigue con la mirada y levanta el brazo para saludar (IK).
/// - Al recibir la pizza celebra (trigger "Celebrar" del Animator).
/// Necesita un Animator humanoide con "IK Pass" activado en la capa base.
/// </summary>
[RequireComponent(typeof(Animator))]
public class ClienteMeta : MonoBehaviour
{
    [Tooltip("Distancia (m) a la que empieza a saludar.")]
    [SerializeField] private float distanciaSaludo = 45f;
    [Tooltip("Saludos por segundo (vaivén de la mano).")]
    [SerializeField] private float ritmoSaludo = 1.6f;
    [SerializeField] private bool saludarConDerecha = true;

    private Animator animator;
    private Transform jugador;
    private float pesoSaludo;
    private float pesoMirada;
    private bool celebrando;

    private static readonly int Celebrar_ = Animator.StringToHash("Celebrar");

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void Start()
    {
        var moto = FindAnyObjectByType<ControladorMoto>();
        if (moto != null) jugador = moto.transform;
    }

    public void Celebrar()
    {
        if (celebrando) return;
        celebrando = true;
        animator.SetTrigger(Celebrar_);
    }

    private void Update()
    {
        float distancia = jugador != null ? Vector3.Distance(jugador.position, transform.position) : float.MaxValue;
        bool cerca = distancia < distanciaSaludo;
        float k = 1f - Mathf.Exp(-4f * Time.deltaTime);
        pesoSaludo = Mathf.Lerp(pesoSaludo, cerca && !celebrando ? 1f : 0f, k);
        pesoMirada = Mathf.Lerp(pesoMirada, distancia < distanciaSaludo * 1.6f ? 1f : 0f, k);
    }

    private void OnAnimatorIK(int capa)
    {
        if (jugador != null && pesoMirada > 0.01f)
        {
            animator.SetLookAtWeight(pesoMirada * 0.8f, 0.2f, 0.9f, 1f, 0.5f);
            animator.SetLookAtPosition(jugador.position + Vector3.up * 1.4f);
        }

        AvatarIKGoal mano = saludarConDerecha ? AvatarIKGoal.RightHand : AvatarIKGoal.LeftHand;
        if (pesoSaludo < 0.01f)
        {
            animator.SetIKPositionWeight(mano, 0f);
            animator.SetIKRotationWeight(mano, 0f);
            return;
        }

        Transform hombro = animator.GetBoneTransform(saludarConDerecha ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
        if (hombro == null) return;

        float lado = saludarConDerecha ? 1f : -1f;
        float vaiven = Mathf.Sin(Time.time * ritmoSaludo * Mathf.PI * 2f);
        Vector3 derecha = transform.right * lado;
        Vector3 objetivo = hombro.position
                           + Vector3.up * 0.5f
                           + derecha * (0.28f + 0.16f * vaiven)
                           + transform.forward * 0.12f;

        animator.SetIKPositionWeight(mano, pesoSaludo);
        animator.SetIKPosition(mano, objetivo);

        // Palma hacia adelante, dedos hacia arriba, inclinada al ritmo del saludo.
        Quaternion palma = Quaternion.LookRotation(transform.forward, Vector3.up) *
                           Quaternion.Euler(0f, 0f, -lado * (15f * vaiven)) *
                           Quaternion.Euler(-90f, 0f, lado * 90f);
        animator.SetIKRotationWeight(mano, pesoSaludo * 0.6f);
        animator.SetIKRotation(mano, palma);
    }
}
