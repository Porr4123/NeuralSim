using NeuralSim.Core.Maths;

namespace NeuralSim.Core.Worlds;

/// <summary>
/// Gera o mundo em 4 passos:
///  1) relevo (elevação + umidade) -> terreno, usando quantis para que as frações sejam respeitadas;
///  2) mantém só o maior continente (nada de ilhas inalcançáveis);
///  3) escolhe o ponto de spawn;
///  4) espalha os recursos seguindo as regras do <see cref="WorldConfig"/>.
/// Os campos de ruído são calculados em paralelo (cada célula é independente), então o resultado
/// continua idêntico para a mesma seed.
/// </summary>
internal static class WorldGenerator
{
    public static void Populate(World world)
    {
        GenerateTerrain(world);
        KeepLargestLandmass(world);
        world.SpawnPoint = FindSpawnPoint(world);
        PlaceResources(world);
    }

    // ---------------------------------------------------------------- 1) terreno

    private static void GenerateTerrain(World world)
    {
        var cfg = world.Config;
        int w = cfg.Width, h = cfg.Height;
        var tiles = world.Tiles;

        var elevation = new float[w * h];
        var moisture = new float[w * h];
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                elevation[i] = Noise.Fbm(x / cfg.TerrainScale, y / cfg.TerrainScale, cfg.Seed, octaves: 5);
                moisture[i] = Noise.Fbm(x / (cfg.TerrainScale * 1.5f), y / (cfg.TerrainScale * 1.5f), cfg.Seed + 7919, octaves: 3);
            }
        });

        var sortedElevation = SortedCopy(elevation);
        float waterCut = Quantile(sortedElevation, cfg.WaterFraction);
        float beachCut = Quantile(sortedElevation, cfg.WaterFraction + cfg.BeachFraction);
        float rockCut = Quantile(sortedElevation, 1f - cfg.RockFraction);
        float dryCut = Quantile(SortedCopy(moisture), cfg.DryFraction);

        for (int i = 0; i < tiles.Length; i++)
        {
            float e = elevation[i];
            tiles[i].Elevation = e;
            tiles[i].Terrain =
                e <= waterCut ? TerrainType.Water :
                e <= beachCut ? TerrainType.Sand :
                e >= rockCut ? TerrainType.Rock :
                moisture[i] <= dryCut ? TerrainType.Sand :
                TerrainType.Grass;
        }
    }

    // ---------------------------------------------------------------- 2) continente único

    private static void KeepLargestLandmass(World world)
    {
        int w = world.Width, h = world.Height;
        var tiles = world.Tiles;
        var label = new int[tiles.Length];
        Array.Fill(label, -1);

        var sizes = new List<int>();
        var stack = new Stack<int>();

        for (int start = 0; start < tiles.Length; start++)
        {
            if (label[start] != -1 || !tiles[start].Terrain.IsWalkable()) continue;

            int id = sizes.Count, count = 0;
            label[start] = id;
            stack.Push(start);

            while (stack.Count > 0)
            {
                int cur = stack.Pop();
                count++;
                int cx = cur % w, cy = cur / w;
                foreach (var d in Vec2i.Cardinals)
                {
                    int nx = cx + d.X, ny = cy + d.Y;
                    if ((uint)nx >= (uint)w || (uint)ny >= (uint)h) continue;
                    int ni = ny * w + nx;
                    if (label[ni] != -1 || !tiles[ni].Terrain.IsWalkable()) continue;
                    label[ni] = id;
                    stack.Push(ni);
                }
            }
            sizes.Add(count);
        }

        if (sizes.Count <= 1) return;

        int best = 0;
        for (int i = 1; i < sizes.Count; i++)
            if (sizes[i] > sizes[best]) best = i;

        for (int i = 0; i < tiles.Length; i++)
            if (label[i] >= 0 && label[i] != best)
                tiles[i].Terrain = TerrainType.Water;
    }

    // ---------------------------------------------------------------- 3) spawn

    /// <summary>
    /// Procura a partir do centro, em anéis cada vez maiores, e usa o primeiro candidato da melhor categoria:
    /// grama com área aberta em volta > qualquer terreno com área aberta > qualquer terreno andável.
    /// </summary>
    private static Vec2i FindSpawnPoint(World world)
    {
        int r = world.Config.SpawnClearRadius;
        var center = new Vec2i(world.Width / 2, world.Height / 2);
        var tiles = world.Tiles;

        TerrainType TerrainAt(int x, int y) => tiles[y * world.Width + x].Terrain;

        var found =
            Search(world, center, (x, y) => TerrainAt(x, y) == TerrainType.Grass && OpenArea(world, x, y, r))
            ?? Search(world, center, (x, y) => TerrainAt(x, y).IsWalkable() && OpenArea(world, x, y, r))
            ?? Search(world, center, (x, y) => TerrainAt(x, y).IsWalkable());

        return found ?? center;
    }

    private static Vec2i? Search(World world, Vec2i center, Func<int, int, bool> accept)
    {
        int maxRing = Math.Max(world.Width, world.Height);
        for (int ring = 0; ring <= maxRing; ring++)
        {
            Vec2i? best = null;
            long bestDist = long.MaxValue;

            void Visit(int x, int y)
            {
                if ((uint)x >= (uint)world.Width || (uint)y >= (uint)world.Height || !accept(x, y)) return;
                long dx = x - center.X, dy = y - center.Y, dist = dx * dx + dy * dy;
                if (dist < bestDist) { bestDist = dist; best = new Vec2i(x, y); }
            }

            if (ring == 0) Visit(center.X, center.Y);
            for (int d = -ring; ring > 0 && d <= ring; d++)
            {
                Visit(center.X + d, center.Y - ring);
                Visit(center.X + d, center.Y + ring);
                if (d > -ring && d < ring)
                {
                    Visit(center.X - ring, center.Y + d);
                    Visit(center.X + ring, center.Y + d);
                }
            }
            if (best is not null) return best;
        }
        return null;
    }

    private static bool OpenArea(World world, int cx, int cy, int radius)
    {
        for (int y = cy - radius; y <= cy + radius; y++)
        for (int x = cx - radius; x <= cx + radius; x++)
        {
            if ((uint)x >= (uint)world.Width || (uint)y >= (uint)world.Height) return false;
            if (!world.Tiles[y * world.Width + x].Terrain.IsWalkable()) return false;
        }
        return true;
    }

    // ---------------------------------------------------------------- 4) recursos

    private static void PlaceResources(World world)
    {
        var cfg = world.Config;
        int w = cfg.Width, h = cfg.Height;
        var tiles = world.Tiles;
        var rng = new Random(cfg.Seed * 31 + 17);
        var field = new float[w * h];

        for (int ruleIndex = 0; ruleIndex < cfg.ResourceRules.Count; ruleIndex++)
        {
            var rule = cfg.ResourceRules[ruleIndex];
            int noiseSeed = cfg.Seed + 1000 * (ruleIndex + 1);

            // Ruído só onde a regra pode agir (NaN = não elegível). A elegibilidade vale no início da regra.
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    field[i] = IsEligible(rule, tiles[i])
                        ? Noise.Fbm(x / rule.ClusterScale, y / rule.ClusterScale, noiseSeed, octaves: 3)
                        : float.NaN;
                }
            });

            var eligibleValues = new List<float>();
            foreach (float v in field)
                if (!float.IsNaN(v)) eligibleValues.Add(v);
            if (eligibleValues.Count == 0) continue;

            // Corte em quantil: garante que ~ClusterCoverage dos tiles elegíveis fica em manchas.
            float cutoff = Quantile(SortedCopy(eligibleValues.ToArray()), 1f - rule.ClusterCoverage);

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (float.IsNaN(field[i]) || field[i] < cutoff) continue;

                var pos = new Vec2i(x, y);
                if (pos.Chebyshev(world.SpawnPoint) <= cfg.SpawnClearRadius) continue;
                if (rng.NextDouble() >= rule.Density) continue;

                world.PlaceNode(pos, rule.Node);
            }
        }
    }

    private static bool IsEligible(ResourceSpawnRule rule, in Tile tile) =>
        tile.Node is null && Array.IndexOf(rule.Terrains, tile.Terrain) >= 0;

    // ---------------------------------------------------------------- util

    private static float[] SortedCopy(float[] values)
    {
        var sorted = (float[])values.Clone();
        Array.Sort(sorted);
        return sorted;
    }

    private static float Quantile(float[] sorted, float q)
    {
        if (sorted.Length == 0) return float.PositiveInfinity;
        int index = Math.Clamp((int)MathF.Round(q * (sorted.Length - 1)), 0, sorted.Length - 1);
        return sorted[index];
    }
}
