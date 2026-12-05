# SpaceCorredor 2

Jogo de nave em realidade virtual: atravesse um túnel espacial, desvie de obstáculos, destrua esquadrões inimigos e vença três chefes. Feito em Unity 6 (URP) para Android com óculos tipo Google Cardboard e controle Bluetooth, e jogável também no PC.

## Funcionalidades

- Visão de cabine estereoscópica (óculos VR) no celular e tela única no PC
- Menu acionado pelo olhar (1 segundo), pelo controle ou pelo toque
- Abertura com bloqueio de 5 naves que saem da formação e atacam uma de cada vez
- 4 fases e 3 chefes até a saída do túnel
- Ondas de ataque alternadas com momentos de respiro
- Aviso visual, som e vibração ao levar dano
- Música e efeitos sonoros gerados por código

## Modos de jogo

| Modo | Vidas | Desafio |
|---|---|---|
| Fácil | 6 | Menos blocos e tiros mais lentos |
| Médio | 5 | Equilíbrio padrão |
| Difícil | 4 | Mais blocos, tiros rápidos e inimigos resistentes |

## Stack

Unity 6000.5.9f1, URP, C#, uGUI com TextMesh Pro. Alvo: Android (IL2CPP, ARM64) e PC.

## Controles

| Ação | Controle Bluetooth | PC |
|---|---|---|
| Guiar | Analógico | Mouse ou WASD |
| Atirar / confirmar | A, B, X, Y, R1 ou R2 | Clique ou F |
| Pausar | Start | Esc |
| Recentralizar | Select | R |

Sem controle, no celular, a inclinação da cabeça guia a nave.

## Como executar

1. Abra a pasta no Unity Hub com a versão 6000.5.9f1 (com suporte a Android).
2. Abra `Assets/Scenes/SpaceCorridorScene.unity` e aperte Play.
3. Para o celular, use o menu **Space Corridor > Build > Gerar APK Android**. O arquivo sai em `Build/Android/SpaceCorredor2.apk`.

O passo a passo de instalação e teste está no [guia de configuração](GUIA_CONFIGURACAO.md).

## Estrutura do projeto

```
Assets/
  Scenes/            cena do jogo
  Scripts/           jogo, interface e áudio
    Combat/          naves, chefes, fases e efeitos
    VR/              óculos, entrada e menus
    Editor/          build e ferramentas de teste
  Resources/         modelos e materiais carregados em execução
docs/                documentação
```

## Créditos

Modelos das naves inimigas: Quaternius (CC0). Detalhes em `Assets/Resources/Enemies`.

## Autor

Bruno Moura
