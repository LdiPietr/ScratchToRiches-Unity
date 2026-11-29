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
    private static readonly Color32[] BranchColors =
    {
        new Color32(75, 160, 245, 150),
        new Color32(232, 181, 81, 150),
        new Color32(93, 213, 132, 150),
        new Color32(235, 114, 177, 150),
        new Color32(152, 129, 248, 150)
    };

    [SerializeField] private int column = -1;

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

    private static int BranchIndex(string id)
    {
        if (string.IsNullOrEmpty(id)) return 0;
        switch (id[0])
        {
            case 'G': return 0;
            case 'C': return 1;
            case 'E': return 2;
            case 'F': return 3;
            case 'A': return 4;
            default: return 0;
        }
    }

    private static Vector2 Position(int branch, int index)
    {
        int lanes = branch == 4 ? 2 : 4;
        int ring = index / lanes + 1;
        float angle = -90f + 72f * branch +
            (index % lanes - (lanes - 1) * .5f) * 16f;
        float radius = 230f + ring * 220f;
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
    }

    private string selectedId;

    public void SetSelection(string id)
    {
        if (selectedId == id) return;
        selectedId = id;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (column < 0 || column >= 4) return;
        // One visual grammar: source bottom port, orthogonal side rail,
        // destination top port and downward arrow. Only the selected skill's
        // incoming dependencies are shown, avoiding overlapping graph paths.
        var entry = ScratchSkillCatalogV2.Find(selectedId);
        if (entry == null || !entry.demoEligible || BranchIndex(entry.id) != column) return;
        int railIndex = 0;
        foreach (string raw in (entry.prerequisites ?? "").Split(';'))
        {
            if (string.IsNullOrEmpty(raw)) continue;
            var parent = ScratchSkillCatalogV2.Find(raw.Split(':')[0]);
            if (parent == null || !parent.demoEligible || BranchIndex(parent.id) != column) continue;
            float lane = railIndex++ % 2 == 0 ? 113f : -119f;
            Vector2 start = PositionOf(parent.id) + Vector2.down * 53f;
            Vector2 end = PositionOf(entry.id) + Vector2.up * 53f;
            // Offset the two destination ports to avoid merging two inputs.
            if (railIndex > 1) end.x -= 18f;
            else end.x += 18f;
            var a = new Vector2(lane, start.y - 6f);
            var b = new Vector2(lane, end.y + 8f);
            var tint = BranchColors[column];
            tint.a = 255;
            DrawConnector(vh, start, new Vector2(start.x, a.y), tint);
            DrawConnector(vh, new Vector2(start.x, a.y), a, tint);
            DrawConnector(vh, a, b, tint);
            DrawConnector(vh, b, new Vector2(end.x, b.y), tint);
            DrawConnector(vh, new Vector2(end.x, b.y), end, tint);
            DrawLine(vh, end + new Vector2(-4f, 5f), end, 2f, tint);
            DrawLine(vh, end + new Vector2(4f, 5f), end, 2f, tint);
        }
    }

    private static void DrawConnector(VertexHelper vh, Vector2 from, Vector2 to, Color32 tint)
    {
        DrawLine(vh, from, to, 4f, new Color32(12, 24, 20, 220));
        DrawLine(vh, from, to, 2f, tint);
    }

    private static void DrawRing(VertexHelper vh, Vector2 center,
        float radius, float width, Color32 tint, int segments)
    {
        for (int i = 0; i < segments; i++)
        {
            float a = Mathf.PI * 2f * i / segments;
            float b = Mathf.PI * 2f * (i + 1) / segments;
            Vector2 start = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            Vector2 end = center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius;
            DrawLine(vh, start, end, width, tint);
        }
    }

    private static void DrawLine(VertexHelper vh, Vector2 from, Vector2 to,
        float width, Color32 tint)
    {
        Vector2 delta = to - from;
        if (delta.sqrMagnitude < 1f) return;
        Vector2 normal = new Vector2(-delta.y, delta.x).normalized * width * .5f;
        int start = vh.currentVertCount;
        AddVert(vh, from - normal, tint);
        AddVert(vh, from + normal, tint);
        AddVert(vh, to + normal, tint);
        AddVert(vh, to - normal, tint);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }

    private static void AddVert(VertexHelper vh, Vector2 pos, Color32 tint)
    {
        UIVertex v = UIVertex.simpleVert;
        v.position = pos;
        v.color = tint;
        vh.AddVert(v);
    }
}
