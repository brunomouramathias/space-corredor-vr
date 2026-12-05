using UnityEditor;
using UnityEngine;

/// <summary>
/// Utilitário para demonstração: abre o Play Mode respeitando a plataforma real.
/// PC/Editor = modo PC (tela cheia, mono). Para pré-visualizar o modo Óculos VR
/// (tela dividida), use o botão MODO dentro do menu do jogo ou a tecla S durante o Play.
/// </summary>
public static class AutoPlayViewer
{
    [MenuItem("Space Corridor/Ver Funcionando/Entrar em Play (Plataforma Real)")]
    public static void EnterPlay()
    {
        // IMPORTANTE: NÃO força mais o modo Óculos VR no editor.
        // A demo anterior gravou LaunchMode=VR no PlayerPrefs do editor e o Unity
        // passou a abrir com a tela dividida como se fosse celular. Aqui limpamos a
        // preferência para o VRManager usar o padrão da plataforma real (PC = mono).
        PlayerPrefs.DeleteKey(VRManager.LaunchModePrefKey);
        EditorApplication.isPlaying = true;
        Debug.Log("[AutoPlayViewer] Play iniciado com o padrão da plataforma real (PC = tela cheia). Para ver o modo Óculos VR: botão MODO no menu do jogo ou tecla S durante o Play.");
    }
}
