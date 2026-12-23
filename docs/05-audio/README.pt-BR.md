| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Áudio

O jogo não tem arquivos de som. Tudo é calculado quando ele abre.

## Um som é uma lista de números

`ToneGenerator` cria 44.100 números por segundo. Cada efeito é uma onda com três decisões:

- **Forma:** ondas quadradas zumbem, ondas triangulares são suaves. A maioria dos efeitos usa
  triângulos.
- **Deslize de frequência:** subir soa positivo, descer soa negativo. O tiro cai de 620 para
  380 Hz; uma célula infectada sobe de 330 para 880 Hz.
- **Envelope:** um ataque de 4 ms evita um estalo no início, e depois o volume diminui.

```csharp
Add(SoundCue.CellInfected, ToneGenerator.Generate(330f, 880f, 0.35f, Waveform.Triangle, 0.4f));
```

## Tocar dezenas de sons sem virar barulho

Com três tiros por vez e muitos inimigos, os sons se acumulam. `RunEffects` faz três coisas:

- O mesmo som não se repete dentro de 45 ms.
- O som vem do lado em que aconteceu (panorama estéreo).
- O tiro muda um pouco de tom a cada vez, para não soar como uma máquina.

## Sons que carregam informação

- O batimento toca exatamente quando o empurrão começa: você pode reagir olhando para outra
  coisa.
- O tom que sobe no pavio do mastócito e na investida do guardião significa "saia daí".

## A música do menu

`MenuTheme` é um loop original de 16 compassos, escrito como dados: notas com instrumento,
altura, início e duração. `SongRenderer` a transforma em amostras.

- 92 BPM em mi menor, um clima escuro e calmo.
- Bumbo e baixo fazem o "tum-tum" de um coração. Na parte do meio o coração para, e só ficam a
  melodia e os acordes.
- A melodia usa só cinco notas (mi, sol, lá, si, ré). Elas nunca brigam entre si.
- Nada passa do sol 5 (784 Hz), e um filtro passa-baixa suaviza o resultado.

Notas que soam além do fim continuam no começo, então o loop não tem buraco. Durante as
partidas a música some aos poucos e abre espaço para os efeitos.

`MusicTests` protege essas decisões: faixa das notas, escala, compassos completos e volume
seguro.

Anterior: [4. Design da campanha](../04-campaign/README.pt-BR.md) · Voltar ao [README](../../README.pt-BR.md)
