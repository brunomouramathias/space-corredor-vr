# Build Android

Passo a passo para gerar o `SpaceCorredor2.apk` e publicar no aparelho.

## Requisitos

- Unity Hub com **Unity 6000.5.9f1**.
- Módulo **Android Build Support** com *SDK*, *NDK* e *OpenJDK*, instalados pelo Hub.
- ~6 GB livres em disco para o build IL2CPP.
- Opcional: `adb` no PATH para instalar por USB e ver os logs do aparelho.

## Configuração usada pelo projeto

| Item | Valor |
| --- | --- |
| Application ID | `br.edu.utfpr.spacecorredor2` |
| Nome do produto | SpaceCorredor 2 |
| Versão | 1.0 |
| Nível mínimo de API | 26 (Android 8.0) |
| API alvo | automática (a mais recente instalada) |
| Backend de scripts | IL2CPP |
| Arquitetura | ARM64 |
| Formato | APK (não AAB) |
| Orientação | paisagem, à esquerda |

## Build pelo menu

1. Abra o projeto no Unity.
2. Confirme que `Assets/Scenes/SpaceCorridorScene.unity` está em **File > Build Settings**
   e que a plataforma ativa é **Android** (o builder troca sozinho se precisar).
3. Use **Space Corridor > Build > Gerar APK Android**.
4. O arquivo sai em `Build/Android/SpaceCorredor2.apk` e o tamanho é informado no Console.

O menu `AndroidBuilder` faz, em ordem:

1. aponta SDK, NDK e OpenJDK do módulo Android do editor atual;
2. muda a plataforma ativa para Android, se necessário;
3. fixa nome, pacote, versão, IL2CPP, ARM64, API 26 e orientação;
4. cria a pasta de saída e compila `SpaceCorridorScene.unity` em APK.

## Build pela linha de comando

Windows (PowerShell):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.5.9f1\Editor\Unity.exe" `
  -batchmode -quit `
  -projectPath "C:\caminho\space-corredor-vr" `
  -executeMethod AndroidBuilder.BuildAPK `
  -logFile "Build\android-build.log"
```

macOS:

```bash
/Applications/Unity/Hub/Editor/6000.5.9f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -quit \
  -projectPath "$HOME/space-corredor-vr" \
  -executeMethod AndroidBuilder.BuildAPK \
  -logFile "Build/android-build.log"
```

O código de saída é `0` quando o build termina com sucesso. Em caso de falha, procure
`[AndroidBuilder Erro]` no log.

## Instalação no aparelho

Por USB:

```bash
adb install -r Build/Android/SpaceCorredor2.apk
adb logcat -s Unity
```

Ou copie o APK para o celular e abra o arquivo, permitindo a instalação de fontes
desconhecidas para o gerenciador de arquivos.

> Se já existir uma versão instalada assinada com outra chave, desinstale antes:
> `adb uninstall br.edu.utfpr.spacecorredor2`.

## Assinatura

Para testes, o Unity assina com a *debug keystore* (`~/.android/debug.keystore`), o que
basta para instalar por cabo ou por link direto.

Para publicar na Play Store:

1. Crie uma keystore de release e guarde a senha com segurança.
2. Em **Player Settings > Publishing Settings**, marque **Custom Keystore** e informe
   caminho, alias e senhas.
3. Em **Build Settings**, marque **Build App Bundle (Google Play)** para gerar o `.aab`.
4. Envie o `.aab` no Play Console (o APK de release também serve para distribuição direta).

## Checklist antes de publicar

- [ ] `bundleVersion` e `bundleVersionCode` incrementados em **Player Settings**.
- [ ] Cena única `SpaceCorridorScene.unity` habilitada no build.
- [ ] Teste de 5 minutos em aparelho real, com óculos e controle pareados.
- [ ] Recentralização (`Select`) e pausa (`Start`) funcionando.
- [ ] Áudio audível com o celular dentro dos óculos.
- [ ] APK instalado a partir do link do release.

## Problemas comuns

| Sintoma | Causa provável | Solução |
| --- | --- | --- |
| `Android SDK not found` | Módulo Android ausente no Hub | Instale *Android Build Support* + SDK/NDK/OpenJDK |
| Build para em `Building Gradle project` | NDK/OpenJDK incompatíveis | Use os módulos do Hub e apague `Library/Bee` antes de repetir |
| `App not installed` no celular | Assinatura diferente da versão instalada | Desinstale a versão antiga e instale de novo |
| Tela preta nos óculos | Modo errado (PC) selecionado | Toque em **MODO** no menu ou aperte `F2` no editor |
| Visão torta | Orientação não calibrada | Aperte `Select` (ou toque duplo na tela) para recentralizar |
| Controle sem resposta | Gamepad pareado como teclado | Repareie no modo **gamepad** |
