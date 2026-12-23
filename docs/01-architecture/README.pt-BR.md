| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Arquitetura

O jogo separa **o que acontece** de **como aparece e soa**. Este capítulo mostra onde cada
parte fica e por quê.

## A regra central

`Core/` contém as regras do jogo e nunca referencia o MonoGame. Ele usa só tipos do .NET,
como `System.Numerics.Vector2`. As dependências apontam para o Core, nunca para fora dele.

```
Input ──► Scenes ──► Core ◄── Rendering
             │         │
             ▼         ▼ eventos
           Audio ◄── RunEffects
```

O que isso traz:

- **Testes sem janela.** `WorldTests` cria uma sala com um inimigo e verifica o que acontece
  após meio segundo de jogo.
- **Simulações.** Centenas de campanhas rodam em minutos, e foi assim que a
  dificuldade foi ajustada ([capítulo 4](../04-campaign/README.pt-BR.md#equilíbrio-por-simulação)).
- **Foco.** Para mudar uma regra, você nunca precisa ler código de desenho.

## Pastas

| Pasta | Conteúdo |
|---|---|
| `Core/` | `World` (uma partida), `Parasite`, tiros, biomassa, células-alvo |
| `Core/Organs/` | Regras de cada órgão, gerador de mapas, correntezas, busca de caminhos |
| `Core/Immunity/` | Células imunes, guardiões e seus comportamentos |
| `Core/Directors/` | Quem decide as chegadas e a vitória: campanha ou sobrevivência |
| `Core/Evolution/` | Melhorias e progresso da campanha |
| `Core/Controllers/` | Interface dos controles, mira automática e piloto automático |
| `Core/Events/` | Barramento e lista de eventos |
| `Scenes/` | Uma classe por tela, mais os efeitos e o HUD da partida |
| `Rendering/` | Tela virtual, câmera, desenho, temas, captura |
| `Input/`, `Audio/`, `UI/`, `Localization/`, `Settings/` | Serviços de apoio |
| `ParasiteGame.cs` | Raiz de composição: cria e conecta tudo |

## Eventos: falar sem saber quem ouve

`World` não toca sons. Ele publica fatos:

```csharp
_events.Publish(new CellInfected(target.Position, infected, total));
```

`RunEffects` ouve e transforma o fato em som, partículas e mensagem. Adicionar uma reação
nunca toca na simulação. É a mesma ideia dos eventos de domínio de uma aplicação de
negócios, com uma diferença: aqui eles são síncronos e vivem só durante uma partida.

As cenas assinam em `Enter` e cancelam em `Exit`. Esquecer a segunda parte tocaria cada som
duas vezes ao voltar da tela de opções.

## Diretores: uma simulação, dois modos

Campanha e sobrevivência compartilham movimento, combate e inimigos. Elas diferem em duas
perguntas: quando os inimigos aparecem e quando a partida termina? Essas perguntas são de um
`IDirector`:

- `InfectionDirector` cria inimigos por tempo, envia o guardião após a última célula e
  encerra a partida quando ele morre.
- `WaveDirector` cria inimigos por ondas e para a simulação (`IsWaiting`) enquanto o jogador
  escolhe uma melhoria.

Um modo novo é um diretor novo. Não existe `if (mode == Survival)` dentro de `World`.

## Controles: intenções, não ações

Um controle responde a uma pergunta por passo: o que você quer fazer?

```csharp
public readonly record struct ParasiteCommand(Vector2 Move, Vector2 Aim, bool Fire);
```

Teclado, mouse, gamepad e piloto automático devolvem o mesmo comando. `World` aplica os
limites de velocidade e de cadência, então nenhum dispositivo leva vantagem e o piloto
automático não consegue trapacear. Os controles recebem um `IWorldView`, uma interface
somente leitura: podem olhar, mas não mexer.

## Dados em vez de condições

O coração não é uma classe. É uma linha em `OrganCatalog` com estilo de mapa, correnteza,
inimigos e guardião. A simulação lê os números e nunca pergunta em qual órgão está. Inimigos
(`EnemyCatalog`), guardiões (`GuardianSpec`) e melhorias funcionam do mesmo jeito.

Variações temporárias usam `with`, que copia um record imutável:

```csharp
Get(id) with { EnemyHealth = 0.8f, EnemyDamage = 0.65f }
```

## Comparação com uma aplicação de negócios

| Aplicação de negócios | Este jogo |
|---|---|
| Espera requisições | Roda 60 vezes por segundo, com ou sem entrada |
| Banco de dados e repositórios | Dois pequenos arquivos JSON |
| Contêiner de injeção de dependência | Cerca de dez linhas de `new` em `ParasiteGame.LoadContent` |
| Eventos de domínio, muitas vezes assíncronos | Eventos síncronos dentro de um passo |

Um entity component system (ECS) não foi usado. Ele compensa com milhares de objetos; aqui
há no máximo algumas dezenas.

Próximo: [2. A vida de um frame e a simulação](../02-simulation/README.pt-BR.md)
