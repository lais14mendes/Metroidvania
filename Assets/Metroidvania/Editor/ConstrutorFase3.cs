using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// =====================================================================
//  CONSTRUTOR DA FASE 3 — "A Fortaleza das Sentinelas"  (roda só no editor)
//
//  Menu  Metroidvania > Construir Fase 3
//  Habilidade nova: DASH (Botas do Vento no pedestal do começo).
//    L = arrancada rápida que deixa INVENCÍVEL por 1 segundo.
//  Novidades: BARREIRAS DE ENERGIA (só passa invencível pelo dash),
//    ATIRADORES e SENTINELAS (tiro amarelo = parry, ele volta neles!),
//    PLATAFORMAS QUE QUEBRAM.
//
//  MAPA (chão de baixo na altura 0; a parte final fica na altura 14):
//   x -5-21    Cofre com relíquia, Mestre do Vento, Botas do Vento e o PORTÃO de energia
//   x 21-45    Pátio: primeiro atirador, buraco com plataforma que quebra
//   x 45-84    CORREDOR DAS SENTINELAS: torres no teto, espinhos, guarda e outra barreira
//   x 84-101   Buraco largo (só com DASH no ar) e relíquia secreta lá em cima
//   x 101-128  Torre com atirador, plataformas que quebram e a parte alta
//   x 128-137  CORTINA DE ENERGIA no meio do buraco: pule e dê o dash lá no alto
//   x 137-152  Reta final: pilar, relíquia secreta, atirador e a SAÍDA
// =====================================================================
public static class ConstrutorFase3
{
    const string CAMINHO_CENA = "Assets/Scenes/Fase3.unity";

    // ------------------------- PALETA: fortaleza de pedra avermelhada -------------------------
    static readonly Color CorCeu = new Color(0.08f, 0.045f, 0.06f);
    static readonly Color CorLua = new Color(1f, 0.78f, 0.55f);
    static readonly Color CorLonge = new Color(0.15f, 0.075f, 0.09f);
    static readonly Color CorPerto = new Color(0.2f, 0.1f, 0.11f);
    static readonly Color CorRuinas = new Color(0.25f, 0.13f, 0.13f);
    static readonly Color CorChao = new Color(0.4f, 0.3f, 0.29f);
    static readonly Color CorParede = new Color(0.27f, 0.19f, 0.2f);
    static readonly Color CorFortaleza = new Color(0.21f, 0.14f, 0.16f);
    static readonly Color CorPedra = new Color(0.5f, 0.38f, 0.35f);
    static readonly Color CorFerrugem = new Color(0.8f, 0.47f, 0.26f);
    static readonly Color CorRachada = new Color(0.58f, 0.45f, 0.38f);
    static readonly Color SemTopo = new Color(0f, 0f, 0f, 0f);
    static readonly Color CorMestre = new Color(0.62f, 0.88f, 1f);

    [MenuItem("Metroidvania/Construir Fase 3", false, 30)]
    public static void Construir()
    {
        if (!KitConstrucao.Preparar("Construir Fase 3", CAMINHO_CENA)) return;
        Scene cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject jogador = MontarFase();
        KitConstrucao.Salvar(cena, CAMINHO_CENA, 2, jogador,
            "A cena Fase3 foi criada e já está aberta.\n\n" +
            "Aperte PLAY para testar direto, ou jogue a Fase 2 até a porta de saída (ela leva para a Fase 3).\n\n" +
            "Novidade: pegue as BOTAS DO VENTO no pedestal. L = DASH (fica invencível por 1 segundo).");
    }

    [MenuItem("Metroidvania/Abrir Fase 3", false, 31)]
    public static void Abrir()
    {
        KitConstrucao.Abrir(CAMINHO_CENA, "Metroidvania > Construir Fase 3");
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

        KitConstrucao.CriarFundo(fundo, new Vector2(12f, 7f), CorLua, CorLonge, CorPerto, CorRuinas);

        // ---------------- Cenário (x0, y0, x1, y1) ----------------
        // Bordas da fortaleza (o teto fecha tudo: não dá para escalar por cima das barreiras)
        KitConstrucao.Bloco("Parede Esquerda", cenario, -7f, -4f, -5f, 30f, CorParede, SemTopo);
        KitConstrucao.Bloco("Teto da Fortaleza", cenario, -5f, 28f, 152f, 30f, CorFortaleza, SemTopo);
        KitConstrucao.Bloco("Parede Direita", cenario, 152f, -4f, 154f, 30f, CorParede, SemTopo);

        // 1) Portão
        KitConstrucao.Bloco("Chao - Entrada", cenario, -5f, -4f, 33f, 0f, CorChao, CorFerrugem);
        KitConstrucao.Bloco("Teto do Cofre", cenario, -5f, 2.6f, -1f, 28f, CorFortaleza, SemTopo);
        KitConstrucao.Bloco("Pedestal", cenario, 7.4f, 0f, 8.6f, 0.8f, CorPedra, SemTopo);
        KitConstrucao.Bloco("Muralha do Portao", cenario, 12.5f, 3.6f, 21f, 28f, CorFortaleza, SemTopo);

        // 2) Pátio
        KitConstrucao.Bloco("Degrau do Atirador", cenario, 26.5f, 0f, 30.5f, 1.2f, CorPedra, CorFerrugem);
        KitConstrucao.Bloco("Fundo do Buraco 1", cenario, 33f, -4f, 42f, -2f, CorChao, SemTopo);
        KitConstrucao.Bloco("Chao - Meio", cenario, 42f, -4f, 88f, 0f, CorChao, CorFerrugem);

        // 3) Corredor das Sentinelas
        KitConstrucao.Bloco("Teto do Corredor", cenario, 52f, 4.6f, 80f, 28f, CorFortaleza, SemTopo);
        KitConstrucao.Bloco("Parede das Sentinelas", cenario, 80f, 2.4f, 84f, 28f, CorFortaleza, SemTopo);

        // 4) Buraco largo e torre
        KitConstrucao.Bloco("Fundo do Buraco 2", cenario, 88f, -4f, 97.5f, -2f, CorChao, SemTopo);
        KitConstrucao.Bloco("Ressalto Secreto", cenario, 94f, 6.2f, 96.6f, 6.7f, CorPedra, CorFerrugem);
        KitConstrucao.Bloco("Base da Torre", cenario, 97.5f, -4f, 101f, 0f, CorChao, CorFerrugem);
        KitConstrucao.Bloco("Torre", cenario, 101f, -4f, 105f, 8f, CorParede, CorFerrugem);
        KitConstrucao.Bloco("Fundo do Buraco 3", cenario, 105f, -4f, 114f, -2f, CorChao, SemTopo);
        KitConstrucao.Bloco("Chao Alto", cenario, 114f, -4f, 128f, 14f, CorParede, CorFerrugem);

        // 5) Grande buraco com a cortina de energia
        KitConstrucao.Bloco("Fundo do Grande Buraco", cenario, 128f, -4f, 137f, 8f, CorChao, SemTopo);

        // 6) Reta final
        KitConstrucao.Bloco("Chao Final", cenario, 137f, -4f, 152f, 14f, CorParede, CorFerrugem);
        KitConstrucao.Bloco("Pilar", cenario, 144f, 14f, 146f, 20f, CorPedra, CorFerrugem);
        KitConstrucao.Bloco("Plataforma do Tesouro", cenario, 139.5f, 20.2f, 141.5f, 20.7f, CorPedra, CorFerrugem);

        // ---------------- Plataformas que quebram ----------------
        KitConstrucao.CriarPlataformaQuebradica(cenario, 36.8f, -0.4f, 38.2f, 0.1f, CorRachada);
        KitConstrucao.CriarPlataformaQuebradica(cenario, 107.4f, 9.4f, 109.6f, 9.9f, CorRachada);
        KitConstrucao.CriarPlataformaQuebradica(cenario, 112.2f, 11.4f, 114f, 11.9f, CorRachada);

        // ---------------- Perigos ----------------
        KitConstrucao.CriarEspinhosChao(perigos, 33f, 42f, -2f);
        KitConstrucao.CriarEspinhosChao(perigos, 62.5f, 65f, 0f);          // no corredor
        KitConstrucao.CriarEspinhosChao(perigos, 88f, 97.5f, -2f);
        KitConstrucao.CriarEspinhosChao(perigos, 105f, 114f, -2f);
        KitConstrucao.CriarEspinhosChao(perigos, 128f, 137f, 8f);
        KitConstrucao.CriarEspinhosParede(perigos, 105f, -2f, 5f, 1);      // lado direito da torre
        KitConstrucao.CriarEspinhosParede(perigos, 114f, -2f, 10.5f, -1);  // parede do chão alto
        KitConstrucao.CriarEspinhosParede(perigos, 128f, 8f, 12.5f, 1);    // paredes do grande buraco
        KitConstrucao.CriarEspinhosParede(perigos, 137f, 8f, 12.5f, -1);

        // ---------------- Barreiras de energia (só passa com o DASH) ----------------
        KitConstrucao.CriarBarreira(perigos, -1.9f, 0f, -1.1f, 2.6f, 0);   // cofre (não machuca: é para aprender)
        KitConstrucao.CriarBarreira(perigos, 16.2f, 0f, 17f, 3.6f, 0);     // portão (não machuca: é para aprender)
        KitConstrucao.CriarBarreira(perigos, 81.6f, 0f, 82.4f, 2.4f, 1);   // saída do corredor
        KitConstrucao.CriarBarreira(perigos, 134f, 12f, 134.8f, 28f, 1);   // cortina no meio do grande buraco

        // ---------------- Jogador ----------------
        GameObject jogador = KitConstrucao.CriarJogador(1.5f, 0f);

        // ---------------- NPC e as botas ----------------
        KitConstrucao.CriarNPC(npcs, "Mestre do Vento", 4.5f, 0f, CorMestre, GerenciadorTutorial.Licao.Nenhuma, new string[]
        {
            "Bem-vindo à <b>Fortaleza das Sentinelas</b>. Aqui acabou o treino: daqui pra frente é pra valer!",
            "Está vendo essas <b>barreiras de energia</b>? Elas empurram e queimam quem encosta. Só passa quem está <b>INVENCÍVEL</b>.",
            "Pegue as <b>Botas do Vento</b> no pedestal. Com elas, aperte <b>L</b> para dar um <b>DASH</b>: uma arrancada que te deixa <b>invencível por 1 segundo</b> (só os espinhos continuam machucando!).",
            "No ar você tem <b>1 dash</b> (volta ao tocar o chão ou uma parede). Agarrado na parede, o dash te joga para longe dela!",
            "As sentinelas atiram bolas <b><color=#FFD84A>AMARELAS</color></b>. Dê <b>PARRY (K)</b> na hora certa e o tiro volta direto em quem atirou!",
            "Ah... e cuidado com as pedras <b>rachadas</b>: elas caem logo depois que você pisa. Boa sorte!"
        }, "");
        KitConstrucao.CriarHabilidade(coletaveis, Habilidade.Dash, "Botas do Vento", 8f, 1.7f);

        // ---------------- Placas ----------------
        KitConstrucao.CriarPlaca(objetos, 10.8f, 0f, "PORTÃO DE ENERGIA\nsó passa quem está INVENCÍVEL\nDASH = L");
        KitConstrucao.CriarPlaca(objetos, 31.8f, 0f, "pedra RACHADA:\ncai logo depois que você pisa!");
        KitConstrucao.CriarPlaca(objetos, 48.8f, 0f, "CORREDOR DAS SENTINELAS\ntiro AMARELO = PARRY (K)\nele volta e destrói a torre!");
        KitConstrucao.CriarPlaca(objetos, 86.4f, 0f, "buraco largo demais!\nCORRA + PULE + DASH no ar");
        KitConstrucao.CriarPlaca(objetos, 126.6f, 14f, "CORTINA DE ENERGIA\ncorra, pule e dê o DASH lá no alto!");

        // ---------------- Checkpoints ----------------
        KitConstrucao.CriarFogueira(objetos, 45.5f, 0f);
        KitConstrucao.CriarFogueira(objetos, 99.3f, 0f);
        KitConstrucao.CriarFogueira(objetos, 116.5f, 14f);

        // ---------------- Inimigos ----------------
        // Pátio
        KitConstrucao.CriarAtirador(inimigos, 29f, 1.2f, 1.4f, 0.8f);
        // Corredor: duas torres no teto (atiram para baixo) e uma na parede do fundo (atira para a esquerda)
        KitConstrucao.CriarSentinela(inimigos, 58.5f, 4.6f, new Vector2(0f, -1f), 9f, 1.1f, 0.3f);
        KitConstrucao.CriarSentinela(inimigos, 69f, 4.6f, new Vector2(0f, -1f), 9f, 1.1f, 1f);
        KitConstrucao.CriarSentinela(inimigos, 80f, 3.5f, new Vector2(-1f, 0f), 16f, 1.2f, 0.5f);
        KitConstrucao.CriarGuarda(inimigos, 74f, 0f, 2f);
        // Buraco largo e torre
        KitConstrucao.CriarMorcego(inimigos, 92.5f, 4.5f);
        KitConstrucao.CriarAtirador(inimigos, 104.2f, 8f, 1.3f, 0.6f);
        // Parte alta
        KitConstrucao.CriarMorcego(inimigos, 121f, 18f);
        KitConstrucao.CriarGuarda(inimigos, 122.5f, 14f, 2f);
        // Reta final
        KitConstrucao.CriarRastejante(inimigos, 141f, 14f, 1.5f, -1);
        KitConstrucao.CriarMorcego(inimigos, 142.5f, 23.5f);
        KitConstrucao.CriarAtirador(inimigos, 148f, 14f, 1.3f, 1f);

        // ---------------- Coletáveis ----------------
        float[,] gemas =
        {
            { 3f, 0.7f }, { 6f, 0.7f }, { 11.8f, 0.7f }, { 14.5f, 0.7f }, { 19f, 0.7f },
            { 24f, 0.7f }, { 28.5f, 2.6f }, { 35f, 2.2f }, { 37.5f, 1.4f }, { 40f, 2.2f },
            { 50f, 0.7f }, { 56f, 0.7f }, { 63.75f, 2.4f }, { 67f, 0.7f }, { 72f, 0.7f },
            { 86f, 0.7f }, { 92.75f, 3.9f }, { 94.6f, 7.4f }, { 100.4f, 5f }, { 108.5f, 10.6f }, { 113.1f, 12.6f },
            { 119.5f, 14.7f }, { 125f, 14.7f }, { 130.5f, 17.5f }, { 135.6f, 17.9f },
            { 143f, 14.7f }, { 145f, 20.7f }, { 149.5f, 14.7f }
        };
        for (int i = 0; i < gemas.GetLength(0); i++)
            KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Gema, gemas[i, 0], gemas[i, 1]);
        KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Reliquia, -3.6f, 0.8f);    // no cofre (dash na barreira)
        KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Reliquia, 95.6f, 7.5f);    // ressalto: escale a torre e dê dash da parede
        KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Reliquia, 140.5f, 21.5f);  // plataforma perto do pilar
        KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Coracao, 77.5f, 0.8f);
        KitConstrucao.CriarColetavel(coletaveis, Coletavel.Tipo.Coracao, 139f, 14.8f);

        // ---------------- Saída ----------------
        KitConstrucao.CriarPorta(objetos, 150.4f, 14f);

        // ---------------- Gerenciadores e câmera ----------------
        KitConstrucao.CriarGerenciadores("FASE 3", "A Fortaleza das Sentinelas", "Fase4", 3, -8f, true, false);
        KitConstrucao.CriarCamera(jogador.transform, new Vector2(-7f, -4f), new Vector2(154f, 30f), CorCeu);

        return jogador;
    }
}
