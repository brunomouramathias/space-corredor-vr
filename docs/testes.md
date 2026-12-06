# Testes

O projeto não tem suíte automatizada. A validação é feita no editor, em **Play mode**,
com os menus **Space Corridor > Teste** e **Space Corridor > Validar Inimigos (em Play)**.

## Atalhos de teste

| Tecla | Menu equivalente | O que faz |
| --- | --- | --- |
| `F4` | Teste/Olhar para Iniciar (óculos) | Simula o olhar fixo no botão **Iniciar partida** no modo óculos |
| `F6` | Teste/Saltar para o próximo chefe | Pula para o chefe do setor atual (`PhaseDirector.DebugJumpTo`) |
| `F7` | Teste/Piloto automático invencível | Liga o piloto automático com `debugGodMode` |
| `F8` | Teste/Piloto automático com dano | Piloto automático sem invencibilidade, para ver colisões e dano |
| `F9` | Validar Inimigos (em Play) | Valida as naves comuns criando cada tipo em sequência |

## Atalhos de jogo

| Tecla | Ação |
| --- | --- |
| `V` | Alterna entre câmera de cabine e atrás da nave |
| `F2` | Alterna o modo estéreo (VR) no editor |
| `R` | Recentraliza a visão; depois do fim de jogo, reinicia a cena |
| `Esc` | Pausa / retoma |
| `Shift` | Impulso |
| `Espaço` | Freio |
| `F` ou clique | Atirar |

## Checklist de validação

- [ ] Menu inicia por clique, por controle e por olhar (1 s).
- [ ] Bloqueio de entrada com 5 naves: todas aparecem e são destruídas.
- [ ] Os quatro setores anunciam título e dica ao começar.
- [ ] Sentinela, Colosso e Dreadnought aparecem, têm barra de vida e morrem.
- [ ] Após cada chefe o casco recupera 1 vida.
- [ ] Dano tira 1 vida, pisca o HUD e mostra o aviso.
- [ ] Fim de jogo mostra pontuação e recorde; reinício funciona.
- [ ] Vitória mostra o painel final.
- [ ] No editor, `V` e `F2` trocam câmera e estéreo sem quebrar o HUD.

## Teste em aparelho real

Pendente de registro formal. O roteiro mínimo é:

1. Instalar o APK do release.
2. Parear o controle Bluetooth no modo gamepad.
3. Abrir o jogo, encaixar o celular nos óculos e recentralizar com `Select`.
4. Jogar até o primeiro chefe, pausar e retomar.
5. Conferir áudio, vibração no dano e desempenho estável.
