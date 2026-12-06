# Space Corredor 2

Um jogo de nave em realidade virtual para Android, feito com Unity e óculos do tipo
Google Cardboard. Você pilota por um túnel espacial de 3.300 m, desvia de obstáculos
procedurais, destrói esquadrões inimigos e enfrenta três chefes até a saída. Funciona
também no PC, com mouse, teclado ou controle Bluetooth.

[Baixar o APK mais recente](https://github.com/brunomouramathias/space-corredor-vr/releases/latest)

![Menu principal](docs/images/menu.png)

| Bloqueio da entrada | Chefe Colosso | Chefe Dreadnought |
| --- | --- | --- |
| ![Bloqueio da entrada](docs/images/bloqueio-da-entrada.png) | ![Chefe Colosso](docs/images/chefe-colosso.png) | ![Chefe Dreadnought](docs/images/chefe-dreadnought.png) |

## Funcionalidades

- Visão de cabine estereoscópica (VR) no celular e tela única no PC, com troca de
  câmera entre **cabine** e **atrás da nave**.
- Menu acionado pelo olhar (1 segundo), pelo controle ou pelo toque na tela.
- Abertura com bloqueio de 5 naves que saem da formação e atacam uma de cada vez.
- Quatro setores com dificuldade crescente e três chefes: Sentinela, Colosso e
  Dreadnought, cada um com padrões de ataque e pontos fracos próprios.
- Inimigos com telegrafia: o anel vermelho mostra onde o tiro vai passar antes do
  disparo, então dá para desviar de verdade.
- Obstáculos procedurais em sete padrões (bloqueio central, cruz, espiral, corredor
  com buraco e outros), com pausa antes de cada chefe.
- Três dificuldades que mudam vidas, vida dos inimigos, cadência, velocidade dos
  tiros e densidade dos obstáculos.
- HUD com pontuação, vidas, progresso do túnel, velocidade e barra de vida do chefe.
- Música e efeitos sonoros gerados por código, sem arquivos de áudio no projeto.
- Recorde salvo no aparelho (`PlayerPrefs`).

## Modos de jogo

| Modo | Vidas | Desafio |
| --- | ---: | --- |
| Fácil | 6 | Menos blocos, tiros mais lentos e inimigos com 70% da vida |
| Médio | 5 | Equilíbrio padrão |
| Difícil | 4 | Mais blocos, tiros rápidos e inimigos com 135% da vida |

## Stack

| Camada | Tecnologia |
| --- | --- |
| Engine | Unity 6000.5.9f1 |
| Renderização | Universal Render Pipeline (URP) 17 |
| Linguagem | C# |
| Entrada | Input Manager (teclado, mouse, controle) + giroscópio do Android |
| VR | Estéreo *side-by-side* e rastreamento 3DoF implementados no projeto |
| UI | uGUI + TextMesh Pro |
| Áudio | Síntese procedural em tempo de execução |
| Plataforma | Android (IL2CPP, arm64) e PC |

## Controles

| Ação | PC / editor | Celular com óculos |
| --- | --- | --- |
| Guiar a nave | Mouse ou `WASD` / setas | Inclinar a cabeça (giroscópio) |
| Atirar | Clique ou `F` | Toque na tela, botão do Cardboard ou A/B/X/Y/R1/R2 |
| Impulso (boost) | `Shift` | — |
| Frear | `Espaço` | L1 / L2 do controle |
| Trocar visão (cabine / atrás) | `V` | Y / triângulo |
| Pausar | `Esc` | Start |
| Recentralizar a visão | `R` | Select ou toque duplo na tela |
| Confirmar no menu | `Enter`, `Espaço` ou clique | Olhar por 1 s, toque ou controle |

Os controles do editor servem para testes rápidos. A visão estéreo e o giroscópio só
funcionam em um aparelho Android compatível.

## Como executar

Requisitos:

- Unity Hub e Unity **6000.5.9f1**.
- Android Build Support (SDK, NDK e OpenJDK) para gerar o APK.

Passos:

1. Clone o repositório.
2. No Unity Hub, escolha **Add project from disk** e selecione a pasta do projeto.
3. Abra `Assets/Scenes/SpaceCorridorScene.unity`.
4. Aperte **Play**.

## Como gerar o APK Android

1. Abra **File > Build Settings**.
2. Selecione **Android** e clique em **Switch Platform**.
3. Confirme que `Assets/Scenes/SpaceCorridorScene.unity` é a única cena habilitada.
4. Clique em **Build** e escolha o caminho de saída.

Também é possível usar **Space Corridor > Build > Gerar APK Android**. O build é gerado
em `Build/Android/SpaceCorredor2.apk` dentro do projeto.

Configurações usadas pelo projeto:

- Application ID: `br.edu.utfpr.spacecorredor2`
- Nível mínimo de API: 26 (Android 8.0)
- Arquitetura: ARM64
- Backend de scripts: IL2CPP
- Orientação: paisagem, à esquerda

O passo a passo de instalação no aparelho está no [guia de configuração](GUIA_CONFIGURACAO.md)
e os detalhes de linha de comando, assinatura e publicação em
[docs/build-android.md](docs/build-android.md).

## Estrutura do projeto

```
Assets/
  Scenes/            SpaceCorridorScene.unity (cena principal)
  Scripts/           Voo, fases, obstáculos, interface e áudio
    Combat/          Inimigos, chefes, projéteis e diretor de fases
    VR/              Óculos, entrada, menus e conforto
    Editor/          Build do APK e ferramentas de cena
  Resources/         Modelos e texturas carregados em tempo de execução
  Models/            Modelos-fonte das naves
Build/               APK gerado localmente (fora do versionamento)
docs/                Arquitetura, build e capturas de tela
ProjectSettings/     Configurações de build, gráficos e entrada
```

## Como funciona

- `GameManager` mantém o estado da partida, a pontuação, as vidas, a dificuldade e o
  recorde. Ele descongela a nave no início e decide entre vitória e fim de jogo.
- `PhaseDirector` divide o túnel em quatro setores, cria o bloqueio de entrada, chama
  as ondas de inimigos e os chefes e mede a distância percorrida. A distância só conta
  em voo livre: durante um chefe o percurso espera.
- `ShipFlightController` move a nave com física, dentro de um tubo de 5 m de raio, com
  velocidade de cruzeiro, impulso e inclinação visual.
- `CombatWorld` converte tudo para o referencial da nave, o que mantém a mira e os
  desvios precisos em qualquer velocidade. `PlayerGun` dispara com mira assistida e
  `EnemyProjectile` avisa antes de acertar.
- `EnemySpawner` cria as naves (drone, caça e bombardeiro) pelas laterais do túnel, com
  teto de naves simultâneas e ritmo definido pelo setor.
- `ObstacleGenerator` gera os obstáculos procedurais; `DifficultyManager` define a
  curva de velocidade, quantidade e tipos de padrão ao longo do percurso.
- `VRManager`, `VRCockpitView` e `StereoUIManager` alternam entre a visão de PC e a
  estéreo, duplicando a interface para cada olho.
- `AudioManager` e `ProceduralSpaceMusic` sintetizam todos os sons e a trilha.

Mais detalhes estão em [docs/architecture.md](docs/architecture.md).

## Documentação

| Documento | Conteúdo |
| --- | --- |
| [docs/architecture.md](docs/architecture.md) | Classes, fluxo de uma partida, balanceamento e onde mexer |
| [docs/build-android.md](docs/build-android.md) | Build por menu e por linha de comando, assinatura e instalação |
| [docs/testes.md](docs/testes.md) | Atalhos de teste no editor e checklist de validação |
| [GUIA_CONFIGURACAO.md](GUIA_CONFIGURACAO.md) | Instalação no celular, óculos e controle Bluetooth |

## Testes

O projeto não tem suíte automatizada: a validação é feita no editor com os menus
**Space Corridor > Teste** e **Space Corridor > Validar Inimigos (em Play)**, que
cobrem olhar-para-iniciar, salto de chefe, piloto automático com e sem dano e a
validação das naves. Veja [docs/testes.md](docs/testes.md).

## Créditos

- Modelos das naves inimigas: **Quaternius**, *Ultimate Spaceships* (CC0 1.0).
  Veja [Assets/Models/Enemies/LICENSE.txt](Assets/Models/Enemies/LICENSE.txt).
- Música e efeitos sonoros: gerados em tempo de execução pelo próprio projeto.
- Avisos de terceiros: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## Autor

Bruno Moura — [@brunomouramathias](https://github.com/brunomouramathias)

## Licença

Este projeto está sob a licença MIT. Veja [LICENSE](LICENSE).
