| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. A vida de um frame e a simulação

## O loop

O MonoGame chama `Update` 60 vezes por segundo (`IsFixedTimeStep`). Um frame acontece assim:

1. `InputState` tira uma foto dos dispositivos.
2. `PlayScene` pede um `ParasiteCommand` ao controle.
3. `World.Update` avança a simulação em 1/60 s.
4. Os eventos do passo viram sons e partículas.
5. `Draw` pinta o estado atual. Ele nunca o altera.

A ordem dentro de `World.Update` é fixa: batimento, parasita, busca de caminhos, células
imunes, tiros, biomassa, infecção, remoção, diretor. Objetos mortos são apenas marcados
durante o passo e removidos no fim, porque remover itens de uma lista enquanto ela é
percorrida é uma fonte clássica de bugs.

Um passo nunca passa de 1/30 s. Se o computador engasga, o jogo fica lento por um instante em
vez de teleportar todos através das paredes.

## Movimento que não depende da taxa de frames

O parasita se aproxima da velocidade desejada aos poucos:

```csharp
Velocity = Vector2.Lerp(target, Velocity, MathF.Exp(-Responsiveness * deltaSeconds));
```

Por que não `Velocity += (target - Velocity) * 0.2f`? Porque rodar isso duas vezes na metade
do tempo dá outro resultado. A exponencial não: `exp(-14/60)` aplicada duas vezes é igual a
`exp(-14/30)` aplicada uma vez. Com responsividade 14, o parasita chega a 90% da velocidade
máxima em `ln(10) / 14 = 0,16` segundo: rápido, mas não robótico.

O empurrão nos inimigos e a câmera usam a mesma fórmula.

## Paredes

O mapa é uma grade de blocos de 64 unidades. Para colidir um círculo com uma parede:

1. Olhe só os blocos que o círculo pode tocar.
2. Em cada bloco sólido, ache o ponto mais próximo do centro (`Vector2.Clamp`).
3. Se esse ponto está mais perto que o raio, empurre o círculo para fora na linha entre eles.

A parede **mais próxima** é resolvida primeiro. Em uma parede reta feita de vários blocos,
corrigir o mais próximo também corrige os vizinhos, então o círculo desliza sem prender em
emendas invisíveis.

## Tiros e subpassos

Um tiro viaja a 640 unidades/s, ou 10,7 unidades por passo. O raio dele é 6. Movê-lo de uma
vez poderia pular a quina de uma parede, então cada passo é dividido em dois: 5,3 unidades é
menos que o raio, e nada pode ser pulado. Esse problema se chama *tunneling*.

## Veneno: um motivo para parar de atirar

Sem limite, a melhor estratégia seria segurar o tiro para sempre, e um botão que está sempre
apertado não é uma decisão. Cada disparo usa 5% do veneno, então a barra cheia dá 20 disparos,
ou cerca de 5 segundos.

| Situação | O que acontece |
|---|---|
| Para de atirar | Após 0,4 s o veneno começa a voltar; do zero ao cheio leva 2 s |
| Zera | O tiro trava até 30% voltar, cerca de 1 s |

A trava é a parte importante. Se o tiro voltasse na primeira gota, segurar o botão continuaria
funcionando, só que mais devagar. Munição no chão foi evitada de propósito: um jogador sem
munição na frente de um guardião não tem mais o que fazer.

`TriggerRhythm` dá a mesma paciência ao modo só teclado e ao piloto automático. Ele descansa
abaixo de 10% e volta a atirar acima de 75%. Usar dois limites em vez de um se chama
*histerese*; com um só, o tiro ficaria gaguejando em volta dele.

## Correntezas

`Current` é uma função pura: entram posição e tempo, sai velocidade. Ela não guarda estado,
então o desenho também pode chamá-la, e as partículas que você vê sempre se movem para onde
você é empurrado.

| Tipo | Movimento |
|---|---|
| Steady | Constante, para a direita |
| Pulse | Do centro para fora, no último quarto de cada batimento |
| Breath | Uma onda senoidal, para baixo e para cima; na média, não move nada |

O parasita sente 100% da correnteza, e as células imunes e a biomassa, 50%. Os tiros a
ignoram, para a mira continuar previsível.

## Achar o jogador: uma busca para todos

Com 18 inimigos, 18 buscas de caminho por frame seriam desperdício. `FlowField` inverte o
problema: uma única busca em largura começa no **parasita** e escreve a distância em cada
bloco. Cada inimigo só vai para o vizinho de menor número.

```
4 3 2 3        # = tecido
3 # 1 2        0 = parasita
2 1 0 1
```

A busca só roda de novo quando o parasita muda de bloco. Inimigos com visão livre pulam essa
etapa e vão em linha reta, o que parece mais natural.

Passos na diagonal exigem os dois blocos laterais abertos. Sem essa verificação, as células
tentariam cortar as quinas e ficariam presas.

## Comportamentos

| Comportamento | Célula | O que aprender com ele |
|---|---|---|
| Chase | Neutrófilo, macrófago | O mesmo código, números diferentes |
| Attach | Anticorpo | Uma ameaça que tira velocidade em vez de vida |
| Shoot | Célula T | Fica parada em uma faixa de distâncias; com uma única distância ideal, ela tremeria |
| Burst | Mastócito | Sempre avisa por 0,75 s e também fere o próprio lado |
| Guard | Guardião | Uma lista de ataques em ordem fixa, para o jogador poder aprender |

Guardiões com menos de metade da vida esperam 35% menos entre os ataques. Antes de uma
investida, eles param por 0,6 s, piscam e mostram a direção: um ataque forte é justo quando
pode ser lido.

Cada guardião abre a luta com um golpe exclusivo, pensado em torno de uma pergunta:

| Guardião | Golpe exclusivo | A pergunta que ele faz |
|---|---|---|
| Neutrófilo Gigante | Três redes que tiram metade da velocidade, 0,6 s após cair | Você sai a tempo? |
| Macrófago Cardíaco | Um anel de tiros em cada um dos próximos dois batimentos | Você segue um ritmo? |
| Célula de Poeira | Bolas lentas que se quebram em 7 tiros | Você olha duas ameaças ao mesmo tempo? |
| Sentinela de Peyer | Quatro anticorpos arremessados | Você limpa a tela rápido? |
| Célula de Kupffer | Sucção por 1,7 s, mais fraca que a sua velocidade | Você nada para o outro lado? |
| Micróglia Suprema | Dois ataques ao mesmo tempo abaixo de metade da vida | Você combina tudo? |

O anel do Macrófago Cardíaco não tem um relógio próprio: ele espera o mesmo `HeartBeat` que
empurra o jogador. Na sobrevivência, a arena pode não ter pulso, então um temporizador de
1,2 s o substitui.

## Proteção após o dano

Depois de um golpe, o parasita não pode ser ferido por 0,55 s e fica piscando. Sem isso,
encostar em um grupo de cinco neutrófilos seria levar cinco golpes em um frame. O ácido é a
exceção: ele queima continuamente, senão ficar dentro dele viraria um escudo contra todo o
resto.

Anterior: [1. Arquitetura](../01-architecture/README.pt-BR.md) · Próximo: [3. Receitas](../03-how-to/README.pt-BR.md)
