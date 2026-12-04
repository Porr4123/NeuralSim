using NeuralSim.Core.Maths;
using NeuralSim.Core.Resources;

namespace NeuralSim.Core.Worlds;

/// <summary>
/// O mundo: uma grade 2D de células com terreno e nós de recurso (1000x1000 por padrão).
///
/// Duas formas de olhar para ele:
///  - por CÉLULA (<see cref="Vec2i"/>): terreno, nós, coleta - é assim que o mundo guarda os dados;
///  - por POSIÇÃO CONTÍNUA (<see cref="Vec2f"/>): quem se move (humano ou bot) tem posição livre,
///    e o mundo só diz o que é sólido (<see cref="IsBlocked"/> / <see cref="MoveBox"/>).
///
/// Não conhece renderização nem agentes, então roda "headless" (treino acelerado)
/// ou ligado a qualquer front-end (console, MonoGame, Unity...).
/// </summary>
public sealed class World
{
    /// <summary>Maior deslocamento, em células, resolvido de uma vez em <see cref="MoveBox"/> (evita atravessar paredes).</summary>
    private const float MaxMoveStep = 0.25f;

    private readonly Tile[] _tiles;
    private readonly int[] _nodeCounts = new int[NodeCatalog.Count];
    private readonly Random _rng;
    private readonly PriorityQueue<RespawnEntry, long> _respawns = new();

    private readonly record struct RespawnEntry(Vec2i Position, NodeType Type);

    public WorldConfig Config { get; }
    public int Width => Config.Width;
    public int Height => Config.Height;

    /// <summary>Tempo do mundo, em ticks. Avança com <see cref="Step"/>.</summary>
    public long CurrentTick { get; private set; }

    /// <summary>Célula onde o líder (e o grupo) nasce. Sempre andável e com área livre em volta.</summary>
    public Vec2i SpawnPoint { get; internal set; }

    /// <summary>Centro da célula de spawn, em coordenadas contínuas.</summary>
    public Vec2f SpawnPosition => CellCenter(SpawnPoint);

    internal Tile[] Tiles => _tiles;

    private World(WorldConfig config)
    {
        if (config.Width < 16 || config.Height < 16)
            throw new ArgumentException("O mundo precisa ter pelo menos 16x16 células.", nameof(config));

        Config = config;
        _rng = new Random(config.Seed ^ 0x5EED); // sorteio de coleta: reproduzível para a mesma sequência de ações
        _tiles = new Tile[config.Width * config.Height];
    }

    /// <summary>Gera um mundo novo. Para reiniciar um episódio de treino, gere outro (mesma seed = mesmo mundo).</summary>
    public static World Generate(WorldConfig config)
    {
        var world = new World(config);
        WorldGenerator.Populate(world);
        return world;
    }

    // ------------------------------------------------------------ consulta por célula

    public bool InBounds(Vec2i p) => (uint)p.X < (uint)Width && (uint)p.Y < (uint)Height;

    /// <summary>Cópia da célula. Fora do mapa devolve <see cref="Tile.OutOfBounds"/>.</summary>
    public Tile GetTile(Vec2i p) => InBounds(p) ? _tiles[Index(p)] : Tile.OutOfBounds;

    public ResourceNode? NodeAt(Vec2i p) => InBounds(p) ? _tiles[Index(p)].Node : null;

    /// <summary>Dá para pisar aqui? (dentro do mapa, não é água e não tem nó em cima)</summary>
    public bool IsWalkable(Vec2i p) => InBounds(p) && _tiles[Index(p)].IsFree;

    /// <summary>Quantos nós de um tipo existem agora no mundo.</summary>
    public int CountNodes(NodeType type) => _nodeCounts[(int)type];

    public int CountTerrain(TerrainType terrain)
    {
        int count = 0;
        foreach (var tile in _tiles)
            if (tile.Terrain == terrain) count++;
        return count;
    }

    // ------------------------------------------------------------ posição contínua

    /// <summary>Em que célula está um ponto (funciona também fora do mapa: devolve coordenadas negativas/maiores).</summary>
    public static Vec2i CellOf(Vec2f p) => new((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y));

    public static Vec2f CellCenter(Vec2i c) => new(c.X + 0.5f, c.Y + 0.5f);

    /// <summary>
    /// Uma caixa de meia-largura <paramref name="half"/> centrada em <paramref name="center"/> encosta em algo sólido?
    /// Sólido = fora do mapa, água ou célula com nó. Encostar só na borda não conta.
    /// </summary>
    public bool IsBlocked(Vec2f center, float half)
    {
        int x0 = (int)MathF.Floor(center.X - half), x1 = (int)MathF.Ceiling(center.X + half) - 1;
        int y0 = (int)MathF.Floor(center.Y - half), y1 = (int)MathF.Ceiling(center.Y + half) - 1;

        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            if (!IsWalkable(new Vec2i(x, y))) return true;
        return false;
    }

    /// <summary>
    /// Move uma caixa de meia-largura <paramref name="half"/> por <paramref name="delta"/>, parando nas paredes
    /// e deslizando ao longo delas (cada eixo é resolvido separado). Devolve a nova posição;
    /// <paramref name="hitX"/>/<paramref name="hitY"/> dizem em qual eixo bateu, para o chamador zerar a velocidade.
    /// Se a caixa JÁ começa dentro de algo sólido (ex.: um nó reapareceu em cima), ela se move livremente
    /// até sair, para nunca ficar presa.
    /// </summary>
    public Vec2f MoveBox(Vec2f from, Vec2f delta, float half, out bool hitX, out bool hitY)
    {
        hitX = hitY = false;
        if (IsBlocked(from, half)) return from + delta;

        float x = from.X, y = from.Y;
        float longest = MathF.Max(MathF.Abs(delta.X), MathF.Abs(delta.Y));
        int steps = Math.Max(1, (int)MathF.Ceiling(longest / MaxMoveStep));
        float sx = delta.X / steps, sy = delta.Y / steps;

        for (int i = 0; i < steps; i++)
        {
            if (sx != 0f)
            {
                float nx = x + sx;
                if (IsBlocked(new Vec2f(nx, y), half))
                {
                    hitX = true;
                    nx = sx > 0f
                        ? MathF.Floor(nx + half) - half - Epsilon
                        : MathF.Floor(nx - half) + 1f + half + Epsilon;
                    sx = 0f;
                }
                x = nx;
            }
            if (sy != 0f)
            {
                float ny = y + sy;
                if (IsBlocked(new Vec2f(x, ny), half))
                {
                    hitY = true;
                    ny = sy > 0f
                        ? MathF.Floor(ny + half) - half - Epsilon
                        : MathF.Floor(ny - half) + 1f + half + Epsilon;
                    sy = 0f;
                }
                y = ny;
            }
            if (sx == 0f && sy == 0f) break;
        }
        return new Vec2f(x, y);
    }

    private const float Epsilon = 1e-3f;

    // ------------------------------------------------------------ ações

    /// <summary>
    /// Faz UMA coleta no nó da célula <paramref name="cell"/>. O que veio é escrito em <paramref name="gained"/>
    /// (indexado por <see cref="ResourceType"/>, tamanho >= ResourceCatalog.Count; o conteúdo anterior é zerado),
    /// para o chamador somar ao inventário como quiser.
    /// Cada coleta sorteia UM dos drops do nó (ex.: veio de metal = metal ou pedra).
    /// Devolve false se não há nó ali ou se o nó não é coletável (petróleo).
    /// Nó sem coletas restantes some e reaparece depois.
    /// </summary>
    public bool Harvest(Vec2i cell, Span<int> gained)
    {
        if (gained.Length < ResourceCatalog.Count)
            throw new ArgumentException($"'gained' precisa ter pelo menos {ResourceCatalog.Count} posições.", nameof(gained));
        gained.Clear();

        if (!InBounds(cell)) return false;

        ref Tile tile = ref _tiles[Index(cell)];
        var node = tile.Node;
        if (node is null) return false;

        var def = NodeCatalog.Get(node.Type);
        if (!def.Harvestable) return false;

        var drop = PickDrop(def);
        gained[(int)drop.Resource] += drop.Min == drop.Max ? drop.Min : _rng.Next(drop.Min, drop.Max + 1);

        node.HitsRemaining--;
        if (node.HitsRemaining <= 0)
        {
            tile.Node = null;
            _nodeCounts[(int)node.Type]--;

            if (def.RespawnTicks > 0)
                _respawns.Enqueue(new RespawnEntry(cell, node.Type), CurrentTick + def.RespawnTicks);
        }
        return true;
    }

    private NodeDrop PickDrop(NodeDefinition def)
    {
        var drops = def.Drops;
        if (drops.Count == 1) return drops[0];

        float total = 0f;
        foreach (var d in drops) total += d.Weight;

        float roll = (float)(_rng.NextDouble() * total);
        foreach (var d in drops)
        {
            roll -= d.Weight;
            if (roll < 0f) return d;
        }
        return drops[^1];
    }

    /// <summary>Avança o relógio do mundo e faz reaparecer os nós cujo tempo chegou.</summary>
    public void Step(int ticks = 1)
    {
        for (int t = 0; t < ticks; t++)
        {
            CurrentTick++;
            while (_respawns.TryPeek(out var entry, out long dueTick) && dueTick <= CurrentTick)
            {
                _respawns.Dequeue();
                // Quando existirem agentes: adiar o respawn se alguém estiver em cima da célula.
                PlaceNode(entry.Position, entry.Type);
            }
        }
    }

    // ------------------------------------------------------------ interno

    internal bool PlaceNode(Vec2i p, NodeType type)
    {
        if (!InBounds(p)) return false;

        ref Tile tile = ref _tiles[Index(p)];
        if (tile.Node is not null || !tile.Terrain.IsWalkable()) return false;

        tile.Node = new ResourceNode(type, p);
        _nodeCounts[(int)type]++;
        return true;
    }

    private int Index(Vec2i p) => p.Y * Width + p.X;
}
