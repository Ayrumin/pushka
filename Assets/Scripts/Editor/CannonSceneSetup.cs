#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Редакторский скрипт для автоматической сборки сцены задания:
/// Меню: Tools -> Setup Cannon Scene
/// При первом открытии проекта автоматически расставляет все объекты!
/// </summary>
[InitializeOnLoad]
public static class CannonSceneSetup
{
    static CannonSceneSetup()
    {
        EditorApplication.delayCall += AutoSetupIfNeeded;
    }

    private static void AutoSetupIfNeeded()
    {
        if (Application.isPlaying) return;

        // Если пушка еще не создана на сцене, собираем сцену автоматически
        if (Object.FindFirstObjectByType<CannonController>() == null)
        {
            SetupScene();
        }
    }

    [MenuItem("Tools/Setup Cannon Scene", false, 1)]
    public static void SetupScene()
    {
        // 1. Создаем / настраиваем землю (Ground)
        // Размер Plane: 10х10 м при scale=1. 
        // scale (12, 1, 25) дает поле 120х250 метров, покрывая дистанцию полета ядер до 200+ метров.
        GameObject ground = GameObject.Find("Ground");
        if (ground == null)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
        }
        ground.transform.position = new Vector3(0f, 0f, 1900f);
        ground.transform.localScale = new Vector3(100f, 1f, 400f);

        Renderer groundRenderer = ground.GetComponent<Renderer>();
        if (groundRenderer != null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (s != null)
            {
                Material groundMat = new Material(s);
                groundMat.color = new Color(0.22f, 0.32f, 0.22f); // Зеленый газон полигона
                groundRenderer.material = groundMat;
            }
        }

        // 2. Настраиваем камеру
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            mainCam = camObj.AddComponent<Camera>();
            camObj.tag = "MainCamera";
        }
        mainCam.transform.position = new Vector3(0f, 4.5f, -9f);
        mainCam.transform.rotation = Quaternion.Euler(15f, 0f, 0f);
        mainCam.farClipPlane = 10000f;

        // 3. Создаем пушку (Cannon)
        GameObject cannon = GameObject.Find("Cannon");
        if (cannon != null)
        {
            Object.DestroyImmediate(cannon);
        }

        cannon = new GameObject("Cannon");
        cannon.transform.position = new Vector3(0f, 0f, 0f);

        // Основание (Base)
        GameObject cannonBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cannonBase.name = "Base";
        cannonBase.transform.SetParent(cannon.transform, false);
        cannonBase.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        cannonBase.transform.localScale = new Vector3(1.8f, 0.5f, 2.4f);
        SetColor(cannonBase, new Color(0.18f, 0.2f, 0.24f));

        // Ствол (Barrel), наклоненный вверх на 30 градусов
        GameObject barrelMount = new GameObject("BarrelMount");
        barrelMount.transform.SetParent(cannon.transform, false);
        barrelMount.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        barrelMount.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f); // Наклон 30 градусов вверх

        GameObject barrelVis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrelVis.name = "BarrelVisual";
        barrelVis.transform.SetParent(barrelMount.transform, false);
        barrelVis.transform.localPosition = new Vector3(0f, 0f, 1.2f);
        barrelVis.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        barrelVis.transform.localScale = new Vector3(0.5f, 1.2f, 0.5f);
        // Удаляем коллайдер со ствола, чтобы он не задевал вылетающее из дула ядро
        Collider barrelCol = barrelVis.GetComponent<Collider>();
        if (barrelCol != null) Object.DestroyImmediate(barrelCol);
        SetColor(barrelVis, new Color(0.28f, 0.3f, 0.35f));

        // Дуло (Muzzle) — отдельный дочерний объект на конце ствола
        GameObject muzzleObj = new GameObject("Muzzle");
        muzzleObj.transform.SetParent(barrelMount.transform, false);
        muzzleObj.transform.localPosition = new Vector3(0f, 0f, 2.7f);
        muzzleObj.transform.localRotation = Quaternion.identity;

        // Добавляем TrajectoryRenderer
        TrajectoryRenderer traj = cannon.AddComponent<TrajectoryRenderer>();
        traj.SetMuzzle(muzzleObj.transform);

        // Добавляем CannonController
        CannonController controller = cannon.AddComponent<CannonController>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("muzzle").objectReferenceValue = muzzleObj.transform;
        so.FindProperty("trajectoryRenderer").objectReferenceValue = traj;
        so.ApplyModifiedProperties();

        // 4. Менеджер счета (ScoreManager)
        GameObject scoreObj = GameObject.Find("ScoreManager");
        if (scoreObj == null)
        {
            scoreObj = new GameObject("ScoreManager");
            scoreObj.AddComponent<ScoreManager>();
        }

        // 5. Спавнер мишеней (TargetSpawner)
        GameObject spawnerObj = GameObject.Find("TargetSpawner");
        if (spawnerObj == null)
        {
            spawnerObj = new GameObject("TargetSpawner");
            spawnerObj.AddComponent<TargetSpawner>();
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("<color=green>[Баллистика] Сцена 'Пушка и мишени' успешно собрана и готова к запуску!</color>");
    }

    private static void SetColor(GameObject go, Color color)
    {
        Renderer r = go.GetComponent<Renderer>();
        if (r != null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (s != null)
            {
                Material m = new Material(s);
                m.color = color;
                r.material = m;
            }
        }
    }
}
#endif
