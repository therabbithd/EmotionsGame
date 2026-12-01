using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using EmotionsGame.Enemies;
using EmotionsGame.Levels;

public static class Level2Setup
{
    private const string Level2Path = "Assets/Scenes/Level2.unity";
    private const string EnemyPrefabPath = "Assets/EnemySystem/Enemy.prefab";
    private const string TantrumPrefabPath = "Assets/EnemySystem/Enemy_TANTRUM.prefab";
    private const string StressFbxPath = "Assets/models/STRESS.fbx";
    private const string TantrumFbxPath = "Assets/models/TANTRUM.fbx";
    private const string AngryPrefabPath = "Assets/prefabs/ANGRY.prefab";
    private const string CalmConfigPath = "Assets/Levels/Enemy_Calm.asset";

    public static string Run()
    {
        StringBuilder log = new StringBuilder();
        try
        {
            EnsureTantrumPrefab(log);

            Scene scene = EditorSceneManager.OpenScene(Level2Path, OpenSceneMode.Single);
            log.Append("Opened ").Append(scene.name).Append("\n");

            RemoveRoot(scene, "Obstacle Rotating");
            RemoveRoot(scene, "Obstacle Moving");
            RemoveRoot(scene, "ANGRY");
            RemoveRoot(scene, "Obstacles");
            RemoveRoot(scene, "SpawnPoints");

            GameObject enemySystem = FindRoot(scene, "EnemySystem");
            if (enemySystem == null) throw new Exception("EnemySystem root not found");

            ConfigureEnemyPool(enemySystem, log);
            Transform[] spawns = CreateSpawnPoints(scene);
            ConfigureSpawner(enemySystem, spawns, scene, log);
            CreateObstacles(scene, log);
            ConfigureDirector(scene, log);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.Append("DONE");
        }
        catch (Exception e)
        {
            log.Append("ERROR ").Append(e);
        }
        return log.ToString();
    }

    private static void EnsureTantrumPrefab(StringBuilder log)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(TantrumPrefabPath) == null)
        {
            if (!AssetDatabase.CopyAsset(EnemyPrefabPath, TantrumPrefabPath))
                throw new Exception("CopyAsset failed: " + TantrumPrefabPath);
            AssetDatabase.Refresh();
            log.Append("Created ").Append(TantrumPrefabPath).Append("\n");
        }

        GameObject tantrumAsset = AssetDatabase.LoadAssetAtPath<GameObject>(TantrumFbxPath);
        if (tantrumAsset == null) throw new Exception("TANTRUM.fbx not found");

        GameObject contents = PrefabUtility.LoadPrefabContents(TantrumPrefabPath);
        try
        {
            Transform model = null;
            foreach (Transform c in contents.transform)
            {
                string p = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(c.gameObject);
                if (!string.IsNullOrEmpty(p) && p.Replace("\\", "/").EndsWith("STRESS.fbx", StringComparison.OrdinalIgnoreCase))
                {
                    model = c;
                    break;
                }
            }

            if (model != null)
            {
                Vector3 lp = model.localPosition;
                Quaternion lr = model.localRotation;
                Vector3 ls = model.localScale;
                UnityEngine.Object.DestroyImmediate(model.gameObject);

                GameObject t = (GameObject)PrefabUtility.InstantiatePrefab(tantrumAsset, contents.transform);
                t.name = "TANTRUM";
                t.transform.localPosition = lp;
                t.transform.localRotation = lr;
                t.transform.localScale = ls;
                log.Append("Replaced STRESS model with TANTRUM (pos ").Append(lp)
                   .Append(", rot ").Append(lr.eulerAngles).Append(", scale ").Append(ls).Append(")\n");
            }
            else
            {
                log.Append("STRESS model not found in copy (already replaced)\n");
            }

            BoxCollider box = contents.GetComponent<BoxCollider>();
            if (box != null)
            {
                box.center = new Vector3(-1.25f, 0.25f, 0f);
                box.size = new Vector3(2.49f, 1.2f, 1f);
                log.Append("Collider set center(-1.25,0.25,0) size(2.49,1.2,1)\n");
            }

            PrefabUtility.SaveAsPrefabAsset(contents, TantrumPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureEnemyPool(GameObject enemySystem, StringBuilder log)
    {
        EnemyPool pool = enemySystem.GetComponentInChildren<EnemyPool>(true);
        if (pool == null) throw new Exception("EnemyPool not found");

        GameObject tantrum = AssetDatabase.LoadAssetAtPath<GameObject>(TantrumPrefabPath);
        EnemyController controller = tantrum.GetComponent<EnemyController>();
        if (controller == null) throw new Exception("EnemyController not found on TANTRUM prefab");

        SerializedObject so = new SerializedObject(pool);
        SerializedProperty prop = so.FindProperty("prefab");
        prop.objectReferenceValue = controller;
        so.ApplyModifiedPropertiesWithoutUndo();
        Record(pool);
        log.Append("EnemyPool.prefab -> ").Append(TantrumPrefabPath).Append("\n");
    }

    private static Transform[] CreateSpawnPoints(Scene scene)
    {
        float[] xs = { -16f, -10f, -3.5f, 3.5f, 9f, 15f };
        GameObject root = new GameObject("SpawnPoints");
        root.transform.SetParent(null);
        root.transform.position = Vector3.zero;

        Transform[] result = new Transform[xs.Length];
        for (int i = 0; i < xs.Length; i++)
        {
            GameObject go = new GameObject("SpawnPoint_" + (i + 1));
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(xs[i], 0.6f, 0f);
            result[i] = go.transform;
        }
        return result;
    }

    private static void ConfigureSpawner(GameObject enemySystem, Transform[] spawns, Scene scene, StringBuilder log)
    {
        EnemySpawner spawner = enemySystem.GetComponentInChildren<EnemySpawner>(true);
        if (spawner == null) throw new Exception("EnemySpawner not found");

        EnemyConfigSO calm = AssetDatabase.LoadAssetAtPath<EnemyConfigSO>(CalmConfigPath);
        if (calm == null) throw new Exception("Enemy_Calm.asset not found");
        GameObject player = FindRoot(scene, "Player");

        SerializedObject so = new SerializedObject(spawner);

        SerializedProperty types = so.FindProperty("enemyTypes");
        types.arraySize = 1;
        types.GetArrayElementAtIndex(0).objectReferenceValue = calm;

        SerializedProperty points = so.FindProperty("spawnPoints");
        points.arraySize = spawns.Length;
        for (int i = 0; i < spawns.Length; i++)
            points.GetArrayElementAtIndex(i).objectReferenceValue = spawns[i];

        so.FindProperty("initialDelay").floatValue = 1.5f;
        so.FindProperty("activationDistance").floatValue = 35f;
        so.FindProperty("enemiesPerWave").intValue = 3;
        so.FindProperty("waveIncrement").intValue = 1;
        so.FindProperty("maxActiveEnemies").intValue = 2;
        so.FindProperty("maxEnemiesPerLevel").intValue = 6;
        so.FindProperty("wavePause").floatValue = 5f;
        so.FindProperty("spawnAboveTarget").boolValue = false;
        if (player != null)
            so.FindProperty("assignedTarget").objectReferenceValue = player.transform;

        so.ApplyModifiedPropertiesWithoutUndo();
        Record(spawner);
        log.Append("Spawner configured (Calm, 6 spawn points, wavePause 5)\n");
    }

    private static void CreateObstacles(Scene scene, StringBuilder log)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AngryPrefabPath);
        if (prefab == null) throw new Exception("ANGRY.prefab not found");

        GameObject root = new GameObject("Obstacles");
        root.transform.SetParent(null);
        root.transform.position = Vector3.zero;

        float[] xs = { -13f, -6.5f, 0.5f };
        int n = 0;
        for (int i = 0; i < xs.Length; i++)
        {
            SpawnHazard(prefab, root.transform, new Vector3(xs[i], 0f, -2.6f), new Vector3(1f, 2f, 1.5f), ref n);
            SpawnHazard(prefab, root.transform, new Vector3(xs[i], 0f, 3.4f), new Vector3(1f, 2f, 1f), ref n);
        }
        log.Append("Placed ").Append(n).Append(" ANGRY hazards in 3 clusters\n");
    }

    private static void SpawnHazard(GameObject prefab, Transform parent, Vector3 localPos, Vector3 scale, ref int n)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        n++;
        go.name = "ANGRY_Obstacle_" + n;
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
    }

    private static void ConfigureDirector(Scene scene, StringBuilder log)
    {
        GameObject go = FindRoot(scene, "Level Director");
        if (go == null) throw new Exception("Level Director not found");
        LevelDirector director = go.GetComponent<LevelDirector>();
        if (director == null) throw new Exception("LevelDirector component not found");

        SerializedObject so = new SerializedObject(director);
        so.FindProperty("displayName").stringValue = "El despertar";
        so.FindProperty("objective").stringValue = "Derrota 6 enemigos para abrir la salida.";
        so.FindProperty("targetDefeats").intValue = 6;
        so.FindProperty("timeLimit").floatValue = 0f;
        so.FindProperty("failOnTimeout").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(director);
        log.Append("LevelDirector configured (6 defeats, no timer)\n");
    }

    private static void Record(UnityEngine.Object obj)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(obj))
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        EditorUtility.SetDirty(obj);
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == name) return go;
        return null;
    }

    private static void RemoveRoot(Scene scene, string name)
    {
        GameObject go = FindRoot(scene, name);
        if (go != null) UnityEngine.Object.DestroyImmediate(go);
    }
}
