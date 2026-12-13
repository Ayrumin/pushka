using UnityEngine;

/// <summary>
/// Снаряд (ядро пушки).
/// Оснащен физикой с квадратичным сопротивлением воздуха (QuadraticDrag).
/// Отслеживает честное попадание в мишени без дублирования.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(SphereCollider), typeof(QuadraticDrag))]
public class Projectile : MonoBehaviour
{
    private Rigidbody rb;
    private QuadraticDrag drag;
    private bool hasHitTarget = false;

    public QuadraticDrag Drag => drag;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        drag = GetComponent<QuadraticDrag>();
    }

    private void Update()
    {
        // Снаряд НЕ исчезает в полете.
        // Защита от бесконечного падения: удаляем только если снаряд упал глубоко под землю в бездну (y < -50)
        if (transform.position.y < -50f)
        {
            Destroy(gameObject);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Проверяем попадание в мишень
        Target target = collision.gameObject.GetComponent<Target>();
        if (target != null)
        {
            // Одно попадание засчитывается один раз
            if (!hasHitTarget && !target.IsHit)
            {
                hasHitTarget = true;
                target.OnHit();
            }
        }
        else
        {
            // При ударе о землю ядро теряет кинетическую энергию и плавно останавливается,
            // как настоящее тяжелое чугунное ядро в грунте, останавливаясь в точке падения
            if (rb != null)
            {
#if UNITY_6000_0_OR_NEWER
                rb.linearDamping = 1.5f;
                rb.angularDamping = 3.0f;
#else
                rb.drag = 1.5f;
                rb.angularDrag = 3.0f;
#endif
            }
        }
    }
}
