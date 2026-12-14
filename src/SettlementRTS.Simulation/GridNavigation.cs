namespace SettlementRTS.Simulation;

internal static class GridNavigation
{
    private static readonly (int X, int Y, int Cost)[] Directions =
        [(0, -1, 10), (-1, 0, 10), (1, 0, 10), (0, 1, 10),
            (-1, -1, 14), (1, -1, 14), (-1, 1, 14), (1, 1, 14)];

    public static bool TryFindPath(int width, int height, Func<int, int, bool> isBlocked,
        Vec2 start, Vec2 destination, out List<Vec2> path, bool allowBlockedDestination = false)
    {
        path = [];
        if (!IsInside(width, height, start) || !IsInside(width, height, destination)) return false;
        var startX = (int)Math.Floor(start.X);
        var startY = (int)Math.Floor(start.Y);
        var goalX = (int)Math.Floor(destination.X);
        var goalY = (int)Math.Floor(destination.Y);
        if (isBlocked(goalX, goalY) && !allowBlockedDestination) return false;

        var startIndex = startY * width + startX;
        var goalIndex = goalY * width + goalX;
        var costs = new Dictionary<int, int> { [startIndex] = 0 };
        var previous = new Dictionary<int, int>();
        var open = new HashSet<int> { startIndex };
        while (open.Count > 0)
        {
            var current = open.OrderBy(index =>
                    costs[index] + Heuristic(index % width, index / width, goalX, goalY))
                .ThenBy(index => index / width).ThenBy(index => index % width).First();
            if (current == goalIndex) break;
            open.Remove(current);
            var currentX = current % width;
            var currentY = current / width;
            foreach (var direction in Directions)
            {
                var x = currentX + direction.X;
                var y = currentY + direction.Y;
                if (x < 0 || y < 0 || x >= width || y >= height ||
                    (isBlocked(x, y) && !(allowBlockedDestination && x == goalX && y == goalY))) continue;
                if (direction.X != 0 && direction.Y != 0 &&
                    (isBlocked(currentX + direction.X, currentY) ||
                     isBlocked(currentX, currentY + direction.Y))) continue;
                var next = y * width + x;
                var cost = costs[current] + direction.Cost;
                if (costs.TryGetValue(next, out var oldCost) && oldCost <= cost) continue;
                costs[next] = cost;
                previous[next] = current;
                open.Add(next);
            }
        }

        if (!costs.ContainsKey(goalIndex)) return false;
        var cells = new List<int> { goalIndex };
        while (cells[^1] != startIndex) cells.Add(previous[cells[^1]]);
        cells.Reverse();
        var waypointCells = allowBlockedDestination && isBlocked(goalX, goalY)
            ? cells.Skip(1).SkipLast(1)
            : cells.Skip(1);
        foreach (var index in waypointCells)
            path.Add(new Vec2(index % width + 0.5, index / width + 0.5));
        if (path.Count == 0 || path[^1] != destination) path.Add(destination);
        if (path.Count < 2) return true;

        var smoothed = new List<Vec2>();
        var anchor = start;
        var nextIndex = 0;
        while (nextIndex < path.Count)
        {
            var furthestVisible = nextIndex;
            for (var candidate = path.Count - 1; candidate >= nextIndex; candidate--)
            {
                if (!HasLineOfSight(width, height, isBlocked, anchor, path[candidate],
                        allowBlockedDestination, goalX, goalY)) continue;
                furthestVisible = candidate;
                break;
            }
            smoothed.Add(path[furthestVisible]);
            anchor = path[furthestVisible];
            nextIndex = furthestVisible + 1;
        }
        path = smoothed;
        return true;
    }

    public static IReadOnlyList<Vec2> GetReachableCells(int width, int height,
        Func<int, int, bool> isBlocked, Vec2 origin)
    {
        if (!IsInside(width, height, origin)) return [];
        var startX = (int)Math.Floor(origin.X);
        var startY = (int)Math.Floor(origin.Y);
        var visited = new HashSet<int> { startY * width + startX };
        var queue = new Queue<int>();
        queue.Enqueue(startY * width + startX);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var direction in Directions)
            {
                var x = current % width + direction.X;
                var y = current / width + direction.Y;
                if (x < 0 || y < 0 || x >= width || y >= height || isBlocked(x, y)) continue;
                if (direction.X != 0 && direction.Y != 0 &&
                    (isBlocked(current % width + direction.X, current / width) ||
                     isBlocked(current % width, current / width + direction.Y))) continue;
                var next = y * width + x;
                if (visited.Add(next)) queue.Enqueue(next);
            }
        }
        return visited.OrderBy(index => index / width).ThenBy(index => index % width)
            .Select(index => new Vec2(index % width + 0.5, index / width + 0.5)).ToArray();
    }

    private static bool IsInside(int width, int height, Vec2 position) =>
        double.IsFinite(position.X) && double.IsFinite(position.Y) &&
        position.X >= 0 && position.Y >= 0 && position.X < width && position.Y < height;

    private static int Heuristic(int x, int y, int goalX, int goalY)
    {
        var dx = Math.Abs(x - goalX);
        var dy = Math.Abs(y - goalY);
        return 10 * Math.Max(dx, dy) + 4 * Math.Min(dx, dy);
    }

    private static bool HasLineOfSight(int width, int height, Func<int, int, bool> isBlocked,
        Vec2 start, Vec2 end, bool allowBlockedDestination, int goalX, int goalY)
    {
        var distance = Math.Sqrt(start.LengthSquaredTo(end));
        var samples = Math.Max(1, (int)Math.Ceiling(distance * 10));
        for (var sample = 1; sample <= samples; sample++)
        {
            var amount = (double)sample / samples;
            var position = start + (end - start) * amount;
            var x = (int)Math.Floor(position.X);
            var y = (int)Math.Floor(position.Y);
            if (x < 0 || y < 0 || x >= width || y >= height) return false;
            if (isBlocked(x, y) && !(allowBlockedDestination && x == goalX && y == goalY)) return false;
        }
        return true;
    }
}
