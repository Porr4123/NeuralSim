using System.Text;
using NeuralSim.Core.Maths;
using NeuralSim.Core.Worlds;
using NeuralSim.Play;

// Uso: dotnet run --project src/NeuralSim.Play -- [--seed N] [--size LxA] [--at X,Y] [--stats [--focus 1-7]]
//   --size LxA : tamanho do mundo (padrão 1000x1000; mínimo 16x16)
//   --at X,Y   : começa na célula X,Y em vez do spawn (útil num mundo grande)
//   --stats    : não abre o jogo; só imprime estatísticas e o mapa geral (útil p/ testar a geração)
//   --focus N  : com --stats, destaca no mapa o recurso N (1 Árvore ... 7 Arbusto de tomate)

Console.OutputEncoding = Encoding.UTF8;

var config = new WorldConfig();
Vec2i? start = null;
bool statsOnly = false;
NodeType? focus = null;

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--seed" when i + 1 < args.Length && int.TryParse(args[i + 1], out int seed):
            config = config with { Seed = seed };
            i++;
            break;

        case "--size" when i + 1 < args.Length:
            var size = args[++i].Split('x', 'X');
            if (size.Length == 2 && int.TryParse(size[0], out int w) && int.TryParse(size[1], out int h))
            {
                // O relevo acompanha o tamanho: em mundos menores, formas menores.
                float scale = config.TerrainScale * Math.Min(w, h) / Math.Min(config.Width, config.Height);
                config = config with { Width = w, Height = h, TerrainScale = Math.Max(6f, scale) };
            }
            break;

        case "--at" when i + 1 < args.Length:
            var at = args[++i].Split(',');
            if (at.Length == 2 && int.TryParse(at[0], out int ax) && int.TryParse(at[1], out int ay))
                start = new Vec2i(ax, ay);
            break;

        case "--stats":
            statsOnly = true;
            break;

        case "--focus" when i + 1 < args.Length && int.TryParse(args[i + 1], out int f) && f is >= 1 and <= 7:
            focus = (NodeType)(f - 1);
            i++;
            break;
    }
}

try
{
    Console.WriteLine($"Gerando mundo {config.Width}x{config.Height} (seed {config.Seed})...");
    var game = new ExplorerGame(config, start);

    if (statsOnly)
        game.ShowOverview(interactive: false, focus);
    else
        game.Run();
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}
return 0;
