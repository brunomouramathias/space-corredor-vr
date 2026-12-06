# Avisos de terceiros

O Space Corredor 2 é distribuído sob a licença MIT (veja [LICENSE](LICENSE)). Os itens
abaixo continuam sob as licenças originais.

## Modelos 3D das naves

**Quaternius — Ultimate Spaceships** (maio de 2021), licença **CC0 1.0** (domínio
público, uso comercial liberado).

- Origem: https://opengameart.org/content/lowpoly-spaceships-pack
- Autor: Quaternius (https://quaternius.com)
- Textura dos modelos: `*_tex.png` do mesmo pacote.

Arquivos em `Assets/Resources/Enemies` e o uso de cada um:

| Arquivo | Modelo do pacote | Uso no jogo |
| --- | --- | --- |
| `Drone.fbx` | Spitfire (vermelha) | Drone interceptador |
| `Fighter.fbx` | Insurgent (roxa) | Caça |
| `Bomber.fbx` | Challenger (verde) | Bombardeiro |
| `Boss.fbx` | Executioner (repintada) | Sentinela e Dreadnought |
| `Mothership.fbx` | Imperial (vermelha) | Colosso, a nave-mãe |

Os materiais, os shaders e os efeitos aplicados a esses modelos são do próprio projeto.

## Fontes

**Liberation Sans** (SIL Open Font License 1.1), distribuída com o pacote TextMesh Pro
do Unity e usada em `Assets/TextMesh Pro/Fonts/LiberationSans.ttf`.

## Pacotes Unity

Os pacotes abaixo são do Unity e seguem o Unity Companion License / os termos da
Unity Technologies, não a licença MIT deste repositório:

| Pacote | Versão | Uso |
| --- | --- | --- |
| `com.unity.render-pipelines.universal` | 17.0.3 | Renderização URP |
| `com.unity.textmeshpro` | 3.2.0-pre.10 | Texto da interface |
| `com.unity.mathematics` | 1.3.2 | Dependência do URP |
| `com.unity.modules.*` | 1.0.0 | Áudio, física, partículas, UI e serialização |

## Áudio

Não há arquivos de áudio no repositório. Toda a música e todos os efeitos sonoros são
sintetizados em tempo de execução por `AudioManager` e `ProceduralSpaceMusic`.

## Capturas de tela

As imagens em `docs/images` foram capturadas do próprio jogo e podem ser usadas na
divulgação do projeto.
