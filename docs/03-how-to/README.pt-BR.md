| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. Receitas

Guias passo a passo para as mudanças mais comuns, com os arquivos que cada uma toca.

## Adicionar um órgão

1. Adicione um valor a `OrganId` (`Core/Organs/OrganId.cs`). A ordem é a da campanha.
2. Adicione as regras dele a `OrganCatalog.All`, na mesma posição.
3. Adicione a cor dele a `OrganPalette.Create` em `Rendering/Themes.cs`.
4. Adicione `organ.{Id}`, `.story`, `.rule`, `.science` e `guardian.{Guardian.Id}` a todos os
   arquivos de idioma.
5. Rode `dotnet test`: os testes verificam a ordem, os mapas e os textos.
6. Simule a dificuldade ([abaixo](#ajustar-a-dificuldade)).

`MenuTop` e a altura das linhas em `CampaignScene` comportam seis órgãos; um sétimo precisa de
linhas menores.

## Adicionar uma célula imune

1. Adicione um valor a `EnemyKind` e os números dela a `EnemyCatalog`. Se um `EnemyBehavior`
   existente serve, a simulação está pronta.
2. Para um comportamento novo, adicione um valor a `EnemyBehavior` e um método a
   `ImmuneSystem`.
3. Dê a ela uma cor e uma **forma** em `Rendering/CellDrawing.cs`. Só a cor não basta: muita
   gente não distingue algumas cores.
4. Adicione-a aos `Spawns` de algum órgão e a `Arrivals` em `WaveDirector`.
5. Escreva um teste em `WorldTests` para o que ela tem de especial.

## Criar um guardião

Guardiões são uma linha de dados:

```csharp
new GuardianSpec("DustCell", 130f, 70f, 2.5f,
    new[] { GuardianAttack.Dust, GuardianAttack.Fan, GuardianAttack.Summon }, Radius: 56f)
```

Os valores são identificador, vida, velocidade, segundos entre ataques, a lista de ataques e o
tamanho. Para um ataque novo, adicione um valor a `GuardianAttack` e um caso a
`ImmuneSystem.StartAttack`.

Para um corpo próprio, adicione a cor dele a `CellDrawing.ColorOf(GuardianSpec)` e um caso a
`CellDrawing.DrawGuardian`. Sem isso, ele recebe a ameba vermelha com espinhos.

## Adicionar uma melhoria

1. Adicione um valor a `UpgradeKind`.
2. Aplique-o em `ParasiteStats.From`. Se nenhum número existente serve, adicione um a
   `ParasiteStats` e use-o em `World`.
3. Adicione `upgrade.{Kind}` e `upgrade.{Kind}.help` a todos os arquivos de idioma.

A tela de evolução e as escolhas da sobrevivência a mostram automaticamente.

## Adicionar uma tela

1. Crie uma classe em `Scenes/` que deriva de `Scene`.
2. Monte um `Menu` no construtor e implemente `Update` e `Draw`.
3. Abra-a com `Services.Scenes.Switch(new MyScene(Services))`.

`SurvivalScene` é um bom exemplo pequeno.

## Adicionar um texto ou um idioma

- **Texto:** adicione a chave aos cinco arquivos de `Content/Lang/` e use
  `Text.Get("my.key")`, ou `Text.Format` para marcadores `{0}`.
- **Idioma:** copie `en.json`, traduza os valores e registre o idioma em
  `Localization/LanguageCatalog.cs`.

As fontes só têm caracteres Latin-1. O tamanho dos textos varia entre idiomas: use
`Renderer.DrawFitted` para uma linha e `Renderer.DrawWrapped` para parágrafos.

## Adicionar uma opção

1. Adicione a propriedade a `Settings/GameSettings.cs` e valide-a em `Sanitize`.
2. Adicione a `Scenes/GameServices.cs` um método que a altera, aplica e salva.
3. Adicione uma linha a `Scenes/OptionsScene.cs` e o texto dela aos arquivos de idioma.

## Adicionar um som

1. Adicione um valor a `SoundCue` e sintetize-o no construtor de `AudioService`.
2. Toque-o em `Scenes/RunEffects.cs`, na reação ao evento certo.

## Ajustar a dificuldade

Não ajuste só pela sensação. O `Core/` não precisa de janela, então um pequeno programa de
console pode incluir os arquivos dele e jogar centenas de partidas:

```csharp
var rules = OrganCatalog.Get(OrganId.Heart);
var world = new World(rules, OrganGenerator.Generate(rules, seed), genome,
    new InfectionDirector(), new EventBus(), seed);
var pilot = new AutoPilot(PilotProfile.Average, seed);
while (world.Phase == RunPhase.Playing)
{
    world.Update(1f / 60f, pilot.GetCommand(world, 1f / 60f));
}
```

A quantidade de tiros é outra alavanca: `VenomPerVolley`, `RechargeDelaySeconds` e
`RecoveredVenom` em `Core/Parasite.cs`, e `RechargeSeconds` em `ParasiteStats.Base`.

Mude **um** número, rode as mesmas seeds e compare. Os resultados de referência estão no
[capítulo 4](../04-campaign/README.pt-BR.md#equilíbrio-por-simulação).

## Capturar telas e vídeos

Os dois funcionam em builds Debug e Release.

- **F2** salva um PNG em `Imagens/Parasite Shooter/`.
- **F3** inicia e para a gravação de um MP4 (H.264, 60 fps) em `Vídeos/Parasite Shooter/`.

Se o sistema não tem essas pastas, os arquivos vão para a pasta do usuário. As capturas têm
sempre 1280x720, sem as barras pretas, seja qual for o tamanho da janela. O ponto vermelho e
as mensagens são desenhados só na janela e nunca aparecem nas capturas.

A gravação precisa do [ffmpeg](https://ffmpeg.org) no `PATH`. No Windows, rode
`winget install Gyan.FFmpeg` e reabra o terminal e a IDE: até lá eles mantêm o `PATH` antigo,
e o F3 avisa que o ffmpeg não foi encontrado.

Como funciona (`Rendering/FrameCapture.cs`): o frame pronto continua no `RenderTarget2D` do
renderer. O gravador o copia com `GetData` e escreve os pixels crus na entrada de um processo
`ffmpeg`. Vale saber:

- O vídeo não tem som, porque o MonoGame não expõe o áudio mixado. Use o OBS Studio para um
  trailer com som.
- Se o ffmpeg se atrasa, o jogo espera. Nenhum frame se perde, mas uma máquina lenta roda o
  jogo mais devagar durante a gravação.
- Pare com F3 ou fechando a janela. O botão Stop do depurador mata o processo e pode deixar
  um arquivo corrompido.

## Gerar as versões de navegador e Android

As duas compilam os mesmos arquivos do jogo de desktop; cada projeto só acrescenta um ponto de
entrada e uma classe de plataforma. Elas não estão na solution, porque precisam de ferramentas
extras e o jogo de desktop não.

### Navegador

**Usa:** o projeto `src/ParasiteShooter.Web`, o .NET compilado para WebAssembly e uma prévia do
MonoGame, a primeira com suporte à web.

**Instale**, só uma vez (o `dotnet-serve` é um pequeno servidor web para testar):

```bash
dotnet workload restore src/ParasiteShooter.Web/ParasiteShooter.Web.csproj
dotnet tool install -g dotnet-serve
```

**Gere e teste:**

```bash
dotnet publish src/ParasiteShooter.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Abra `http://localhost:8080`. Abrir o `index.html` direto do disco não funciona. Para publicar,
envie o conteúdo de `artifacts/web/wwwroot` para o itch.io ou o GitHub Pages como está. Os saves
ficam no navegador do jogador.

### Android

**Usa:** o projeto `src/ParasiteShooter.Android`, o MonoGame estável, o Android SDK e um JDK. O Visual
Studio não é necessário.

**Instale**, só uma vez. O segundo comando baixa o Android SDK e o JDK para `C:\android` e aceita
as licenças do Android; os dois últimos dizem ao build onde eles estão. No Linux e no macOS, troque
as pastas e defina as duas variáveis no seu shell.

```powershell
dotnet workload install android
dotnet build src/ParasiteShooter.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Depois, abra um novo terminal. Se você usa o Visual Studio, a carga de trabalho "Desenvolvimento de
interface do usuário de aplicativo multiplataforma do .NET" substitui este passo.

**Gere e teste**, com um celular conectado (depuração USB ligada) ou um emulador aberto:

```bash
dotnet build src/ParasiteShooter.Android -t:Run
```

Para ter um `.apk` e copiar para o celular, use `./scripts/publish.ps1 -Android`
([Publicar uma release](#publicar-uma-release)).

Para atender outro sistema, implemente `Platform/IGamePlatform.cs` em um projeto como esses.

## Publicar uma release

`scripts/publish.ps1` gera os pacotes que os jogadores baixam. Ele roda no PowerShell 7.4+
(Windows, Linux ou macOS):

1. Mude a versão em **dois** lugares: `<Version>` no `ParasiteShooter.csproj` e
   `GameInfo.Version` (mostrada no menu). O script para se os dois não baterem.
2. Rode `./scripts/publish.ps1` na raiz do repositório. Ele roda os testes, publica um build
   Release autocontido por sistema (o jogador não precisa do .NET) e empacota cada um em
   `artifacts/release/<versão>/`.
3. Crie a tag `v<versão>` (por exemplo `v1.1.0`) no GitHub e anexe os pacotes na release.

O padrão são todos os sistemas desktop que o MonoGame suporta: Windows, Linux e macOS, cada um
em x64 e ARM64. Escolha menos com `-Runtimes win-x64, linux-x64`. Builds Release não têm as
teclas de debug (F9/F10). Os pacotes de Windows são `.zip`; os de Linux e macOS são `.tar.gz`,
que guarda a permissão de executar o jogo. O build de macOS não é notarizado pela Apple, então
na primeira abertura o jogador precisa autorizá-lo nos ajustes de privacidade e segurança do
sistema.

O script vem da skill e encontra sozinho o projeto, o nome e a versão. `-Web` acrescenta a
versão de navegador em `.zip` e `-Android` acrescenta um `.apk`, assinado com a chave de debug
do computador que o gera: o celular só atualiza o jogo se o `.apk` novo tiver a mesma chave.

Anterior: [2. A vida de um frame e a simulação](../02-simulation/README.pt-BR.md) · Próximo: [4. Design da campanha](../04-campaign/README.pt-BR.md)
