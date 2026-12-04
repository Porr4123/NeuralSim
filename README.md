# NeuralSim

Simulador para treinar redes neurais (C# / .NET 8).

## Estrutura
- `src/NeuralSim.Core` - mundo, terreno, recursos, colisão. Sem renderização: roda headless (treino acelerado).
- `src/NeuralSim.Play` - versão jogável de console (modo explorador, física livre 2D) para testar o ambiente.

## Rodar
```
dotnet run --project src/NeuralSim.Play
dotnet run --project src/NeuralSim.Play -- --seed 42 --size 300x300 --at 150,150
dotnet run --project src/NeuralSim.Play -- --stats --focus 3     # só imprime o mapa geral destacando o Metal
```
Controles: WASD/setas = impulso (um toque ~ 1 célula, segurar acelera até 6 células/s),
E/Espaço = coletar o que está à sua frente, M = mapa geral (teclas 1-7 destacam um recurso),
F = +1000 ticks, R = novo mundo, Q = sair. O mundo roda em tempo real, 30 ticks/s.

## O mundo
- Grade de **1000x1000 células** (padrão; gerar leva ~2,5 s). Mesma seed + mesma config = mesmo mundo.
- Terreno: água, areia, grama, rocha. Sempre um único continente; o spawn fica perto do centro.
- Nós (`NodeType`) e o que cada coleta rende (tudo em `NodeCatalog.cs`):

| Nó | Cada coleta | Coletas | Rebrota |
|---|---|---|---|
| Árvore | 10 Madeira | 20 | 3000 ticks |
| Pedra | 15 Pedra | 20 | 6000 |
| Metal | 50%: 3-5 Metal / 50%: 5-8 Pedra | 25 | 9000 |
| Enxofre | 50%: 3-5 Enxofre / 50%: 5-8 Pedra | 25 | 9000 |
| Petróleo | **não coletável** (precisa de bomba) | - | - |
| Arbusto de laranja | 4-5 Laranja | 1 | 4000 |
| Arbusto de tomate | 4-5 Tomate | 1 | 4000 |

Laranja e Tomate ainda não têm função. Todo nó ocupa uma célula e bloqueia a passagem.

## Posição contínua x grade
O mundo guarda dados por **célula** (`Vec2i`), mas quem se move (humano ou bot) tem **posição contínua** (`Vec2f`):
1.0 = 1 célula, e a célula (cx, cy) cobre [cx, cx+1) x [cy, cy+1). O mundo só informa o que é sólido
(fora do mapa, água, célula com nó); a velocidade/atrito ficam com quem se move.

## Usar o Core em código (treino headless)
```csharp
var world = World.Generate(new WorldConfig { Seed = 123 });      // 1000x1000
world.Step();                                                     // avança 1 tick

// Movimento: caixa de meia-largura 0.35 que para e desliza nas paredes
Vec2f pos = world.MoveBox(oldPos, velocity * dt, 0.35f, out bool hitX, out bool hitY);
Vec2i cell = World.CellOf(pos);

// Coleta: UMA coleta na célula; 'gained' é indexado por ResourceType
var gained = new int[ResourceCatalog.Count];
if (world.Harvest(cell, gained))
    inventory[(int)ResourceType.Metal] += gained[(int)ResourceType.Metal];
```
