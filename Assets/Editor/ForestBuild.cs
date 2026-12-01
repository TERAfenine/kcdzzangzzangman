using System;
using ForestCleanup;
using Unity.AI.Navigation;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ForestBuild {
    const string ScenePath = "Assets/Scenes/ForestCleanup.unity";
    const string MapPath = "Assets/Resources/Sewer/SewerMap.fbx";
    const string MonsterPrefabPath = "Assets/Model/Assets/Changdae/ChangdaeCharacter.prefab";

    [Serializable]
    class SourceLight {
        public string name;
        public float[] position, color;
        public float energy;
    }

    [Serializable]
    class LightList { public SourceLight[] lights; }

    // The source uses area lights. Recreate their local colour and reach with realtime URP lights.
    static void AttachLighting(Transform parent) {
        var previous = parent.Find("Sewer lighting");
        if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var file = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Editor/SewerLighting.json");
        if (!file) throw new InvalidOperationException("Missing sewer lighting data.");
        var rig = new GameObject("Sewer lighting").transform;
        rig.SetParent(parent, false);
        var lights = JsonUtility.FromJson<LightList>(file.text).lights;
        foreach (var source in lights) {
            var lamp = new GameObject(source.name).AddComponent<Light>();
            lamp.transform.SetParent(rig, false);
            lamp.transform.localPosition = new Vector3(source.position[0], source.position[1], source.position[2]);
            lamp.color = new Color(source.color[0], source.color[1], source.color[2]).gamma;
            lamp.type = LightType.Point;
            lamp.intensity = Mathf.Clamp(Mathf.Sqrt(source.energy) * .12f, .45f, 6f);
            lamp.range = Mathf.Clamp(3f + Mathf.Sqrt(source.energy) * .18f, 4f, 13f);
        }
    }

    static void BakeNavigation(GameObject map) {
        foreach (var filter in map.GetComponentsInChildren<MeshFilter>()) {
            if (!filter.sharedMesh || filter.GetComponent<Collider>()) continue;
            filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
        }
        Physics.SyncTransforms();
        if (!map.TryGetComponent(out NavMeshSurface surface))
            surface = map.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = 1;
        surface.overrideVoxelSize = true;
        surface.voxelSize = .1f;
        surface.BuildNavMesh();
        if (!surface.navMeshData || NavMesh.CalculateTriangulation().indices.Length == 0)
            throw new InvalidOperationException("No walkable sewer geometry was baked.");

        const string assetPath = "Assets/Scenes/SewerNavigation.asset";
        var saved = AssetDatabase.LoadAssetAtPath<NavMeshData>(assetPath);
        if (saved) {
            var baked = surface.navMeshData;
            surface.RemoveData();
            EditorUtility.CopySerialized(baked, saved);
            surface.navMeshData = saved;
            UnityEngine.Object.DestroyImmediate(baked);
            EditorUtility.SetDirty(saved);
            surface.AddData();
        } else {
            AssetDatabase.CreateAsset(surface.navMeshData, assetPath);
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(map);
    }
    [MenuItem("Forest Cleanup/Create or refresh game scene")]
    public static void CreateScene() {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var map = AssetDatabase.LoadAssetAtPath<GameObject>(MapPath);
        if (!map) throw new InvalidOperationException("Missing sewer model: " + MapPath);
        Scene scene = System.IO.File.Exists(ScenePath)
            ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var world = UnityEngine.Object.FindFirstObjectByType<ForestWorld>();
        if (!world) world = new GameObject("Forest Cleanup").AddComponent<ForestWorld>();
        if (!world.baseMaterial)
            world.baseMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/ForestBase.mat");
        if (!world.monsterVisualPrefab) {
            world.monsterVisualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MonsterPrefabPath);
            if (!world.monsterVisualPrefab)
                throw new InvalidOperationException("Missing monster prefab: " + MonsterPrefabPath);
        }
        if (!world.sewerMap) {
            world.sewerMap = (GameObject)PrefabUtility.InstantiatePrefab(map, world.transform);
            world.sewerMap.name = "Sewer Map";
        }
        foreach (Transform child in world.sewerMap.GetComponentsInChildren<Transform>())
            if (child.name.StartsWith("Basis", StringComparison.Ordinal))
                Debug.Log(child.name + " at " + child.position.ToString("F3"));
        var ladder = Array.Find(world.sewerMap.GetComponentsInChildren<MeshRenderer>(),
            renderer => renderer.name.Contains("벽 사다리"));
        if (!ladder || Vector3.Distance(ladder.bounds.center, new Vector3(20.3f, 2.15f, 3.81f)) > 1f)
            throw new InvalidOperationException("Unexpected sewer model origin or scale. Ladder at " +
                (ladder ? ladder.bounds.center.ToString("F2") : "missing"));
        BakeNavigation(world.sewerMap);
        AttachLighting(world.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    public static void Build() {
        if (!System.IO.File.Exists(ScenePath)) CreateScene();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/Windows/ForestCleanup.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Build failed: " + report.summary.result);
        Debug.Log("FOREST_BUILD_PASS");
    }

    public static void UpdateMapAndBuild() {
        CreateScene();
        Build();
    }
}
