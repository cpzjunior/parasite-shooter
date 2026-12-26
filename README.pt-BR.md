| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Parasite Shooter: Microscopic Menace

Um jogo de tiro visto de cima, feito com MonoGame (C#/.NET). Você é um parasita. Atravesse
seis órgãos, infecte as células deles, sobreviva ao sistema imunológico e domine o hospedeiro.

Este é um **jogo didático**, feito com a skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
o código é todo documentado, e a [documentação](#aprenda-com-o-código) explica como e por
que ele foi construído assim.

## Recursos

- **Seis órgãos, seis regras:** a corrente sanguínea arrasta, o coração empurra a cada
  batimento, os pulmões inspiram e expiram, os intestinos escondem ácido, o fígado deixa
  você lento com toxinas e o cérebro combina tudo.
- **Um sistema imunológico baseado em biologia real:** neutrófilos perseguem, anticorpos
  grudam em você, macrófagos aguentam muito dano, células T atiram e mastócitos explodem.
- **Seis guardiões:** cada órgão tem um chefe com corpo e golpe exclusivos.
- **Veneno limitado:** segurar o tiro gasta o veneno, e ficar sem ele trava os seus tiros por
  um instante. Escolher quando atirar importa.
- **Evolução:** colete biomassa e gaste em seis melhorias com três níveis cada.
- **Sobrevivência:** ondas infinitas, uma melhoria após cada onda, um guardião a cada cinco
  ondas e um recorde para bater.
- **Mapas gerados:** cada campanha tem os seus próprios órgãos, reconstruídos a partir de um
  único número.
- **Opções:** 5 idiomas (English, Português, Español, Italiano, Deutsch); volumes geral, da
  música e dos efeitos; teclado e mouse, só teclado (mira automática) ou gamepad; tela
  cheia; 4 temas de cores; cor do parasita; e um botão para o tremor da tela.
- **Nenhum arquivo de imagem ou som:** a arte é feita de círculos e linhas, e todo o áudio é
  sintetizado no código.

## Screenshots

> As capturas mostram o jogo em inglês; troque o idioma em **Opções**.

<table>
<tr>
<td align="center"><img src="docs/media/images/infection.png" alt="Infectando uma célula nos intestinos"><br><sub>Infectando uma célula nos intestinos</sub></td>
<td align="center"><img src="docs/media/images/acid.png" alt="Mastócitos entre poças de ácido"><br><sub>Mastócitos entre poças de ácido</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/guardian.png" alt="O guardião dos intestinos"><br><sub>O guardião dos intestinos</sub></td>
<td align="center"><img src="docs/media/images/survival-upgrade.png" alt="Sobrevivência: escolha de uma melhoria"><br><sub>Sobrevivência: escolha de uma melhoria</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/menu.png" alt="Menu principal"><br><sub>Menu principal</sub></td>
<td align="center"><img src="docs/media/images/campaign.png" alt="Campanha"><br><sub>Campanha</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/evolution.png" alt="Evolução"><br><sub>Evolução</sub></td>
<td align="center"><img src="docs/media/images/result.png" alt="Resultado"><br><sub>Resultado</sub></td>
</tr>
</table>

## Vídeos

> **Nota:** os vídeos não têm som. O MonoGame não expõe o áudio mixado, então o gravador do jogo (F3) captura só a imagem.

Clique em uma imagem para abrir o vídeo.

<table>
<tr>
<td align="center"><a href="docs/media/videos/video-20261224-145254.mp4"><img src="docs/media/images/video-bloodstream.png" alt="Corrente sanguínea: as primeiras infecções"></a><br><sub>▶ Corrente sanguínea: as primeiras infecções</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-145408.mp4"><img src="docs/media/images/video-guardian.png" alt="A luta contra o Neutrófilo Gigante"></a><br><sub>▶ A luta contra o Neutrófilo Gigante</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-145446.mp4"><img src="docs/media/images/video-heart.png" alt="Coração: macrófagos, anticorpos e o veneno acabando"></a><br><sub>▶ Coração: macrófagos, anticorpos e o veneno acabando</sub></td>
</tr>
</table>

## Requisitos

O jogo de desktop só precisa do [.NET 10 SDK](https://dotnet.microsoft.com/download). As outras
versões são opcionais:

| Versão | Projeto | MonoGame | O que instalar além do .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/ParasiteShooter` | DesktopGL 3.8.6.1 | Nada |
| Navegador | `src/ParasiteShooter.Web` | WebGL2 3.8.7-preview.1 (uma prévia) | Workload `wasm-tools` |
| Android 9 ou mais novo | `src/ParasiteShooter.Android` | Android 3.8.6.1 | Workload `android`, Android SDK e um JDK |

Os comandos estão em [Gerar as versões de navegador e Android](docs/03-how-to/README.pt-BR.md#gerar-as-versões-de-navegador-e-android).

## Executar

```bash
dotnet tool restore
dotnet run --project src/ParasiteShooter
dotnet test
```

## Como jogar

| | Teclado + mouse | Só teclado | Gamepad | Toque |
|---|---|---|---|---|
| Mover | WASD ou setas | WASD ou setas | Analógico esquerdo | Polegar esquerdo, em qualquer ponto da metade esquerda |
| Mirar | Mouse | Automático | Analógico direito | Automático, ou o polegar direito na metade direita |
| Atirar | Botão esquerdo ou Espaço | Automático | Empurre o analógico direito | Automático, ou enquanto o polegar direito empurra |
| Menus | Setas, Enter, Esc ou mouse | Setas, Enter, Esc | Direcional, A, B | Botões na tela, ou dois toques na linha |
| Pausa | Esc ou P | Esc ou P | Start | Botão no alto |

| Tecla | Ação |
|---|---|
| F2 | Salva uma captura de tela |
| F3 | Inicia ou para a gravação de um vídeo (precisa do ffmpeg) |
| F11 ou Alt+Enter | Tela cheia |

1. Encontre as células marcadas; o mapa no canto mostra onde estão.
2. Fique dentro do anel até a célula ser infectada. O progresso nunca se perde, então recue
   quando precisar. Uma célula infectada também cura você.
3. Com todas as células infectadas, o guardião aparece. Derrote-o para conquistar o órgão.
4. Olhe a barra roxa. Ela dá 20 disparos e enche quando você para de atirar; se zerar, você só
   volta a atirar quando 30% recarregar. No modo só teclado, esse ritmo é automático.
5. Gaste a biomassa em **Evoluir**. Depois de uma derrota, você mantém metade do que coletou.

Em builds Debug, **F9** vence a fase atual da campanha e **F10** perde qualquer partida
([detalhes](docs/04-campaign/README.pt-BR.md#modo-debug)).

## Aprenda com o código

| Capítulo | O que você vai aprender |
|---|---|
| [1. Arquitetura](docs/01-architecture/README.pt-BR.md) | Camadas, a regra "o Core não conhece o MonoGame", eventos, padrões |
| [2. A vida de um frame e a simulação](docs/02-simulation/README.pt-BR.md) | Game loop, movimento, colisões, busca de caminhos, comportamento dos inimigos |
| [3. Receitas](docs/03-how-to/README.pt-BR.md) | Adicionar um órgão, um inimigo, uma melhoria, um texto, um som; captura e release |
| [4. Design da campanha](docs/04-campaign/README.pt-BR.md) | Mapas gerados, órgãos como dados, evolução, equilíbrio por simulação |
| [5. Áudio](docs/05-audio/README.pt-BR.md) | Como sons e música são sintetizados sem arquivos |

Regras garantidas pelo build: warnings são erros, sem implicit usings, nullable reference
types e **documentação XML obrigatória** em todo membro público.

## Release

`scripts/publish.ps1` roda os testes e gera um pacote autocontido por sistema em
`artifacts/release/<versão>/` ([detalhes](docs/03-how-to/README.pt-BR.md#publicar-uma-release)).

## Contribuição e licença

Contribuições são bem-vindas: veja o [CONTRIBUTING](CONTRIBUTING.pt-BR.md). O código está
sob a [licença MIT](LICENSE).

## Créditos

Conceito original:
[Parasite Shooter: Microscopic Menace](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/parasite-shooter-microscopic-menace),
do repositório [project-ideas](https://github.com/cpzjunior/project-ideas).

Fontes: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) e Anonymous Pro
(Mark Simonson), ambas sob a SIL Open Font License (veja `src/ParasiteShooter/Content/Fonts`).
Música e efeitos sonoros: originais, gerados pelo código do jogo.
