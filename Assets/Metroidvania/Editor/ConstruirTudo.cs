using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// =====================================================================
//  CONSTRUIR TUDO: monta TODAS as cenas do jogo de uma vez, na ordem do
//  Build (Menu, Fases 1 a 4, Capítulo 2 e Montanhas da Nevasca):
//    Metroidvania > Construir TUDO (todas as cenas)
//  E quando o projeto abre e falta alguma cena (por exemplo, logo depois
//  de baixar o projeto de um .zip ou do GitHub), ele pergunta se pode
//  montar as que faltam. Assim quem recebe o projeto só precisa clicar
//  em "Montar" e depois dar PLAY.
// =====================================================================
[InitializeOnLoad]
public static class ConstruirTudo
{
    struct Cena
    {
        public string caminho, nome;
        public System.Action construir;
    }

    static readonly Cena[] CENAS =
    {
        new Cena { caminho = "Assets/Scenes/Menu.unity", nome = "Menu Principal", construir = ConstrutorMenu.Construir },
        new Cena { caminho = "Assets/Scenes/Fase1.unity", nome = "Fase 1", construir = ConstrutorFase1.Construir },
        new Cena { caminho = "Assets/Scenes/Fase2.unity", nome = "Fase 2", construir = ConstrutorFase2.Construir },
        new Cena { caminho = "Assets/Scenes/Fase3.unity", nome = "Fase 3", construir = ConstrutorFase3.Construir },
        new Cena { caminho = "Assets/Scenes/Fase4.unity", nome = "Fase 4", construir = ConstrutorFase4.Construir },
        new Cena { caminho = "Assets/Scenes/Capitulo2.unity", nome = "Capítulo 2", construir = ConstrutorCapitulo2.Construir },
        new Cena { caminho = "Assets/Scenes/Capitulo2_Montanha.unity", nome = "Montanhas da Nevasca", construir = ConstrutorMontanha.Construir },
    };

    const string CHAVE_SESSAO = "Metroidvania.PerguntouCenas";

    static ConstruirTudo()
    {
        EditorApplication.delayCall += PerguntarSeFaltar;
    }

    // "Não perguntar mais" vale só para este projeto
    static string ChaveNuncaMais
    {
        get { return "Metroidvania.NaoPerguntarCenas." + Application.dataPath; }
    }

    // Ao abrir o projeto: se faltar alguma cena, pergunta (uma vez cada vez que a Unity abre)
    static void PerguntarSeFaltar()
    {
        if (Application.isBatchMode || BuildPipeline.isBuildingPlayer || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += PerguntarSeFaltar;      // espera a Unity terminar de importar
            return;
        }
        if (SessionState.GetBool(CHAVE_SESSAO, false) || EditorPrefs.GetBool(ChaveNuncaMais, false)) return;
        SessionState.SetBool(CHAVE_SESSAO, true);

        List<string> faltam = new List<string>();
        foreach (Cena c in CENAS)
            if (!File.Exists(c.caminho)) faltam.Add(c.nome);
        if (faltam.Count == 0) return;

        string msg = faltam.Count == CENAS.Length
            ? "As cenas do jogo ainda não foram montadas neste projeto.\n\n" +
              "Montar todas agora? Leva alguns segundos. Depois é só apertar PLAY."
            : "Falta montar: " + string.Join(", ", faltam.ToArray()) + ".\n\nMontar agora?";
        int resposta = EditorUtility.DisplayDialogComplex("Metroidvania", msg, "Montar", "Agora não", "Não perguntar mais");
        if (resposta == 0) Montar(true);
        else if (resposta == 2) EditorPrefs.SetBool(ChaveNuncaMais, true);
    }

    [MenuItem("Metroidvania/Construir TUDO (todas as cenas)", false, -100)]
    public static void ConstruirTodas()
    {
        if (!EditorUtility.DisplayDialog("Construir TUDO",
                "Isso vai criar (ou recriar) TODAS as cenas do jogo: Menu, Fases 1 a 4, Capítulo 2 e Montanhas da Nevasca.\n\n" +
                "Se você mexeu em alguma delas, as mudanças serão substituídas.",
                "Construir tudo", "Cancelar"))
            return;
        Montar(false);
    }

    static void Montar(bool soAsQueFaltam)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        int feitas = 0;
        KitConstrucao.Silencioso = true;
        try
        {
            for (int i = 0; i < CENAS.Length; i++)
            {
                if (soAsQueFaltam && File.Exists(CENAS[i].caminho)) continue;
                EditorUtility.DisplayProgressBar("Metroidvania", "Montando: " + CENAS[i].nome, (float)i / CENAS.Length);
                CENAS[i].construir();
                if (File.Exists(CENAS[i].caminho)) feitas++;
            }
        }
        finally
        {
            KitConstrucao.Silencioso = false;
            EditorUtility.ClearProgressBar();
        }
        AssetDatabase.SaveAssets();
        if (File.Exists(CENAS[0].caminho)) EditorSceneManager.OpenScene(CENAS[0].caminho);
        EditorUtility.DisplayDialog("Pronto!",
            feitas + " cena(s) montada(s).\n\n" +
            "O Menu Principal está aberto: aperte PLAY (o triângulo lá em cima) para jogar.",
            "Bora!");
    }
}
