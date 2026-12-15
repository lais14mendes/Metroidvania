using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =====================================================================
//  CONSTRUTOR DA FASE 4 — "O Trono do Trovão"  (a luta contra o CHEFE)
//
//  Menu  Metroidvania > Construir Fase 4
//  O chefe: FULGOR, o Cavaleiro do Trovão (espada de trovão).
//    Golpe AMARELO = PARRY (K)   |   Golpe VERMELHO = só o DASH (L) salva
//    Fase 1: 4 ataques   |   Fase 2 (metade da vida): os mesmos, mais rápidos, e mais 2
//
//  MAPA (chão na altura 0):
//   x -1-29   Caminho até o trono: Guardiã Ferida (explica amarelo x vermelho) e fogueira
//   x 29-31   Portão da arena (fecha quando a luta começa)
//   x 31-59   ARENA: o chefe espera no trono, lá no alto à direita
// =====================================================================
public static class ConstrutorFase4
{
    const string CAMINHO_CENA = "Assets/Scenes/Fase4.unity";

    // ------------------------- PALETA: tempestade -------------------------
    static readonly Color CorCeu = new Color(0.06f, 0.06f, 0.1f);
    static readonly Color CorLua = new Color(0.85f, 0.88f, 1f);
    static readonly Color CorLonge = new Color(0.1f, 0.1f, 0.16f);
    static readonly Color CorPerto = new Color(0.13f, 0.12f, 0.2f);
    static readonly Color CorRuinas = new Color(0.17f, 0.15f, 0.24f);
    static readonly Color CorChao = new Color(0.32f, 0.3f, 0.38f);
    static readonly Color CorParede = new Color(0.24f, 0.22f, 0.3f);
    static readonly Color CorArena = new Color(0.19f, 0.17f, 0.25f);
    static readonly Color CorPedra = new Color(0.45f, 0.42f, 0.52f);
    static readonly Color CorTopo = new Color(0.55f, 0.62f, 0.9f);
    static readonly Color CorEnfeite = new Color(0.15f, 0.14f, 0.21f);
    static readonly Color SemTopo = new Color(0f, 0f, 0f, 0f);
    static readonly Color CorGuardia = new Color(0.95f, 0.65f, 0.45f);

    [MenuItem("Metroidvania/Construir Fase 4", false, 40)]
    public static void Construir()
    {
        if (!KitConstrucao.Preparar("Construir Fase 4", CAMINHO_CENA)) return;
        Scene cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject jogador = MontarFase();
        KitConstrucao.Salvar(cena, CAMINHO_CENA, 3, jogador,
            "A cena Fase4 foi criada e já está aberta.\n\n" +
            "Aperte PLAY para testar direto, ou jogue a Fase 3 até a porta de saída.\n\n" +
            "O CHEFE: golpe AMARELO = PARRY (K)  |  golpe VERMELHO = DASH (L)!");
    }

    [MenuItem("Metroidvania/Abrir Fase 4", false, 41)]
    public static void Abrir()
    {
        KitConstrucao.Abrir(CAMINHO_CENA, "Metroidvania > Construir Fase 4");
    }

    static GameObject MontarFase()
    {
        Transform fundo = KitConstrucao.Grupo("Fundo");
        Transform cenario = KitConstrucao.Grupo("Cenario");
        Transform enfeites = KitConstrucao.Grupo("Enfeites");
        Transform npcs = KitConstrucao.Grupo("NPCs");
        Transform inimigos = KitConstrucao.Grupo("Chefe");
        Transform coletaveis = KitConstrucao.Grupo("Coletaveis");
        Transform objetos = KitConstrucao.Grupo("Objetos");

        KitConstrucao.CriarFundo(fundo, new Vector2(16f, 7.5f), CorLua, CorLonge, CorPerto, CorRuinas);

        // ---------------- Cenário (x0, y0, x1, y1) ----------------
        KitConstrucao.Bloco("Parede Esquerda", cenario, -3f, -4f, -1f, 22f, CorParede, SemTopo);
        KitConstrucao.Bloco("Teto (fora da tela)", cenario, -3f, 20f, 61f, 22f, CorCeu, SemTopo);
        KitConstrucao.Bloco("Chao", cenario, -1f, -4f, 59f, 0f, CorChao, CorTopo);
        KitConstrucao.Bloco("Pedra do Caminho", cenario, 15f, 2.4f, 17.4f, 2.9f, CorPedra, CorTopo);
        // a arena: paredes e teto
        KitConstrucao.Bloco("Fachada da Arena", cenario, 29f, 3.6f, 31f, 20f, CorParede, SemTopo);
        KitConstrucao.Bloco("Teto da Arena", cenario, 29f, 15f, 61f, 20f, CorArena, SemTopo);
        KitConstrucao.Bloco("Parede Direita", cenario, 59f, -4f, 61f, 22f, CorParede, SemTopo);
        // o trono, lá no alto (desaba quando o chefe pula)
        GameObject trono = KitConstrucao.Bloco("Trono", cenario, 54f, 10f, 59f, 10.6f, CorPedra, CorTopo);
        GameObject encosto = KitConstrucao.Enfeite("Encosto do Trono", trono.transform, 57.6f, 10.6f, 58.8f, 13.4f, CorPedra, -1);
        KitConstrucao.Enfeite("Joia do Trono", encosto.transform, 58f, 12.5f, 58.4f, 12.9f, new Color(0.6f, 0.9f, 1f), 0);

        // ---------------- Enfeites (sem colisão) ----------------
        KitConstrucao.Enfeite("Coluna quebrada", enfeites, 3f, 0f, 4f, 5f, CorEnfeite, -8);
        KitConstrucao.Enfeite("Coluna quebrada", enfeites, 8.5f, 0f, 9.5f, 7f, CorEnfeite, -8);
        KitConstrucao.Enfeite("Coluna quebrada", enfeites, 19f, 0f, 20f, 4.5f, CorEnfeite, -8);
        KitConstrucao.Enfeite("Coluna quebrada", enfeites, 24.5f, 0f, 25.5f, 6.5f, CorEnfeite, -8);
        // o salão do trono fica dentro do grupo "Fundo": na luta ele também fica vermelho
        KitConstrucao.Enfeite("Fundo da Arena", fundo, 31f, 0f, 59f, 15f, new Color(0.11f, 0.1f, 0.16f), -9);
        KitConstrucao.Enfeite("Janela", fundo, 37.5f, 5.5f, 41f, 11.5f, new Color(0.16f, 0.17f, 0.28f), -8);
        KitConstrucao.Enfeite("Janela", fundo, 48f, 5.5f, 51.5f, 11.5f, new Color(0.16f, 0.17f, 0.28f), -8);
        KitConstrucao.Enfeite("Estandarte", fundo, 34f, 6.5f, 35.4f, 12.5f, new Color(0.3f, 0.2f, 0.45f), -7);
        KitConstrucao.Enfeite("Estandarte", fundo, 44.1f, 6.5f, 45.5f, 12.5f, new Color(0.3f, 0.2f, 0.45f), -7);
        KitConstrucao.Enfeite("Raio do Estandarte", fundo, 34.5f, 8.5f, 34.9f, 10.8f, new Color(0.65f, 0.85f, 1f), -6);
        KitConstrucao.Enfeite("Raio do Estandarte", fundo, 44.6f, 8.5f, 45f, 10.8f, new Color(0.65f, 0.85f, 1f), -6);

        // ---------------- Jogador ----------------
        GameObject jogador = KitConstrucao.CriarJogador(1.5f, 0f);

        // ---------------- NPC ----------------
        KitConstrucao.CriarNPC(npcs, "Guardiã Ferida", 11f, 0f, CorGuardia, GerenciadorTutorial.Licao.Nenhuma, new string[]
        {
            "Você chegou ao <b>Trono do Trovão</b>... Eu tentei enfrentar o cavaleiro que mora ali. Olha só como eu fiquei.",
            "Os golpes dele que brilham em <b><color=#FFD84A>AMARELO</color></b> dá para aparar com o <b>PARRY (K)</b>. Apare a segunda espadada e ele fica tonto!",
            "Mas os que brilham em <b><color=#FF4A3D>VERMELHO</color></b>... nem tente aparar! Só o <b>DASH (L)</b> salva: atravesse o golpe enquanto está invencível.",
            "Quando ele perder metade da vida, vai ficar furioso: mais rápido e com golpes novos. Descanse na fogueira antes de entrar!"
        }, "");

        // ---------------- Placas ----------------
        KitConstrucao.CriarPlaca(objetos, 5.5f, 0f, "O TRONO DO TROVÃO\núltima fase");
        KitConstrucao.CriarPlaca(objetos, 26.3f, 0f, "PORTÃO DO TRONO\nAMARELO = PARRY (K)\nVERMELHO = DASH (L)");

        // ---------------- Checkpoint ----------------
        KitConstrucao.CriarFogueira(objetos, 22.5f, 0f);

        // ---------------- Coletáveis ----------------
        float[,] gemas = { { 7f, 0.7f }, { 13.5f, 0.7f }, { 16.2f, 3.6f }, { 18.5f, 0.7f }, { 27.5f, 0.7f } };
        for (int i = 0; i < gemas.GetLength(0); i++)
            KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Gema, gemas[i, 0], gemas[i, 1]);

        // ---------------- A arena e o chefe ----------------
        Chefe chefe = KitConstrucao.CriarChefe(inimigos, 56.5f, 10.6f);
        GameObject portao = KitConstrucao.CriarPortao(objetos, 29.5f, 0f, 30.5f, 3.6f, CorParede);
        GameObject saida = KitConstrucao.CriarPorta(objetos, 56f, 0f);
        saida.SetActive(false);

        GameObject arenaGo = KitConstrucao.NovoObjeto("Arena do Chefe", null, new Vector3(45f, 7.5f, 0f));
        ArenaChefe arena = arenaGo.AddComponent<ArenaChefe>();
        arena.chefe = chefe;
        arena.arenaMinimo = new Vector2(31f, 0f);
        arena.arenaMaximo = new Vector2(59f, 15f);
        arena.xGatilho = 33.5f;
        arena.pontoPouso = new Vector2(50f, 0f);
        arena.portao = portao;
        arena.trono = trono;
        arena.saida = saida;
        arena.fundo = fundo;
        chefe.arena = arena;

        // ---------------- Gerenciadores e câmera ----------------
        GameObject ger = KitConstrucao.CriarGerenciadores("FASE 4", "O Trono do Trovão", "", 1, -8f, true, true);
        GerenciadorJogo gj = ger.GetComponent<GerenciadorJogo>();
        gj.ultimaFase = true;
        gj.mensagemFinal = "Você derrotou FULGOR, o Cavaleiro do Trovão!";
        ger.GetComponent<GerenciadorAudio>().trilhaGerada = TrilhaGerada.Chefe;
        KitConstrucao.CriarCamera(jogador.transform, new Vector2(-3f, -4f), new Vector2(61f, 20f), CorCeu);

        return jogador;
    }
}
