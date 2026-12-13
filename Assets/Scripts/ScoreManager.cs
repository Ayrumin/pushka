using UnityEngine;

/// <summary>
/// Менеджер счета и параметров стрельбы.
/// Отображает удобную экранную сводку через OnGUI (параметры следующего снаряда, выстрелы, попадания, точность, ветер).
/// </summary>
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [Header("Статистика")]
    [SerializeField] private int shotsFired = 0;
    [SerializeField] private int targetsHit = 0;

    [Header("Текущие параметры выстрела")]
    private float nextMass = 4.0f;
    private float nextRadius = 0.15f;
    private Vector3 currentWind = Vector3.zero;

    public int ShotsFired => shotsFired;
    public int TargetsHit => targetsHit;

    private GUIStyle headerStyle;
    private GUIStyle labelStyle;
    private GUIStyle highlightStyle;
    private GUIStyle boxStyle;
    private bool stylesInitialized = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void RegisterShot(float mass, float radius)
    {
        shotsFired++;
        Debug.Log($"[Баллистика] Выстрел №{shotsFired}: Масса = {mass:F2} кг, Радиус = {radius:F2} м");
    }

    public void RegisterHit()
    {
        targetsHit++;
        float accuracy = (shotsFired > 0) ? ((float)targetsHit / shotsFired * 100f) : 0f;
        Debug.Log($"[Баллистика] Попадание! Всего попаданий: {targetsHit}/{shotsFired} (Точность: {accuracy:F1}%)");
    }

    public void SetNextProjectileInfo(float mass, float radius, Vector3 wind)
    {
        nextMass = mass;
        nextRadius = radius;
        currentWind = wind;
    }

    public void ResetStats()
    {
        shotsFired = 0;
        targetsHit = 0;
    }

    private void InitStyles()
    {
        if (stylesInitialized) return;

        headerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1f, 0.9f, 0.2f) }
        };

        highlightStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.2f, 1f, 0.5f) }
        };

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            normal = { textColor = Color.white }
        };

        boxStyle = new GUIStyle(GUI.skin.box);
        Texture2D bgTex = new Texture2D(1, 1);
        bgTex.SetPixel(0, 0, new Color(0.08f, 0.1f, 0.15f, 0.85f));
        bgTex.Apply();
        boxStyle.normal.background = bgTex;

        stylesInitialized = true;
    }

    private void OnGUI()
    {
        InitStyles();

        float width = 360f;
        float height = 330f;
        Rect rect = new Rect(16f, 16f, width, height);

        GUI.Box(rect, GUIContent.none, boxStyle);
        GUILayout.BeginArea(new Rect(rect.x + 12f, rect.y + 10f, rect.width - 24f, rect.height - 20f));

        GUILayout.Label("Задание №1: Пушка и мишени", headerStyle);
        GUILayout.Space(6f);

        GUILayout.Label($"СЛЕДУЮЩИЙ СНАРЯД:", highlightStyle);
        GUILayout.Label($"  • Масса ядра (m): {nextMass:F2} кг", labelStyle);
        GUILayout.Label($"  • Радиус (r): {nextRadius:F3} м (диаметр: {nextRadius * 2f:F2} м)", labelStyle);
        GUILayout.Label($"  • Ветер (Wind): ({currentWind.x:F1}, {currentWind.y:F1}, {currentWind.z:F1}) м/с", labelStyle);

        GUILayout.Space(6f);
        GUILayout.Label($"СТАТИСТИКА:", highlightStyle);
        GUILayout.Label($"  • Сделано выстрелов: {shotsFired}", labelStyle);
        GUILayout.Label($"  • Сбито мишеней: {targetsHit}", labelStyle);
        float accuracy = (shotsFired > 0) ? ((float)targetsHit / shotsFired * 100f) : 0f;
        GUILayout.Label($"  • Точность: {accuracy:F1}%", labelStyle);

        GUILayout.Space(6f);
        GUILayout.Label("УПРАВЛЕНИЕ:", highlightStyle);
        GUILayout.Label("[W/A/S/D] — Движение | [Q/E] — Поворот", labelStyle);
        GUILayout.Label("[Пробел] — Выстрел | [T] — Вкл/выкл ветер", labelStyle);

        GUILayout.EndArea();
    }
}
