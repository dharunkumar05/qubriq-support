namespace Qubriq.Application.LoadPlanning;

public record PackableItem(
    Guid ShipmentId,
    Guid CargoItemId,
    string Description,
    int StopSequence,
    int PriorityScore,
    double WeightKg,
    double LengthCm,
    double WidthCm,
    double HeightCm,
    bool IsFragile,
    bool IsStackable);

public record PlacedBox(
    Guid ShipmentId,
    Guid CargoItemId,
    string Description,
    int StopSequence,
    double X,
    double Y,
    double Z,
    double Length,
    double Width,
    double Height,
    double WeightKg,
    string Orientation,
    bool IsFragile,
    bool IsStackable);

public record UnplacedBox(Guid ShipmentId, Guid CargoItemId, string Description, string Reason);

public record PackingResult(
    IReadOnlyList<PlacedBox> Placed,
    IReadOnlyList<UnplacedBox> Unplaced,
    double TotalWeightKg,
    double TotalVolumeCm3,
    double CogX,
    double CogY,
    double CogZ);

/// <summary>
/// Priority-based 3D bin packer:
/// - Last-drop items (higher StopSequence) are loaded first near the cab (X = 0).
/// - Heavier and non-fragile items are placed lower (Y = 0) and toward the axle/front.
/// - Respects weight capacity, 3D bounds, and stackability/fragility constraints.
/// </summary>
public static class BinPacker3D
{
    public static PackingResult Pack(
        double containerL,
        double containerW,
        double containerH,
        double maxWeightKg,
        IEnumerable<PackableItem> items)
    {
        // Order: last-drop first (StopSequence desc), highest priority, heaviest first, non-fragile first
        var ordered = items
            .OrderByDescending(i => i.StopSequence)
            .ThenByDescending(i => i.PriorityScore)
            .ThenBy(i => i.IsFragile)
            .ThenByDescending(i => i.WeightKg)
            .ToList();

        var placed = new List<PlacedBox>();
        var unplaced = new List<UnplacedBox>();
        double currentWeight = 0;

        // Candidate anchor points (X, Y, Z)
        var anchors = new List<(double X, double Y, double Z)> { (0, 0, 0) };

        foreach (var item in ordered)
        {
            if (currentWeight + item.WeightKg > maxWeightKg)
            {
                unplaced.Add(new UnplacedBox(item.ShipmentId, item.CargoItemId, item.Description, "Exceeds vehicle weight capacity."));
                continue;
            }

            PlacedBox? bestPlacement = null;
            var orientations = new[]
            {
                (L: item.LengthCm, W: item.WidthCm, H: item.HeightCm, Label: "Standard"),
                (L: item.WidthCm, W: item.LengthCm, H: item.HeightCm, Label: "Rotated-90")
            };

            // Prefer lower Y (floor/axle weight distribution), then smaller X (cab-first for last drop), then smaller Z
            var sortedAnchors = anchors
                .Distinct()
                .OrderBy(a => a.Y)
                .ThenBy(a => a.X)
                .ThenBy(a => a.Z)
                .ToList();

            foreach (var (ax, ay, az) in sortedAnchors)
            {
                foreach (var (l, w, h, label) in orientations)
                {
                    if (ax + l > containerL || ay + h > containerH || az + w > containerW)
                        continue;

                    if (OverlapsAny(ax, ay, az, l, w, h, placed))
                        continue;

                    if (ay > 0 && !HasValidSupport(ax, ay, az, l, w, placed))
                        continue;

                    bestPlacement = new PlacedBox(
                        item.ShipmentId,
                        item.CargoItemId,
                        item.Description,
                        item.StopSequence,
                        ax, ay, az,
                        l, w, h,
                        item.WeightKg,
                        label,
                        item.IsFragile,
                        item.IsStackable);
                    break;
                }
                if (bestPlacement != null) break;
            }

            if (bestPlacement == null)
            {
                unplaced.Add(new UnplacedBox(item.ShipmentId, item.CargoItemId, item.Description, "No valid 3D space remaining without violating bounds or fragility."));
                continue;
            }

            placed.Add(bestPlacement);
            currentWeight += item.WeightKg;

            // Generate new candidate anchors from placed box corners
            anchors.Add((bestPlacement.X + bestPlacement.Length, bestPlacement.Y, bestPlacement.Z));
            anchors.Add((bestPlacement.X, bestPlacement.Y, bestPlacement.Z + bestPlacement.Width));
            if (bestPlacement.IsStackable && !bestPlacement.IsFragile)
            {
                anchors.Add((bestPlacement.X, bestPlacement.Y + bestPlacement.Height, bestPlacement.Z));
            }
        }

        double totalVol = placed.Sum(p => p.Length * p.Width * p.Height);
        double cogX = currentWeight > 0 ? placed.Sum(p => (p.X + p.Length / 2.0) * p.WeightKg) / currentWeight : 0;
        double cogY = currentWeight > 0 ? placed.Sum(p => (p.Y + p.Height / 2.0) * p.WeightKg) / currentWeight : 0;
        double cogZ = currentWeight > 0 ? placed.Sum(p => (p.Z + p.Width / 2.0) * p.WeightKg) / currentWeight : 0;

        return new PackingResult(placed, unplaced, currentWeight, totalVol,
            Math.Round(cogX, 1), Math.Round(cogY, 1), Math.Round(cogZ, 1));
    }

    private static bool OverlapsAny(double x, double y, double z, double l, double w, double h, List<PlacedBox> placed)
    {
        foreach (var b in placed)
        {
            bool overlapX = x < b.X + b.Length && x + l > b.X;
            bool overlapY = y < b.Y + b.Height && y + h > b.Y;
            bool overlapZ = z < b.Z + b.Width && z + w > b.Z;
            if (overlapX && overlapY && overlapZ) return true;
        }
        return false;
    }

    private static bool HasValidSupport(double x, double y, double z, double l, double w, List<PlacedBox> placed)
    {
        // Must rest on top of at least one stackable, non-fragile box directly below
        foreach (var b in placed)
        {
            if (Math.Abs((b.Y + b.Height) - y) > 0.01) continue;
            if (!b.IsStackable || b.IsFragile) continue;
            bool overlapX = x < b.X + b.Length && x + l > b.X;
            bool overlapZ = z < b.Z + b.Width && z + w > b.Z;
            if (overlapX && overlapZ) return true;
        }
        return false;
    }
}
