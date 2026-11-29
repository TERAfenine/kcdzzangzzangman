using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.AI;

namespace ForestCleanup {
public class ForestWorld : MonoBehaviour {
    public Material baseMaterial;
    public GameObject monsterVisualPrefab;
    public GameObject sewerMap;
    readonly List<Material> materials = new List<Material>();

    void Awake() {
        if (!sewerMap) throw new InvalidOperationException("The scene is missing the Sewer Map model.");

        var game = gameObject.AddComponent<GameSession>();
        game.exit = SewerLayout.Exit;
        game.monsterSpawnPoints = SewerLayout.MonsterSpawns;
        CreatePickups();
        CreatePlayer(game);
        CreateMonster(game);
        LightLevel();
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-forestSmoke") >= 0)
            gameObject.AddComponent<ForestSmokeTest>();
    }

    Material ColoredMaterial(string label, Color color) {
        var material = new Material(baseMaterial) { name = label, color = color };
        materials.Add(material);
        return material;
    }

    void CreatePickups() {
        var cardboard = ColoredMaterial("Cardboard", new Color(.64f, .52f, .32f));
        var tin = ColoredMaterial("Can", new Color(.55f, .62f, .62f));
        var parent = new GameObject("Litter").transform;
        parent.SetParent(transform, false);
        for (int i = 0; i < SewerLayout.Litter.Length; i++) {
            bool can = i % 3 == 0;
            var type = can ? PrimitiveType.Cylinder : i % 3 == 1 ? PrimitiveType.Cube : PrimitiveType.Sphere;
            var item = GameObject.CreatePrimitive(type);
            item.name = "Trash " + (i + 1);
            item.transform.SetParent(parent, false);
            item.transform.position = SewerLayout.Litter[i] + Vector3.up * (can ? .25f : .275f);
            item.transform.localScale = can ? new Vector3(.3f, .25f, .3f) : Vector3.one * .55f;
            item.GetComponent<Renderer>().sharedMaterial = can ? tin : cardboard;
            item.AddComponent<Pickup>();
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
        view.backgroundColor = new Color(.025f, .035f, .04f);
        cameraObject.AddComponent<AudioListener>();
        game.player.view = view;
        var flashlight = cameraObject.AddComponent<Light>();
        flashlight.type = LightType.Spot;
        flashlight.range = 25;
        flashlight.spotAngle = 74;
        flashlight.innerSpotAngle = 38;
        flashlight.intensity = 9;
        flashlight.color = new Color(.93f, .95f, 1);
        flashlight.shadows = LightShadows.Soft;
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
        agent.speed = 2;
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
        RenderSettings.fogDensity = .014f;
        RenderSettings.fogColor = new Color(.055f, .075f, .08f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.32f, .35f, .37f);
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
        foreach (var material in materials) Destroy(material);
    }
}
}


