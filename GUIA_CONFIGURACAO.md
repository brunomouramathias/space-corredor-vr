# Guia de configuração

Como instalar o Space Corredor 2 no celular e ajustar óculos e controle.

## 1. Instalar no celular

1. Gere o APK no Unity (**Space Corridor > Build > Gerar APK Android**) ou use
   `Build/Android/SpaceCorredor2.apk`.
2. Copie o arquivo para o celular (cabo USB, Google Drive ou link direto).
3. Abra o APK e permita a instalação de fontes desconhecidas para o gerenciador de
   arquivos.
4. Se já houver uma versão instalada assinada com outra chave, desinstale antes.

Requisitos do aparelho: Android 8.0 (API 26) ou superior, ARM64 e sensores de
orientação (giroscópio).

## 2. Óculos

1. Abra o jogo com o celular fora dos óculos; ele já inicia no modo VR, com a tela
   dividida em duas imagens.
2. Encaixe o celular no suporte dos óculos, na orientação paisagem.
3. Olhe para a frente e aperte **Select** no controle (ou dê um toque duplo na tela)
   para recentralizar.
4. Mire no botão **Iniciar partida** por 1 segundo ou aperte **A** no controle.

Use fones de ouvido para aproveitar a trilha synthwave e ouvir de que lado vem cada
nave. A vinheta nas bordas pode ser desligada no menu para quem não sente desconforto.

## 3. Controle Bluetooth

1. Pareie o controle no modo **gamepad** (não no modo teclado).
2. No jogo: analógico guia, **A/B/X/Y** ou **R1/R2** atiram, **Start** pausa,
   **Select** recentraliza, **Y** troca a câmera e **L1/L2** freiam.
3. Sem controle, a inclinação da cabeça guia a nave e o toque na tela atira.

## 4. Modo PC

No computador o jogo abre em tela única. Para jogar com mouse e teclado:

- mouse ou `WASD`/setas guiam;
- clique ou `F` atiram;
- `Shift` dá impulso e `Espaço` freia;
- `V` troca a câmera, `Esc` pausa e `R` recentraliza.

O botão **MODO** do menu alterna entre **PC** e **óculos** na sessão atual. No editor,
`F2` faz a mesma troca para conferir o estéreo.

## 5. Problemas comuns

| Problema | Solução |
| --- | --- |
| Controle sem resposta | Repareie no modo gamepad e reabra o jogo |
| Visão torta ou deslocada | Aperte **Select** ou dê um toque duplo na tela |
| Tela preta nos óculos | Toque em **MODO** para voltar ao modo VR |
| Jogo abre em tela única no celular | Verifique se o modo VR está selecionado no menu |
| Sem som | Confira o volume de mídia do Android e se os fones estão conectados |
| Instalação bloqueada | Permita fontes desconhecidas para o app de arquivos |

Mais detalhes de build e publicação em [docs/build-android.md](docs/build-android.md).
