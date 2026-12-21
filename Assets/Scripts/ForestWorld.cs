using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace ForestCleanup {
public class ForestWorld : MonoBehaviour {
    public Material baseMaterial;
    public GameObject monsterVisualPrefab;
    public GameObject sewerMap;
    [SerializeField] GameAudio sounds = new GameAudio();
    readonly List<Material> materials = new List<Material>();

    void Awake() {
        if (!sewerMap) throw new InvalidOperationException("The scene is missing the Sewer Map model.");

        var game = gameObject.AddComponent<GameSession>();
        game.exit = SewerLayout.Exit;
        game.monsterSpawnPoints = SewerLayout.MonsterSpawns;
        game.hidingSpots = HidingSpotLayout.Create(transform);
        CreatePlayer(game);
        game.interaction.pickups = CreatePickups();
        CreateMonster(game);
        game.sounds = sounds;
        sounds.Initialize(game);
        LightLevel();
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-forestSmoke") >= 0)
            gameObject.AddComponent<ForestSmokeTest>();
    }

    Material ColoredMaterial(string label, Color color) {
        var material = new Material(baseMaterial) { name = label, color = color };
        materials.Add(material);
        return material;
    }

    Pickup[] CreatePickups() {
        var models = Array.FindAll(Resources.LoadAll<GameObject>("Trash"),
            model => model.transform.parent == null);
        if (models.Length == 0) throw new InvalidOperationException("No trash models found in Resources/Trash.");

        Shuffle(models);
        var placements = new GameObject[SewerLayout.Litter.Length];
        for (int i = 0; i < placements.Length; i++)
            placements[i] = models[i % models.Length];
        Shuffle(placements);

        var parent = new GameObject("Litter").transform;
        parent.SetParent(transform, false);
        var glow = new Material(Resources.Load<Shader>("PickupGlow"));
        materials.Add(glow);
        var pickups = new Pickup[placements.Length];
        for (int i = 0; i < placements.Length; i++) {
            var item = new GameObject("Trash " + (i + 1));
            item.transform.SetPositionAndRotation(SewerLayout.Litter[i], Quaternion.identity);
            item.transform.SetParent(parent, true);
            var visual = Instantiate(placements[i], item.transform, false);
            visual.name = placements[i].name;

            var renderers = visual.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0)
                throw new InvalidOperationException("Trash model has no visible mesh: " + visual.name);
            var bounds = renderers[0].bounds;
            for (int j = 1; j < renderers.Length; j++) bounds.Encapsulate(renderers[j].bounds);
            // Sit the lowest point on the walkway even when the artist's pivot differs.
            var bottom = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            visual.transform.position += item.transform.position - bottom;
            var box = item.AddComponent<BoxCollider>();
            box.size = new Vector3(bounds.size.x + .05f, Mathf.Max(.09f, bounds.size.y), bounds.size.z + .05f);
            box.center = Vector3.up * (box.size.y * .5f);
            var pool = AddPickupGlow(renderers, box, glow);
            item.transform.rotation = Quaternion.Euler(0, UnityEngine.Random.Range(0f, 360f), 0);
            pickups[i] = item.AddComponent<Pickup>();
            pickups[i].Configure(box, pool);
        }
        return pickups;
    }

    static Light AddPickupGlow(MeshRenderer[] renderers, BoxCollider box, Material glow) {
        // Draw over the original meshes so shared materials on hiding piles stay dark.
        foreach (var source in renderers) {
            var mesh = source.GetComponent<MeshFilter>().sharedMesh;
            var overlay = new GameObject("Pickup rim");
            overlay.transform.SetParent(source.transform, false);
            overlay.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rim = overlay.AddComponent<MeshRenderer>();
            rim.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var slots = new Material[mesh.subMeshCount];
            Array.Fill(slots, glow);
            rim.sharedMaterials = slots;
        }

        var pool = new GameObject("Pickup light").AddComponent<Light>();
        pool.transform.SetParent(renderers[0].transform, false);
        pool.type = LightType.Point;
        pool.color = new Color(1f, .87f, .64f);
        pool.range = Mathf.Clamp(box.size.magnitude * .85f, .62f, 1.3f);
        pool.transform.position = box.transform.position + Vector3.up * (pool.range * .35f);
        pool.intensity = .19f * pool.range * pool.range;
        return pool;
    }

    static void Shuffle(GameObject[] models) {
        for (int i = models.Length - 1; i > 0; i--) {
            int j = UnityEngine.Random.Range(0, i + 1);
            var swap = models[i];
            models[i] = models[j];
            models[j] = swap;
        }
    }

    void CreatePlayer(GameSession game) {
        var player = new GameObject("Player");
        player.layer = 2;
        player.transform.SetPositionAndRotation(SewerLayout.Start + Vector3.up * .08f, Quaternion.Euler(0, SewerLayout.Facing, 0));
        var controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = .28f;
        controller.stepOffset = .35f;
        controller.center = Vector3.up * .9f;
        game.player = player.AddComponent<PlayerMotor>();
        var cameraObject = new GameObject("Player camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(player.transform, false);
        cameraObject.transform.localPosition = Vector3.up * 1.6f;
        var view = cameraObject.AddComponent<Camera>();
        view.nearClipPlane = .05f;
        view.farClipPlane = 150f;
        view.fieldOfView = 75;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(.012f, .018f, .022f);
        cameraObject.AddComponent<RetroCameraView>();
        cameraObject.AddComponent<AudioListener>();
        game.player.view = view;
        var flashlight = cameraObject.AddComponent<Light>();
        flashlight.type = LightType.Spot;
        flashlight.range = 34;
        flashlight.spotAngle = 86;
        flashlight.innerSpotAngle = 46;
        flashlight.intensity = 17;
        flashlight.color = new Color(.93f, .95f, 1);
        flashlight.shadows = LightShadows.Soft;
        // The shaft is long, but the strands and fingers casting shadows are millimetres apart.
        var shadowSettings = flashlight.GetUniversalAdditionalLightData();
        shadowSettings.usePipelineSettings = false;
        shadowSettings.additionalLightsShadowResolutionTier = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierCustom;
        flashlight.shadowCustomResolution = 2048;
        flashlight.shadowBias = .04f;
        flashlight.shadowNormalBias = .035f;
        game.interaction = player.AddComponent<Interaction>();
        game.interaction.view = view;
    }

    void CreateMonster(GameSession game) {
        var enemy = new GameObject("Monster");
        enemy.SetActive(false);
        enemy.layer = 2;
        var agent = enemy.AddComponent<NavMeshAgent>();
        agent.radius = .38f;
        agent.height = 2;
        agent.angularSpeed = 240;
        agent.acceleration = 14;
        agent.stoppingDistance = .3f;
        game.monster = enemy.AddComponent<MonsterBrain>();
        var visual = new GameObject("Visual").transform;
        visual.SetParent(enemy.transform, false);
        game.monster.visualRoot = visual;
        if (monsterVisualPrefab) Instantiate(monsterVisualPrefab, visual);
        else {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Placeholder body";
            body.layer = 2;
            body.transform.SetParent(visual, false);
            body.transform.localPosition = Vector3.up * 1.1f;
            body.transform.localScale = new Vector3(.8f, 1.1f, .8f);
            body.GetComponent<Collider>().enabled = false;
            body.GetComponent<Renderer>().sharedMaterial = ColoredMaterial("Monster", new Color(.09f, .07f, .08f));
        }
    }

    void LightLevel() {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .017f;
        RenderSettings.fogColor = new Color(.022f, .03f, .038f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.12f, .14f, .16f);
        RenderSettings.reflectionIntensity = .18f;
        var sewerLights = transform.Find("Sewer lighting");
        if (sewerLights) {
            foreach (var lamp in sewerLights.GetComponentsInChildren<Light>()) {
                lamp.intensity *= .20f;
                lamp.range *= .68f;
            }
        }
        Vector3 signPosition = SewerLayout.Exit + Vector3.up * 1.85f;
        var sign = new GameObject("Exit marker").AddComponent<TextMesh>();
        sign.transform.position = signPosition;
        sign.transform.rotation = Quaternion.Euler(0, SewerLayout.ExitSignYaw, 0);
        sign.anchor = TextAnchor.MiddleCenter;
        sign.fontSize = 64;
        sign.characterSize = .075f;
        sign.text = "EXIT";
        sign.color = new Color(.55f, 1, .72f);
        var light = new GameObject("Exit light").AddComponent<Light>();
        light.transform.position = signPosition;
        light.type = LightType.Point;
        light.color = sign.color;
        light.range = 7;
        light.intensity = 3;
    }

    void OnDestroy() {
        sounds.Dispose();
        foreach (var material in materials) Destroy(material);
    }
}
}


