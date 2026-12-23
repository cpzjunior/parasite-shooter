| 🇺🇸 [en](CONTRIBUTING.md) | 🇧🇷 [pt-BR](CONTRIBUTING.pt-BR.md) | 🤖 [ai](CONTRIBUTING.ai.md) |
|---|---|---|

# Contribuindo

Contribuições para o Parasite Shooter são bem-vindas.

Este é um jogo didático, então o código foi feito para ser lido tanto quanto jogado. As
contribuições podem incluir correções de bugs, ideias de jogabilidade, ajustes de equilíbrio,
traduções, melhorias na documentação e código mais claro.

## Issues

Use as issues para relatar bugs, propor ideias ou discutir mudanças relevantes. Para um bug,
informe sempre que possível:

* Versão do jogo (mostrada no menu principal) e sistema operacional
* Controle usado
* Passos para reproduzir, o que aconteceu e o que você esperava

## Pull Requests

Mantenha os pull requests focados e explique o que foi alterado e por quê. Para mudanças
relevantes (novos modos, novos órgãos, mudanças de arquitetura), abra uma issue antes.

Antes de abrir um pull request:

* Rode `dotnet build` e `dotnet test`. Warnings são erros, então o build precisa sair limpo.
* Jogue a mudança pelo menos uma vez: os testes não mostram se algo ficou divertido.

## Diretrizes de Código

* Mantenha o `Core/` livre de MonoGame.
* Comunique-se por eventos (`EventBus`) em vez de chamadas diretas entre sistemas.
* Prefira dados nos catálogos a novas condições na simulação.
* Documente todo membro público com `/// <summary>`; o build falha sem isso.
* Escreva todo `using` explicitamente.
* Adicione ou atualize testes para mudanças no `Core/`.
* Escreva os comentários do código em inglês e explique o porquê, não só o quê.
* Embase mudanças de equilíbrio com uma simulação (veja as
  [Receitas](docs/03-how-to/README.pt-BR.md#ajustar-a-dificuldade)).

## Traduções

* Um texto novo precisa da sua chave em todos os arquivos de
  `src/ParasiteShooter/Content/Lang/`.
* Use só caracteres Latin-1 e mantenha os textos curtos.
* A documentação existe em inglês e português do Brasil, mais uma versão para agentes de IA.
  Se você não puder atualizar todas, altere a versão em inglês e avise no pull request.

## Recursos

A arte é feita de formas primitivas, e todo o áudio é sintetizado pelo código. Não adicione
imagens, sons, músicas ou fontes que você não tenha direito de compartilhar.

## Licença

Ao contribuir, você concorda que suas contribuições poderão ser distribuídas sob a
[licença MIT](LICENSE) do projeto.
