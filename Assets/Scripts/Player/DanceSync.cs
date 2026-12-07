using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ortak dans (yalnızca görüntü, düz hesap): birbirine <c>radius</c> kadar yakın dans edenler zincirleme bir grup olur. İki ve daha
/// kalabalık grupta herkes grubun ilk başlayanının ritmini kullanır (aynı anda zıplarlar) ve yerde disko ışıkları yanar.
/// </summary>
public static class DanceSync
{
    /// <summary>
    /// <paramref name="positions"/> ve <paramref name="starts"/> (dansa başlama anları) aynı sıradadır. Sonuçta her dansçı için
    /// <paramref name="groupOf"/> grup numarası (yalnız dans edende -1) ve <paramref name="beatOrigin"/> ritmin başlangıcı yazılır.
    /// </summary>
    public static void Solve(IReadOnlyList<Vector2> positions, IReadOnlyList<float> starts, float radius,
                             List<int> groupOf, List<float> beatOrigin)
    {
        groupOf.Clear();
        beatOrigin.Clear();
        int n = positions.Count;
        var parent = new int[n];
        for (int i = 0; i < n; i++) parent[i] = i;

        float r2 = radius * radius;
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
                if ((positions[i] - positions[j]).sqrMagnitude <= r2) Union(parent, i, j);

        var size = new Dictionary<int, int>();
        var earliest = new Dictionary<int, float>();
        for (int i = 0; i < n; i++)
        {
            int root = Find(parent, i);
            size[root] = size.TryGetValue(root, out int s) ? s + 1 : 1;
            earliest[root] = earliest.TryGetValue(root, out float e) ? Mathf.Min(e, starts[i]) : starts[i];
        }

        for (int i = 0; i < n; i++)
        {
            int root = Find(parent, i);
            bool together = size[root] >= 2;
            groupOf.Add(together ? root : -1);
            beatOrigin.Add(together ? earliest[root] : starts[i]);
        }
    }

    static int Find(int[] parent, int i)
    {
        while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; }
        return i;
    }

    static void Union(int[] parent, int a, int b)
    {
        int ra = Find(parent, a), rb = Find(parent, b);
        if (ra != rb) parent[rb] = ra;
    }
}
