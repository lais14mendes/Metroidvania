using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =====================================================================
//  CONSTRUTOR DO CAPÍTULO 2 — "As Montanhas da Nevasca"  (roda só no editor)
//
//  Menu  Metroidvania > Construir Montanhas da Nevasca
//  Depois do treino com a Friren, ela deixa a heroína no PORTÃO DO REINO
//  e a fase começa (a Friren se despede com o controle já na sua mão).
//  Habilidade nova: MAGIA (F) — o CORTE MÁGICO azul. Ele quebra o GELO
//  MÁGICO (a espada não quebra) e atravessa os inimigos.
//  Novidades: VENTO com rajadas, neve caindo, estalactites que caem,
//  LOBOS DA NEVASCA (bote = parry), ESPÍRITOS DE GELO (estilhaços = parry)
//  e a PRAGA (roxa) tomando conta da montanha perto do comandante.
//  Fase longa, com os checkpoints mais afastados.
//
//  MAPA (o chão começa na altura 0 e termina no planalto, na altura 15):
//   x -10-22   O PORTÃO DO REINO (a Friren fica no vão do portão)
//   x  22-60   Encosta: o primeiro lobo e o TÚNEL com o gelo mágico
//   x  56-88   Cumeeira do VENTO: pedras com buracos (espinhos de gelo)
//              e um espírito de gelo. Relíquia 1 em cima do último buraco
//   x  85-106  Checkpoint 1
//   x 100-156  CAVERNA DE GELO: estalactites que caem, lobo, morcegos,
//              buraco com espinhos. Relíquia 2 presa num gelo mágico
//   x 152      Checkpoint 2
//   x 156-200  PENHASCOS: escale duas paredes; lá em cima, VENTO forte e
//              plataformas de gelo sobre o vale (espinhos lá embaixo).
//              Relíquia 3 em cima de um bloco de gelo flutuando
//   x 200-262  PLANALTO e a PRAGA: lobos, espírito, o segundo túnel de
//              gelo mágico e um gelo com um coração dentro
//   x 262      Checkpoint 4 (o último antes do comandante)
//   x 262-303  A ARENA do 1º comandante: o ESPECTRO GLACIAL (a parede de
//              gelo fecha a saída, a neblina, os olhos, os pés presos no
//              gelo e a lança: só o parry salva... e a luta em 2 fases).
//              Depois vem a FALSA VITÓRIA: a câmera vai até a PORTA (o arco
//              de onde ele saiu), ENTRAR / AINDA NÃO, os cristais sobem, a
//              explosão... e a fase 3, a VERDADEIRA FORMA
// =====================================================================
public static class ConstrutorMontanha
{
    const string CAMINHO_CENA = "Assets/Scenes/Capitulo2_Montanha.unity";

    // ------------------------- PALETA: noite de nevasca -------------------------
    // (as cores dos blocos são as "cores-chave" do tema 6 no CatalogoCenario)
    static readonly Color CorCeu = new Color(0.05f, 0.07f, 0.13f);
    static readonly Color CorLua = new Color(0.9f, 0.93f, 1f);
    static readonly Color CorLonge = new Color(0.14f, 0.17f, 0.27f);
    static readonly Color CorPerto = new Color(0.09f, 0.12f, 0.2f);
    static readonly Color CorRuinas = new Color(0.12f, 0.16f, 0.26f);
    static readonly Color CorNeve = new Color(0.42f, 0.47f, 0.58f);
    static readonly Color CorRocha = new Color(0.26f, 0.29f, 0.38f);
    static readonly Color CorGelo = new Color(0.55f, 0.75f, 0.9f);
    static readonly Color CorPedra = new Color(0.48f, 0.5f, 0.56f);
    static readonly Color CorPraga = new Color(0.3f, 0.18f, 0.36f);
    static readonly Color CorNeveTopo = new Color(0.92f, 0.95f, 1f);
    static readonly Color SemTopo = new Color(0f, 0f, 0f, 0f);
    // enfeites (sem a arte, ficam desta cor)
    static readonly Color CorPinheiro = new Color(0.12f, 0.18f, 0.28f);
    static readonly Color CorMuralha = new Color(0.55f, 0.55f, 0.6f);
    static readonly Color CorPragaEnfeite = new Color(0.5f, 0.25f, 0.6f);
    static readonly Color CorFundoCaverna = new Color(0.1f, 0.12f, 0.18f);
    static readonly Color CorFundoPraga = new Color(0.14f, 0.08f, 0.18f);

    const float FIM = 303f;

    [MenuItem("Metroidvania/Construir Montanhas da Nevasca", false, 52)]
    public static void Construir()
    {
        if (!KitConstrucao.Preparar("Construir Montanhas da Nevasca", CAMINHO_CENA)) return;
        Scene cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject jogador = Montar();
        KitConstrucao.Salvar(cena, CAMINHO_CENA, 6, jogador,
            "A cena Capitulo2_Montanha foi criada e já está aberta.\n\n" +
            "Aperte PLAY para testar direto, ou jogue o Capítulo 2: depois do treino com a Friren, o jogo continua aqui.\n\n" +
            "Novidade: MAGIA (F) = corte mágico. Só ele quebra o GELO MÁGICO!\n\n" +
            "No fim: a arena do 1º comandante, o ESPECTRO GLACIAL.");
    }

    [MenuItem("Metroidvania/Abrir Montanhas da Nevasca", false, 53)]
    public static void Abrir()
    {
        KitConstrucao.Abrir(CAMINHO_CENA, "Metroidvania > Construir Montanhas da Nevasca");
    }

    // (ordem dos enfeites: maior que -10, para ficarem NA FRENTE dos pinheiros do fundo, que andam no parallax)
    static GameObject Montar()
    {
        Transform fundo = KitConstrucao.Grupo("Fundo");
        Transform cenario = KitConstrucao.Grupo("Cenario");
        Transform enfeites = KitConstrucao.Grupo("Enfeites");
        Transform perigos = KitConstrucao.Grupo("Perigos");
        Transform inimigos = KitConstrucao.Grupo("Inimigos");
        Transform coletaveis = KitConstrucao.Grupo("Coletaveis");
        Transform objetos = KitConstrucao.Grupo("Objetos");

        KitConstrucao.CriarFundo(fundo, new Vector2(14f, 8f), CorLua, CorLonge, CorPerto, CorRuinas, FIM);

        // ================= 0) O PORTÃO DO REINO (x -10 a 22) =================
        KitConstrucao.Bloco("Muralha do Reino", cenario, -10f, -4f, -7f, 40f, CorPedra, SemTopo);
        KitConstrucao.Bloco("Chao - Portao", cenario, -7f, -4f, 22f, 0f, CorNeve, CorNeveTopo);
        KitConstrucao.Enfeite("Neve - Muralha", enfeites, -12f, 0f, 14f, 5.25f, CorMuralha, -9);      // passa atrás do portão
        NoChao("Neve - Portao do Reino", enfeites, 0f, 0f, 9f, 10f, new Color(0.35f, 0.25f, 0.2f), -8);
        NoChao("Neve - Lanterna de Pedra", enfeites, 6.2f, 0f, 1.375f, 2.5f, new Color(0.5f, 0.5f, 0.55f), -6);
        NoChao("Neve - Pinheiro", enfeites, 15.5f, 0f, 3.5f, 7f, CorPinheiro, -7);
        NoChao("Neve - Rocha", enfeites, 10.2f, 0f, 2.5f, 1.5f, CorRocha, -5);
        KitConstrucao.CriarPlaca(objetos, 12.6f, 0f, "MONTANHAS DA NEVASCA\no 1º comandante espera lá no alto");

        // ================= 1) ENCOSTA E O PRIMEIRO TÚNEL (x 22 a 60) =================
        KitConstrucao.Bloco("Degrau", cenario, 22f, -4f, 30f, 1.5f, CorNeve, CorNeveTopo);
        KitConstrucao.Bloco("Encosta", cenario, 30f, -4f, 60f, 3f, CorNeve, CorNeveTopo);
        KitConstrucao.Bloco("Rocha do Tunel", cenario, 37f, 7f, 52f, 40f, CorRocha, CorNeveTopo);
        KitConstrucao.CriarGeloMagico(perigos, 44f, 3f, 45.25f, 7f);
        // a parede do fundo do túnel (sem ela, dava para ver o céu "através" da montanha)
        KitConstrucao.Enfeite("Neve - Fundo da Caverna", enfeites, 37f, 2.5f, 52f, 7.5f, CorFundoCaverna, -9);
        NoChao("Neve - Pinheiro", enfeites, 26f, 1.5f, 3.5f, 7f, CorPinheiro, -7);
        NoChao("Neve - Rocha", enfeites, 32.5f, 3f, 2.5f, 1.5f, CorRocha, -5);
        NoChao("Neve - Pinheiro", enfeites, 55.5f, 3f, 3.5f, 7f, CorPinheiro, -7);
        KitConstrucao.CriarPlaca(objetos, 35f, 3f, "GELO MÁGICO no túnel:\na espada não quebra!\nMAGIA = F");
        KitConstrucao.CriarLobo(inimigos, 31.5f, 3f, 2.2f);

        // ================= 2) A CUMEEIRA DO VENTO (x 56 a 88) =================
        KitConstrucao.Bloco("Fosso 1", cenario, 60f, -4f, 64f, -1f, CorRocha, SemTopo);
        KitConstrucao.Bloco("Pedra 1", cenario, 64f, -4f, 70f, 3.5f, CorNeve, CorNeveTopo);
        KitConstrucao.Bloco("Fosso 2", cenario, 70f, -4f, 74.5f, -1f, CorRocha, SemTopo);
        KitConstrucao.Bloco("Pedra 2", cenario, 74.5f, -4f, 80f, 4f, CorNeve, CorNeveTopo);
        KitConstrucao.Bloco("Fosso 3", cenario, 80f, -4f, 85f, -1f, CorRocha, SemTopo);
        KitConstrucao.CriarEspinhosChao(perigos, 60f, 64f, -1f);
        KitConstrucao.CriarEspinhosChao(perigos, 70f, 74.5f, -1f);
        KitConstrucao.CriarEspinhosChao(perigos, 80f, 85f, -1f);
        KitConstrucao.CriarVento(perigos, 56f, -2f, 88f, 18f, -2.5f, 3f, 4.5f, 0.5f);
        KitConstrucao.CriarEspirito(inimigos, 77f, 8.5f);
        KitConstrucao.CriarPlaca(objetos, 57.5f, 3f, "VENTO FORTE!\npule entre as rajadas\n(a neve avisa)");
        NoChao("Neve - Rocha", enfeites, 67f, 3.5f, 2.5f, 1.5f, CorRocha, -5);

        // ================= 3) CHECKPOINT 1 E A CAVERNA DE GELO (x 85 a 156) =================
        KitConstrucao.Bloco("Pedra 3", cenario, 85f, -4f, 106f, 3f, CorNeve, CorNeveTopo);
        KitConstrucao.CriarFogueira(objetos, 95f, 3f);
        NoChao("Neve - Pinheiro", enfeites, 89f, 3f, 3.5f, 7f, CorPinheiro, -7);
        KitConstrucao.Bloco("Teto da Caverna", cenario, 100f, 9f, 146f, 40f, CorRocha, CorNeveTopo);
        KitConstrucao.Enfeite("Neve - Fundo da Caverna", enfeites, 100f, -2.5f, 146f, 9.5f, CorFundoCaverna, -9);
        KitConstrucao.Bloco("Caverna - Chao Baixo", cenario, 106f, -4f, 124f, 0f, CorGelo, SemTopo);
        KitConstrucao.Bloco("Caverna - Fosso", cenario, 124f, -4f, 129f, -2f, CorGelo, SemTopo);
        KitConstrucao.CriarEspinhosChao(perigos, 124f, 129f, -2f);
        KitConstrucao.Bloco("Caverna - Chao Alto", cenario, 129f, -4f, 146f, 1.5f, CorGelo, SemTopo);
        KitConstrucao.Bloco("Saida da Caverna", cenario, 146f, -4f, 156f, 3f, CorNeve, CorNeveTopo);
        foreach (float x in new[] { 103.5f, 114.5f, 119f, 133f, 138.5f })
            KitConstrucao.CriarEstalactite(perigos, x, 9f);
        KitConstrucao.CriarLobo(inimigos, 116f, 0f, 3f);
        KitConstrucao.CriarMorcego(inimigos, 121f, 5f);
        KitConstrucao.CriarMorcego(inimigos, 140f, 6f);
        // relíquia presa no gelo mágico (o corte quebra e ela aparece)
        GameObject reliquiaCaverna = KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Reliquia, 111f, 1f);
        KitConstrucao.CriarGeloMagico(perigos, 110f, 0f, 112f, 2f, reliquiaCaverna);
        KitConstrucao.CriarPlaca(objetos, 107.3f, 0f, "cuidado com o teto:\nas ESTALACTITES caem!");
        KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Coracao, 136f, 2.3f);

        // ================= 4) CHECKPOINT 2 E OS PENHASCOS (x 152 a 200) =================
        KitConstrucao.CriarFogueira(objetos, 151f, 3f);
        NoChao("Neve - Rocha", enfeites, 147.5f, 3f, 2.5f, 1.5f, CorRocha, -5);
        KitConstrucao.Bloco("Penhasco A", cenario, 156f, -4f, 166f, 9f, CorRocha, CorNeveTopo);
        KitConstrucao.Bloco("Penhasco B", cenario, 166f, -4f, 172f, 15f, CorRocha, CorNeveTopo);
        KitConstrucao.CriarPlaca(objetos, 153.6f, 3f, "PENHASCOS\nagarre na parede e suba!");
        NoChao("Neve - Pinheiro", enfeites, 161f, 9f, 3.5f, 7f, CorPinheiro, -7);
        // o vale (espinhos de gelo lá embaixo) e as plataformas de gelo
        KitConstrucao.Bloco("Fundo do Vale", cenario, 172f, -4f, 200f, 3f, CorRocha, SemTopo);
        KitConstrucao.CriarEspinhosChao(perigos, 172f, 200f, 3f);
        KitConstrucao.Bloco("Gelo Flutuante 1", cenario, 175f, 14.5f, 178f, 15.5f, CorGelo, CorNeveTopo);
        KitConstrucao.Bloco("Gelo Flutuante 2", cenario, 181.5f, 15.5f, 184.5f, 16.5f, CorGelo, CorNeveTopo);
        KitConstrucao.Bloco("Bloco de Gelo Alto", cenario, 182.5f, 18.5f, 183.5f, 20.5f, CorGelo, CorNeveTopo);
        KitConstrucao.Bloco("Gelo Flutuante 3", cenario, 188f, 15f, 191f, 16f, CorGelo, CorNeveTopo);
        KitConstrucao.Bloco("Gelo Flutuante 4", cenario, 194f, 15.5f, 197f, 16.5f, CorGelo, CorNeveTopo);
        KitConstrucao.CriarVento(perigos, 170f, 12f, 202f, 30f, -3f, 3.5f, 4f, 1.5f);
        KitConstrucao.CriarEspirito(inimigos, 186f, 21f);

        // ================= 5) O PLANALTO E A PRAGA (x 200 a 262) =================
        KitConstrucao.Bloco("Planalto", cenario, 200f, -4f, 236f, 15f, CorNeve, CorNeveTopo);
        KitConstrucao.CriarFogueira(objetos, 204f, 15f);
        KitConstrucao.Bloco("Rocha da Praga", cenario, 230f, 21f, 246f, 40f, CorPraga, CorNeveTopo);
        KitConstrucao.CriarGeloMagico(perigos, 238f, 15f, 239.25f, 21f);
        KitConstrucao.Enfeite("Neve - Fundo da Praga", enfeites, 230f, 14.5f, 246f, 21.5f, CorFundoPraga, -9);
        KitConstrucao.Bloco("Chao da Praga", cenario, 236f, -4f, 262f, 15f, CorPraga, SemTopo);
        KitConstrucao.CriarLobo(inimigos, 212f, 15f, 3f);
        KitConstrucao.CriarLobo(inimigos, 220f, 15f, 2.5f, 1);
        KitConstrucao.CriarEspirito(inimigos, 226f, 20f);
        KitConstrucao.CriarLobo(inimigos, 252f, 15f, 2.5f);
        GameObject coracaoPraga = KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Coracao, 248.75f, 15.8f);
        KitConstrucao.CriarGeloMagico(perigos, 248f, 15f, 249.5f, 16.5f, coracaoPraga);
        KitConstrucao.CriarPlaca(objetos, 209f, 15f, "a PRAGA começa aqui...\ncuidado com os lobos");
        NoChao("Neve - Pinheiro", enfeites, 207f, 15f, 3.5f, 7f, CorPinheiro, -7);
        NoChao("Neve - Arvore Seca", enfeites, 216f, 15f, 4.5f, 5.5f, CorPragaEnfeite, -7);
        NoChao("Neve - Arvore Seca", enfeites, 229f, 15f, 4.5f, 5.5f, CorPragaEnfeite, -7);
        NoChao("Neve - Praga", enfeites, 233.5f, 15f, 2.25f, 2f, CorPragaEnfeite, -5);
        NoChao("Neve - Praga", enfeites, 244.5f, 15f, 2.25f, 2f, CorPragaEnfeite, -5);
        NoChao("Neve - Arvore Seca", enfeites, 255f, 15f, 4.5f, 5.5f, CorPragaEnfeite, -7);
        NoChao("Neve - Praga", enfeites, 259f, 15f, 2.25f, 2f, CorPragaEnfeite, -5);

        // ================= 6) CHECKPOINT 4 E A ARENA DO COMANDANTE (x 262 a 303) =================
        KitConstrucao.CriarFogueira(objetos, 263f, 15f);
        KitConstrucao.CriarPlaca(objetos, 266.5f, 15f, "ADIANTE:\no 1º COMANDANTE");
        KitConstrucao.Bloco("Arena", cenario, 262f, -4f, 300f, 15f, CorPraga, SemTopo);
        KitConstrucao.Bloco("Paredao da Arena", cenario, 300f, -4f, FIM, 40f, CorRocha, SemTopo);
        NoChao("Neve - Arco da Arena", enfeites, 287f, 15f, 9f, 9.5f, new Color(0.45f, 0.45f, 0.5f), -8);
        NoChao("Neve - Pilar", enfeites, 276f, 15f, 1.5f, 5f, CorPedra, -9);
        NoChao("Neve - Pilar", enfeites, 297.5f, 15f, 1.5f, 5f, CorPedra, -9);
        NoChao("Neve - Praga", enfeites, 280.5f, 15f, 2.25f, 2f, CorPragaEnfeite, -5);
        NoChao("Neve - Praga", enfeites, 294f, 15f, 2.25f, 2f, CorPragaEnfeite, -5);

        // o 1º COMANDANTE: o ESPECTRO GLACIAL (fica escondido até a neblina se abrir)
        GameObject espectroGo = KitConstrucao.NovoObjeto("Espectro Glacial (1º comandante)", inimigos, new Vector3(288f, 15f, 0f));
        espectroGo.layer = KitConstrucao.CamadaInimigo;
        BoxCollider2D espectroCaixa = espectroGo.AddComponent<BoxCollider2D>();
        espectroCaixa.isTrigger = true;
        espectroCaixa.size = new Vector2(0.85f, 1.5f);
        espectroCaixa.offset = new Vector2(0f, 0.97f);
        Rigidbody2D espectroRb = espectroGo.AddComponent<Rigidbody2D>();
        espectroRb.bodyType = RigidbodyType2D.Kinematic;
        espectroRb.gravityScale = 0f;
        ChefeEspectro espectro = espectroGo.AddComponent<ChefeEspectro>();
        // a parede de gelo que sobe e fecha a saída da arena (começa desligada)
        GameObject paredeGelo = KitConstrucao.NovoObjeto("Parede de Gelo da Arena", cenario, new Vector3(271.5f, 21f, 0f));
        paredeGelo.layer = KitConstrucao.CamadaChao;
        BoxCollider2D paredeCaixa = paredeGelo.AddComponent<BoxCollider2D>();
        paredeCaixa.size = new Vector2(1f, 12f);
        GameObject paredeVisual = KitConstrucao.NovoObjeto("Visual", paredeGelo.transform, paredeGelo.transform.position);
        KitConstrucao.AdicionarSprite(paredeVisual, new Vector2(1f, 12f), KitConstrucao.CorGeloMagico, 2);
        GameObject arenaGo = KitConstrucao.NovoObjeto("Arena do Espectro", objetos, new Vector3(286f, 15f, 0f));
        ArenaEspectro arena = arenaGo.AddComponent<ArenaEspectro>();
        arena.chefe = espectro;
        arena.arenaMinimo = new Vector2(272f, 15f);
        arena.arenaMaximo = new Vector2(300f, 27f);
        arena.xGatilho = 275f;
        arena.paredeGelo = paredeGelo;
        arena.portaCentro = new Vector2(287f, 15f);   // o vão do "Arco da Arena" (a porta da falsa vitória)
        arena.portaAltura = 9.5f;
        espectro.arena = arena;

        // ---------------- Coletáveis: gemas no caminho ----------------
        float[,] gemas =
        {
            { 7.5f, 0.7f }, { 18f, 0.7f }, { 24f, 2.2f }, { 27f, 2.2f }, { 39f, 3.7f }, { 41f, 3.7f }, { 48f, 3.7f }, { 50f, 3.7f },
            { 62f, 6.2f }, { 67f, 4.2f }, { 72.25f, 6.6f }, { 77f, 4.7f }, { 92f, 3.7f }, { 99f, 3.7f },
            { 108.8f, 0.7f }, { 118f, 0.7f }, { 126.5f, 3.0f }, { 132f, 2.2f }, { 143f, 2.2f },
            { 160f, 9.7f }, { 169f, 15.7f }, { 176.5f, 16.2f }, { 179.8f, 18.5f }, { 186f, 18f }, { 189.5f, 16.7f }, { 195.5f, 17.2f },
            { 214f, 15.7f }, { 222f, 15.7f }, { 241f, 15.7f }, { 243f, 15.7f }, { 257f, 15.7f },
        };
        for (int i = 0; i < gemas.GetLength(0); i++)
            KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Gema, gemas[i, 0], gemas[i, 1]);
        KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Reliquia, 82.5f, 7.2f);     // em cima do buraco do vento (pule alto)
        KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Reliquia, 183f, 21.6f);     // em cima do bloco de gelo alto (escale)

        // ---------------- a heroína (com a katana) ----------------
        GameObject jogador = KitConstrucao.CriarJogador(3.5f, 0f);

        // ---------------- neve caindo e o vento uivando ----------------
        GameObject neve = KitConstrucao.NovoObjeto("Neve Caindo", null, Vector3.zero);
        Nevasca nevasca = neve.AddComponent<Nevasca>();
        // dentro dos túneis e da caverna não neva
        nevasca.abrigos = new[] { new Rect(37f, 3f, 15f, 4f), new Rect(100f, -4f, 46f, 13f), new Rect(230f, 15f, 16f, 6f) };
        GameObject som = KitConstrucao.NovoObjeto("Som do Vento", null, Vector3.zero);
        SomAmbiente sa = som.AddComponent<SomAmbiente>();
        sa.tipo = SomAmbiente.Tipo.Vento;
        sa.volume = 0.5f;

        // ---------------- o roteiro (Friren no portão e a arena) ----------------
        GameObject roteiroGo = KitConstrucao.NovoObjeto("Montanha - Roteiro", null, Vector3.zero);
        CenaMontanha roteiro = roteiroGo.AddComponent<CenaMontanha>();
        roteiro.posicaoFriren = new Vector2(0f, 0f);
        arena.nevasca = nevasca;     // na arena a nevasca aperta

        // ---------------- gerenciadores e câmera ----------------
        GameObject ger = KitConstrucao.CriarGerenciadores("CAPÍTULO 2", "Montanhas da Nevasca", "", 3, -8f, true, true);
        GerenciadorJogo gj = ger.GetComponent<GerenciadorJogo>();
        gj.comecarComMagia = true;
        gj.temaDoCenario = 6;                  // a arte das Montanhas da Nevasca
        gj.cenaDoProximoCapitulo = "";
        ger.GetComponent<GerenciadorAudio>().trilhaGerada = TrilhaGerada.Montanha;
        KitConstrucao.CriarCamera(jogador.transform, new Vector2(-10f, -4f), new Vector2(FIM, 32f), CorCeu);

        return jogador;
    }

    // Enfeite apoiado no chão: (x, chão) = meio da base
    static void NoChao(string nome, Transform pai, float x, float chao, float largura, float altura, Color cor, int ordem)
    {
        KitConstrucao.Enfeite(nome, pai, x - largura * 0.5f, chao, x + largura * 0.5f, chao + altura, cor, ordem);
    }
}
