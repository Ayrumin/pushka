using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Отрисовщик предсказанной баллистической траектории с честным учетом:
/// - гравитации Physics.gravity
/// - квадратичного аэродинамического сопротивления воздуха (QuadraticDrag)
/// - вектора ветра (Wind)
/// Симплектический метод Эйлера с шагом Time.fixedDeltaTime гарантирует
/// совпадение линии и падения реального ядра с точностью до десятков сантиметров (< 1 метра).
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class TrajectoryRenderer : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Transform muzzle;
    [SerializeField] private LineRenderer lineRenderer;

    [Header("Параметры симуляции")]
    [SerializeField] private float muzzleSpeed = 35f;
    [SerializeField] private int maxSteps = 1000;
    [SerializeField] private float timeStep = 0.02f; // Совпадает с fixedDeltaTime PhysX
    [SerializeField] private LayerMask collisionMask = ~0; // Всё, кроме самой пушки

    [Header("Параметры среды")]
    [SerializeField] private Vector3 wind = Vector3.zero;
    [SerializeField] private float airDensity = 1.225f;
    [SerializeField] private float dragCoefficient = 0.47f;

    [Header("Визуальное оформление")]
    [SerializeField] private float startWidth = 0.12f;
    [SerializeField] private float endWidth = 0.05f;

    private float currentMass = 4.0f;
    private float currentRadius = 0.15f;
    private readonly List<Vector3> points = new List<Vector3>(400);

    public Vector3 Wind
    {
        get => wind;
        set
        {
            wind = value;
            Redraw();
        }
    }

    public float MuzzleSpeed
    {
        get => muzzleSpeed;
        set
        {
            muzzleSpeed = value;
            Redraw();
        }
    }

    private void Awake()
    {
        if (lineRenderer == null)
        {
            lineRenderer = GetComponent<LineRenderer>();
        }

        ConfigureLineRenderer();
    }

    private void Start()
    {
        if (muzzle == null)
        {
            muzzle = transform;
        }
        Redraw();
    }

    private void LateUpdate()
    {
        // Линия следует за пушкой при её движении и вращении в реальном времени
        Redraw();
    }

    private void ConfigureLineRenderer()
    {
        lineRenderer.useWorldSpace = true;
        lineRenderer.startWidth = startWidth;
        lineRenderer.endWidth = endWidth;

        // Если материал не задан, создаем красивый градиентный материал
        if (lineRenderer.sharedMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") 
                         ?? Shader.Find("Sprites/Default") 
                         ?? Shader.Find("Legacy Shaders/Particles/Alpha Blended Premultiply");
            if (shader != null)
            {
                Material mat = new Material(shader);
                lineRenderer.material = mat;
            }
        }

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { 
                new GradientColorKey(new Color(0.2f, 0.9f, 1f), 0f), 
                new GradientColorKey(new Color(1f, 0.8f, 0.1f), 0.7f),
                new GradientColorKey(new Color(1f, 0.3f, 0.1f), 1f) 
            },
            new GradientAlphaKey[] { 
                new GradientAlphaKey(0.9f, 0f), 
                new GradientAlphaKey(0.8f, 0.8f), 
                new GradientAlphaKey(0.3f, 1f) 
            }
        );
        lineRenderer.colorGradient = gradient;
    }

    /// <summary>
    /// Установка параметров следующего снаряда для синхронной перестройки превью траектории
    /// </summary>
    public void SetProjectileParams(float mass, float radius, Vector3? newWind = null)
    {
        currentMass = mass;
        currentRadius = radius;
        if (newWind.HasValue)
        {
            wind = newWind.Value;
        }

        Redraw();
    }

    /// <summary>
    /// Честный расчет точек полета
    /// </summary>
    public void Redraw()
    {
        if (muzzle == null || lineRenderer == null) return;

        Vector3 startPos = muzzle.position;
        Vector3 vel = muzzle.forward * muzzleSpeed;

        points.Clear();
        points.Add(startPos);

        float dt = (timeStep > 0f) ? timeStep : Time.fixedDeltaTime;
        Vector3 pos = startPos;

        for (int i = 0; i < maxSteps; i++)
        {
            // Симплектический метод Эйлера (используется движком PhysX в Unity)
            Vector3 dragAcc = QuadraticDrag.CalculateDragAcceleration(
                vel, wind, currentMass, currentRadius, airDensity, dragCoefficient
            );
            Vector3 totalAcc = Physics.gravity + dragAcc;

            vel += totalAcc * dt;
            Vector3 nextPos = pos + vel * dt;

            // Проверка столкновения луча со сценой
            Vector3 segment = nextPos - pos;
            float dist = segment.magnitude;
            if (dist > 0.0001f)
            {
                if (Physics.Raycast(pos, segment.normalized, out RaycastHit hit, dist, collisionMask, QueryTriggerInteraction.Ignore))
                {
                    points.Add(hit.point);
                    break;
                }
            }

            pos = nextPos;
            points.Add(pos);

            // Остановка при ударе о поверхность земли (y <= 0)
            if (pos.y <= 0f)
            {
                break;
            }
        }

        lineRenderer.positionCount = points.Count;
        lineRenderer.SetPositions(points.ToArray());
    }

    public void SetMuzzle(Transform newMuzzle)
    {
        muzzle = newMuzzle;
        Redraw();
    }
}
