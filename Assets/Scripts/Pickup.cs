using UnityEngine;
using UnityEngine.InputSystem;
namespace ForestCleanup {
public class Pickup : MonoBehaviour {
    internal const float Reach = 2f;
    BoxCollider shape;
    float glowRadiusSquared;
    public bool Collected { get; private set; }

    internal void Configure(BoxCollider box, Light light) {
        shape = box;
        float height = light.transform.position.y - transform.position.y;
        glowRadiusSquared = light.range * light.range - height * height;
    }

    internal bool AimedAtGlow(Ray aim, out float distanceSquared) {
        distanceSquared = float.PositiveInfinity;
        if (!isActiveAndEnabled || aim.direction.y >= 0f) return false;
        Vector3 center = transform.position;
        // The far edge of the light can be beyond reach while the item itself is close.
        float depth = (center.y - aim.origin.y) / aim.direction.y;
        distanceSquared = (aim.GetPoint(depth) - center).sqrMagnitude;
        if (depth <= 0f || distanceSquared > glowRadiusSquared ||
            (shape.ClosestPoint(aim.origin) - aim.origin).sqrMagnitude > Reach * Reach) return false;
        return Physics.Linecast(aim.origin, shape.bounds.center, out var hit, ~(1 << 2),
            QueryTriggerInteraction.Ignore) && hit.collider == shape;
    }

    public void Collect() {
        var game = GameSession.Current;
        if (Collected || !game.Playing || game.Paused || game.IsHidden) return;
        Collected = true; gameObject.SetActive(false); GameSession.Current.RecordPickup();
    }
}
public class Interaction : MonoBehaviour {
    public Camera view;
    internal Pickup[] pickups;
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
        var aim = new Ray(eye, view.transform.forward);
        if (Physics.Raycast(aim, out var hit, Pickup.Reach, ~(1 << 2), QueryTriggerInteraction.Ignore))
            Target = hit.collider.GetComponentInParent<Pickup>();
        if (Target != null) return;
        float bestAim = float.PositiveInfinity;
        foreach (var pickup in pickups) {
            if (pickup.AimedAtGlow(aim, out float offset) && offset < bestAim) {
                Target = pickup;
                bestAim = offset;
            }
        }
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
