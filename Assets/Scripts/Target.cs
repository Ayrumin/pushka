using UnityEngine;

/// <summary>
/// Летающая мишень.
/// Имеет массу, радиус (масштаб 2*r), начальную горизонтальную скорость.
/// Гравитация отключена. При попадании окрашивается и честно засчитывает 1 попадание.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class Target : MonoBehaviour
{
    [Header("Состояние")]
    [SerializeField] private float mass = 2f;
    [SerializeField] private float radius = 0.5f;
    [SerializeField] private float lifeTime = 25f;
    [SerializeField] private Color hitColor = new Color(1f, 0.2f, 0.2f); // Красный цвет при попадании

    private Rigidbody rb;
    private Renderer rend;
    private bool isHit = false;
    private float timer = 0f;

    public bool IsHit => isHit;
    public float Radius => radius;
    public float Mass => mass;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rend = GetComponent<Renderer>();
        if (rb != null)
        {
            rb.useGravity = false;
        }
    }

    /// <summary>
    /// Инициализация параметров мишени при спавне
    /// </summary>
    public void Initialize(float newMass, float newRadius, Vector3 velocity)
    {
        mass = newMass;
        radius = newRadius;

        if (rb != null)
        {
            rb.mass = mass;
            rb.useGravity = false;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = velocity;
#else
            rb.velocity = velocity;
#endif
        }

        // Диаметр сферы-примитива равен 1, поэтому масштаб 2 * r
        transform.localScale = Vector3.one * (2f * radius);
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= lifeTime)
        {
            DestroyTarget();
        }

        // Если мишень улетела слишком далеко по горизонтали
        if (Mathf.Abs(transform.position.x) > 50f || transform.position.z > 80f || transform.position.z < -10f)
        {
            DestroyTarget();
        }
    }

    /// <summary>
    /// Честная обработка попадания: засчитывается ровно 1 раз
    /// </summary>
    public void OnHit()
    {
        if (isHit) return;
        isHit = true;

        // Покраска попавшей мишени
        if (rend != null)
        {
            rend.material.color = hitColor;
        }

        // Уведомление менеджера счета
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.RegisterHit();
        }

        // Включаем гравитацию для эффекта сбития
        if (rb != null)
        {
            rb.useGravity = true;
#if UNITY_6000_0_OR_NEWER
            rb.angularVelocity = Random.insideUnitSphere * 10f;
#else
            rb.angularVelocity = Random.insideUnitSphere * 10f;
#endif
        }

        // Уничтожаем через короткое время, дав игроку увидеть попадание
        Destroy(gameObject, 1.2f);
    }

    private void DestroyTarget()
    {
        if (TargetSpawner.Instance != null)
        {
            TargetSpawner.Instance.NotifyTargetDestroyed(this);
        }
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (TargetSpawner.Instance != null)
        {
            TargetSpawner.Instance.NotifyTargetDestroyed(this);
        }
    }
}
