#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System.IO;

/// <summary>
/// =========================================================================================
/// BUILDER AUTOMÁTICO DE APK ANDROID (AndroidBuilder)
/// =========================================================================================
/// Responsável por compilar e gerar o pacote .apk instalável para celular Android e óculos VR.
/// =========================================================================================
/// </summary>
public static class AndroidBuilder
{
    public const string OUTPUT_APK_PATH = "Build/Android/SpaceCorredor2.apk";

    [MenuItem("Space Corridor/Build/Gerar APK Android", false, 100)]
    public static void BuildAPK()
    {
        Debug.Log("[AndroidBuilder] =====================================================");
        Debug.Log("[AndroidBuilder] INICIANDO BUILD DO APK ANDROID (SPACECORREDOR 2)");
        Debug.Log("[AndroidBuilder] =====================================================");

        try
        {
            // 1. Configura caminhos do SDK, NDK e OpenJDK bundled no Unity Hub
            // Caminho da instalação do editor que está executando o build (funciona em qualquer máquina).
            string androidPlayerDir = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");

            string sdkPath = Path.Combine(androidPlayerDir, "SDK");
            string ndkPath = Path.Combine(androidPlayerDir, "NDK");
            string jdkPath = Path.Combine(androidPlayerDir, "OpenJDK");

            if (Directory.Exists(sdkPath))
            {
                EditorPrefs.SetString("AndroidSdkRoot", sdkPath);
                Debug.Log($"[AndroidBuilder] AndroidSdkRoot configurado: {sdkPath}");
            }
            if (Directory.Exists(ndkPath))
            {
                EditorPrefs.SetString("AndroidNdkRootR16b", ndkPath);
                EditorPrefs.SetString("AndroidNdkRoot", ndkPath);
                Debug.Log($"[AndroidBuilder] AndroidNdkRoot configurado: {ndkPath}");
            }
            if (Directory.Exists(jdkPath))
            {
                EditorPrefs.SetString("JdkPath", jdkPath);
                Debug.Log($"[AndroidBuilder] JdkPath configurado: {jdkPath}");
            }

            // 2. Muda target ativo para Android se necessário
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.Log("[AndroidBuilder] Alternando plataforma ativa para Android...");
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            // 3. Configura parâmetros do Player Android
            PlayerSettings.companyName = "UTFPR-BCC";
            PlayerSettings.productName = "SpaceCorredor 2";
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "br.edu.utfpr.spacecorredor2");

            // Configura IL2CPP para suportar ARM64 em celulares modernos
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // Garante geração direta de arquivo .apk instalável
            EditorUserBuildSettings.buildAppBundle = false;

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            // 4. Garante que a pasta de destino existe
            string fullOutputPath = Path.GetFullPath(OUTPUT_APK_PATH);
            string outDir = Path.GetDirectoryName(fullOutputPath);
            if (!Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            // 5. Coleta as cenas para o build
            string[] scenes = new string[] { "Assets/Scenes/SpaceCorridorScene.unity" };

            BuildPlayerOptions buildOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = fullOutputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            Debug.Log($"[AndroidBuilder] Gerando APK em: {fullOutputPath}");
            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                FileInfo fi = new FileInfo(fullOutputPath);
                float sizeMB = fi.Length / (1024f * 1024f);
                Debug.Log($"[AndroidBuilder] ✅ SUCESSO! APK gerado com {sizeMB:F1} MB em: {fullOutputPath}");
            }
            else
            {
                Debug.LogError($"[AndroidBuilder] ❌ FALHA NO BUILD: {summary.result}");
                Debug.LogError($"[AndroidBuilder] Total Erros: {summary.totalErrors}, Warnings: {summary.totalWarnings}");

                foreach (BuildStep step in report.steps)
                {
                    foreach (BuildStepMessage msg in step.messages)
                    {
                        if (msg.type == LogType.Error || msg.type == LogType.Exception)
                        {
                            Debug.LogError($"[AndroidBuilder Erro] {msg.content}");
                        }
                    }
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[AndroidBuilder Exceção] {ex.Message}\n{ex.StackTrace}");
        }
    }
}
#endif