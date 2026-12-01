using UnityEngine;

namespace ForestCleanup {
internal static class SewerLayout {
    // Metres in the imported model. All markers are on the dry walkways.
    internal static readonly Vector3 Start = new Vector3(0.25f, 0, -12.75f);
    internal const float Facing = -11;
    internal static readonly Vector3 Exit = new Vector3(19.5f, 0, 3.75f);
    internal const float ExitSignYaw = 90;

    internal static readonly Vector3[] Litter = {
        new Vector3(2.25f, 0, -9f), new Vector3(-4f, 0, -21f),
        new Vector3(-3f, 0, 16f), new Vector3(2f, 0, 21f),
        new Vector3(-18.5f, 0, 20f), new Vector3(-19f, 0, -17f),
        new Vector3(-12.25f, 0, -24f), new Vector3(-18.5f, 0, 13f),
        new Vector3(13.75f, 0, -15f), new Vector3(19f, 0, 12f)
    };

    internal static readonly Vector3[] MonsterSpawns = {
        new Vector3(18f, 0, 14.75f), new Vector3(-19f, 0, -23f),
        new Vector3(-18.5f, 0, 22f), new Vector3(2.25f, 0, -24f)
    };
}
}
