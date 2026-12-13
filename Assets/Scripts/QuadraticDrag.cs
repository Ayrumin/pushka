using UnityEngine;

/// <summary>
/// Реалистичное квадратичное аэродинамическое сопротивление воздуха:
/// F_drag = -0.5 * Cd * rho * A * |v_rel| * v_rel
/// где A = pi * r^2, v_rel = v - wind.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class QuadraticDrag : MonoBehaviour
{
    [Header("Параметры объекта")]
    [SerializeField] private float mass = 4.0f;
    [SerializeField] private float radius = 0.15f;

    [Header("Параметры среды")]
    [SerializeField] private Vector3 wind = Vector3.zero;
    [SerializeField] private float airDensity = 1.225f; // Плотность воздуха (кг/м^3)
    [SerializeField] private float dragCoefficient = 0.47f; // Коэффициент лобового сопротивления сферы

    private Rigidbody rb;

    public float Mass => mass;
    public float Radius => radius;
    public Vector3 Wind => wind;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        ApplyParams();
    }

    /// <summary>
    /// Установка физических параметров (масса, радиус, ветер) снаряда.
    /// Вызывается как для реального снаряда, так и для превью траектории.
    /// </summary>
    public void SetPhysicalParams(float newMass, float newRadius, Vector3? newWind = null)
    {
        mass = Mathf.Max(0.01f, newMass);
        radius = Mathf.Max(0.01f, newRadius);
        if (newWind.HasValue)
        {
            wind = newWind.Value;
        }

        ApplyParams();
    }

    private void ApplyParams()
    {
        if (rb != null)
        {
            rb.mass = mass;
        }
        // Диаметр сферы-примитива равен 1, поэтому масштаб 2 * r
        transform.localScale = Vector3.one * (2f * radius);
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        // В Unity 6 linearVelocity, для совместимости со старыми версиями rb.velocity
#if UNITY_6000_0_OR_NEWER
        Vector3 vel = rb.linearVelocity;
#else
        Vector3 vel = rb.velocity;
#endif

        Vector3 relVel = vel - wind;
        float speed = relVel.magnitude;

        if (speed > 0.0001f)
        {
            float area = Mathf.PI * radius * radius;
            Vector3 dragForce = -0.5f * dragCoefficient * airDensity * area * speed * relVel;
            rb.AddForce(dragForce, ForceMode.Force);
        }
    }

    /// <summary>
    /// Вычисляет ускорение сопротивления воздуха в заданной точке при заданной скорости.
    /// Используется численным симулятором в TrajectoryRenderer для точного совпадения линии и полёта.
    /// </summary>
    public static Vector3 CalculateDragAcceleration(
        Vector3 velocity, 
        Vector3 currentWind, 
        float currentMass, 
        float currentRadius, 
        float density = 1.225f, 
        float cd = 0.47f)
    {
        if (currentMass <= 0.0001f) return Vector3.zero;

        Vector3 relVel = velocity - currentWind;
        float speed = relVel.magnitude;
        if (speed < 0.0001f) return Vector3.zero;

        float area = Mathf.PI * currentRadius * currentRadius;
        Vector3 dragForce = -0.5f * cd * density * area * speed * relVel;
        return dragForce / currentMass;
    }
}
