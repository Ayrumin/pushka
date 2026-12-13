using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Управление пушкой:
/// - Движение по земле (W/A/S/D) по осям X и Z
/// - Поворот вокруг оси Y (Q/E)
/// - Выстрел (Пробел)
/// - Дуло (дочерний объект Muzzle), от которого исходит TrajectoryRenderer
/// - Случайные параметры следующего снаряда (масса и радиус) с синхронным превью
/// </summary>
public class CannonController : MonoBehaviour
{
    [Header("Узлы пушки")]
    [SerializeField] private Transform muzzle;
    [SerializeField] private TrajectoryRenderer trajectoryRenderer;
    [SerializeField] private GameObject projectilePrefab;

    [Header("Параметры движения")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float rotateSpeed = 60f;

    [Header("Параметры стрельбы")]
    [SerializeField] private float muzzleVelocity = 35f;

    [Header("Диапазоны случайных параметров ядра")]
    [SerializeField] private float minMass = 2f;
    [SerializeField] private float maxMass = 6f;
    [SerializeField] private float minRadius = 0.1f;
    [SerializeField] private float maxRadius = 0.2f;

    [Header("Ветер (бонусное задание)")]
    [SerializeField] private Vector3 testWind = new Vector3(4f, 0f, 0f); // Боковой ветер 4 м/с
    [SerializeField] private bool useWind = false;

    // Параметры, заготовленные для СЛЕДУЮЩЕГО выстрела
    private float nextMass;
    private float nextRadius;
    private Vector3 activeWind = Vector3.zero;

    public float NextMass => nextMass;
    public float NextRadius => nextRadius;
    public Vector3 ActiveWind => activeWind;

    private void Awake()
    {
        if (trajectoryRenderer == null)
        {
            trajectoryRenderer = GetComponentInChildren<TrajectoryRenderer>();
        }
    }

    private void Start()
    {
        if (muzzle == null)
        {
            Transform found = transform.Find("Muzzle");
            muzzle = found != null ? found : transform;
        }

        if (trajectoryRenderer != null)
        {
            trajectoryRenderer.SetMuzzle(muzzle);
            trajectoryRenderer.MuzzleSpeed = muzzleVelocity;
        }

        EnsureGroundAndCamera();

        // Генерируем первую пару параметров для самого первого выстрела
        RollNextParameters();
    }

    private void Update()
    {
        HandleMovementInput();
        HandleShootingInput();
        HandleWindToggleInput();
    }

    private void HandleMovementInput()
    {
        float moveX = 0f;
        float moveZ = 0f;
        float rotY = 0f;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            var kb = Keyboard.current;
            if (kb.wKey.isPressed) moveZ += 1f;
            if (kb.sKey.isPressed) moveZ -= 1f;
            if (kb.aKey.isPressed) moveX -= 1f;
            if (kb.dKey.isPressed) moveX += 1f;
            if (kb.qKey.isPressed) rotY -= 1f;
            if (kb.eKey.isPressed) rotY += 1f;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (moveX == 0f && moveZ == 0f && rotY == 0f)
        {
            if (Input.GetKey(KeyCode.W)) moveZ += 1f;
            if (Input.GetKey(KeyCode.S)) moveZ -= 1f;
            if (Input.GetKey(KeyCode.A)) moveX -= 1f;
            if (Input.GetKey(KeyCode.D)) moveX += 1f;
            if (Input.GetKey(KeyCode.Q)) rotY -= 1f;
            if (Input.GetKey(KeyCode.E)) rotY += 1f;
        }
#endif

        // Перемещение по плоскости X/Z (по мировым осям, оставаясь на земле)
        if (moveX != 0f || moveZ != 0f)
        {
            Vector3 movement = new Vector3(moveX, 0f, moveZ).normalized * (moveSpeed * Time.deltaTime);
            transform.position += movement;
            // Фиксируем y на уровне земли
            transform.position = new Vector3(transform.position.x, Mathf.Max(0f, transform.position.y), transform.position.z);
        }

        // Вращение вокруг вертикальной оси Y
        if (rotY != 0f)
        {
            transform.Rotate(0f, rotY * rotateSpeed * Time.deltaTime, 0f, Space.World);
        }
    }

    private void HandleShootingInput()
    {
        bool shootPressed = false;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            shootPressed = true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (!shootPressed && Input.GetKeyDown(KeyCode.Space))
        {
            shootPressed = true;
        }
#endif

        if (shootPressed)
        {
            Fire();
        }
    }

    private void HandleWindToggleInput()
    {
        bool toggleWind = false;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
        {
            toggleWind = true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (!toggleWind && Input.GetKeyDown(KeyCode.T))
        {
            toggleWind = true;
        }
#endif

        if (toggleWind)
        {
            useWind = !useWind;
            activeWind = useWind ? testWind : Vector3.zero;
            UpdateTrajectoryPreview();
        }
    }

    /// <summary>
    /// Генерация случайных параметров (m, r) для следующего снаряда
    /// </summary>
    private void RollNextParameters()
    {
        nextMass = Random.Range(minMass, maxMass);
        nextRadius = Random.Range(minRadius, maxRadius);
        activeWind = useWind ? testWind : Vector3.zero;

        UpdateTrajectoryPreview();
    }

    /// <summary>
    /// Перестраивает траекторию под текущие заготовленные параметры
    /// </summary>
    private void UpdateTrajectoryPreview()
    {
        if (trajectoryRenderer != null)
        {
            trajectoryRenderer.SetProjectileParams(nextMass, nextRadius, activeWind);
        }

        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.SetNextProjectileInfo(nextMass, nextRadius, activeWind);
        }
    }

    /// <summary>
    /// Выстрел ядра:
    /// Создает снаряд, передает ему СТРОГО заготовленные параметры (m, r),
    /// регистрирует выстрел и немедленно генерирует новые параметры для следующего ядра.
    /// </summary>
    public void Fire()
    {
        if (muzzle == null) return;

        // Фиксируем значения текущего выстрела (те же, что показывало превью)
        float firedMass = nextMass;
        float firedRadius = nextRadius;
        Vector3 firedWind = activeWind;

        GameObject projObj;
        if (projectilePrefab != null)
        {
            projObj = Instantiate(projectilePrefab, muzzle.position, muzzle.rotation);
        }
        else
        {
            // Создаем физическую сферу-снаряд на лету
            projObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projObj.name = "CannonBall";
            projObj.transform.position = muzzle.position;
            projObj.transform.rotation = muzzle.rotation;

            // Материал темного металла
            Renderer r = projObj.GetComponent<Renderer>();
            if (r != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (s != null)
                {
                    Material m = new Material(s);
                    m.color = new Color(0.15f, 0.15f, 0.18f);
                    r.material = m;
                }
            }

            projObj.AddComponent<Projectile>();
        }

        Rigidbody rb = projObj.GetComponent<Rigidbody>();
        if (rb == null) rb = projObj.AddComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        QuadraticDrag drag = projObj.GetComponent<QuadraticDrag>();
        if (drag == null) drag = projObj.AddComponent<QuadraticDrag>();

        // Передаем точные параметры в QuadraticDrag
        drag.SetPhysicalParams(firedMass, firedRadius, firedWind);

        // Начальная скорость по направлению ствола
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = muzzle.forward * muzzleVelocity;
#else
        rb.velocity = muzzle.forward * muzzleVelocity;
#endif

        // Регистрируем в статистике
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.RegisterShot(firedMass, firedRadius);
        }

        // Сразу генерируем параметры для СЛЕДУЮЩЕГО снаряда, и превью перестраивается
        RollNextParameters();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        EnsureGroundAndCamera();
    }
#endif

    public static void EnsureGroundAndCamera()
    {
        // Ищем объект земли
        GameObject ground = GameObject.Find("Ground");
        if (ground == null)
        {
            var planeMesh = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
            foreach (var mf in planeMesh)
            {
                if (mf.gameObject.name.ToLower().Contains("ground") || mf.gameObject.name.ToLower().Contains("plane"))
                {
                    ground = mf.gameObject;
                    break;
                }
            }
        }

        if (ground != null)
        {
            // Увеличиваем поле боя: длина 4000 м (scale Z = 400), ширина 1000 м (scale X = 100).
            // Позиция Z = 1900: поле простирается от Z = -100 м до Z = +3900 м.
            ground.transform.position = new Vector3(0f, 0f, 1900f);
            ground.transform.localScale = new Vector3(100f, 1f, 400f);
        }

        // Дальность прорисовки камеры до 10000 метров, чтобы горизонт и снаряды не обрезались
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.farClipPlane = 10000f;
        }
    }
}
