using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One scene-authored decorative Graphic behind all ninety square icons.
/// The radial layout is deterministic and shared by the map controller.
/// It never creates UI at runtime and never catches pointer events.
/// </summary>
[DisallowMultipleComponent]
public sealed class ScratchRadialLinks : MaskableGraphic
{
    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    /// <summary>Positions each branch in a 72-degree wedge around one nucleus.</summary>
    public static Vector2 PositionOf(string stableId)
    {
        switch (stableId)
        {
            case "G01": return new Vector2(-3, 448);
            case "G02": return new Vector2(-3, 322);
            case "G03": return new Vector2(-3, 196);
            case "G04": return new Vector2(-3, 70);
            case "G05": return new Vector2(-3, -56);
            case "G06": return new Vector2(-3, -182);
            case "G07": return new Vector2(-3, -308);
            case "G08": return new Vector2(-3, -434);
            case "C01": return new Vector2(-3, 385);
            case "C03": return new Vector2(-3, 259);
            case "C02": return new Vector2(-3, 7);
            case "C04": return new Vector2(-3, -119);
            case "C05": return new Vector2(-3, -245);
            case "C06": return new Vector2(-3, -371);
            case "C11": return new Vector2(-3, 133);
            case "E01": return new Vector2(-3, 322);
            case "E02": return new Vector2(-3, 196);
            case "E03": return new Vector2(-3, -56);
            case "E04": return new Vector2(-3, -308);
            case "E05": return new Vector2(-3, 70);
            case "E06": return new Vector2(-3, -182);
            case "F01": return new Vector2(-3, 204);
            case "F02": return new Vector2(-3, 78);
            case "F03": return new Vector2(-3, -48);
            case "F04": return new Vector2(-3, -174);
            default: return Vector2.zero;
        }
    }

    // Dependency visualization is handled by exact source highlights in the
    // authored cards. No arrow implies a dependency between neighboring rows.
    protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();
}
