namespace Qubriq.Application.Disruptions;

public record GraphNode(Guid Id, string Code, string Name, bool IsOperational);
public record GraphEdge(Guid Id, Guid FromHubId, Guid ToHubId, double DistanceKm, double EstimatedMinutes, bool IsBlocked);
public record ShortestPathResult(bool Found, IReadOnlyList<string> HubPath, double TotalDistanceKm, double TotalMinutes);

public static class NetworkGraphAnalyzer
{
    public static ShortestPathResult FindShortestPath(
        IReadOnlyList<GraphNode> nodes,
        IReadOnlyList<GraphEdge> edges,
        Guid startHubId,
        Guid endHubId,
        ISet<Guid>? excludedHubIds = null,
        ISet<Guid>? excludedEdgeIds = null)
    {
        excludedHubIds ??= new HashSet<Guid>();
        excludedEdgeIds ??= new HashSet<Guid>();

        if (excludedHubIds.Contains(startHubId) || excludedHubIds.Contains(endHubId))
            return new ShortestPathResult(false, [], 0, 0);

        var activeNodes = nodes.Where(n => n.IsOperational && !excludedHubIds.Contains(n.Id))
            .ToDictionary(n => n.Id);
        if (!activeNodes.ContainsKey(startHubId) || !activeNodes.ContainsKey(endHubId))
            return new ShortestPathResult(false, [], 0, 0);

        var adj = new Dictionary<Guid, List<(Guid To, double Dist, double Min)>>();
        foreach (var e in edges)
        {
            if (e.IsBlocked || excludedEdgeIds.Contains(e.Id)) continue;
            if (!activeNodes.ContainsKey(e.FromHubId) || !activeNodes.ContainsKey(e.ToHubId)) continue;

            if (!adj.TryGetValue(e.FromHubId, out var list1)) adj[e.FromHubId] = list1 = [];
            list1.Add((e.ToHubId, e.DistanceKm, e.EstimatedMinutes));

            if (!adj.TryGetValue(e.ToHubId, out var list2)) adj[e.ToHubId] = list2 = [];
            list2.Add((e.FromHubId, e.DistanceKm, e.EstimatedMinutes));
        }

        var dist = new Dictionary<Guid, double> { [startHubId] = 0 };
        var mins = new Dictionary<Guid, double> { [startHubId] = 0 };
        var prev = new Dictionary<Guid, Guid>();
        var visited = new HashSet<Guid>();
        var pq = new PriorityQueue<Guid, double>();
        pq.Enqueue(startHubId, 0);

        while (pq.Count > 0)
        {
            var u = pq.Dequeue();
            if (!visited.Add(u)) continue;
            if (u == endHubId) break;
            if (!adj.TryGetValue(u, out var neighbors)) continue;

            foreach (var (v, d, m) in neighbors)
            {
                var alt = dist[u] + d;
                if (!dist.TryGetValue(v, out var cur) || alt < cur)
                {
                    dist[v] = alt;
                    mins[v] = mins[u] + m;
                    prev[v] = u;
                    pq.Enqueue(v, alt);
                }
            }
        }

        if (!dist.ContainsKey(endHubId))
            return new ShortestPathResult(false, [], 0, 0);

        var path = new List<string>();
        var curr = endHubId;
        while (true)
        {
            path.Add(activeNodes[curr].Name);
            if (curr == startHubId) break;
            curr = prev[curr];
        }
        path.Reverse();

        return new ShortestPathResult(true, path, Math.Round(dist[endHubId], 2), Math.Round(mins[endHubId], 1));
    }
}
