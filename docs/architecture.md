# Arquitetura

## Visão geral

O Space Corredor 2 é uma experiência de **cena única** (`Assets/Scenes/SpaceCorridorScene.unity`).
O jogador fica sempre no centro do eixo Z: o túnel, os obstáculos, as naves inimigas e os
projéteis são calculados **no referencial da nave** (`CombatWorld`). Isso mantém a precisão
dos desvios mesmo com a nave a 300 km/h em um corredor de 3.300 m.

Quase todo o conteúdo é montado em tempo de execução: modelos procedurais, materiais,
efeitos, HUD e áudio (sons sintetizados em código). O projeto depende apenas de assets
externos em `Assets/Resources/Enemies` (naves do Quaternius) e das texturas de interface.

```mermaid
flowchart TD
    MM[MainMenuController] -->|IniciarPartida| GM[GameManager]
    GM -->|StartGameSession| PD[PhaseDirector]
    PD -->|bloqueio de 5 naves| EB[EntryBlockade]
    PD -->|ondas de inimigos| SP[EnemySpawner]
    PD -->|padroes de obstaculos| OG[ObstacleGenerator]
    PD -->|chefes| BS[BossShip / Mothership / MiniBoss]
    SP -->|cria| EN[EnemyShip: Drone, Fighter, Bomber]
    EN -->|dano| GM
    PG[PlayerGun] -->|dano| CW[CombatWorld.Targets]
    EN -->|projetil| SF[ShipFlightController]
    SF -->|colisao| GM
    GM --> HUD[SpaceHUD]
    PD --> PH[PhaseHud]
    BS --> BHB[BossHealthBar]
    VR[VRManager] --> CV[VRCockpitView]
    VR --> IP[VRInputProvider]
    VR --> SU[StereoUIManager]
```

## Fluxo de uma partida

1. `MainMenuController` mostra o menu e a nave fica congelada (`isKinematic`).
   O menu pode ser acionado por toque, controle, teclado ou **olhar por 1 segundo**.
2. `IniciarPartida()` grava `GameStarted` e chama `GameManager.StartGameSession()`.
3. O `GameManager` descongela a nave, registra o `PlayerGun` e o `ShipCustomizer` e chama
   `PhaseDirector.Begin()`, que cria o bloqueio de entrada (`EntryBlockade`).
4. Destruídas as 5 naves do bloqueio, o diretor percorre os 4 setores do túnel, cobrando
   uma nova onda de inimigos, obstáculos e, no fim de cada setor, um chefe.
5. Depois de cada chefe, o casco é reparado (+1 vida) e o setor seguinte começa.
6. No fim do túnel o `Dreadnought` encerra a campanha. `GameManager.TriggerVictory()`
   mostra o painel de vitória; se as vidas acabarem, `TriggerGameOver()` mostra o de derrota.

## Sistemas principais

### Estado e progressão (`GameManager`)

Singleton com a pontuação, as vidas, o progresso do túnel e o recorde (`PlayerPrefs`).
A dificuldade é escolhida no menu e também fica salva em `PlayerPrefs`.

| Dificuldade | Vidas | Pontos por segundo | Escala de vida | Cadência inimiga |
|---|---:|---:|---:|---:|
| Fácil | 6 | 8 | 0,70× | 1,45× mais lenta |
| Médio | 5 | 12 | 1,00× | padrão |
| Difícil | 4 | 20 | 1,35× | 0,75× mais rápida |

Levar dano custa 1 vida e 100 pontos. O recorde é atualizado em `PlayerPrefs["HighScore"]`.

### Voo (`ShipFlightController`)

O movimento é físico (`Rigidbody`) com rotação travada: a nave só translada no plano XY e a
inclinação é puramente visual (`tiltAngle` 28°, `pitchAngle` 14°).

| Parâmetro | Valor |
|---|---|
| Velocidade de cruzeiro | 35 m/s |
| Velocidade máxima | 120 m/s |
| Impulso (boost) | 2× com cadência de tiro dobrada |
| Raio útil do corredor | 5 m |
| Invencibilidade após dano | janela curta de invulnerabilidade |

A nave é mantida dentro do tubo por `CombatWorld.ClampToTube`, então nenhuma posição ilegal
chega à física. Colisões passam por `OnShipCollision()`.

### Entrada unificada (`UniversalInput` + `VRInputProvider`)

`UniversalInput` encapsula teclado, mouse e controle e funciona nos dois backends de input.
`VRInputProvider` combina as quatro fontes em um único conjunto de eixos:

- **Celular/óculos:** giroscópio/inclinação da cabeça (com deadzone e suavização), toque na tela;
- **PC:** mouse calibrado por `CalibrateMouse()` ou WASD/setas;
- **Controle Bluetooth:** analógico esquerdo, gatilhos para atirar, Start para pausar, Select para recentralizar.

O menu também aceita **olhar fixo por 1 s** (`VRGazePointer.dwellTime`), com anel de progresso.

### Combate (`CombatWorld`, `PlayerGun`, `EnemyProjectile`)

`CombatWorld` é o referencial compartilhado: converte posições do mundo para coordenadas
relativas à nave (`ToRel`/`ToWorld`), expõe a lista de alvos (`ICombatTarget`) e mantém as
zonas de perigo usadas pelo piloto automático de teste.

- `PlayerGun`: cadência de 0,28 s (0,12 s com boost), projéteis a 85 m/s e **mira assistida**
  de 1,1 m de folga em 60 m de alcance. O retículo fica vermelho quando há alvo travado.
- `EnemyProjectile`: projéteis telegrafados com raio de colisão e vida própria; cada tipo tem
  velocidade e padrão diferentes (tiro único, rajada de três, leque de minas).
- `EnemyShip` / `EnemyPart`: dano por partes nos chefes, flash de impacto e knockback.

### Inimigos (`EnemySpawner`)

| Nave | Comportamento |
|---|---|
| Drone | Velocidade alta, tiro único e mergulho avisado antes do disparo. |
| Caça | Voa ao lado do jogador, atira em rajadas de três e esquiva quando é atingido. |
| Bombardeiro | Resistente, solta leque de minas e um canhão de plasma. |

As naves entram pelas laterais alternando os lados, com teto de 4 simultâneas. O ritmo
vem do setor atual: `maxEnemies`, `charges` (quantas podem mirar ao mesmo tempo) e
`interval` (segundos entre chegadas). A primeira nave de cada setor é sempre a novidade.

### Setores e chefes (`PhaseDirector`)

| Setor | Distância | Novidade | Chefe | Vida do chefe |
|---|---|---|---|---:|
| Entrada do túnel | 0–750 m | Interceptadores | — | — |
| Esquadrão de caça | 750–1.650 m | Caças em rajada | Sentinela | 28 |
| Campo de bombardeio | 1.650–2.550 m | Bombardeiros e minas | Colosso | 80 |
| Linha final | 2.550–3.300 m | Tudo junto | Dreadnought | 90 |

- A distância só conta em voo livre: durante um chefe o percurso espera.
- Cada chefe tem seu controlador: `MiniBossController` (Sentinela), `MothershipController`
  (Colosso, com dois turrets e um núcleo) e `BossController` (Dreadnought, com estágios).
- `PhaseHud` anuncia o setor e as dicas; `BossHealthBar` mostra a vida do chefe.

### Obstáculos (`ObstacleGenerator` + `DifficultyManager`)

Os padrões de onda variam de cubos aleatórios a paredes com um único buraco:
`Random`, `CenterBlock`, `CrossSweep`, `SpiralRing`, `Gauntlet`, `WallWithHole` e `CenterTunnel`.
A curva de dificuldade é avaliada pelo progresso (0–1):

| Parâmetro | Início | Fim |
|---|---:|---:|
| Intervalo entre ondas | 5,0 s | 1,5 s |
| Obstáculos por onda | 1 | 3 |
| Velocidade dos obstáculos | 5 m/s | 24 m/s |
| Chance de anel de pontuação | 30% | 12% |
| Chance de esfera | 15% | 45% |
| Padrão agressivo (bloqueio central) | 0% até 30% do percurso | 45% no fim |

O ritmo alterna 22 s de pressão e 14 s de respiro (`CombatWorld.CycleLength = 36 s`).
No respiro, os intervalos crescem 30%. Entre os chefes, os obstáculos pausam.

### Interface

| Componente | Responsabilidade |
|---|---|
| `SpaceHUD` | Placar, vidas, barra de progresso, velocidade e flash de dano. |
| `PhaseHud` | Faixas de anúncio de setor/dica e mensagens rápidas (pop-ups). |
| `BossHealthBar` | Barra da vida do chefe, criada em runtime se faltar na cena. |
| `VRCrosshair` | Retículo com estado de mira assistida. |
| `VRComfortVignette` | Vinheta anti-enjoo (pode ser desligada nas opções). |
| `GameOverUI` | Painel de fim de jogo com pontuação e recorde. |

### Áudio

Não há arquivos de áudio no projeto: tudo é sintetizado em tempo de execução.
`AudioManager` gera o loop do propulsor, o impulso, a colisão e a passagem de anéis;
`ProceduralSpaceMusic` gera a trilha synthwave (arpejo, baixo e pad a 44,1 kHz) e
`CombatAudio` dispara os efeitos de combate e de vitória.

### Realidade virtual (`VR/`)

| Classe | Papel |
|---|---|
| `VRManager` | Modo de plataforma (PC × óculos), ponto de vista e recentralização. |
| `VRCockpitView` | Câmeras dos dois olhos em *side-by-side* e visão cockpit/atrás da nave. |
| `StereoUIManager` | Converte cada canvas de tela para `ScreenSpaceCamera`, um por olho. |
| `VRInputProvider` | Giroscópio, inclinação da cabeça, toque e controle. |
| `VRGazePointer` / `VRMenuNavigator` | Navegação de menu por olhar e por controle. |
| `VRCockpitFrame` | Moldura da cabine desenhada em geometria 3D. |

No celular o jogo abre sempre em modo óculos (estéreo + giroscópio). No PC/editor abre
em modo mono. O botão **MODO** do menu troca a escolha na sessão atual.

### Ferramentas de editor (`Assets/Scripts/Editor`)

| Ferramenta | Uso |
|---|---|
| `AndroidBuilder` | Menu **Space Corridor > Build > Gerar APK Android**. |
| `SceneAutomator` | Reconstrói a cena inteira a partir do código. |
| `SetupGameUI` | Refaz o menu e o HUD em 1920×1080 com TextMesh Pro. |
| `VRSetupWizard` | Prepara e valida os subsistemas de VR na cena. |
| `ShipSwapperWindow` | Troca os modelos das naves em lote. |
| `EnemyValidation` | Valida naves comuns e chefes sem abrir o jogo. |
| `SkyboxVerifier` / `HDRIConfigurator` | Conferem o céu HDRI e o material do skybox. |
| `AutoPlayViewer` | Piloto automático para observar o jogo no editor. |

## Convenções do projeto

- **Referencial relativo:** distância em Z a partir da nave, nunca coordenadas absolutas.
- **Autodescoberta:** os sistemas se encontram por `FindAnyObjectByType` e criam o que falta
  (`EnsureEventSystem`, `BossHealthBar.GetOrCreate`, `PhaseHud.GetOrCreate`).
- **Tolerância a cena incompleta:** `RuntimeMaterialFixer` corrige materiais, colisor e
  `Rigidbody` da nave em tempo de execução, evitando artefatos de importação.
- **Idioma:** a interface e os comentários são em português; os identificadores, em inglês.

## Onde mexer

| Quero… | Arquivo |
|---|---|
| Deixar mais fácil/difícil | `CombatWorld` (escalas) e `DifficultyManager` |
| Mudar tamanho do túnel ou dos setores | `PhaseDirector.Phases` |
| Alterar a vida dos chefes | `PhaseDirector` (Sentinela, Colosso, Dreadnought) |
| Ajustar a cadência ou a mira do tiro | `PlayerGun` |
| Mudar o comportamento das naves | `EnemyController`, `EnemyDroneController`, `EnemyBomberController` |
| Trocar padrões de obstáculos | `ObstacleGenerator.WavePattern` |
| Ajustar o HUD | `SpaceHUD`, `PhaseHud` |
| Ajustar a visão VR | `VRManager`, `VRCockpitView`, `StereoUIManager` |

## Verificação

Os atalhos de teste no editor estão em [testes.md](testes.md). O build Android está em
[build-android.md](build-android.md).
