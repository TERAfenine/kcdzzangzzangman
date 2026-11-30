using UnityEngine;
using UnityEngine.InputSystem;
namespace ForestCleanup {
public class Pickup : MonoBehaviour {
    public bool Collected { get; private set; }
    public void Collect() {
        var game = GameSession.Current;
        if (Collected || !game.Playing || game.Paused || game.IsHidden) return;
        Collected = true; gameObject.SetActive(false); GameSession.Current.RecordPickup();
    }
}
public class Interaction : MonoBehaviour {
    public Camera view;
    public Pickup Target { get; private set; }
    public HidingSpot HideTarget { get; private set; }
    void Update() {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) Interact();
        else FindTargets();
    }

    void FindTargets() {
        Target = null;
        HideTarget = null;
        var game = GameSession.Current;
        if (!game.Playing || game.Paused || game.IsHidden) return;
        Vector3 eye = view.transform.position;
        if (Physics.Raycast(eye, view.transform.forward, out var hit, 2f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            Target = hit.collider.GetComponentInParent<Pickup>();
        if (Target != null) return;
        float nearest = float.PositiveInfinity;
        foreach (var spot in game.hidingSpots) {
            if (spot.InReach(eye, out float distanceSquared) && distanceSquared < nearest) {
                HideTarget = spot;
                nearest = distanceSquared;
            }
        }
    }

    public void Interact() {
        FindTargets();
        var game = GameSession.Current;
        if (!game.Playing || game.Paused) return;
        if (game.IsHidden) game.LeaveHiding();
        else if (Target != null) Target.Collect();
        else if (HideTarget != null) {
            game.EnterHiding(HideTarget);
            HideTarget = null;
        }
    }
}
}
