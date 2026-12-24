| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Design da campanha

## Uma ideia nova por órgão

Cada órgão muda **uma** coisa, para o jogador aprendê-la antes da próxima.

| Órgão | Mapa | O que muda | Inimigo novo | Guardião |
|---|---|---|---|---|
| Corrente sanguínea | Cavernas abertas | Uma correnteza leve | Neutrófilo, anticorpo | Neutrófilo Gigante |
| Coração | Quatro câmaras | Os batimentos empurram para fora | Macrófago | Macrófago Cardíaco |
| Pulmões | Cavernas | A correnteza muda de direção | Célula T | Célula de Poeira |
| Intestinos | Corredores dobrados | Poças de ácido | Mastócito | Sentinela de Peyer |
| Fígado | Cavernas densas | Nuvens de toxina | Todos juntos | Célula de Kupffer |
| Cérebro | Cavernas abertas | Pulsos lentos e toxinas | Todos juntos | Micróglia Suprema |

Cada guardião tem corpo, tamanho e golpe exclusivos
([capítulo 2](../02-simulation/README.pt-BR.md#comportamentos)). O primeiro alterna só dois
ataques; o último tem cinco e, quando fraco, usa dois por vez.

## Mapas a partir de um número

Os mapas não são desenhados à mão nem salvos. `OrganGenerator` os constrói a partir de uma
seed:

```csharp
MapSeed = campaignSeed + (int)organ * 7919
```

A mesma campanha tem sempre os mesmos órgãos, então uma derrota ensina algo sobre o mapa.
Reiniciar a campanha sorteia outra seed. Os inimigos usam uma seed diferente, nova a cada
tentativa: o mapa é conhecido, mas a luta não.

**As cavernas** usam um autômato celular. Cada bloco começa como tecido com chance de cerca de
40%. Depois, quatro vezes, cada bloco vira o que a maioria da sua vizinhança 3x3 é. O ruído
aleatório derrete em cavernas suaves.

**O coração** é construído com regras: uma cruz de tecido forma quatro câmaras, e cada braço da
cruz tem uma válvula. **Os intestinos** são dobras horizontais com a passagem alternando entre
direita e esquerda, mais um atalho estreito em cada uma.

Depois de construir, o gerador garante que o mapa é justo:

- Bolsões que ninguém alcança são preenchidos.
- Mapas com menos de 40% de área aberta são descartados, e outro é construído.
- As células a infectar são posicionadas com *farthest-point sampling*: cada uma vai para o
  lugar mais distante da entrada e das outras, então o órgão inteiro importa.
- Uma zona só é aceita se todas as células ainda podem ser alcançadas **sem tocar em nenhuma
  zona**. Um perigo que não dá para evitar é um imposto, não um desafio.

`OrganGeneratorTests` verifica isso em 150 seeds de cada órgão.

## Evolução

As melhorias custam 40, 90 e 170 de biomassa, ou seja, 300 pelos três níveis e 1.800 por tudo.
A biomassa vem das células destruídas, das células infectadas, dos guardiões e de pedaços
espalhados pelo mapa.

Duas decisões evitam frustração:

- Uma derrota mantém **metade** da biomassa, então uma tentativa perdida ainda facilita a
  próxima.
- Uma vitória coleta tudo que ainda flutua no mapa.

`ParasiteStats.From(genome)` sempre recalcula as habilidades a partir dos níveis. Nada é
somado a um valor guardado, então nenhum bônus é aplicado duas vezes.

## Sobrevivência

A sobrevivência começa sem melhorias, para todo recorde ser conquistado do mesmo jeito. As
ondas têm `4 + 2 x onda` células (60 no máximo), e cada onda soma 15% de vida e 8% de dano. As
melhorias acabam após 18 escolhas, mas as ondas continuam crescendo: toda partida um dia
termina.

Todos os órgãos têm a mesma força base aqui (`OrganCatalog.ForSurvival`); só mudam o mapa, a
correnteza e as zonas.

## Equilíbrio por simulação

`AutoPilot` joga com três perfis que diferem em erro de mira, tempo de reação e cautela. O
iniciante também segura o tiro o tempo todo e fica sem veneno. Cada perfil jogou 60 campanhas, comprando melhorias quando podia e tentando de novo até 12 vezes.
A tabela mostra as vitórias na primeira tentativa e, entre parênteses, em todas as tentativas:

| | Iniciante | Médio | Experiente |
|---|---|---|---|
| Corrente sanguínea | 88% (88%) | 92% (92%) | 97% (97%) |
| Coração | 53% (68%) | 92% (92%) | 85% (87%) |
| Pulmões | 45% (50%) | 67% (72%) | 87% (88%) |
| Intestinos | 40% (52%) | 67% (71%) | 75% (78%) |
| Fígado | 28% (40%) | 60% (65%) | 70% (73%) |
| Cérebro | 12% (24%) | 40% (44%) | 58% (55%) |
| Sobrevivência: mediana de ondas | 4 | 11 | 22 |

Como ler:

- O primeiro órgão é fácil até para o iniciante, os do meio são parecidos entre si e o cérebro é claramente o mais difícil.
- Nenhum perfil ficou preso: todas as campanhas foram concluídas.
- Pilotos automáticos não são pessoas. Eles nunca exploram por diversão e desviam sem
  antecipar. Os números mostram se um órgão é mais difícil que outro, não a sensação de jogar.

As simulações também acharam um problema real. No começo, o ácido podia fechar um corredor do
intestino por completo, e o piloto automático morria tentando passar. A garantia de um caminho
limpo nasceu ali.

## Modo debug

Em builds Debug (o padrão do `dotnet run`), **F9** vence a fase atual da campanha e **F10**
perde qualquer partida. As duas teclas chamam `World.Finish`, o mesmo caminho de um fim real,
então o resultado, o save e a cena final podem ser testados em segundos. Builds Release as
ignoram.

Anterior: [3. Receitas](../03-how-to/README.pt-BR.md) · Próximo: [5. Áudio](../05-audio/README.pt-BR.md)
