using UnityEngine;

namespace ForestCleanup {
internal static class SewerLayout {
    // Metres in the imported model. All markers are on the dry walkways.
    internal static readonly Vector3 Start = new Vector3(8.07f, 0, -10.40f);
    internal const float Facing = -11;
    internal static readonly Vector3 Exit = new Vector3(31, 0, 3.81f);
    internal const float ExitSignYaw = 90;

    internal static readonly Vector3[] Litter = {
        new Vector3(9, 0, -8), new Vector3(2, 0, -22),
        new Vector3(1, 0, 15), new Vector3(9, 0, 20),
        new Vector3(-25, 0, 21), new Vector3(-27, 0, -18),
        new Vector3(-13, 0, -24), new Vector3(-16, 0, 13),
        new Vector3(25, 0, -15), new Vector3(30, 0, 12)
    };

    internal static readonly Vector3[] MonsterSpawns = {
        new Vector3(30, 0, 15), new Vector3(-27, 0, -23),
        new Vector3(-26, 0, 21), new Vector3(9, 0, -24)
    };
}
}
