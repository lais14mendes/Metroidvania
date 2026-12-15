using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =====================================================================
//  CONSTRUTOR DO MENU PRINCIPAL
//  Menu "Metroidvania > Construir Menu Principal": cria a cena
//  Assets/Scenes/Menu.unity (tela de título com Continuar, Novo Jogo,
//  Controles e Sair) e coloca ela em PRIMEIRO na lista do Build,
//  então o jogo sempre abre pelo menu.
//  O fundo usa as mesmas cores da Fase 1, por isso ganha a mesma arte
//  (floresta, lua, montanhas) automaticamente quando o jogo roda.
// =====================================================================
public static class ConstrutorMenu
{
    const string CAMINHO_CENA = "Assets/Scenes/Menu.unity";

    static readonly Color CorCeu = new Color(0.07f, 0.08f, 0.14f);
    static readonly Color CorLua = new Color(0.95f, 0.92f, 0.75f);
    static readonly Color CorMontanhaLonge = new Color(0.11f, 0.12f, 0.21f);
    static readonly Color CorMontanhaPerto = new Color(0.14f, 0.14f, 0.24f);
    static readonly Color CorColuna = new Color(0.17f, 0.16f, 0.27f);
    static readonly Color CorChao = new Color(0.33f, 0.29f, 0.40f);
    static readonly Color CorPlataforma = new Color(0.44f, 0.38f, 0.50f);
    static readonly Color CorGrama = new Color(0.36f, 0.62f, 0.42f);

    [MenuItem("Metroidvania/Construir Menu Principal", false, 0)]
    public static void Construir()
    {
        if (!KitConstrucao.Preparar("Construir Menu Principal", CAMINHO_CENA)) return;

        Scene cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject menu = Montar();

        KitConstrucao.Salvar(cena, CAMINHO_CENA, 0, menu,
            "O menu principal foi criado e já está aberto.\n\n" +
            "Ele ficou em PRIMEIRO na lista do Build, então o jogo começa por ele.\n\n" +
            "Aperte PLAY para testar: Continuar, Novo Jogo, Controles (trocar as teclas) e Sair.");
    }

    [MenuItem("Metroidvania/Abrir Menu Principal", false, 0)]
    public static void Abrir()
    {
        KitConstrucao.Abrir(CAMINHO_CENA, "Metroidvania > Construir Menu Principal");
    }

    // Apaga o save e as teclas escolhidas (útil para testar o jogo "do zero")
    [MenuItem("Metroidvania/Apagar Save e Teclas (teste)", false, 40)]
    public static void ApagarTudo()
    {
        if (!EditorUtility.DisplayDialog("Apagar save e teclas",
                "Isso apaga o jogo salvo e volta todas as teclas para o padrão.", "Apagar", "Cancelar"))
            return;
        Salvamento.Apagar();
        Controles.RestaurarPadrao();
        EditorUtility.DisplayDialog("Pronto", "Save apagado e teclas no padrão.", "OK");
    }

    static GameObject Montar()
    {
        Transform fundo = KitConstrucao.Grupo("Fundo");
        Transform cenario = KitConstrucao.Grupo("Cenario");

        KitConstrucao.CriarFundo(fundo, new Vector2(14f, 7f), CorLua, CorMontanhaLonge, CorMontanhaPerto, CorColuna);

        // chão comprido (a câmera passeia de x = 0 até x = 120)
        KitConstrucao.Bloco("Chao", cenario, -40f, -4f, 200f, 0f, CorChao, CorGrama);
        // algumas plataformas no alto, só de enfeite
        float[] xs = { 8f, 23f, 37f, 54f, 69f, 86f, 101f, 117f };
        for (int i = 0; i < xs.Length; i++)
        {
            float y = 3.2f + (i % 3) * 0.9f;
            float w = 3f + (i % 2) * 1.5f;
            KitConstrucao.Bloco("Plataforma", cenario, xs[i], y, xs[i] + w, y + 0.6f, CorPlataforma, CorGrama);
        }

        // câmera (quem move é o MenuPrincipal)
        GameObject camGo = KitConstrucao.NovoObjeto("Main Camera", null, new Vector3(0f, 2.5f, -10f));
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6.5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = CorCeu;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        camGo.AddComponent<AudioListener>();

        // menu + som
        GameObject menu = KitConstrucao.NovoObjeto("Menu", null, Vector3.zero);
        MenuPrincipal mp = menu.AddComponent<MenuPrincipal>();
        mp.materialSprites = KitConstrucao.Material;
        string nomeJogo = PlayerSettings.productName;
        if (!string.IsNullOrEmpty(nomeJogo) && nomeJogo != "My project" && nomeJogo != "New Unity Project")
            mp.titulo = nomeJogo.ToUpperInvariant();
        GerenciadorAudio audio = menu.AddComponent<GerenciadorAudio>();
        audio.trilhaGerada = TrilhaGerada.Treino;
        return menu;
    }
}
