using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Спавнер летающих мишеней (TargetSpawner).
/// Создает мишени на высоте ~8 м и расстоянии ~40 м от пушки.
/// Мишени летят горизонтально с отключенной гравитацией, имеют случайную массу и радиус (масштаб 2*r).
/// </summary>
public class TargetSpawner : MonoBehaviour
{
    public static TargetSpawner Instance { get; private set; }

    [Header("Лимиты и интервалы")]
    [SerializeField] private int maxSimultaneousTargets = 4;
    [SerializeField] private float spawnInterval = 3.5f;

    [Header("Зона появления мишеней")]
    [SerializeField] private float targetHeight = 8.0f;
    [SerializeField] private float targetDistanceZ = 40.0f;
    [SerializeField] private float spawnWidthX = 28.0f;

    [Header("Диапазоны параметров мишеней")]
    [SerializeField] private float minMass = 1.0f;
    [SerializeField] private float maxMass = 5.0f;
    [SerializeField] private float minRadius = 0.4f;
    [SerializeField] private float maxRadius = 1.0f;
    [SerializeField] private float minSpeed = 2.0f;
    [SerializeField] private float maxSpeed = 5.0f;

    [Header("Префаб (опционально)")]
    [SerializeField] private GameObject targetPrefab;

    private readonly List<Target> activeTargets = new List<Target>();
    private float spawnTimer = 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        // Спавним 2 мишени сразу на старте
        SpawnTarget();
        SpawnTarget();
    }

    private void Update()
    {
        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            if (activeTargets.Count < maxSimultaneousTargets)
            {
                SpawnTarget();
            }
        }
    }

    public void NotifyTargetDestroyed(Target target)
    {
        activeTargets.Remove(target);
    }

    private void SpawnTarget()
    {
        // Случайные параметры
        float mass = Random.Range(minMass, maxMass);
        float radius = Random.Range(minRadius, maxRadius);
        float speed = Random.Range(minSpeed, maxSpeed);

        // Направление полета: слева направо или справа налево
        bool fromLeft = Random.value > 0.5f;
        float startX = fromLeft ? -spawnWidthX : spawnWidthX;
        float dirX = fromLeft ? 1f : -1f;

        Vector3 spawnPos = new Vector3(
            startX,
            targetHeight + Random.Range(-0.8f, 0.8f),
            targetDistanceZ + Random.Range(-2f, 2f)
        );

        Vector3 velocity = new Vector3(dirX * speed, 0f, 0f);

        GameObject targetObj;
        if (targetPrefab != null)
        {
            targetObj = Instantiate(targetPrefab, spawnPos, Quaternion.identity);
        }
        else
        {
            // Создаем сферу-примитив
            targetObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            targetObj.name = $"Target_{activeTargets.Count + 1}";
            targetObj.transform.position = spawnPos;

            // Назначаем приятный цвет мишени (оранжевый / золотистый)
            Renderer rend = targetObj.GetComponent<Renderer>();
            if (rend != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader != null)
                {
                    Material mat = new Material(shader);
                    mat.color = new Color(1f, 0.6f, 0.1f);
                    rend.material = mat;
                }
            }

            targetObj.AddComponent<Target>();
        }

        Target targetComp = targetObj.GetComponent<Target>();
        if (targetComp == null)
        {
            targetComp = targetObj.AddComponent<Target>();
        }

        targetComp.Initialize(mass, radius, velocity);
        activeTargets.Add(targetComp);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 center = new Vector3(0f, targetHeight, targetDistanceZ);
        Gizmos.DrawWireCube(center, new Vector3(spawnWidthX * 2f, 2f, 4f));
    }
}
