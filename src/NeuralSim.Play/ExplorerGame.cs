using System.Diagnostics;
using System.Globalization;
using NeuralSim.Core.Maths;
using NeuralSim.Core.Resources;
using NeuralSim.Core.Worlds;

namespace NeuralSim.Play;

/// <summary>
/// Versão jogável (modo explorador): você anda pelo mundo com física livre 2D e coleta recursos
/// para testar o ambiente. Ainda não é o modo "proteja o líder" - isso entra junto com os agentes.
///
/// Física: posição contínua + velocidade com atrito. Cada toque de tecla dá um impulso (um toque ~ 1 célula
/// de deslize; segurar a tecla acelera até a velocidade máxima). O mundo roda em passo fixo de 30 ticks/s,
/// ou seja, em tempo real (1x).
/// </summary>
internal sealed class ExplorerGame
{
    private const int HudLines = 7;

    private const float TickSeconds = 1f / 30f;
    private const float BodyHalf = 0.35f;   // caixa de colisão de 0.7 x 0.7 célula
    private const float MaxSpeed = 6f;      // células por segundo
    private const float TapImpulse = 4f;    // células/s adicionadas por toque de tecla
    private const float Damping = 4f;       // atrito (1/s): sem input a velocidade cai ~98% em 1 s
    private const float Reach = 0.9f;       // alcance da coleta a partir do centro, na direção que você olha

    private static readonly float DampPerTick = MathF.Exp(-Damping * TickSeconds);

    private WorldConfig _config;
    private World _world;
    private Vec2f _pos;
    private Vec2f _vel;
    private float _moveSpeed;
    private Vec2i _facing = Vec2i.Down;
    private readonly int[] _inventory = new int[ResourceCatalog.Count];
    private string _message = "Bem-vindo! Explore o mundo.";
    private (int W, int H) _lastSize;
    private bool _needsClear = true;
    private bool _dirty = true;

    public ExplorerGame(WorldConfig config, Vec2i? startCell = null)
    {
        _config = config;
        _world = World.Generate(config);
        _pos = startCell is { } c && !_world.IsBlocked(World.CellCenter(c), BodyHalf)
            ? World.CellCenter(c)
            : _world.SpawnPosition;
    }

    public World World => _world;

    // ------------------------------------------------------------ loop em tempo real

    public void Run()
    {
        Console.CursorVisible = false;
        try
        {
            var clock = Stopwatch.StartNew();
            double last = 0, acc = 0;
            int idleFrames = 0;

            while (true)
            {
                while (Console.KeyAvailable)
                    if (!HandleKey(Console.ReadKey(intercept: true).Key)) return;

                double now = clock.Elapsed.TotalSeconds;
                acc = Math.Min(acc + (now - last), 0.25); // se travar, não tenta "recuperar" tudo de uma vez
                last = now;

                while (acc >= TickSeconds)
                {
                    Simulate();
                    acc -= TickSeconds;
                }

                // Redesenha enquanto algo muda; parado, só de vez em quando (para o contador de ticks).
                if (_dirty || _vel != Vec2f.Zero || _moveSpeed != 0f || ++idleFrames >= 15)
                {
                    Draw();
                    _dirty = false;
                    idleFrames = 0;
                }
                Thread.Sleep(Math.Max(1, (int)((TickSeconds - acc) * 1000)));
            }
        }
        finally
        {
            Console.ResetColor();
            Console.CursorVisible = true;
            Console.Clear();
        }
    }

    private void Simulate()
    {
        _world.Step();

        _moveSpeed = _vel.Length; // a velocidade com que ESTE tick realmente anda (é a que aparece no HUD)
        if (_vel == Vec2f.Zero) return;

        _pos = _world.MoveBox(_pos, _vel * TickSeconds, BodyHalf, out bool hitX, out bool hitY);
        if (hitX) _vel = new Vec2f(0f, _vel.Y);
        if (hitY) _vel = new Vec2f(_vel.X, 0f);

        _vel *= DampPerTick; // atrito depois de mover: a velocidade máxima é de fato a usada
        if (_vel.Length < 0.05f)
        {
            _vel = Vec2f.Zero;
            _dirty = true; // um último redesenho para mostrar que parou
        }
    }

    // ------------------------------------------------------------ input

    private bool HandleKey(ConsoleKey key)
    {
        _dirty = true;
        switch (key)
        {
            case ConsoleKey.W or ConsoleKey.UpArrow: Push(Vec2i.Up); break;
            case ConsoleKey.D or ConsoleKey.RightArrow: Push(Vec2i.Right); break;
            case ConsoleKey.S or ConsoleKey.DownArrow: Push(Vec2i.Down); break;
            case ConsoleKey.A or ConsoleKey.LeftArrow: Push(Vec2i.Left); break;
            case ConsoleKey.E or ConsoleKey.Spacebar: Harvest(); break;
            case ConsoleKey.F:
                _world.Step(1000);
                _message = "+1000 ticks (nós esgotados podem ter reaparecido).";
                break;
            case ConsoleKey.M: ShowOverview(); break;
            case ConsoleKey.R: Regenerate(); break;
            case ConsoleKey.Q or ConsoleKey.Escape: return false;
        }
        return true;
    }

    private void Push(Vec2i dir)
    {
        _facing = dir;
        _message = "";
        var v = _vel + new Vec2f(dir.X, dir.Y) * TapImpulse;
        float speed = v.Length;
        _vel = speed > MaxSpeed ? v * (MaxSpeed / speed) : v;
    }

    /// <summary>A célula que você está "tocando": um pouco à frente do centro, na direção em que olha.</summary>
    private Vec2i TargetCell() => World.CellOf(_pos + new Vec2f(_facing.X, _facing.Y) * Reach);

    private void Harvest()
    {
        var target = TargetCell();
        var node = _world.NodeAt(target);
        if (node is null)
        {
            _message = "Nada para coletar ali.";
            return;
        }

        var def = NodeCatalog.Get(node.Type);
        if (!def.Harvestable)
        {
            _message = $"{def.Name}: não dá para coletar à mão. Precisa de uma bomba (ainda não existe).";
            return;
        }

        Span<int> gained = stackalloc int[ResourceCatalog.Count];
        _world.Harvest(target, gained);

        var parts = new List<string>();
        for (int i = 0; i < gained.Length; i++)
        {
            if (gained[i] == 0) continue;
            _inventory[i] += gained[i];
            parts.Add($"+{gained[i]} {ResourceCatalog.All[i].Name}");
        }
        _message = string.Join(", ", parts) + (_world.NodeAt(target) is null ? " (esgotado)" : "");
    }

    private void Regenerate()
    {
        SafeClear();
        Console.WriteLine($"Gerando mundo {_config.Width}x{_config.Height}...");

        _config = _config with { Seed = Random.Shared.Next() };
        _world = World.Generate(_config);
        _pos = _world.SpawnPosition;
        _vel = Vec2f.Zero;
        _facing = Vec2i.Down;
        Array.Clear(_inventory);
        _message = $"Novo mundo gerado (seed {_config.Seed}).";
        _needsClear = true;
    }

    // ------------------------------------------------------------ desenho

    private void Draw()
    {
        var (winW, winH) = WindowSize();
        if (_needsClear || (winW, winH) != _lastSize)
        {
            SafeClear();
            _lastSize = (winW, winH);
            _needsClear = false;
        }
        SafeHome();

        int viewW = Math.Min(_world.Width, Math.Clamp((winW - 1) / 2, 11, 45));
        int viewH = Math.Min(_world.Height, Math.Clamp(winH - HudLines - 1, 9, 31));
        var playerCell = World.CellOf(_pos);
        int camX = Math.Clamp(playerCell.X - viewW / 2, 0, _world.Width - viewW);
        int camY = Math.Clamp(playerCell.Y - viewH / 2, 0, _world.Height - viewH);
        var target = TargetCell();

        var painter = new Painter();
        for (int vy = 0; vy < viewH; vy++)
        {
            for (int vx = 0; vx < viewW; vx++)
            {
                var p = new Vec2i(camX + vx, camY + vy);
                var (glyph, fg, bg) = Look(p, playerCell, target);
                painter.Put(glyph, fg, bg);
            }
            painter.EndLine();
        }

        var tile = _world.GetTile(playerCell);
        string speed = _moveSpeed.ToString("0.0", CultureInfo.InvariantCulture);
        HudLine($"Seed {_config.Seed} | {_world.Width}x{_world.Height} | Tick {_world.CurrentTick} | Pos {_pos} | Vel {speed} c/s | {Palette.TerrainName(tile.Terrain)}", winW);
        HudLine($"Alvo: {DescribeTarget(target)}", winW);
        HudLine("Inventário: " + string.Join(" | ", ResourceCatalog.All.Select(d => $"{d.Name} {_inventory[(int)d.Type]}")), winW);
        foreach (var line in NodeCountLines()) HudLine(line, winW);
        HudLine(_message, winW);
        HudLine("WASD/Setas: impulso (segure p/ correr) | E/Espaço: coletar | M: mapa | F: +1000 ticks | R: novo mundo | Q: sair", winW);
    }

    private (string Glyph, ConsoleColor Fg, ConsoleColor Bg) Look(Vec2i p, Vec2i playerCell, Vec2i target)
    {
        var tile = _world.GetTile(p);
        var (glyph, fg, bg) = Palette.Terrain(tile.Terrain);

        if (tile.Node is { } node)
        {
            var (nodeGlyph, nodeFg) = Palette.Node(node.Type);
            glyph = nodeGlyph + " ";
            fg = nodeFg;
        }
        if (p == target) bg = ConsoleColor.DarkMagenta;
        if (p == playerCell) return ("@ ", ConsoleColor.White, ConsoleColor.Red);
        return (glyph, fg, bg);
    }

    private string DescribeTarget(Vec2i p)
    {
        if (!_world.InBounds(p)) return "limite do mundo";
        var tile = _world.GetTile(p);
        if (tile.Node is not { } node)
            return Palette.TerrainName(tile.Terrain) + (tile.Terrain.IsWalkable() ? "" : " (intransitável)");

        var def = NodeCatalog.Get(node.Type);
        if (!def.Harvestable) return $"{def.Name} | não coletável (precisa de bomba)";

        float totalWeight = def.Drops.Sum(d => d.Weight);
        string drops = string.Join(" ou ", def.Drops.Select(d =>
        {
            string range = d.Min == d.Max ? $"{d.Min}" : $"{d.Min}-{d.Max}";
            string chance = def.Drops.Count > 1 ? $"{100 * d.Weight / totalWeight:0}% " : "";
            return $"{chance}{ResourceCatalog.Get(d.Resource).Name} {range}";
        }));
        return $"{def.Name} {node.HitsRemaining}/{node.MaxHits} coletas | cada coleta: {drops}";
    }

    private IEnumerable<string> NodeCountLines()
    {
        var items = NodeCatalog.All.Select(d => $"{d.Name} {_world.CountNodes(d.Type)}").ToArray();
        for (int i = 0; i < items.Length; i += 4)
            yield return (i == 0 ? "Nós no mundo: " : "              ") + string.Join(" | ", items.Skip(i).Take(4));
    }

    // ------------------------------------------------------------ mapa geral

    /// <summary>
    /// Mapa do mundo inteiro, reduzido (cada caractere cobre vários blocos de células).
    /// Mostra o relevo; as teclas 1-7 destacam onde cada recurso aparece acima da média.
    /// </summary>
    public void ShowOverview(bool interactive = true, NodeType? focus = null)
    {
        if (interactive) SafeClear();
        while (true)
        {
            DrawOverview(focus);
            if (!interactive) return;

            var key = Console.ReadKey(intercept: true).Key;
            int digit = key >= ConsoleKey.D1 && key <= ConsoleKey.D7 ? key - ConsoleKey.D1
                      : key >= ConsoleKey.NumPad1 && key <= ConsoleKey.NumPad7 ? key - ConsoleKey.NumPad1
                      : -1;
            if (digit < 0) break;

            var chosen = (NodeType)digit;
            focus = focus == chosen ? null : chosen;
        }
        _needsClear = true;
    }

    private void DrawOverview(NodeType? focus)
    {
        var (winW, winH) = WindowSize();
        SafeHome();

        // Cada caractere cobre sx x (2*sx) células (caractere é ~2x mais alto que largo).
        int sx = 1;
        while ((_world.Width + sx - 1) / sx > winW - 1 || (_world.Height + 2 * sx - 1) / (2 * sx) > winH - 9) sx++;
        int sy = sx * 2;
        var playerCell = World.CellOf(_pos);

        // Densidade média do recurso em terra firme: base para dizer "acima da média".
        double landCells = (double)_world.Width * _world.Height - _world.CountTerrain(TerrainType.Water);
        double avgDensity = focus is { } f ? _world.CountNodes(f) / landCells : 0;

        var painter = new Painter();
        for (int y0 = 0; y0 < _world.Height; y0 += sy)
        {
            for (int x0 = 0; x0 < _world.Width; x0 += sx)
            {
                var (glyph, fg, bg) = SummarizeBlock(x0, y0, sx, sy, playerCell, focus, avgDensity);
                painter.Put(glyph, fg, bg);
            }
            painter.EndLine();
        }

        HudLine($"1 caractere = {sx}x{sy} células | @ você | azul água, amarelo areia, verde grama, cinza rocha", winW);
        HudLine(focus is { } t
            ? $"Destaque: {NodeCatalog.Get(t).Name} ({Palette.Node(t).Glyph} = região acima da média)"
            : "Destaque: nenhum", winW);
        foreach (var line in StatsLines()) HudLine(line, winW);
        HudLine("Teclas 1-7 destacam: 1 Árvore, 2 Pedra, 3 Metal, 4 Enxofre, 5 Petróleo, 6 Arbusto de laranja, 7 Arbusto de tomate | outra tecla volta", winW);
    }

    private (string Glyph, ConsoleColor Fg, ConsoleColor Bg) SummarizeBlock(
        int x0, int y0, int sx, int sy, Vec2i playerCell, NodeType? focus, double avgDensity)
    {
        var terrainCount = new int[4];
        int focusCount = 0, total = 0;
        bool hasPlayer = false;

        for (int y = y0; y < Math.Min(y0 + sy, _world.Height); y++)
        for (int x = x0; x < Math.Min(x0 + sx, _world.Width); x++)
        {
            var p = new Vec2i(x, y);
            var tile = _world.GetTile(p);
            terrainCount[(int)tile.Terrain]++;
            if (focus is { } f && tile.Node is { } node && node.Type == f) focusCount++;
            if (p == playerCell) hasPlayer = true;
            total++;
        }

        int dominant = 0;
        for (int i = 1; i < terrainCount.Length; i++)
            if (terrainCount[i] > terrainCount[dominant]) dominant = i;
        var (_, tFg, bg) = Palette.Terrain((TerrainType)dominant);

        if (hasPlayer) return ("@", ConsoleColor.White, ConsoleColor.Red);

        if (focus is { } type)
        {
            int land = total - terrainCount[(int)TerrainType.Water];
            double needed = Math.Max(1.0, 1.5 * avgDensity * land);
            if (focusCount >= needed)
            {
                var (g, fg) = Palette.Node(type);
                return (g.ToString(), fg, bg);
            }
        }
        return (dominant == (int)TerrainType.Water ? "~" : " ", tFg, bg);
    }

    /// <summary>Resumo numérico do mundo (também usado pelo modo --stats).</summary>
    public IEnumerable<string> StatsLines()
    {
        long total = (long)_world.Width * _world.Height;
        yield return $"Seed {_world.Config.Seed} | {_world.Width}x{_world.Height} | spawn {_world.SpawnPoint}";
        yield return "Terreno: " + string.Join(" | ", Enum.GetValues<TerrainType>()
            .Select(t => $"{Palette.TerrainName(t)} {(100.0 * _world.CountTerrain(t) / total).ToString("0.0", CultureInfo.InvariantCulture)}%"));
        foreach (var line in NodeCountLines()) yield return line;
    }

    // ------------------------------------------------------------ console util

    private static void HudLine(string text, int width)
    {
        int max = Math.Max(1, width - 1);
        Console.ResetColor();
        Console.WriteLine(text.Length > max ? text[..max] : text.PadRight(max));
    }

    private static (int W, int H) WindowSize()
    {
        try
        {
            int w = Console.WindowWidth, h = Console.WindowHeight;
            return w > 0 && h > 0 ? (w, h) : (120, 30);
        }
        catch (IOException) { return (120, 30); }
    }

    private static void SafeClear()
    {
        try { Console.Clear(); } catch (IOException) { }
    }

    private static void SafeHome()
    {
        try { Console.SetCursorPosition(0, 0); } catch (Exception) { SafeClear(); }
    }
}
