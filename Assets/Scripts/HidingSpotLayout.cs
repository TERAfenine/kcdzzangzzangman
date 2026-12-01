using System;
using UnityEngine;
using UnityEngine.AI;

namespace ForestCleanup {
internal static class HidingSpotLayout {
    // Yaw points toward the hidden side. Both approaches are on the same dry walkway.
    static readonly (Vector3 center, float yaw)[] Piles = {
        (new Vector3(2.25f, 0, -4f), 0f),
        (new Vector3(-18.5f, 0, 8f), 0f),
        (new Vector3(-7f, 0, -20f), 90f),
        (new Vector3(13.75f, 0, 4f), 0f),
        (new Vector3(-20f, 0, 15f), 0f),
        (new Vector3(-3.75f, 0, -10f), 0f),
        (new Vector3(2f, 0, -19f), 90f)
    };

    internal static HidingSpot[] Create(Transform parent) {
        var source = Resources.Load<GameObject>("Hiding/TrashDummy");
        if (!source) throw new InvalidOperationException("Missing hiding pile model Hiding/TrashDummy.");

        var spots = new HidingSpot[Piles.Length];
        for (int i = 0; i < spots.Length; i++) {
            var (center, yaw) = Piles[i];
            var pile = new GameObject("Hiding pile " + (i + 1));
            var root = pile.transform;
            root.SetParent(parent, true);
            root.position = center;
            var visual = UnityEngine.Object.Instantiate(source, root, false);
            visual.name = source.name;
            visual.transform.localScale = Vector3.Scale(visual.transform.localScale, new Vector3(.42f, .84f, .42f));
            var meshes = visual.GetComponentsInChildren<MeshRenderer>();
            if (meshes.Length == 0) throw new InvalidOperationException("Hiding pile has no visible geometry.");
            var bounds = meshes[0].bounds;
            for (int j = 1; j < meshes.Length; j++) bounds.Encapsulate(meshes[j].bounds);
            visual.transform.position += center - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            // The mesh bounds include small scraps around the main heap.
            var cover = pile.AddComponent<BoxCollider>();
            cover.size = Vector3.Scale(bounds.size, new Vector3(.88f, .96f, .84f));
            cover.center = Vector3.up * (cover.size.y * .5f);
            var obstacle = pile.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = cover.center;
            obstacle.size = cover.size;
            obstacle.carving = true;

            root.rotation = Quaternion.Euler(0, yaw, 0);
            float halfDepth = bounds.extents.z;
            Vector3 feet = center + Vector3.up * .08f;
            var spot = pile.AddComponent<HidingSpot>();
            spot.Configure(feet + root.forward * (halfDepth + .64f),
                feet - root.forward * (halfDepth + .86f));
            spots[i] = spot;
        }
        return spots;
    }
}
}
