using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
namespace ForestCleanup {
public class ForestSmokeTest : MonoBehaviour {
    static int phase;
    void Check(bool condition,string message) {if(!condition)throw new System.Exception(message);Debug.Log("FOREST CHECK: "+message);}
    IEnumerator Start() {
        yield return null;
        var routine=Run();
        while(true) {
            bool next; object current=null;
            try {next=routine.MoveNext();if(next)current=routine.Current;}
            catch(System.Exception e) {Debug.LogException(e);Application.Quit(1);yield break;}
            if(!next)yield break;
            yield return current;
        }
    }
    Texture2D RenderGameCamera(Camera view) {
        var retro = view.GetComponent<RetroCameraView>();
        Check(retro != null && retro.OutputCamera != null, "World camera has a presentation camera");
        var output = retro.OutputCamera;
        var target = RenderTexture.GetTemporary(1280, 720, 24);
        var previousTarget = output.targetTexture;
        var previousActive = RenderTexture.active;
        try {
            output.targetTexture = target;
            retro.Resize(target.width, target.height);
            Check(retro.WorldTexture == view.targetTexture && retro.WorldTexture != null
                && retro.WorldTexture.width == 853 && retro.WorldTexture.height == 480
                && retro.WorldTexture.filterMode == FilterMode.Point,
                "A 1280x720 frame uses the game's 853x480 point-filtered world texture");
            Canvas.ForceUpdateCanvases();
            view.Render();
            output.Render();
            RenderTexture.active = target;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            pixels.Apply();
            return pixels;
        } finally {
            output.targetTexture = previousTarget;
            retro.Resize(Screen.width, Screen.height);
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(target);
        }
    }

    void Capture(Camera view, string fileName) {
        var pixels = RenderGameCamera(view);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"..",fileName),pixels.EncodeToPNG());
        if (fileName == "SewerRetro480.png") CheckUpscaledScene(pixels);
        Destroy(pixels);
    }

    void CheckUpscaledScene(Texture2D image) {
        // With point scaling from 480 rows to 720, one in three output rows repeats.
        // Sample the textured sewer interior, away from the HUD and screen edges.
        var colors = image.GetPixels32();
        int repeated = 0, tested = 0;
        for (int y = image.height / 6 + 1; y < image.height * 5 / 6; y++) {
            bool same = true;
            for (int x = image.width / 6; x < image.width * 5 / 6; x++) {
                var a = colors[y * image.width + x];
                var b = colors[(y - 1) * image.width + x];
                if (a.r != b.r || a.g != b.g || a.b != b.b) {
                    same = false;
                    break;
                }
            }
            if (same) repeated++;
            tested++;
        }
        float fraction = (float)repeated / tested;
        Check(Mathf.Abs(fraction - 1f / 3f) < .04f,
            $"Presented sewer frame repeats {repeated} of {tested} rows as expected for 480-to-720 point scaling");
    }
    void CheckStamina(GameSession game) {
        var player = game.player;
        player.TickStamina(true, false, 1f);
        Check(player.StaminaBarVisible && player.Stamina == 1f && !player.IsSprinting, "Shift shows stamina without draining while stationary");
        player.TickStamina(true, true, player.sprintDuration / 2);
        Check(Mathf.Abs(player.Stamina - .5f) < .001f && player.IsSprinting, "Running consumes stamina");
        game.SetPause(true);
        player.TickStamina(false, false, 20f);
        Check(Mathf.Abs(player.Stamina - .5f) < .001f, "Pause freezes stamina recovery");
        game.SetPause(false);
        player.TickStamina(false, true, player.staminaRecoveryDuration / 4);
        Check(Mathf.Abs(player.Stamina - .75f) < .001f && !player.IsSprinting, "Walking immediately restores partial stamina");
        player.TickStamina(true, true, player.sprintDuration);
        Check(player.Stamina == 0 && !player.IsSprinting, "Exhaustion stops sprinting");
        player.TickStamina(true, true, player.staminaRecoveryDelay);
        Check(player.Stamina == 0, "Only exhaustion delays stamina recovery");
        player.TickStamina(true, true, player.staminaRecoveryDuration / 2);
        Check(Mathf.Abs(player.Stamina - .5f) < .001f && !player.IsSprinting, "Holding Shift after exhaustion recovers without sprint flicker");
        player.TickStamina(false, true, .01f);
        player.TickStamina(true, true, .1f);
        Check(player.IsSprinting && player.Stamina < .5f, "Releasing and pressing Shift resumes sprinting");
        player.TickStamina(false, false, player.staminaRecoveryDelay + player.staminaRecoveryDuration);
        Check(player.Stamina == 1f && player.StaminaBarVisible, "Full stamina remains visible briefly");
        player.TickStamina(false, false, player.staminaBarHideDelay / 2);
        Check(player.StaminaBarVisible, "Full bar waits before hiding");
        game.SetPause(true);
        player.TickStamina(false, false, 20f);
        Check(player.StaminaBarVisible, "Pause freezes bar hide timer");
        game.SetPause(false);
        player.TickStamina(false, false, player.staminaBarHideDelay);
        Check(!player.StaminaBarVisible, "Full stamina bar hides after delay");
    }
    Vector3 ReachableFloor(Vector3 position, Vector3 start, NavMeshPath path, string label) {
        Check(NavMesh.SamplePosition(position, out var floor, 1.5f, NavMesh.AllAreas),
            label + " has nearby walkable ground");
        Check(NavMesh.CalculatePath(start, floor.position, NavMesh.AllAreas, path)
            && path.status == NavMeshPathStatus.PathComplete, label + " connects to the start");
        return floor.position;
    }

    // Find a standing position from which the game's normal two-metre pickup ray hits the item.
    bool TryGetPickupApproach(Pickup item, Vector3 itemFloor, Vector3 start, float eyeHeight,
        NavMeshPath path, out Vector3 standing, out Vector3 target) {
        standing = default;
        target = item.GetComponent<BoxCollider>().bounds.center;
        for (int i = 0; i < 12; i++) {
            Vector3 offset = Quaternion.Euler(0f, 30f * i, 0f) * Vector3.forward * .8f;
            if (!NavMesh.SamplePosition(itemFloor + offset, out var approach, .65f, NavMesh.AllAreas)) continue;
            if (!NavMesh.CalculatePath(start, approach.position, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete) continue;
            Vector3 eye = approach.position + Vector3.up * eyeHeight;
            if (Physics.Raycast(eye, target - eye, out var hit, 2f, ~(1 << 2), QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<Pickup>() == item) {
                standing = approach.position;
                return true;
            }
        }
        return false;
    }

    void CheckLitterModels(Pickup[] items) {
        string[] expected = {
            "Bag_Ash", "Bag_Charcoal", "Bottle_Amber", "Bottle_Olive", "Bottle_Teal",
            "Can_Cream", "Can_Open", "Can_Red", "Paper_Folded"
        };
        var counts = new Dictionary<string, int>();
        foreach (string variant in expected) counts.Add(variant, 0);
        Check(items.Length == GameSession.Total, "Fresh sewer contains all ten pickups");
        foreach (var pickup in items) {
            Check(!pickup.Collected && pickup.transform.childCount == 1,
                pickup.name + " starts uncollected with one visual model");
            var model = pickup.transform.GetChild(0);
            Check(counts.ContainsKey(model.name), pickup.name + " uses an imported litter model: " + model.name);
            counts[model.name]++;
            var source = Resources.Load<GameObject>("Trash/" + model.name);
            Check(source != null, model.name + " is included in the player build");
            var sourceMeshes = new HashSet<Mesh>();
            foreach (var filter in source.GetComponentsInChildren<MeshFilter>(true))
                sourceMeshes.Add(filter.sharedMesh);
            bool renderedMesh = false;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>()) {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (filter.sharedMesh == null || filter.sharedMesh.vertexCount == 0 || renderer == null
                    || !renderer.enabled || renderer.bounds.size.sqrMagnitude < .0001f) continue;
                Check(sourceMeshes.Contains(filter.sharedMesh), model.name + " renders its imported geometry");
                var material = renderer.sharedMaterial;
                Check(material != null && material.shader != null && material.shader.name != "Hidden/InternalErrorShader",
                    model.name + " has a usable material");
                renderedMesh = true;
            }
            Check(renderedMesh, model.name + " has a visible mesh");
            var glow = pickup.GetComponentInChildren<Light>();
            Check(glow && glow.enabled && glow.intensity > 0f, model.name + " has a pickup glow");
            var box = pickup.GetComponent<BoxCollider>();
            Check(box != null && box.enabled && !box.isTrigger, pickup.name + " accepts the normal pickup ray");
        }
        int minCount = items.Length / expected.Length;
        int maxCount = (items.Length + expected.Length - 1) / expected.Length;
        foreach (var variant in counts) {
            Check(variant.Value >= minCount && variant.Value <= maxCount,
                variant.Key + " appears " + variant.Value + " time(s) in the shuffled selection");
        }
    }

    bool FindSightLine(Vector3[] anchors, out Vector3 near, out Vector3 far) {
        foreach (Vector3 anchor in anchors) {
            for (int i = 0; i < 24; i++) {
                Vector3 direction = Quaternion.Euler(0f, 15f * i, 0f) * Vector3.forward;
                if (!NavMesh.SamplePosition(anchor + 5f * direction, out var end, .75f, NavMesh.AllAreas)) continue;
                if (NavMesh.Raycast(anchor, end.position, out _, NavMesh.AllAreas)) continue;
                if (Physics.Linecast(anchor + Vector3.up * 1.45f, end.position + Vector3.up * 1.6f, 1)) continue;
                near = anchor;
                far = end.position;
                return true;
            }
        }
        near = far = Vector3.zero;
        return false;
    }

    void CheckWallOcclusion(MonsterBrain brain, Transform map, Vector3[] anchors) {
        foreach (Vector3 anchor in anchors) {
            Vector3 eye = anchor + Vector3.up * 1.45f;
            for (int i = 0; i < 24; i++) {
                Vector3 direction = Quaternion.Euler(0, i * 15, 0) * Vector3.forward;
                if (!Physics.Raycast(eye, direction, out var wall, brain.sightRange - 1f, brain.sightBlockers)
                    || Mathf.Abs(wall.normal.y) > .5f || !wall.collider.transform.IsChildOf(map)) continue;
                brain.transform.position = anchor;
                Check(!brain.ClearSight(wall.point + direction * .5f), "Imported sewer wall occludes sight");
                return;
            }
        }
        Check(false, "Sewer contains a collidable wall at eye height");
    }

    static Vector3 FarthestFloor(Vector3[] anchors, Vector3 from) {
        Vector3 farthest = anchors[0];
        foreach (Vector3 anchor in anchors)
            if ((anchor - from).sqrMagnitude > (farthest - from).sqrMagnitude) farthest = anchor;
        return farthest;
    }

    static bool HasAnimation(Animator animator, string state) {
        if (!animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer." + state)) return false;
        foreach (var playing in animator.GetCurrentAnimatorClipInfo(0)) {
            if (playing.weight > 0f && playing.clip != null && playing.clip.name == state) return true;
        }
        return false;
    }

    static bool HasVisibleSkin(Camera view, SkinnedMeshRenderer[] skins) {
        var planes = GeometryUtility.CalculateFrustumPlanes(view);
        foreach (var skin in skins) {
            if (!skin.enabled || !skin.gameObject.activeInHierarchy || skin.sharedMesh == null) continue;
            if ((view.cullingMask & (1 << skin.gameObject.layer)) == 0) continue;
            if (GeometryUtility.TestPlanesAABB(planes, skin.bounds)) return true;
        }
        return false;
    }

    static bool CameraIncludes(Camera camera, HidingSpot spot) {
        foreach (var renderer in spot.GetComponentsInChildren<MeshRenderer>()) {
            if (renderer.enabled && (camera.cullingMask & (1 << renderer.gameObject.layer)) != 0)
                return true;
        }
        return false;
    }

    void CaptureHiddenScreen(Camera camera) {
        var image = RenderGameCamera(camera);
        var pixels = image.GetPixels32();
        int width = image.width, height = image.height;
        bool sceneVisible = false, barsBlack = true;
        for (int y = 0; y < height; y += Mathf.Max(1, height / 100)) {
            for (int x = width / 8; x < width * 7 / 8; x += Mathf.Max(1, width / 64)) {
                Color32 pixel = pixels[y * width + x];
                int level = Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b));
                // Sample away from the centred exit/countdown text on the lower bar.
                if ((y < height * .14f || y > height * .86f) && (x < width / 4 || x > width * 3 / 4))
                    barsBlack &= level <= 4;
                if (y > height * .15f && y < height * .85f && level > 12) sceneVisible = true;
            }
        }
        int hintPixels = 0;
        for (int y = 0; y < height * .15f; y++) {
            for (int x = width / 4; x < width * 3 / 4; x++) {
                Color32 pixel = pixels[y * width + x];
                if (pixel.r > 150 && pixel.g > 150 && pixel.b > 150) hintPixels++;
            }
        }
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "..", "HidePreview.png"),
            image.EncodeToPNG());
        Destroy(image);
        Check(sceneVisible && barsBlack, "Hidden view renders black upper and lower bars around the sewer");
        Check(hintPixels > 100, "Exit instruction and countdown render on the lower bar");
    }

    IEnumerator CheckHiding(GameSession game) {
        var spots = Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None);
        Check(spots.Length >= 7, "Multiple TrashDummy hiding spots are available");
        var player = game.player;
        var camera = player.view;
        var controller = player.GetComponent<CharacterController>();
        var path = new NavMeshPath();
        Check(NavMesh.SamplePosition(player.transform.position, out var start, 1f, NavMesh.AllAreas),
            "Player starts on the walkway for hiding tests");
        foreach (var spot in spots) {
            foreach (var anchor in new[] { spot.EntryPosition, spot.HiddenPosition }) {
                ReachableFloor(anchor, start.position, path, spot.name);
                var center = anchor + controller.center;
                var half = Vector3.up * (controller.height * .5f - controller.radius);
                Check(!Physics.CheckCapsule(center - half, center + half, controller.radius - .04f,
                    1, QueryTriggerInteraction.Ignore), "Hiding anchor has room for the player");
            }
            Check(CameraIncludes(camera, spot), "TrashDummy is rendered before hiding");
        }

        var active = spots[0];
        var adjacent = spots[1];
        var pile = active.GetComponent<BoxCollider>();
        Check(pile && pile.enabled && !pile.isTrigger, "TrashDummy has a solid interaction collider");
        player.Teleport(active.EntryPosition);
        camera.transform.LookAt(pile.bounds.center);
        yield return null;
        Check(game.interaction.HideTarget == active, "Approaching the pile offers the hide interaction");
        if (!Application.isBatchMode) Capture(camera, "HidingPile.png");
        var entryFeet = player.transform.position;
        float eyeHeight = camera.transform.position.y - entryFeet.y;
        game.interaction.Interact();
        yield return null;
        Check(game.IsHidden && game.Playing && !game.ShowingJumpscare, "Interacting hides a living player");
        Check(Vector3.Distance(player.transform.position, active.HiddenPosition) < .08f
            && Mathf.Abs(camera.transform.position.y - active.HiddenPosition.y - eyeHeight) < .08f,
            "First-person viewpoint moves behind the selected pile");
        Check(!CameraIncludes(camera, active) && CameraIncludes(camera, adjacent)
            && pile.enabled, "Hidden camera omits only its own pile while the collider remains solid");
        var beforeLook = camera.transform.rotation;
        player.Look(new Vector2(31f, 18f));
        Check(Quaternion.Angle(camera.transform.rotation, beforeLook) > 30f
            && Vector3.Distance(player.transform.position, active.HiddenPosition) < .08f,
            "Hidden player can turn and look up without leaving cover");
        player.Look(new Vector2(-31f, -18f));
        if (!Application.isBatchMode) {
            yield return new WaitForEndOfFrame();
            CaptureHiddenScreen(camera);
        }

        var brain = game.monster;
        brain.transform.position = active.HiddenPosition;
        brain.gameObject.SetActive(true);
        yield return null;
        Check(Vector3.Distance(brain.transform.position, player.transform.position) < 1.2f
            && brain.ClearSight(camera.transform.position), "Monster is within clear capture range for immunity test");
        yield return new WaitForSeconds(.12f);
        Check(!brain.SeesPlayer() && brain.State == MonsterBrain.Mode.Wander
            && game.Playing && !game.ShowingJumpscare, "A hidden player cannot be seen or caught at contact range");
        brain.gameObject.SetActive(false);

        game.SetPause(true);
        float remaining = game.HideTimeRemaining;
        yield return new WaitForSecondsRealtime(.25f);
        Check(game.IsHidden && Mathf.Approximately(remaining, game.HideTimeRemaining),
            "Pausing freezes the hidden timer");
        game.SetPause(false);
        game.interaction.Interact();
        yield return null;
        Check(game.Playing && !game.IsHidden && Vector3.Distance(player.transform.position, entryFeet) < .08f
            && CameraIncludes(camera, active), "Leaving early restores position and renders the pile again");

        camera.transform.LookAt(pile.bounds.center);
        yield return null;
        Check(game.interaction.HideTarget == active, "The same pile can be used again");
        game.interaction.Interact();
        double enteredAt = Time.timeAsDouble;
        Check(game.IsHidden && Mathf.Abs(game.HideTimeRemaining - 8f) < .01f,
            "Re-entering starts a fresh eight-second timer");
        double lastAlive = enteredAt;
        while (game.IsHidden && Time.timeAsDouble - enteredAt < 9.0) {
            lastAlive = Time.timeAsDouble;
            yield return null;
        }
        double elapsed = Time.timeAsDouble - enteredAt;
        Check(elapsed >= 8.0 - .002 && lastAlive - enteredAt <= 8.0 + .002
            && game.Playing && !game.Won && !game.ShowingJumpscare && !game.IsHidden,
            "Eight active seconds in hiding returns the living player on the deadline frame");
        Check(CameraIncludes(camera, active), "Timeout restores the occupied pile's visibility");
    }

    IEnumerator PhotographPatrol(GameSession game) {
        var monster = game.monster;
        var agent = monster.GetComponent<NavMeshAgent>();
        var animator = monster.visualRoot.GetComponentInChildren<Animator>(true);
        game.player.Teleport(SewerLayout.MonsterSpawns[1]);
        monster.transform.position = SewerLayout.Start;
        monster.gameObject.SetActive(true);
        var camera = game.player.view;
        float limit = Time.time + 12f;
        while (Time.time < limit) {
            yield return new WaitForSeconds(.18f);
            if (monster.State != MonsterBrain.Mode.Wander || agent.velocity.sqrMagnitude < 2f
                || !HasAnimation(animator, "Walk")) continue;
            Vector3 subject = monster.transform.position + Vector3.up * 1.15f;
            for (int angle = 50; angle < 410; angle += 30) {
                Vector3 side = Quaternion.Euler(0f, angle, 0f) * monster.transform.forward;
                Vector3 position = subject + side * 2.8f + Vector3.up * .43f;
                if (Physics.CheckSphere(position, .15f, 1) || Physics.Linecast(position, subject, 1)
                    || Physics.Linecast(position, subject - Vector3.up * .8f, 1)) continue;
                var original = new Pose(camera.transform.position, camera.transform.rotation);
                camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(subject - position));
                Capture(camera, "ChangdaePatrol.png");
                camera.transform.SetPositionAndRotation(original.position, original.rotation);
                Debug.Log("Captured the moving monster in Wander playing Walk");
                yield break;
            }
        }
        Check(false, "Could not photograph a visible walking monster");
    }

    static bool HasSound(Component owner, string prefix, bool loop) {
        return System.Array.Exists(owner.GetComponents<AudioSource>(),
            s => s.clip && s.clip.name.StartsWith(prefix) && s.loop == loop);
    }

    IEnumerator Run() {
        var g = GameSession.Current;
        g.SetPause(false);
        g.player.enabled = false;
        Check(HasSound(g, "브금음", true) && !AudioListener.pause, "Exploration audio resets");
        Check(g.Collected == 0 && g.Playing && !g.ShowingJumpscare && !g.monster.gameObject.activeSelf,
            "Fresh session resets capture state and hides the monster");
        Check(g.player.Stamina == 1f && !g.player.StaminaBarVisible && !g.player.IsSprinting,
            "Fresh session resets stamina and hides bar");
        var items = Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None);
        CheckLitterModels(items);
        Check(!g.IsHidden, "Fresh session clears hiding");
        if (phase == 3) {
            if (!Application.isBatchMode && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-patrolPhoto") >= 0) {
                var patrol = PhotographPatrol(g);
                while (patrol.MoveNext()) yield return patrol.Current;
            }
            Debug.Log("FOREST_SMOKE_PASS");
            Application.Quit(0);
            yield break;
        }
        if (phase == 2) {
            var hiding = CheckHiding(g);
            while (hiding.MoveNext()) yield return hiding.Current;
            phase = 3;
            g.Restart();
            yield break;
        }

        var map = GameObject.Find("Sewer Map");
        Check(map != null && map.GetComponentInChildren<MeshFilter>() != null, "Imported sewer map loaded");
        Vector3 start = g.player.transform.position;
        Check(NavMesh.SamplePosition(start, out var origin, 1f, NavMesh.AllAreas), "Player starts on NavMesh");
        Check(Physics.Raycast(start + Vector3.up * .3f, Vector3.down, out var ground, .9f,
            1, QueryTriggerInteraction.Ignore), "Physical floor supports the player at spawn");
        var path = new NavMeshPath();
        var anchors = new Vector3[items.Length + 2];
        anchors[0] = origin.position;
        anchors[1] = ReachableFloor(g.exit, anchors[0], path, "Exit");
        var view = g.player.view.transform;
        Quaternion initialRotation = view.localRotation;
        float eyeHeight = view.position.y - start.y;
        bool capturedLitter = false;
        for (int i = 0; i < items.Length; i++) {
            anchors[i + 2] = ReachableFloor(items[i].transform.position, anchors[0], path, items[i].name);
            Check(TryGetPickupApproach(items[i], anchors[i+2], anchors[0], eyeHeight, path,
                out var standing, out var aim), items[i].name + " can be targeted from the walkway");
            g.player.Teleport(standing);
            view.LookAt(aim);
            yield return null;
            Check(g.interaction.Target == items[i], "Looking at " + items[i].name + " activates the pickup prompt");
            if (!capturedLitter && phase == 0 && !Application.isBatchMode
                && items[i].transform.GetChild(0).name == "Bag_Charcoal") {
                Capture(g.player.view, "TrashPreview.png");
                capturedLitter = true;
            }
        }
        g.player.Teleport(start);
        view.localRotation = initialRotation;

        if (phase == 1) {
            var brain = g.monster;
            var agent = brain.GetComponent<NavMeshAgent>();
            var animator = brain.visualRoot.GetComponentInChildren<Animator>(true);
            var skins = brain.visualRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Check(animator != null && animator.runtimeAnimatorController != null
                && animator.runtimeAnimatorController.name == "Changdae" && skins.Length > 0,
                "Runtime monster uses Changdae's skinned character and controller");
            CheckWallOcclusion(brain, map.transform, anchors);
            Check(FindSightLine(anchors, out var near, out var far), "Two positions share an open sewer sight line");
            Vector3 forward = Vector3.ProjectOnPlane(far - near, Vector3.up);
            // Set non-default player speeds for this test scene; restarting creates a fresh player.
            g.player.walkSpeed = 2.5f;
            g.player.runSpeed = 6.5f;
            float expectedMonsterSpeed = Mathf.Lerp(g.player.walkSpeed, g.player.runSpeed, .5f);
            agent.updateRotation = false;
            g.player.Teleport(far);
            brain.transform.SetPositionAndRotation(near, Quaternion.LookRotation(forward));
            brain.gameObject.SetActive(true);
            yield return new WaitForSeconds(.1f);
            Check(brain.SeesPlayer() && brain.State == MonsterBrain.Mode.Chase, "Visible player triggers chase");
            Check(HasSound(g, "추격브금", true), "Chase music loops");
            g.sounds.Tick(g, 13f);
            Check(!HasSound(brain, "그랜니", false), "Monster voice waits for its interval");
            g.sounds.Tick(g, 2f);
            Check(HasSound(brain, "그랜니", false), "Monster speaks after 15 seconds");
            Check(Mathf.Approximately(agent.speed, g.player.runSpeed), "Chase matches sprint speed");
            Check(HasAnimation(animator, "RunFast"), "Chasing monster plays the imported RunFast clip");

            brain.transform.rotation = Quaternion.LookRotation(-forward);
            yield return new WaitForSeconds(.1f);
            Check(brain.SeesPlayer() && brain.State == MonsterBrain.Mode.Chase, "Rear detection keeps chase active");
            g.player.Teleport(FarthestFloor(anchors, near));
            yield return new WaitForSeconds(.1f);
            Check(!brain.SeesPlayer() && brain.State == MonsterBrain.Mode.Wander, "Losing sight ends chase");
            Check(Mathf.Approximately(agent.speed, expectedMonsterSpeed), "Wandering keeps the same midpoint speed");
            Check(HasAnimation(animator, "Walk"), "Wandering monster plays the imported Walk clip");
            g.player.Teleport(far);
            agent.Warp(near);
            brain.transform.rotation = Quaternion.LookRotation(forward);
            yield return new WaitForSeconds(.1f);
            Check(brain.State == MonsterBrain.Mode.Chase, "Rediscovered player resumes chase");
            Check(Mathf.Approximately(agent.speed, g.player.runSpeed), "Reacquisition restores sprint speed");
            Check(HasAnimation(animator, "RunFast"), "Reacquiring the player switches back to RunFast");

            Vector3 distant = FarthestFloor(anchors, near);
            Check(Vector3.Distance(distant, near) > brain.sightRange + 1f, "Map has space to escape the monster");
            g.player.Teleport(distant);
            yield return new WaitForSeconds(.1f);
            Check(!brain.SeesPlayer() && brain.State == MonsterBrain.Mode.Wander, "Out-of-range player ends chase");
            float deadline = Time.time + 6f;
            while (!agent.hasPath && Time.time < deadline) yield return null;
            Check(agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathComplete,
                "Monster chooses a reachable sewer patrol destination");
            Vector3 previous = brain.transform.position;
            yield return new WaitForSeconds(1.2f);
            Check(Vector3.Distance(brain.transform.position, previous) > .3f, "Monster patrols the walkway");

            Vector3 destination = agent.destination;
            g.player.Teleport(FarthestFloor(anchors, destination));
            Check(agent.Warp(destination), "Patrol destination lies on NavMesh");
            agent.ResetPath();
            deadline = Time.time + 6f;
            while (!agent.hasPath && Time.time < deadline) yield return null;
            Check(brain.State == MonsterBrain.Mode.Wander && agent.hasPath
                && Vector3.Distance(destination, agent.destination) > 2f, "Monster selects a new patrol destination");
            agent.Warp(near);
            g.player.Teleport(near + forward.normalized * .65f);
            yield return new WaitForSecondsRealtime(.2f);
            Check(g.ShowingJumpscare && !g.Playing && !g.Won && brain.State == MonsterBrain.Mode.Capture,
                "Contact locks gameplay while the scare plays");
            Check(HasAnimation(animator, "Jumpscare"), "Contact starts the imported Jumpscare clip");
            Check(HasSound(g, "비명소리1", false), "Jumpscare uses scream 1");
            float initialProgress = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            g.Finish(true);
            Check(!g.Won && g.ShowingJumpscare, "Capture cannot be replaced by victory");
            // Observe actual animation time, so slower rendering cannot skip the intended shot.
            deadline = Time.realtimeSinceStartup + 5f;
            while (g.ShowingJumpscare && animator.GetCurrentAnimatorStateInfo(0).normalizedTime < .64f
                && Time.realtimeSinceStartup < deadline) yield return null;
            Check(g.ShowingJumpscare && HasAnimation(animator, "Jumpscare")
                && animator.GetCurrentAnimatorStateInfo(0).normalizedTime > initialProgress + .25f,
                "Jumpscare advances without restarting or switching to locomotion");
            Check(HasVisibleSkin(g.player.view, skins), "The player's camera frames Changdae during the scare");
            if (!Application.isBatchMode) Capture(g.player.view, "ChangdaeJumpscare.png");
            deadline = Time.realtimeSinceStartup + 4f;
            while (g.ShowingJumpscare && Time.realtimeSinceStartup < deadline) yield return null;
            Check(!g.ShowingJumpscare && !g.Playing && !g.Won, "Failure appears after the scare");
            yield return new WaitForSecondsRealtime(.2f);
            Check(!g.ShowingJumpscare && !g.Playing, "Monster contact cannot replay the scare after failure");
            phase = 2;
            g.Restart();
            yield break;
        }

        CheckStamina(g);
        if (!Application.isBatchMode) {
            yield return new WaitForSeconds(.25f);
            Capture(g.player.view, "SewerRetro480.png");
            var torch = g.player.view.GetComponent<Light>();
            torch.enabled = false;
            view.LookAt(SewerLayout.Litter[0] + Vector3.up * .56f);
            Capture(g.player.view, "PickupGlow.png");
            torch.enabled = true;
            view.localRotation = initialRotation;
        }
        g.player.Teleport(anchors[1]);
        yield return null;
        Check(g.Playing, "Exit remains locked before collection");
        var small = System.Array.Find(items, item => item.transform.GetChild(0).name == "Can_Red");
        var can = small.GetComponent<BoxCollider>();
        float glowRange = small.GetComponentInChildren<Light>().range;
        Check(TryGetPickupApproach(small, small.transform.position, anchors[0], eyeHeight, path,
            out var approach, out _), "Can has a reachable glow");
        g.player.Teleport(approach);
        var sideways = Vector3.Cross(Vector3.up, small.transform.position - approach).normalized;
        view.LookAt(small.transform.position + sideways * glowRange * 1.1f);
        yield return null;
        Check(g.interaction.Target != small, "Aiming beyond the glow misses the can");
        view.LookAt(small.transform.position + sideways * glowRange * .85f);
        yield return null;
        Check(!can.Raycast(new Ray(view.position, view.forward), out _, Pickup.Reach)
            && g.interaction.Target == small, "Aiming at the glow selects a missed can");
        var barrier = new GameObject("Pickup visibility test").AddComponent<BoxCollider>();
        barrier.transform.position = Vector3.Lerp(view.position, can.bounds.center, .6f);
        barrier.size = Vector3.one * .25f;
        Physics.SyncTransforms();
        g.interaction.Interact();
        Check(!small.Collected && g.interaction.Target != small, "Cover blocks collection through the glow");
        Check(!HasSound(g, "쓰레기 줍는소리", false), "Blocked pickup stays silent");
        barrier.gameObject.SetActive(false);
        Destroy(barrier.gameObject);
        g.interaction.Interact();
        Check(small.Collected && g.Collected == 1, "Interacting at the edge of the glow collects the can");
        Check(HasSound(g, "쓰레기 줍는소리", false), "Collection selects the non-looping pickup sound");
        small.Collect();
        g.player.Teleport(start);
        view.localRotation = initialRotation;
        Check(g.Collected == 1, "Duplicate collection ignored");
        Check(!g.monster.gameObject.activeSelf, "Spawn is delayed");
        yield return new WaitForSeconds(11);
        var spawnedAgent = g.monster.GetComponent<NavMeshAgent>();
        Check(g.monster.gameObject.activeSelf && spawnedAgent.isOnNavMesh,
            "Monster spawns on the sewer NavMesh");
        Check(Mathf.Approximately(spawnedAgent.speed, Mathf.Lerp(g.player.walkSpeed, g.player.runSpeed, .5f)),
            "Naturally spawned monster uses the configured player's midpoint speed");
        ReachableFloor(g.monster.transform.position, anchors[0], path, "Monster spawn");
        g.monster.gameObject.SetActive(false);
        foreach (var item in items) item.Collect();
        Check(g.Collected == GameSession.Total, "All pickups counted");
        g.player.Teleport(anchors[1]);
        yield return null;
        yield return null;
        Check(g.Won && !g.Playing, "Collected trash plus exit triggers victory");
        Check(HasSound(g, "클리어-브금", false), "Victory music plays once");
        g.Finish(false);
        Check(g.Won, "Terminal state cannot change");
        phase = 1;
        g.Restart();
    }
}
}
