using UnityEngine;

namespace ForestCleanup {
[RequireComponent(typeof(BoxCollider))]
public class HidingSpot : MonoBehaviour {
    public Vector3 HiddenPosition { get; private set; }
    public Vector3 EntryPosition { get; private set; }

    int occupiedLayer;
    BoxCollider cover;
    Renderer[] visuals;
    int[] originalLayers;
    int originalCameraMask;

    internal void Configure(Vector3 hiddenPosition, Vector3 entryPosition) {
        HiddenPosition = hiddenPosition;
        EntryPosition = entryPosition;
        occupiedLayer = LayerMask.NameToLayer("OccupiedHidingPile");
        cover = GetComponent<BoxCollider>();
        visuals = GetComponentsInChildren<Renderer>();
        originalLayers = new int[visuals.Length];
        for (int i = 0; i < visuals.Length; i++)
            originalLayers[i] = visuals[i].gameObject.layer;
    }

    internal bool InReach(Vector3 eye, out float distanceSquared) {
        Vector3 surface = cover.ClosestPoint(eye);
        distanceSquared = (surface - eye).sqrMagnitude;
        if (distanceSquared > 4f) return false;
        return !Physics.Linecast(eye, surface, out var hit, ~(1 << 2), QueryTriggerInteraction.Ignore)
            || hit.collider == cover;
    }

    internal void SetOccupied(Camera view, bool occupied) {
        for (int i = 0; i < visuals.Length; i++)
            visuals[i].gameObject.layer = occupied ? occupiedLayer : originalLayers[i];
        if (occupied) {
            originalCameraMask = view.cullingMask;
            view.cullingMask &= ~(1 << occupiedLayer);
        } else {
            view.cullingMask = originalCameraMask;
        }
    }
}
}
