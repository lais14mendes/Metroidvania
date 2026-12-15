using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =====================================================================
//  CONSTRUTOR DO CAPÍTULO 2 — "A Casa da Fonte Termal"
//
//  Menu  Metroidvania > Construir Capítulo 2
//  Depois da tela final do Capítulo 1, o jogo continua aqui (com tudo o
//  que você conquistou). A heroína acorda numa casa grande, em estilo
//  oriental; a Maga leva ela até a fonte termal e se apresenta: FRIREN.
//  O roteiro (falas, quem anda, quem senta...) está no CenaCapitulo2.cs.
//
//  MAPA (o piso da casa fica na altura 0.5; o jardim na altura 0):
//   x  0-13   QUARTO: o futon, um pergaminho, a lamparina, a porta de
//             correr (por onde a Maga entra) e um bonsai
//   x 13-32   CORREDOR: cortina (noren), lanternas de papel, mesinha de
//             chá, outro pergaminho e outra lamparina
//   x 32-47   JARDIM: degrau de pedra, cerca de bambu, lanterna de pedra,
//             bambus, um bordo vermelho e a FONTE TERMAL (x 37-41), com
//             duas pedras no meio da água
//   x 54-82   PÁTIO DE TREINO (separado da casa: a cena leva até ele):
//             postes de treino (makiwara), o suporte com a KATANA,
//             cerca, bambus, lanternas de pedra e um bordo
//  Em casa a heroína está sem a espada (e descalça). No pátio, ela treina
//  com a espada de madeira e aprende a MAGIA (corte mágico, tecla F).
// =====================================================================
public static class ConstrutorCapitulo2
{
    const string CAMINHO_CENA = "Assets/Scenes/Capitulo2.unity";

    // ------------------------- PALETA: noite na casa da fonte -------------------------
    // (as cores dos blocos são as "cores-chave" do tema 5 no CatalogoCenario)
    static readonly Color CorCeu = new Color(0.03f, 0.035f, 0.075f);
    static readonly Color CorLua = new Color(0.98f, 0.95f, 0.82f);
    static readonly Color CorLonge = new Color(0.1f, 0.11f, 0.19f);
    static readonly Color CorPerto = new Color(0.07f, 0.12f, 0.11f);
    static readonly Color CorRuinas = new Color(0.12f, 0.2f, 0.15f);
    static readonly Color CorMadeira = new Color(0.55f, 0.38f, 0.24f);
    static readonly Color CorTatame = new Color(0.66f, 0.63f, 0.38f);
    static readonly Color CorParede = new Color(0.36f, 0.25f, 0.2f);
    static readonly Color CorTeto = new Color(0.2f, 0.13f, 0.1f);
    static readonly Color CorAlicerce = new Color(0.3f, 0.29f, 0.33f);
    static readonly Color CorPedra = new Color(0.4f, 0.42f, 0.46f);
    static readonly Color CorRocha = new Color(0.32f, 0.3f, 0.37f);
    static readonly Color CorMusgo = new Color(0.31f, 0.54f, 0.3f);
    static readonly Color SemTopo = new Color(0f, 0f, 0f, 0f);
    // enfeites (sem a arte, ficam desta cor)
    static readonly Color CorPapel = new Color(0.9f, 0.8f, 0.6f);
    static readonly Color CorMadeiraEscura = new Color(0.29f, 0.17f, 0.12f);
    static readonly Color CorAgua = new Color(0.3f, 0.7f, 0.7f, 0.75f);
    static readonly Color CorBambu = new Color(0.37f, 0.54f, 0.24f);

    const float CHAO_CASA = 0.5f, CHAO_JARDIM = 0f;
    const float FIM_CASA = 32f;
    const float VIGA = 5f, TETO = 6.5f;
    const float X_FUTON = 3.6f;
    const float X_PORTA = 8f;             // a porta de correr ocupa x 8 a 10
    const float FONTE_X0 = 37f, FONTE_X1 = 41f;
    const float AGUA_Y = -0.06f;          // superfície da água (quase na altura da borda: a fonte está cheia)
    const float PATIO_X0 = 56f, PATIO_X1 = 80f, CHAO_PATIO = 0f;

    [MenuItem("Metroidvania/Construir Capítulo 2", false, 50)]
    public static void Construir()
    {
        if (!KitConstrucao.Preparar("Construir Capítulo 2", CAMINHO_CENA)) return;
        Scene cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject jogador = Montar();
        KitConstrucao.Salvar(cena, CAMINHO_CENA, 5, jogador,
            "A cena Capitulo2 foi criada e já está aberta.\n\n" +
            "Aperte PLAY para testar direto, ou termine o Capítulo 1: depois da tela final, o jogo continua aqui.\n\n" +
            "As falas ficam no objeto \"Capitulo 2 - Roteiro\" (dá para mudar no Inspector).");
    }

    [MenuItem("Metroidvania/Abrir Capítulo 2", false, 51)]
    public static void Abrir()
    {
        KitConstrucao.Abrir(CAMINHO_CENA, "Metroidvania > Construir Capítulo 2");
    }

    static GameObject Montar()
    {
        Transform fundo = KitConstrucao.Grupo("Fundo");
        Transform cenario = KitConstrucao.Grupo("Cenario");
        Transform casa = KitConstrucao.Grupo("Casa (parede do fundo)");
        Transform enfeites = KitConstrucao.Grupo("Enfeites");
        Transform jardim = KitConstrucao.Grupo("Jardim");
        Transform fonte = KitConstrucao.Grupo("Fonte Termal");

        // a lua: com o parallax, ela aparece bem em cima da fonte na hora da conversa
        KitConstrucao.CriarFundo(fundo, new Vector2(8.5f, 4.7f), CorLua, CorLonge, CorPerto, CorRuinas);

        // ---------------- a casa (x0, y0, x1, y1) ----------------
        KitConstrucao.Bloco("Alicerce", cenario, -2f, -4f, FIM_CASA, CHAO_JARDIM, CorAlicerce, SemTopo);
        KitConstrucao.Bloco("Piso do Quarto (tatame)", cenario, 0f, CHAO_JARDIM, 13f, CHAO_CASA, CorMadeira, CorTatame);
        KitConstrucao.Bloco("Piso do Corredor", cenario, 13f, CHAO_JARDIM, FIM_CASA, CHAO_CASA, CorMadeira, SemTopo);
        KitConstrucao.Bloco("Parede Esquerda", cenario, -2f, CHAO_JARDIM, 0f, TETO, CorParede, SemTopo);
        KitConstrucao.Bloco("Teto", cenario, -2f, TETO, FIM_CASA + 0.6f, 9.5f, CorTeto, SemTopo);

        // parede do fundo: painéis de shoji (2 blocos cada), a faixa de cima, a viga e os pilares
        for (float x = 0f; x < FIM_CASA - 0.01f; x += 2f)
        {
            if (Mathf.Abs(x - X_PORTA) > 0.01f)
                KitConstrucao.Enfeite("Casa - Parede Shoji", casa, x, CHAO_CASA, x + 2f, VIGA, CorPapel, -9);
            KitConstrucao.Enfeite("Casa - Faixa de Cima", casa, x, VIGA, x + 2f, TETO, new Color(0.7f, 0.6f, 0.47f), -9);
        }
        GameObject vao = KitConstrucao.Enfeite("Casa - Vao da Porta", casa, X_PORTA, CHAO_CASA, X_PORTA + 2f, VIGA, new Color(0.95f, 0.8f, 0.5f), -8);
        GameObject folha = KitConstrucao.Enfeite("Casa - Porta de Correr", casa, X_PORTA, CHAO_CASA, X_PORTA + 2f, VIGA, new Color(0.85f, 0.75f, 0.55f), -7);
        KitConstrucao.Enfeite("Casa - Viga", casa, 0f, VIGA - 0.16f, FIM_CASA, VIGA + 0.16f, CorMadeiraEscura, -6);
        foreach (float x in new[] { 0.22f, 13f, 22.5f, FIM_CASA - 0.22f })
            KitConstrucao.Enfeite("Casa - Pilar", casa, x - 0.22f, CHAO_CASA, x + 0.22f, TETO, CorMadeiraEscura, -5);

        // ---------------- enfeites da casa (sem colisão) ----------------
        Pendurado("Casa - Pergaminho", enfeites, 5.9f, 3.0f, 1.0625f, 3.25f, new Color(0.25f, 0.3f, 0.36f), -6, 0);
        Pendurado("Casa - Pergaminho", enfeites, 24.6f, 3.0f, 1.0625f, 3.25f, new Color(0.25f, 0.3f, 0.36f), -6, 0);
        NoChao("Casa - Lamparina", enfeites, 7.0f, CHAO_CASA, 1.25f, 1.75f, CorPapel, -4);
        NoChao("Casa - Lamparina", enfeites, 30.2f, CHAO_CASA, 1.25f, 1.75f, CorPapel, -4);
        NoChao("Casa - Bonsai", enfeites, 11.3f, CHAO_CASA, 1.75f, 1.75f, new Color(0.25f, 0.45f, 0.27f), -4);
        NoChao("Casa - Mesinha de Cha", enfeites, 18.6f, CHAO_CASA, 2.25f, 1.125f, CorMadeira, -4);
        Pendurado("Casa - Cortina", enfeites, 13f, VIGA, 2.25f, 1.875f, new Color(0.15f, 0.22f, 0.45f), -3, 1);
        foreach (float x in new[] { 16.2f, 21f, 27.2f })
            Pendurado("Casa - Lanterna de Papel", enfeites, x, VIGA - 0.16f, 1.125f, 2f, new Color(0.75f, 0.2f, 0.17f), -3, 1);

        // ---------------- o jardim ----------------
        KitConstrucao.Bloco("Degrau de Pedra", cenario, FIM_CASA, CHAO_JARDIM, FIM_CASA + 1.2f, CHAO_JARDIM + 0.25f, CorPedra, SemTopo);
        KitConstrucao.Bloco("Chao do Jardim", cenario, FIM_CASA, -4f, 35.8f, CHAO_JARDIM, CorPedra, CorMusgo);
        KitConstrucao.Bloco("Borda da Fonte", cenario, 35.8f, -4f, FONTE_X0, CHAO_JARDIM, CorRocha, CorMusgo);
        KitConstrucao.Bloco("Fundo da Fonte", cenario, FONTE_X0, -4f, FONTE_X1, -1.3f, CorRocha, SemTopo);
        KitConstrucao.Bloco("Borda da Fonte", cenario, FONTE_X1, -4f, 42.2f, CHAO_JARDIM, CorRocha, CorMusgo);
        KitConstrucao.Bloco("Chao do Jardim", cenario, 42.2f, -4f, 47f, CHAO_JARDIM, CorPedra, CorMusgo);
        KitConstrucao.Bloco("Rochedo", cenario, 47f, -4f, 49f, 9.5f, CorRocha, SemTopo);

        // cerca, árvore, bambus, lanterna e pedras
        KitConstrucao.Enfeite("Casa - Cerca de Bambu", jardim, FIM_CASA, CHAO_JARDIM, 47f, 1.625f, new Color(0.6f, 0.5f, 0.3f), -8);
        NoChao("Casa - Bordo", jardim, 43.4f, CHAO_JARDIM, 5.5f, 6.5f, new Color(0.7f, 0.22f, 0.15f), -9);
        NoChao("Casa - Bambus", jardim, 33.2f, CHAO_JARDIM, 1.75f, 7.5f, CorBambu, -7);
        NoChao("Casa - Bambus", jardim, 45.9f, CHAO_JARDIM, 1.75f, 7.5f, CorBambu, -7);
        NoChao("Casa - Lanterna de Pedra", jardim, 34.3f, CHAO_JARDIM, 1.375f, 2.5f, new Color(0.5f, 0.5f, 0.55f), -6);
        NoChao("Casa - Pedra Grande", jardim, 46.3f, CHAO_JARDIM, 2f, 1.125f, CorRocha, -5);
        NoChao("Casa - Pedra Media", jardim, 35.2f, CHAO_JARDIM, 1.25f, 0.6875f, CorRocha, -5);

        // a fonte: fundo escuro, as pedras do caminho, a água (na frente das pernas) e o vapor
        KitConstrucao.Enfeite("Dentro da Fonte", fonte, FONTE_X0, -1.3f, FONTE_X1, CHAO_JARDIM, new Color(0.06f, 0.12f, 0.13f), -2);
        Vector2[] pedras = { new Vector2(38.3f, -0.03f), new Vector2(39.7f, -0.03f) };
        foreach (Vector2 p in pedras)
            KitConstrucao.Enfeite("Casa - Pedra do Caminho", fonte, p.x - 0.4375f, p.y - 0.1875f, p.x + 0.4375f, p.y + 0.1875f, CorRocha, 17);
        KitConstrucao.Enfeite("Casa - Agua Termal", fonte, FONTE_X0, AGUA_Y - 1.25f, FONTE_X1, AGUA_Y, CorAgua, 24);
        GameObject vapor = KitConstrucao.NovoObjeto("Vapor", fonte, new Vector3((FONTE_X0 + FONTE_X1) * 0.5f, AGUA_Y - 0.05f, 0f));
        VaporTermal vt = vapor.AddComponent<VaporTermal>();
        vt.largura = FONTE_X1 - FONTE_X0 - 0.4f;
        GameObject som = KitConstrucao.NovoObjeto("Som da Agua", fonte, new Vector3((FONTE_X0 + FONTE_X1) * 0.5f, 0f, 0f));
        som.AddComponent<SomAmbiente>();

        // ---------------- o pátio de treino (x 54-82) ----------------
        Transform patio = KitConstrucao.Grupo("Patio de Treino");
        KitConstrucao.Bloco("Muro do Patio (esq)", cenario, PATIO_X0 - 2f, -4f, PATIO_X0, 9.5f, CorRocha, SemTopo);
        KitConstrucao.Bloco("Chao do Patio", cenario, PATIO_X0, -4f, PATIO_X1, CHAO_PATIO, CorPedra, CorMusgo);
        KitConstrucao.Bloco("Muro do Patio (dir)", cenario, PATIO_X1, -4f, PATIO_X1 + 2f, 9.5f, CorRocha, SemTopo);
        KitConstrucao.Enfeite("Casa - Cerca de Bambu", patio, PATIO_X0, CHAO_PATIO, PATIO_X1, 1.625f, new Color(0.6f, 0.5f, 0.3f), -8);
        NoChao("Casa - Bambus", patio, 56.9f, CHAO_PATIO, 1.75f, 7.5f, CorBambu, -7);
        NoChao("Casa - Bambus", patio, 79.1f, CHAO_PATIO, 1.75f, 7.5f, CorBambu, -7);
        NoChao("Casa - Bordo", patio, 76.2f, CHAO_PATIO, 5.5f, 6.5f, new Color(0.7f, 0.22f, 0.15f), -9);
        NoChao("Casa - Lanterna de Pedra", patio, 66.6f, CHAO_PATIO, 1.375f, 2.5f, new Color(0.5f, 0.5f, 0.55f), -6);
        NoChao("Casa - Lanterna de Pedra", patio, 73.4f, CHAO_PATIO, 1.375f, 2.5f, new Color(0.5f, 0.5f, 0.55f), -6);
        NoChao("Casa - Makiwara", patio, 61.2f, CHAO_PATIO, 0.875f, 1.875f, new Color(0.55f, 0.42f, 0.26f), -5);
        NoChao("Casa - Makiwara", patio, 70.0f, CHAO_PATIO, 0.875f, 1.875f, new Color(0.55f, 0.42f, 0.26f), -5);
        NoChao("Casa - Pedra Grande", patio, 78.4f, CHAO_PATIO, 2f, 1.125f, CorRocha, -5);
        GameObject suporte = KitConstrucao.Enfeite("Casa - Suporte de Espadas", patio, 57.95f - 1.125f, CHAO_PATIO, 57.95f + 1.125f, CHAO_PATIO + 1.625f,
                                                   new Color(0.29f, 0.17f, 0.12f), -4);

        // ---------------- a heroína (em casa: sem a espada, descalça e ainda machucada) ----------------
        GameObject jogador = KitConstrucao.CriarJogador(X_FUTON, CHAO_CASA);
        Jogador j = jogador.GetComponent<Jogador>();
        j.arteDoPersonagem = "heroina_casa";
        j.desarmada = true;
        j.vidaInicial = 2;

        // ---------------- o roteiro ----------------
        GameObject futon = KitConstrucao.NovoObjeto("Futon", enfeites, new Vector3(X_FUTON, CHAO_CASA, 0f));
        GameObject roteiroGo = KitConstrucao.NovoObjeto("Capitulo 2 - Roteiro", null, Vector3.zero);
        CenaCapitulo2 roteiro = roteiroGo.AddComponent<CenaCapitulo2>();
        roteiro.futon = futon.transform;
        roteiro.portaFolha = folha.transform;
        roteiro.portaVao = vao.transform;
        roteiro.larguraPorta = 2f;
        roteiro.chaoCasa = CHAO_CASA;
        roteiro.chaoJardim = CHAO_JARDIM;
        roteiro.xFimDaCasa = FIM_CASA;
        roteiro.larguraDegrau = 1.2f;
        roteiro.alturaDegrau = 0.25f;
        roteiro.paradasGuia = new[] { 15f, 23.5f, 30.6f, 35f };
        roteiro.xGatilhoFonte = 33.6f;
        roteiro.xBordaEsquerda = FONTE_X0;
        roteiro.xSentarHeroina = FONTE_X0 - 0.12f;     // o quadril na beira: os joelhos passam da pedra e as canelas ficam na água
        roteiro.xSentarFriren = FONTE_X1 + 0.12f;
        roteiro.pedrasCaminho = pedras;
        roteiro.quartoMin = new Vector2(0.2f, -1.6f);
        roteiro.quartoMax = new Vector2(9.8f, 3.8f);
        roteiro.fonteMin = new Vector2(33.4f, -2.3f);
        roteiro.fonteMax = new Vector2(44.6f, 4.0f);
        roteiro.casaMin = new Vector2(-2f, -1.8f);
        roteiro.casaMax = new Vector2(49f, 9f);
        // o pátio de treino
        roteiro.chaoPatio = CHAO_PATIO;
        roteiro.xPatioMin = PATIO_X0 + 1.4f;
        roteiro.xPatioMax = PATIO_X1 - 1.4f;
        roteiro.xHeroinaTreino = 62.5f;
        roteiro.xFrirenTreino = 71.5f;
        roteiro.patioMin = new Vector2(PATIO_X0 - 2f, -1.8f);
        roteiro.patioMax = new Vector2(PATIO_X1 + 2f, 9f);
        roteiro.patioCenaMin = new Vector2(57f, -2.2f);
        roteiro.patioCenaMax = new Vector2(76f, 5.6f);
        roteiro.suporteEspadas = suporte.GetComponent<SpriteRenderer>();
        roteiro.cenaMontanha = "Capitulo2_Montanha";

        // ---------------- gerenciadores e câmera ----------------
        GameObject ger = KitConstrucao.CriarGerenciadores("CAPÍTULO 2", "A Casa da Fonte Termal", "", 0, -8f, true, true);
        GerenciadorJogo gj = ger.GetComponent<GerenciadorJogo>();
        gj.temaDoCenario = 5;                 // a arte da casa da fonte termal
        gj.cenaDoProximoCapitulo = "";
        ger.GetComponent<GerenciadorAudio>().trilhaGerada = TrilhaGerada.Casa;
        // os limites cobrem a casa E o pátio (o fundo é montado até onde a câmera pode ir); a cena restringe à casa no começo
        Camera cam = KitConstrucao.CriarCamera(jogador.transform, new Vector2(-2f, -1.8f), new Vector2(PATIO_X1 + 2f, 9f), CorCeu);
        cam.orthographicSize = 5.2f;          // um pouco mais perto: a casa é aconchegante

        return jogador;
    }

    // Enfeite apoiado no chão: (x, chão) = meio da base
    static void NoChao(string nome, Transform pai, float x, float chao, float largura, float altura, Color cor, int ordem)
    {
        KitConstrucao.Enfeite(nome, pai, x - largura * 0.5f, chao, x + largura * 0.5f, chao + altura, cor, ordem);
    }

    // Enfeite pendurado (ancora 1: y = o topo) ou na parede (ancora 0: y = o meio)
    static void Pendurado(string nome, Transform pai, float x, float y, float largura, float altura, Color cor, int ordem, int ancora)
    {
        float y1 = ancora == 1 ? y : y + altura * 0.5f;
        KitConstrucao.Enfeite(nome, pai, x - largura * 0.5f, y1 - altura, x + largura * 0.5f, y1, cor, ordem);
    }
}
