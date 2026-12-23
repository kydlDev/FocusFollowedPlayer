// ArrowMesh.cs - The two shapes of the arrow, along +Z and centred: solid, and only its edges as thin ...

using System.Collections.Generic;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Core;
using KydlCore.Common;
using UnityEngine;

namespace FocusFollowedPlayer.Arrow;

/// <summary>
///     The two shapes of the arrow, along +Z and centred: solid, and only its edges as thin square beams
///     (ArrowSeeThrough).
/// </summary>
internal static class ArrowMesh
{
    private const float Length = 2f; // metres
    private const float Width = 2f;
    private const float Height = 0.5f;
    private const float ShaftWidth = 0.7f;
    private const float Half = 0.5f;
    private const float NearlyUpright = 0.9f;
    private const int LastCorner = 3;

    // thickness of an edge beam in metres, before the Size setting; smaller = thinner borders
    private const float EdgeThickness = 0.03f;

    // the outline seen from above, tip first
    private static readonly Vector2[] Outline =
    {
        new(0f, Length * Half), // tip
        new(Width * Half, 0f), // head right
        new(ShaftWidth * Half, 0f), // shaft right top
        new(ShaftWidth * Half, -Length * Half), // shaft right end
        new(-ShaftWidth * Half, -Length * Half), // shaft left end
        new(-ShaftWidth * Half, 0f), // shaft left top
        new(-Width * Half, 0f) // head left
    };

    // the outline's triangles: the head, then the two of the shaft
    private static readonly int[] Face = { 0, 1, 6, 5, 2, 3, 5, 3, 4 };

    /// <summary>The solid arrow.</summary>
    internal static Mesh Solid()
    {
        const float top = Height * Half;
        var corners = new List<Vector3>();
        foreach (float y in new[] { top, -top })
        {
            foreach (int index in Face)
            {
                corners.Add(Corner(index, y));
            }
        }

        for (int i = 0; i < Outline.Length; i++)
        {
            int next = (i + 1) % Outline.Length;
            AddQuad(corners, Corner(i, top), Corner(next, top), Corner(next, -top), Corner(i, -top));
        }

        ModLog.Verbose($"ArrowMesh.Solid: returns {corners.Count} corners");
        return Build(corners, "ArrowMesh");
    }

    /// <summary>Only the edges: top ring, bottom ring and the upright ones.</summary>
    internal static Mesh Edges()
    {
        const float top = Height * Half;
        var corners = new List<Vector3>();
        for (int i = 0; i < Outline.Length; i++)
        {
            int next = (i + 1) % Outline.Length;
            AddBeam(corners, Corner(i, top), Corner(next, top));
            AddBeam(corners, Corner(i, -top), Corner(next, -top));
            AddBeam(corners, Corner(i, top), Corner(i, -top));
        }

        ModLog.Verbose($"ArrowMesh.Edges: returns {corners.Count} corners");
        return Build(corners, "ArrowEdgeMesh");
    }

    private static Vector3 Corner(int index, float y)
    {
        var corner = new Vector3(Outline[index].x, y, Outline[index].y);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ArrowMesh.Corner", RuleLog.StatusSeconds, $"ArrowMesh.Corner: returns {corner}");
        }

        return corner;
    }

    private static void AddQuad(List<Vector3> corners, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        corners.AddRange(new[] { a, b, c, a, c, d });
        if (RuleLog.IsOn())
        {
            ModLog.Every("ArrowMesh.AddQuad", RuleLog.StatusSeconds,
                $"ArrowMesh.AddQuad: {a} to {c}, {corners.Count} corners");
        }
    }

    /// One closed square beam, half a thickness longer at both ends so the corners meet without gaps.
    private static void AddBeam(List<Vector3> corners, Vector3 from, Vector3 to)
    {
        const float half = EdgeThickness * Half;
        Vector3 along = (to - from).normalized * half;
        Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) > NearlyUpright * half ? Vector3.right : Vector3.up)
            .normalized * half;
        Vector3 up = Vector3.Cross(along, side).normalized * half;
        Vector3[] ring = { side + up, up - side, -side - up, side - up };
        Vector3 start = from - along;
        Vector3 end = to + along;
        for (int i = 0; i < ring.Length; i++)
        {
            Vector3 next = ring[(i + 1) % ring.Length];
            AddQuad(corners, start + ring[i], start + next, end + next, end + ring[i]);
        }

        AddQuad(corners, start + ring[0], start + ring[LastCorner], start + ring[LastCorner - 1], start + ring[1]);
        AddQuad(corners, end + ring[0], end + ring[1], end + ring[LastCorner - 1], end + ring[LastCorner]);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ArrowMesh.AddBeam", RuleLog.StatusSeconds, $"ArrowMesh.AddBeam: {from} to {to}");
        }
    }

    private static Mesh Build(List<Vector3> corners, string name)
    {
        var mesh = new Mesh { name = Plugin.ObjPrefix + name };
        var triangles = new int[corners.Count];
        for (int i = 0; i < triangles.Length; i++)
        {
            triangles[i] = i;
        }

        mesh.SetVertices(corners);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        ModLog.Verbose($"ArrowMesh.Build: returns {name}, {corners.Count} corners");
        return mesh;
    }
}
