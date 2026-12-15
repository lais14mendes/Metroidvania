using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =====================================================================
//  CONSTRUTOR DA FASE 2 — "As Ruínas Verticais"  (roda só no editor)
//
//  Menu  Metroidvania > Construir Fase 2
//  Habilidade nova: ESCALADA (Luvas de Escalada no altar do começo).
//  Inimigo novo: MORCEGO (voa e mergulha; o mergulho dá parry).
//
//  MAPA (chão de baixo na altura 0; a fase sobe até a altura 21):
//   x 0-16   Chegada: Mestra da Escalada e o altar com as luvas
//   x 16-19  Muro de 6,5 blocos: só passa escalando
//   x 19-35  Coluna com relíquia no topo, morcegos e buraco com espinhos
//   x 35-50  Fogueira, coração, guarda e a entrada do POÇO
//   x 50-54  O POÇO: subir pulando de parede em parede (espinhos na parede direita!)
//   x 54-68  Topo da torre (altura 16): fogueira, rastejante, morcego
//   x 68-84  Último muro (5 blocos), guarda e a porta de SAÍDA (altura 21)
// =====================================================================
public static class ConstrutorFase2
{
    const string CAMINHO_CENA = "Assets/Scenes/Fase2.unity";

    // ------------------------- PALETA: ruínas com musgo -------------------------
    static readonly Color CorCeu = new Color(0.05f, 0.08f, 0.11f);
    static readonly Color CorLua = new Color(0.85f, 0.95f, 0.9f);
    static readonly Color CorLonge = new Color(0.09f, 0.13f, 0.16f);
    static readonly Color CorPerto = new Color(0.12f, 0.16f, 0.19f);
    static readonly Color CorRuinas = new Color(0.15f, 0.2f, 0.23f);
    static readonly Color CorChao = new Color(0.3f, 0.33f, 0.37f);
    static readonly Color CorParede = new Color(0.23f, 0.26f, 0.3f);
    static readonly Color CorPedra = new Color(0.42f, 0.45f, 0.49f);
    static readonly Color CorMusgo = new Color(0.33f, 0.62f, 0.44f);
    static readonly Color SemTopo = new Color(0f, 0f, 0f, 0f);
    static readonly Color CorMestra = new Color(0.4f, 0.85f, 0.75f);

    [MenuItem("Metroidvania/Construir Fase 2", false, 20)]
    public static void Construir()
    {
        if (!KitConstrucao.Preparar("Construir Fase 2", CAMINHO_CENA)) return;
        Scene cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject jogador = MontarFase();
        KitConstrucao.Salvar(cena, CAMINHO_CENA, 1, jogador,
            "A cena Fase2 foi criada e já está aberta.\n\n" +
            "Aperte PLAY para testar direto, ou jogue a Fase 1 até a porta de saída (ela leva para a Fase 2).\n\n" +
            "Novidade: pegue as LUVAS DE ESCALADA no altar. Na parede: segure a direção dela, W sobe, ESPAÇO pula.");
    }

    [MenuItem("Metroidvania/Abrir Fase 2", false, 21)]
    public static void Abrir()
    {
        KitConstrucao.Abrir(CAMINHO_CENA, "Metroidvania > Construir Fase 2");
    }

    static GameObject MontarFase()
    {
        Transform fundo = KitConstrucao.Grupo("Fundo");
        Transform cenario = KitConstrucao.Grupo("Cenario");
        Transform perigos = KitConstrucao.Grupo("Perigos");
        Transform npcs = KitConstrucao.Grupo("NPCs");
        Transform inimigos = KitConstrucao.Grupo("Inimigos");
        Transform coletaveis = KitConstrucao.Grupo("Coletaveis");
        Transform objetos = KitConstrucao.Grupo("Objetos");

        KitConstrucao.CriarFundo(fundo, new Vector2(18f, 7.5f), CorLua, CorLonge, CorPerto, CorRuinas);

        // ---------------- Cenário (x0, y0, x1, y1) ----------------
        KitConstrucao.Bloco("Parede Esquerda", cenario, -3f, -4f, -1f, 30f, CorParede, SemTopo);
        KitConstrucao.Bloco("Chao - Inicio", cenario, -1f, -4f, 30f, 0f, CorChao, CorMusgo);
        KitConstrucao.Bloco("Altar", cenario, 10.4f, 0f, 11.6f, 0.8f, CorPedra, SemTopo);
        KitConstrucao.Bloco("Muro (precisa escalar)", cenario, 16f, 0f, 19f, 6.5f, CorPedra, CorMusgo);
        KitConstrucao.Bloco("Coluna", cenario, 24f, 0f, 25.5f, 9.5f, CorPedra, CorMusgo);
        KitConstrucao.Bloco("Fundo do Buraco", cenario, 30f, -4f, 35f, -2f, CorChao, CorMusgo);
        KitConstrucao.Bloco("Chao - Meio", cenario, 35f, -4f, 54f, 0f, CorChao, CorMusgo);
        KitConstrucao.Bloco("Parede do Poco (esquerda)", cenario, 47f, 3f, 50f, 22f, CorParede, CorMusgo);
        KitConstrucao.Bloco("Patamar do Poco", cenario, 50f, 6f, 51.2f, 8f, CorPedra, CorMusgo);   // dá para agarrar e subir nele
        KitConstrucao.Bloco("Torre", cenario, 54f, -4f, 68f, 16f, CorParede, CorMusgo);
        KitConstrucao.Bloco("Plataforma Final", cenario, 68f, -4f, 84f, 21f, CorParede, CorMusgo);
        KitConstrucao.Bloco("Parede Direita", cenario, 84f, -4f, 86f, 30f, CorParede, SemTopo);

        // ---------------- Perigos ----------------
        KitConstrucao.CriarEspinhosChao(perigos, 30f, 35f, -2f);
        KitConstrucao.CriarEspinhosParede(perigos, 54f, 10f, 12.5f, -1);   // na parede direita do poço

        // ---------------- Jogador ----------------
        GameObject jogador = KitConstrucao.CriarJogador(1.5f, 0f);

        // ---------------- NPC e as luvas ----------------
        KitConstrucao.CriarNPC(npcs, "Mestra da Escalada", 6f, 0f, CorMestra, GerenciadorTutorial.Licao.Nenhuma, new string[]
        {
            "Você chegou às <b>Ruínas Verticais</b>! Daqui pra frente, o caminho é para <b>CIMA</b>.",
            "Sem as <b>Luvas de Escalada</b>, ninguém passa daquele muro. Elas estão no altar, logo ali!",
            "Com as luvas: pule na parede e <b>segure a direção dela</b> para se agarrar. <b>W</b> sobe, <b>S</b> desce rápido e <b>ESPAÇO</b> pula para longe da parede.",
            "Num corredor estreito, vá pulando de uma parede para a outra. E cuidado com os <b>morcegos</b>: antes do mergulho eles brilham em <b><color=#FFD84A>AMARELO</color></b>... dá para dar parry!"
        }, "");
        KitConstrucao.CriarHabilidade(coletaveis, Habilidade.Escalada, "Luvas de Escalada", 11f, 1.7f);

        // ---------------- Placas ----------------
        KitConstrucao.CriarPlaca(objetos, 14.2f, 0f, "MURO ALTO\nprecisa das LUVAS DE ESCALADA");
        KitConstrucao.CriarPlaca(objetos, 29f, 0f, "Buraco largo!\ncorra (SHIFT) ou quique no morcego (S + J)");
        KitConstrucao.CriarPlaca(objetos, 46.2f, 0f, "O POÇO\npule de uma parede para a outra\n(cuidado com os espinhos!)");
        KitConstrucao.CriarPlaca(objetos, 66.8f, 16f, "Último muro!\nescale até a saída");

        // ---------------- Checkpoints ----------------
        KitConstrucao.CriarFogueira(objetos, 38f, 0f);
        KitConstrucao.CriarFogueira(objetos, 57f, 16f);

        // ---------------- Inimigos ----------------
        KitConstrucao.CriarMorcego(inimigos, 28f, 4.5f);
        KitConstrucao.CriarMorcego(inimigos, 32.5f, 3.5f);
        KitConstrucao.CriarGuarda(inimigos, 44f, 0f, 2.5f);
        KitConstrucao.CriarRastejante(inimigos, 62f, 16f, 3f, -1);
        KitConstrucao.CriarMorcego(inimigos, 63f, 19.5f);
        KitConstrucao.CriarGuarda(inimigos, 76f, 21f, 2f);

        // ---------------- Coletáveis ----------------
        float[,] gemas =
        {
            { 8.5f, 0.7f }, { 13.2f, 0.7f }, { 17.5f, 7.3f }, { 21.5f, 0.7f }, { 23.5f, 5f },
            { 27.5f, 0.7f }, { 32.5f, 3.8f }, { 37f, 0.7f }, { 43f, 0.7f },
            { 52f, 5f }, { 52f, 9.5f }, { 52f, 14.5f },
            { 60f, 16.7f }, { 65.5f, 16.7f }, { 71f, 21.7f }, { 79f, 21.7f }
        };
        for (int i = 0; i < gemas.GetLength(0); i++)
            KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Gema, gemas[i, 0], gemas[i, 1]);
        KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Reliquia, 24.75f, 10.3f);  // topo da coluna
        KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Reliquia, 52.9f, 11.2f);   // no poço, perto dos espinhos
        KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Reliquia, 48.5f, 22.8f);   // topo da parede do poço
        KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Coracao, 41f, 0.8f);

        // ---------------- Saída ----------------
        KitConstrucao.CriarPorta(objetos, 81.5f, 21f);

        // ---------------- Gerenciadores e câmera ----------------
        KitConstrucao.CriarGerenciadores("FASE 2", "As Ruínas Verticais", "Fase3", 3, -8f, false, false);
        KitConstrucao.CriarCamera(jogador.transform, new Vector2(-3f, -4f), new Vector2(86f, 30f), CorCeu);

        return jogador;
    }
}
