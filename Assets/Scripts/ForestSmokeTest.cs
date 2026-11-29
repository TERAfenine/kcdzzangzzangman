using System.Collections;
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
    void Capture(Camera view) {
        var target=new RenderTexture(1280,720,24);var previous=RenderTexture.active;
        view.targetTexture=target;view.Render();RenderTexture.active=target;
        var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../SewerPreview.png"),pixels.EncodeToPNG());
        view.targetTexture=null;RenderTexture.active=previous;target.Release();Destroy(target);Destroy(pixels);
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
        player.TickStamina(false, true, player.staminaRecoveryDelay / 2);
        Check(Mathf.Abs(player.Stamina - .5f) < .001f && !player.IsSprinting, "Walking waits before recovery");
        player.TickStamina(false, true, player.staminaRecoveryDelay / 2 + player.staminaRecoveryDuration / 4);
        Check(Mathf.Abs(player.Stamina - .75f) < .001f && player.StaminaBarVisible, "Walking restores stamina after delay");
        player.TickStamina(true, true, player.sprintDuration);
        Check(player.Stamina == 0 && !player.IsSprinting, "Exhaustion stops sprinting");
        player.TickStamina(true, true, player.staminaRecoveryDelay + player.staminaRecoveryDuration / 2);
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
    bool CanAimAtPickup(Pickup item, Vector3 itemFloor, Vector3 start, float eyeHeight, NavMeshPath path) {
        var hitbox = item.GetComponentInChildren<Collider>();
        if (hitbox == null) return false;
        for (int i = 0; i < 12; i++) {
            Vector3 offset = Quaternion.Euler(0f, 30f * i, 0f) * Vector3.forward * .8f;
            if (!NavMesh.SamplePosition(itemFloor + offset, out var approach, .65f, NavMesh.AllAreas)) continue;
            if (!NavMesh.CalculatePath(start, approach.position, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete) continue;
            Vector3 eye = approach.position + Vector3.up * eyeHeight;
            Vector3 target = hitbox.bounds.center;
            if (Physics.Raycast(eye, target - eye, out var hit, 2f, ~(1 << 2), QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<Pickup>() == item) return true;
        }
        return false;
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

    IEnumerator Run() {
        var g = GameSession.Current;
        g.SetPause(false);
        g.player.enabled = false;
        Check(g.Collected == 0 && g.Playing && !g.monster.gameObject.activeSelf, "Fresh session reset");
        Check(g.player.Stamina == 1f && !g.player.StaminaBarVisible && !g.player.IsSprinting,
            "Fresh session resets stamina and hides bar");
        if (phase == 2) {
            Debug.Log("FOREST_SMOKE_PASS");
            Application.Quit(0);
            yield break;
        }

        var map = GameObject.Find("Sewer Map");
        Check(map != null && map.GetComponentInChildren<MeshFilter>() != null, "Imported sewer map loaded");
        Vector3 start = g.player.transform.position;
        Check(NavMesh.SamplePosition(start, out var origin, 1f, NavMesh.AllAreas), "Player starts on NavMesh");
        Check(Physics.Raycast(start + Vector3.up * .3f, Vector3.down, out var ground, .9f,
            1, QueryTriggerInteraction.Ignore), "Physical floor supports the player at spawn");
        var items = Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None);
        Check(items.Length == GameSession.Total, "Fresh sewer contains all ten pickups");
        var path = new NavMeshPath();
        var anchors = new Vector3[items.Length + 2];
        anchors[0] = origin.position;
        anchors[1] = ReachableFloor(g.exit, anchors[0], path, "Exit");
        for (int i = 0; i < items.Length; i++) {
            anchors[i + 2] = ReachableFloor(items[i].transform.position, anchors[0], path, items[i].name);
            if (phase == 0) Check(CanAimAtPickup(items[i], anchors[i+2], anchors[0],
                g.player.view.transform.position.y - start.y, path), items[i].name + " can be targeted from the walkway");
        }

        if (phase == 1) {
            var brain = g.monster;
            var agent = brain.GetComponent<NavMeshAgent>();
            CheckWallOcclusion(brain, map.transform, anchors);
            Check(FindSightLine(anchors, out var near, out var far), "Two positions share an open sewer sight line");
            Vector3 forward = Vector3.ProjectOnPlane(far - near, Vector3.up);
            agent.updateRotation = false;
            g.player.Teleport(far);
            brain.transform.SetPositionAndRotation(near, Quaternion.LookRotation(forward));
            brain.gameObject.SetActive(true);
            yield return new WaitForSeconds(.1f);
            Check(brain.SeesPlayer() && brain.State == MonsterBrain.Mode.Chase, "Visible player triggers chase");

            brain.transform.rotation = Quaternion.LookRotation(-forward);
            yield return new WaitForSeconds(.1f);
            Check(!brain.SeesPlayer() && brain.State == MonsterBrain.Mode.Wander, "Losing sight ends chase");
            agent.Warp(near);
            brain.transform.rotation = Quaternion.LookRotation(forward);
            yield return new WaitForSeconds(.1f);
            Check(brain.State == MonsterBrain.Mode.Chase, "Rediscovered player resumes chase");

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
            yield return new WaitForSeconds(.2f);
            Check(!g.Playing && !g.Won, "Contact triggers failure");
            phase = 2;
            g.Restart();
            yield break;
        }

        CheckStamina(g);
        if (!Application.isBatchMode) {
            yield return new WaitForSeconds(.25f);
            Capture(g.player.view);
        }
        g.player.Teleport(anchors[1]);
        yield return null;
        Check(g.Playing, "Exit remains locked before collection");
        g.player.Teleport(start);
        items[0].Collect();
        items[0].Collect();
        Check(g.Collected == 1, "Duplicate collection ignored");
        Check(!g.monster.gameObject.activeSelf, "Spawn is delayed");
        yield return new WaitForSeconds(11);
        Check(g.monster.gameObject.activeSelf && g.monster.GetComponent<NavMeshAgent>().isOnNavMesh,
            "Monster spawns on the sewer NavMesh");
        ReachableFloor(g.monster.transform.position, anchors[0], path, "Monster spawn");
        g.monster.gameObject.SetActive(false);
        for (int i = 1; i < items.Length; i++) items[i].Collect();
        Check(g.Collected == GameSession.Total, "All pickups counted");
        g.player.Teleport(anchors[1]);
        yield return null;
        yield return null;
        Check(g.Won && !g.Playing, "Collected trash plus exit triggers victory");
        g.Finish(false);
        Check(g.Won, "Terminal state cannot change");
        phase = 1;
        g.Restart();
    }
}
}
