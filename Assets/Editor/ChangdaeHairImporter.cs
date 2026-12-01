using UnityEditor;
using UnityEngine;

public class ChangdaeHairImporter : AssetPostprocessor {
    void OnPostprocessModel(GameObject model) {
        if (assetPath != "Assets/Model/Assets/Changdae/Changdae.fbx") return;
        foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>()) {
            if (skin.name != "Hair") continue;
            // Keep the authored curves and skinning. Give their cross sections enough
            // width to cover a pixel at the game's patrol distance and 480p resolution.
            var mesh = skin.sharedMesh;
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var toLocal = skin.transform.worldToLocalMatrix;
            var toWorldNormal = toLocal.transpose;
            for (int i = 0; i < vertices.Length; i++) {
                var normal = toWorldNormal.MultiplyVector(normals[i]).normalized;
                vertices[i] += toLocal.MultiplyVector(normal * .0055f);
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
        }
    }
}
