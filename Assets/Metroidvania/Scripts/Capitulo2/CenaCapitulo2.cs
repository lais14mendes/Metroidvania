using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// =====================================================================
//  CAPÍTULO 2 — A CASA DA FONTE TERMAL (o roteiro do começo do capítulo)
//   1) tela preta: "CAPÍTULO 2"
//   2) a heroína dormindo no futon... ela acorda e senta
//   3) a porta de correr abre: a Maga entra e fala com ela
//   4) a heroína levanta e o jogo volta para você: siga a Maga até a
//      fonte termal (ela vai na frente, espera e chama com a mão)
//   5) na fonte: as duas sentam na borda com os pés na água quente. Os
//      corações vão enchendo enquanto a Maga se apresenta (FRIREN) e as
//      duas conversam: Shadow, a praga, a família... "Vou te ensinar magia."
//   6) O TREINO, no pátio (com a espada de madeira):
//      - você tenta acertar a Friren (ela desvia de tudo)
//      - a magia dela te derruba (1 coração)... "Lute..." (tela preta)
//      - você acorda num susto: "Você tentou me MATAR?!"
//      - aperte a MAGIA (F, dá para trocar no menu Controles): o seu corte
//        mágico azul e o da Friren se chocam e a tela treme
//      - você pega a sua katana e a Friren te leva até o portão do reino
//   7) -> Montanhas da Nevasca (cena Capitulo2_Montanha). Se ela ainda não
//      existir: tela preta -> "CONTINUA..." -> menu.
//  As falas ficam aqui (dá para mudar no Inspector, no objeto
//  "Capitulo 2 - Roteiro"). Segure E para pular as cenas.
//  Quem monta a casa, o pátio e preenche os lugares é o ConstrutorCapitulo2.
// =====================================================================
public class CenaCapitulo2 : MonoBehaviour
{
    public static CenaCapitulo2 Instancia { get; private set; }

    const float TEMPO_PULAR = 1.2f;
    const int ORDEM_FRIREN = 18;
    const int ORDEM_FUTON = 15, ORDEM_COBERTA = 26;
    const float PASSO_FRIREN = 0.95f;        // quanto a Friren anda (em blocos) por segundo com a animação na velocidade normal
    static readonly Color CorNomeMaga = new Color(0.55f, 0.95f, 1f);
    static readonly Color CorNomeHeroina = new Color(1f, 0.62f, 0.38f);
    static readonly Color Ciano = new Color(0.62f, 0.95f, 1f);

    [Header("Lugares (o construtor preenche)")]
    [Tooltip("Ponto no chão embaixo do quadril da heroína deitada")]
    public Transform futon;
    [Tooltip("A folha da porta de correr (desliza para a direita para abrir)")]
    public Transform portaFolha;
    [Tooltip("O vão da porta (a Maga aparece aqui)")]
    public Transform portaVao;
    public float larguraPorta = 2f;
    public float chaoCasa = 0.5f;
    public float chaoJardim = 0f;
    [Tooltip("Onde o piso da casa acaba (desce o degrau para o jardim)")]
    public float xFimDaCasa = 32f;
    public float larguraDegrau = 1.2f;
    public float alturaDegrau = 0.25f;
    [Tooltip("Onde a Maga para e espera a heroína (em ordem)")]
    public float[] paradasGuia = { 15f, 23.5f, 31f, 35.2f };
    [Tooltip("A heroína chegando aqui começa a conversa na fonte")]
    public float xGatilhoFonte = 33.6f;
    [Tooltip("Quadril da heroína sentada na borda da esquerda (y = topo da pedra)")]
    public float xSentarHeroina = 36.88f;
    [Tooltip("Quadril da Maga sentada na borda da direita")]
    public float xSentarFriren = 41.12f;
    [Tooltip("Pedras no meio da água por onde a Maga atravessa (onde os pés dela pisam)")]
    public Vector2[] pedrasCaminho = { new Vector2(38.3f, -0.03f), new Vector2(39.7f, -0.03f) };
    public float xBordaEsquerda = 37f;
    public Vector2 quartoMin = new Vector2(0.2f, -1.6f), quartoMax = new Vector2(9.8f, 3.8f);
    public Vector2 fonteMin = new Vector2(33.4f, -2.3f), fonteMax = new Vector2(44.6f, 4.0f);
    [Tooltip("Limites da câmera dentro da casa e do jardim")]
    public Vector2 casaMin = new Vector2(-2f, -1.8f), casaMax = new Vector2(49f, 9f);

    [Header("O pátio de treino (o construtor preenche)")]
    public float chaoPatio = 0f;
    [Tooltip("Até onde a Friren pode ir no pátio (ela desvia, mas não sai dele)")]
    public float xPatioMin = 57.5f, xPatioMax = 78.5f;
    public float xHeroinaTreino = 62f, xFrirenTreino = 71f;
    [Tooltip("Limites da câmera no pátio")]
    public Vector2 patioMin = new Vector2(54f, -1.8f), patioMax = new Vector2(82f, 9f);
    [Tooltip("O pedaço do pátio que aparece nas cenas")]
    public Vector2 patioCenaMin = new Vector2(56.5f, -2.2f), patioCenaMax = new Vector2(75.5f, 5.6f);
    [Tooltip("O suporte com a katana (o desenho troca para o vazio quando ela pega)")]
    public SpriteRenderer suporteEspadas;
    [Tooltip("Por quantos segundos você tenta acertar a Friren")]
    public float tempoTreinoLivre = 15f;
    [Tooltip("Cena das Montanhas da Nevasca (depois do treino)")]
    public string cenaMontanha = "Capitulo2_Montanha";

    [Header("Nomes")]
    public string nomeMaga = "Maga";
    public string nomeFriren = "Friren";
    public string nomeHeroina = "Heroína";

    [Header("Falas: o quarto")]
    [TextArea(1, 3)] public string heroinaAcorda = "Hm...? Onde... eu estou?";
    [TextArea(1, 3)] public string maga1 = "Você acordou!";
    [TextArea(2, 4)] public string maga2 = "Mas você ainda não está totalmente curada. Vamos para a fonte termal para terminar de recuperar suas energias.";
    public string dicaTitulo = "Siga a Maga";
    public string dicaSubtitulo = "até a fonte termal";

    [Header("Falas: a fonte termal")]
    [TextArea(1, 3)] public string heroinaFonte = "Ahh... que água quentinha. Já estou me sentindo bem melhor.";
    [Tooltip("Uma fala por item. Da fala 'linhaDoNome' em diante, o nome dela aparece como Friren")]
    [TextArea(2, 4)]
    public string[] apresentacao =
    {
        "Eu sou Friren, a maga que protege este reino.",
        "Quando Fulgor chegou com a invasão demoníaca, fiz um contrato: aqui, meus poderes contra demônios são muito mais fortes... mas eu nunca posso sair do reino.",
        "Só que Fulgor não era um demônio... eu não conseguia derrotá-lo.",
        "Mas você conseguiu. Muito obrigada.",
    };
    [Tooltip("O rosto da Friren em cada fala: falar, triste ou sorriso")]
    public string[] rostos = { "falar", "triste", "triste", "sorriso" };
    public int linhaDoNome = 0;
    [TextArea(1, 3)] public string heroinaPortal = "Entendi... mas quem era aquele do portal?";
    [TextArea(2, 4)] public string frirenShadow = "Shadow, o Pecado da Soberba, um dos 7 comandantes do Rei Demônio. Ele só fugiu porque, aqui no reino, eu sou mais forte.";
    [TextArea(1, 3)] public string frirenPergunta = "E você? O que estava fazendo lá?";
    [TextArea(2, 4)] public string heroinaObjetivo = "Preciso derrotar o Rei Demônio. A praga dele está apodrecendo pessoas e colheitas... se eu não fizer nada, minha família não tem salvação.";
    [TextArea(2, 4)] public string frirenEnsinar = "Então não temos tempo a perder. Do jeito que está, você não chega nem no primeiro comandante. Vou te ensinar magia.";

    [Header("Falas: o treino")]
    [TextArea(1, 3)] public string frirenTreino = "Todos têm magia. Mas não temos tempo... então vou acelerar o processo.";
    public string dicaTreinoTitulo = "TREINO";
    public string dicaTreinoSubtitulo = "tente acertar a Friren!";
    [Tooltip("O que a Friren fala (texto que sobe) quando desvia")]
    public string[] provocacoes = { "Lenta.", "Quase!", "Por aqui.", "Mais rápido!", "Hmm..." };
    [TextArea(1, 3)] public string frirenLute = "Lute...";
    [TextArea(1, 3)] public string heroinaSusto = "Você tentou me MATAR?!";
    [TextArea(2, 4)] public string frirenMetodo = "Métodos pouco convencionais. Agora concentre a energia na espada... e solte. Tente me acertar.";
    public string dicaMagiaSubtitulo = "concentre a energia na espada... e solte!";
    [TextArea(2, 4)] public string frirenPronta = "Agora você está pronta. Leve sua espada de verdade. Vou te deixar no portão do reino; dali em diante, eu não posso ir.";
    public string textoContinua = "CONTINUA...";

    enum Estado { Comecando, Quarto, Guia, Fonte, Treino, TreinoLivre, Fim }
    Estado estado = Estado.Comecando;

    Jogador j;
    Material mat;
    Transform frirenT;
    AnimadorSprite friren, futonBase, coberta;
    RotuloMundo rotulo;
    Vector3 folhaFechada;
    bool frirenSentada, finalizando, controlesAntes = true;
    bool semPular;          // esperando o jogador apertar a MAGIA: "segure E para pular" fica escondido
    float segurar, esperaDesvio;
    int provocacao;
    Coroutine guia, roteiro;

    // ------------------------------------------------------------------
    void Awake()
    {
        Instancia = this;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    void Start()
    {
        j = Jogador.Instancia;
        mat = GerenciadorEfeitos.MaterialPadrao;
        if (portaFolha != null) folhaFechada = portaFolha.position;
        CriarFuton();
        CriarFriren(new Vector2(portaVao != null ? portaVao.position.x : (futon != null ? futon.position.x + 3f : 0f), chaoCasa));
        if (friren != null) friren.Cor = new Color(1f, 1f, 1f, 0f);
        if (rotulo != null) rotulo.enabled = false;

        // tela preta com o título (por cima da mensagem de começo de fase)
        HUD.MostrarMensagem("", null, 0f);
        HUD.CenaAtiva = true;
        HUD.CenaFaixas = 1f;
        HUD.CenaPreto = 1f;
        HUD.CenaPular = 0f;
        if (HUD.Instancia != null)
        {
            controlesAntes = HUD.Instancia.mostrarControles;
            HUD.Instancia.mostrarControles = false;
        }

        // a heroína dormindo no futon
        if (j != null && futon != null)
        {
            j.EntrarEmCena("dormindo");
            j.FisicaDeCena(false);
            j.OlharEmCena(1);
            j.PosicionarEmCena(new Vector2(futon.position.x, chaoCasa + j.AlturaDosPes));
        }
        // a câmera fica na casa (o pátio de treino é em outra parte do mapa)
        if (CameraSeguir.Instancia != null)
        {
            CameraSeguir.Instancia.DefinirLimites(casaMin, casaMax);
            CameraSeguir.Instancia.Enquadrar(quartoMin, quartoMax);
        }
        estado = Estado.Quarto;
        roteiro = StartCoroutine(Quarto());
    }

    void Update()
    {
        bool emCena = estado == Estado.Quarto || estado == Estado.Fonte || estado == Estado.Treino;
        if (emCena && !finalizando && !semPular)
        {
            bool seg = Controles.InteragirSegurado && !GerenciadorJogo.Pausado;
            segurar = seg ? segurar + Time.unscaledDeltaTime : Mathf.MoveTowards(segurar, 0f, Time.unscaledDeltaTime * 3f);
            HUD.CenaPular = segurar / TEMPO_PULAR;
            if (segurar >= TEMPO_PULAR)
            {
                segurar = 0f;
                if (estado == Estado.Quarto) PularQuarto();
                else if (estado == Estado.Fonte) PularFonte();
                else PularTreino();
            }
        }
        // chegou no jardim: começa a conversa na fonte
        if (estado == Estado.Guia && j != null && j.Vivo && !GerenciadorJogo.Pausado && j.transform.position.x >= xGatilhoFonte)
        {
            if (guia != null) StopCoroutine(guia);
            guia = null;
            estado = Estado.Fonte;
            roteiro = StartCoroutine(Fonte());
        }
        if (estado == Estado.TreinoLivre && !GerenciadorJogo.Pausado) FrirenDesviando();
    }

    // =================================================================
    //  1-4) O QUARTO
    // =================================================================
    IEnumerator Quarto()
    {
        // ---- título ----
        yield return Esperar(0.6f);
        HUD.CenaTitulo = "CAPÍTULO 2";
        HUD.CenaSubtitulo = "A Casa da Fonte Termal";
        yield return StartCoroutine(Animar(k => HUD.CenaTituloAlfa = k, 1.2f));
        float t = 0f;
        while (t < 2.6f && !(t > 0.8f && Avancar()))
        {
            t += Time.deltaTime;
            yield return null;
        }
        yield return StartCoroutine(Animar(k => HUD.CenaTituloAlfa = 1f - k, 0.8f));
        HUD.CenaTitulo = HUD.CenaSubtitulo = null;

        // ---- ela dormindo ----
        yield return StartCoroutine(Animar(k => HUD.CenaPreto = 1f - k, 2.2f));
        yield return Esperar(1.6f);

        // ---- acorda e senta (a coberta escorrega para o colo) ----
        if (j != null) j.AnimacaoDeCena("acordar", true);
        yield return Esperar(0.85f);
        Coberta(1);
        yield return Esperar(0.85f);
        if (j != null) j.AnimacaoDeCena("sentadaCama");
        yield return Esperar(0.4f);
        yield return StartCoroutine(Falar(nomeHeroina, heroinaAcorda, CorNomeHeroina));
        yield return Esperar(0.3f);

        // ---- a porta de correr abre e a Maga entra ----
        yield return StartCoroutine(AbrirPorta());
        if (friren != null)
        {
            FrirenOlhar(-1);
            FrirenAnim("parado");
            yield return StartCoroutine(Animar(k => friren.Cor = new Color(1f, 1f, 1f, k), 0.45f));
        }
        yield return Esperar(0.2f);
        float xPerto = futon != null ? futon.position.x + 1.65f : frirenT.position.x;
        yield return StartCoroutine(FrirenAndar(xPerto, 1.6f));
        FrirenOlhar(-1);
        yield return Esperar(0.25f);
        yield return StartCoroutine(Falar(nomeMaga, maga1, CorNomeMaga, "falar", "parado"));
        yield return StartCoroutine(Falar(nomeMaga, maga2, CorNomeMaga, "falar", "acenar"));

        // ---- ela vai na frente; a heroína levanta ----
        yield return StartCoroutine(Levantar());
        ComecarGuia();
    }

    IEnumerator AbrirPorta()
    {
        if (portaFolha == null) yield break;
        GerenciadorAudio.Tocar(Som.PortaCorrer, 0.9f, 0.03f);
        Vector3 de = portaFolha.position, para = folhaFechada + new Vector3(larguraPorta * 0.96f, 0f, 0f);
        yield return StartCoroutine(Animar(k => portaFolha.position = Vector3.Lerp(de, para, Mathf.SmoothStep(0f, 1f, k)), 0.6f));
    }

    IEnumerator Levantar()
    {
        Coberta(2);
        if (j != null) j.AnimacaoDeCena("levantar", true);
        yield return Esperar(0.6f);
        if (j != null) j.AnimacaoDeCena("parado");
        yield return Esperar(0.2f);
    }

    // Termina o quarto: a heroína em pé (o jogador controla) e a Maga começa a guiar
    void ComecarGuia()
    {
        if (j != null)
        {
            j.PosicionarEmCena(new Vector2(j.transform.position.x, chaoCasa + j.AlturaDosPes));
            j.OlharEmCena(1);
            j.SairDaCena();
        }
        if (CameraSeguir.Instancia != null) CameraSeguir.Instancia.Restaurar(false);
        StartCoroutine(Animar(k => HUD.CenaFaixas = 1f - k, 0.6f));
        HUD.CenaAtiva = false;
        HUD.CenaPular = -1f;
        if (HUD.Instancia != null) HUD.Instancia.mostrarControles = controlesAntes;
        HUD.MostrarMensagem(dicaTitulo, dicaSubtitulo, 3.2f);
        if (rotulo != null) rotulo.enabled = true;
        estado = Estado.Guia;
        guia = StartCoroutine(Guiar());
    }

    void PularQuarto()
    {
        if (roteiro != null) StopCoroutine(roteiro);
        StopAllCoroutines();
        HUD.CenaPreto = 0f;
        HUD.CenaTituloAlfa = 0f;
        HUD.CenaTitulo = HUD.CenaSubtitulo = null;
        Coberta(2);
        if (portaFolha != null) portaFolha.position = folhaFechada + new Vector3(larguraPorta * 0.96f, 0f, 0f);
        if (friren != null) friren.Cor = Color.white;
        if (frirenT != null && futon != null) frirenT.position = new Vector3(futon.position.x + 1.65f, chaoCasa, 0f);
        if (j != null) j.AnimacaoDeCena("parado");
        ComecarGuia();
    }

    // =================================================================
    //  5) A MAGA GUIA ATÉ A FONTE (o jogador anda)
    // =================================================================
    IEnumerator Guiar()
    {
        for (int i = 0; i < paradasGuia.Length; i++)
        {
            yield return StartCoroutine(FrirenAndar(paradasGuia[i], 2.4f));
            bool ultima = i == paradasGuia.Length - 1;
            // espera a heroína chegar perto (olhando para ela e chamando com a mão)
            while (true)
            {
                if (j == null) yield break;
                float dx = j.transform.position.x - frirenT.position.x;
                FrirenOlhar(dx >= 0f ? 1 : -1);
                if (!ultima && dx > -2.6f) break;
                FrirenAnim(Mathf.Abs(dx) < 7f ? "acenar" : "parado");
                yield return null;
            }
        }
    }

    // =================================================================
    //  6) A FONTE TERMAL
    // =================================================================
    IEnumerator Fonte()
    {
        HUD.CenaAtiva = true;
        HUD.CenaPular = 0f;
        segurar = 0f;
        if (HUD.Instancia != null) HUD.Instancia.mostrarControles = false;
        if (j != null)
        {
            j.EntrarEmCena("parado");
            j.FisicaDeCena(false);
        }
        StartCoroutine(Animar(k => HUD.CenaFaixas = k, 0.6f));
        if (CameraSeguir.Instancia != null) CameraSeguir.Instancia.Enquadrar(fonteMin, fonteMax);
        GerenciadorAudio.AbafarMusica(0.7f);

        // a Maga atravessa pelas pedras e senta do outro lado; a heroína vai até a beira
        frirenSentada = false;
        StartCoroutine(FrirenAtravessa());
        yield return StartCoroutine(HeroinaAndar(xSentarHeroina, 2.4f));
        if (j != null) j.OlharEmCena(frirenT != null && frirenT.position.x < j.transform.position.x ? -1 : 1);
        while (!frirenSentada)
        {
            if (j != null && frirenT != null) j.OlharEmCena(frirenT.position.x < j.transform.position.x ? -1 : 1);
            yield return null;
        }
        if (j != null) j.OlharEmCena(1);
        yield return Esperar(0.35f);

        // senta na borda com os pés na água
        if (j != null) j.AnimacaoDeCena("sentarBorda", true);
        yield return Esperar(0.45f);
        GerenciadorAudio.Tocar(Som.Agua, 0.9f, 0.05f);
        Respingo(new Vector2(xSentarHeroina + 0.3f, chaoJardim - 0.2f));
        yield return Esperar(0.2f);
        if (j != null) j.AnimacaoDeCena("sentadaBorda");
        StartCoroutine(Curando());
        yield return Esperar(1.2f);

        yield return StartCoroutine(Falar(nomeHeroina, heroinaFonte, CorNomeHeroina, null, null));
        yield return Esperar(0.3f);

        // a apresentação da Friren
        for (int i = 0; i < apresentacao.Length; i++)
        {
            if (i == linhaDoNome && rotulo != null) rotulo.texto = nomeFriren;
            string nome = i >= linhaDoNome ? nomeFriren : nomeMaga;
            string rosto = rostos != null && i < rostos.Length ? rostos[i] : "falar";
            if (j != null) j.AnimacaoDeCena(i == apresentacao.Length - 1 ? "sentadaBordaFeliz" : "sentadaBorda");
            yield return StartCoroutine(FalarFriren(nome, apresentacao[i], rosto));
        }

        // a conversa: Shadow, a praga e a família
        if (j != null) j.AnimacaoDeCena("sentadaBorda");
        yield return StartCoroutine(Falar(nomeHeroina, heroinaPortal, CorNomeHeroina, "sentada", "sentada"));
        yield return StartCoroutine(FalarFriren(nomeFriren, frirenShadow, "triste"));
        yield return StartCoroutine(FalarFriren(nomeFriren, frirenPergunta, "falar"));
        if (j != null) j.AnimacaoDeCena(j.TemAnimacao("sentadaBordaSeria") ? "sentadaBordaSeria" : "sentadaBorda");
        yield return StartCoroutine(Falar(nomeHeroina, heroinaObjetivo, CorNomeHeroina, "sentada", "sentada"));
        yield return StartCoroutine(FalarFriren(nomeFriren, frirenEnsinar, "falar"));
        yield return Esperar(0.4f);

        // tela preta... e o pátio de treino
        yield return StartCoroutine(IrParaOTreino(1.4f));
    }

    // A Friren falando sentada na borda (com o rosto de cada fala)
    IEnumerator FalarFriren(string nome, string texto, string rosto)
    {
        string animFala = rosto == "triste" ? "sentadaTriste" : (rosto == "sorriso" ? "sentadaSorriso" : "sentadaFalar");
        string animParada = rosto == "sorriso" ? "sentadaSorriso" : "sentada";
        yield return StartCoroutine(Falar(nome, texto, CorNomeMaga, animFala, animParada));
    }

    IEnumerator FrirenAtravessa()
    {
        if (frirenT == null) { frirenSentada = true; yield break; }
        if (rotulo != null) rotulo.enabled = false;
        // até a beira (bem rápido, se ela ficou para trás)
        float distancia = Mathf.Abs(frirenT.position.x - xBordaEsquerda);
        yield return StartCoroutine(FrirenAndar(xBordaEsquerda - 0.05f, distancia > 4f ? 4.5f : 2.6f));
        Vector2 de = frirenT.position;
        if (pedrasCaminho != null)
        {
            foreach (Vector2 p in pedrasCaminho)
            {
                yield return StartCoroutine(Pulo(de, p, 0.38f, 0.5f));
                GerenciadorAudio.Tocar(Som.Pouso, 0.3f, 0.1f);
                de = p;
                yield return Esperar(0.08f);
            }
        }
        yield return StartCoroutine(Pulo(de, new Vector2(xSentarFriren, chaoJardim), 0.38f, 0.5f));
        GerenciadorAudio.Tocar(Som.Pouso, 0.3f, 0.1f);
        FrirenOlhar(-1);
        FrirenAnim("sentar", true);
        yield return Esperar(0.5f);
        GerenciadorAudio.Tocar(Som.Agua, 0.6f, 0.08f);
        Respingo(new Vector2(xSentarFriren - 0.3f, chaoJardim - 0.2f));
        yield return Esperar(0.15f);
        FrirenAnim("sentada");
        frirenSentada = true;
    }

    // Os corações enchem um por um enquanto ela descansa na água quente
    IEnumerator Curando()
    {
        yield return Esperar(1.0f);
        while (j != null && j.Vida < j.vidaMaxima)
        {
            j.Curar(1);
            yield return Esperar(1.4f);
        }
    }

    void PularFonte()
    {
        StopAllCoroutines();
        if (rotulo != null) { rotulo.texto = nomeFriren; rotulo.enabled = false; }
        if (j != null) j.VidaDeCena(j.vidaMaxima);
        HUD.CenaFaixas = 1f;
        StartCoroutine(IrParaOTreino(0.5f));
    }

    // =================================================================
    //  7) O TREINO (no pátio, com a espada de madeira)
    // =================================================================
    // Tela preta: as duas mudam de roupa e de lugar
    IEnumerator IrParaOTreino(float tempoPreto)
    {
        estado = Estado.Treino;
        segurar = 0f;
        HUD.CenaAtiva = true;
        HUD.CenaPular = 0f;
        float preto0 = HUD.CenaPreto;
        GerenciadorAudio.PararMusica(tempoPreto + 0.5f);
        yield return StartCoroutine(Animar(k => HUD.CenaPreto = Mathf.Lerp(preto0, 1f, k), tempoPreto));
        PrepararPatio();
        yield return Esperar(0.6f);
        roteiro = StartCoroutine(Treino());
    }

    void PrepararPatio()
    {
        if (j != null)
        {
            j.TrocarArte("heroina_treino", true);       // a espada de madeira
            j.VidaDeCena(j.vidaMaxima);
            j.EntrarEmCena("parado");
            j.FisicaDeCena(false);
            j.OlharEmCena(1);
            j.PosicionarEmCena(new Vector2(xHeroinaTreino, chaoPatio + j.AlturaDosPes));
        }
        if (friren != null)
        {
            friren.TrocarPersonagem("maga");          // de volta com o cajado e a capa
            friren.Cor = Color.white;
            friren.velocidade = 1f;
        }
        if (frirenT != null) frirenT.position = new Vector3(xFrirenTreino, chaoPatio, 0f);
        FrirenOlhar(-1);
        FrirenAnim("parado");
        if (rotulo != null) { rotulo.texto = nomeFriren; rotulo.deslocamento = new Vector2(0f, 1.75f); rotulo.enabled = false; }
        if (CameraSeguir.Instancia != null)
        {
            CameraSeguir.Instancia.DefinirLimites(patioMin, patioMax);
            CameraSeguir.Instancia.Enquadrar(patioCenaMin, patioCenaMax);
            CameraSeguir.Instancia.Encaixar();
        }
        HUD.CenaFaixas = 1f;
    }

    IEnumerator Treino()
    {
        // ---- a Friren explica (rápido) ----
        GerenciadorAudio.AbafarMusica(1f);
        GerenciadorAudio.MusicaDeCena(TrilhaCena.Acao, 1.5f);
        yield return StartCoroutine(Animar(k => HUD.CenaPreto = 1f - k, 1.1f));
        yield return Esperar(0.3f);
        if (j != null) j.AnimacaoDeCena("parado");
        yield return StartCoroutine(Falar(nomeFriren, frirenTreino, CorNomeMaga, "falar", "parado"));

        // ---- agora é com você: tente acertar a Friren (ela desvia de tudo) ----
        if (j != null)
        {
            j.OlharEmCena(1);
            j.SairDaCena();
        }
        if (CameraSeguir.Instancia != null) CameraSeguir.Instancia.Restaurar(false);
        StartCoroutine(Animar(k => HUD.CenaFaixas = 1f - k, 0.5f));
        HUD.CenaAtiva = false;
        HUD.CenaPular = -1f;
        if (HUD.Instancia != null) HUD.Instancia.mostrarControles = controlesAntes;
        HUD.MostrarMensagem(dicaTreinoTitulo, dicaTreinoSubtitulo, 3f);
        if (rotulo != null) rotulo.enabled = true;
        esperaDesvio = 0.5f;
        estado = Estado.TreinoLivre;
        float t = 0f;
        while (t < tempoTreinoLivre)
        {
            if (!GerenciadorJogo.Pausado) t += Time.deltaTime;
            yield return null;
        }

        // ---- chega de brincadeira: a magia dela (espera ela pisar no chão) ----
        float espera = 0f;
        while (j != null && !j.NoChao && espera < 1.5f)
        {
            espera += Time.deltaTime;
            yield return null;
        }
        estado = Estado.Treino;
        segurar = 0f;
        if (rotulo != null) rotulo.enabled = false;
        if (HUD.Instancia != null) HUD.Instancia.mostrarControles = false;
        HUD.CenaAtiva = true;
        HUD.CenaPular = 0f;
        if (j != null)
        {
            j.EntrarEmCena("parado");
            j.FisicaDeCena(false);
            j.PosicionarEmCena(new Vector2(j.transform.position.x, chaoPatio + j.AlturaDosPes));
        }
        StartCoroutine(Animar(k => HUD.CenaFaixas = k, 0.4f));
        // longe o bastante: se estiver perto demais, ela se teletransporta para longe primeiro
        float xH = j != null ? j.transform.position.x : xHeroinaTreino;
        if (frirenT != null && Mathf.Abs(frirenT.position.x - xH) < 5f) yield return StartCoroutine(Teleportar(EscolherLugar(xH, 6.5f)));
        OlharUmaParaOutra();
        if (frirenT != null) EnquadrarEntre(xH, frirenT.position.x, 3f, 9f);
        GerenciadorAudio.PararMusica(1.2f);
        yield return Esperar(0.4f);
        FrirenAnim("erguer", true);
        GerenciadorAudio.Tocar(Som.Carregar, 0.9f, 0f);
        yield return Esperar(1.1f);
        FrirenAnim("lancar", true);
        yield return Esperar(0.07f);
        yield return StartCoroutine(EsferaNaHeroina());

        // ---- caída... "Lute..." ----
        yield return Esperar(0.9f);
        FrirenAnim("parado");
        float xH2 = j != null ? j.transform.position.x : frirenT.position.x;
        float xPerto = Mathf.Clamp(xH2 + (frirenT.position.x >= xH2 ? 2.4f : -2.4f), xPatioMin, xPatioMax);
        StartCoroutine(FrirenAndar(xPerto, 1.4f));
        StartCoroutine(Animar(k => HUD.CenaPreto = k * k, 3.2f));
        yield return Esperar(1.2f);
        OlharParaHeroina();
        yield return StartCoroutine(FalarSozinho(nomeFriren, frirenLute, CorNomeMaga, 1.9f));
        HUD.CenaPreto = 1f;
        // (no escuro) a câmera chega perto das duas para a conversa
        if (j != null && frirenT != null) EnquadrarEntre(j.transform.position.x, frirenT.position.x, 2.5f, 6.5f, true);
        yield return Esperar(2.2f);

        // ---- acorda num susto ----
        OlharParaHeroina();
        FrirenAnim("parado");
        if (j != null) j.AnimacaoDeCena("susto", true);
        GerenciadorAudio.Tocar(Som.Surgir, 0.7f, 0f);
        yield return StartCoroutine(Animar(k => HUD.CenaPreto = 1f - k, 0.25f));
        yield return Esperar(0.8f);
        if (j != null) j.AnimacaoDeCena("sentadaChaoFalar");
        yield return StartCoroutine(Falar(nomeHeroina, heroinaSusto, CorNomeHeroina));
        if (j != null) j.AnimacaoDeCena("sentadaChao");
        yield return StartCoroutine(Falar(nomeFriren, frirenMetodo, CorNomeMaga, "falar", "parado"));

        // ---- levanta, a Friren se afasta e a energia vai para a espada ----
        if (j != null) j.AnimacaoDeCena("levantarChao", true);
        yield return Esperar(0.6f);
        if (j != null) j.AnimacaoDeCena("parado");
        float xLonge = Mathf.Clamp((j != null ? j.transform.position.x : xHeroinaTreino) + 9f, xPatioMin, xPatioMax);
        if (frirenT != null && Mathf.Abs(frirenT.position.x - xLonge) > 0.5f)
        {
            if (Mathf.Abs(xLonge - (j != null ? j.transform.position.x : 0f)) < 6f) xLonge = EscolherLugar(j.transform.position.x, 7.5f);
            yield return StartCoroutine(Teleportar(xLonge));
        }
        OlharUmaParaOutra();
        if (j != null && frirenT != null) EnquadrarEntre(j.transform.position.x, frirenT.position.x, 3f, 9f);
        if (j != null) j.AnimacaoDeCena("carregar");
        GerenciadorAudio.Tocar(Som.Carregar, 0.8f, 0f);
        DadosJogo.LiberarHabilidade(Habilidade.Magia);       // aprendeu!
        if (j != null) j.RecarregarMagia();
        string tecla = Controles.Nome(Acao.Magia);
        HUD.MostrarMensagem(tecla + "  –  MAGIA", dicaMagiaSubtitulo, 600f, new Color(0.62f, 0.85f, 1f));
        semPular = true;
        segurar = 0f;
        HUD.CenaPular = -1f;
        yield return null;
        while (!(Controles.MagiaPressionado || (Controles.SemTecla(Acao.Magia) && Controles.InteragirPressionado)) || GerenciadorJogo.Pausado)
            yield return null;
        HUD.MostrarMensagem("", null, 0f);
        semPular = false;
        HUD.CenaPular = 0f;

        // ---- o corte mágico... e o da Friren: CHOQUE! ----
        yield return StartCoroutine(Choque());
        GerenciadorAudio.MusicaDeCena(TrilhaCena.Calma, 2.5f);
        yield return Esperar(1.3f);
        if (j != null)
        {
            j.AnimacaoDeCena("parado");
            j.CurarTudo();                       // a magia da Friren cura as feridas do treino
        }
        yield return Esperar(0.3f);
        float xH3 = j != null ? j.transform.position.x : 0f;
        float xConversa = Mathf.Clamp(xH3 + (frirenT.position.x >= xH3 ? 3.4f : -3.4f), xPatioMin, xPatioMax);
        yield return StartCoroutine(FrirenAndar(xConversa, 1.8f));
        OlharParaHeroina();
        yield return StartCoroutine(Falar(nomeFriren, frirenPronta, CorNomeMaga, "falar", "parado"));

        // ---- a katana e o teletransporte ----
        yield return StartCoroutine(PegarKatana());
        yield return StartCoroutine(Teletransporte());
    }

    // A Friren desvia: chegou perto (ou atacou perto), ela some e aparece longe
    void FrirenDesviando()
    {
        if (j == null || frirenT == null) return;
        esperaDesvio -= Time.deltaTime;
        Vector2 h = j.Centro;
        float dx = frirenT.position.x - h.x;
        FrirenOlhar(dx > 0f ? -1 : 1);
        if (esperaDesvio > 0f) return;
        bool perto = Mathf.Abs(dx) < 2.4f && Mathf.Abs(h.y - (frirenT.position.y + 0.8f)) < 2.4f;
        bool golpePerto = j.Atacando && Mathf.Abs(dx) < 3.4f;
        if (!perto && !golpePerto) return;
        esperaDesvio = 0.35f;
        StartCoroutine(Teleportar(EscolherLugar(h.x, Random.Range(4.5f, 7.5f))));
        if (provocacoes != null && provocacoes.Length > 0 && Random.value < 0.55f)
        {
            string p = provocacoes[provocacao % provocacoes.Length];
            provocacao++;
            StartCoroutine(Provocar(p));
        }
    }

    IEnumerator Provocar(string texto)
    {
        yield return Esperar(0.2f);
        if (frirenT != null) HUD.Texto((Vector2)frirenT.position + Vector2.up * 2.2f, texto, CorNomeMaga, 0.85f, 1.1f);
    }

    // Um lugar no pátio longe da heroína (no lado com mais espaço)
    float EscolherLugar(float xHeroina, float distancia)
    {
        float a = xHeroina - distancia, b = xHeroina + distancia;
        bool aOk = a >= xPatioMin, bOk = b <= xPatioMax;
        if (aOk && bOk) return Random.value < 0.5f ? a : b;
        if (aOk) return a;
        if (bOk) return b;
        return (xHeroina - xPatioMin) > (xPatioMax - xHeroina) ? xPatioMin : xPatioMax;
    }

    // Some numa coluna de luz e aparece em outro lugar
    IEnumerator Teleportar(float x)
    {
        if (frirenT == null) yield break;
        x = Mathf.Clamp(x, xPatioMin, xPatioMax);
        Vector3 de = frirenT.position;
        EfeitoSprite.Criar("magia", "teleporte", de, Quaternion.identity, false, ORDEM_FRIREN + 2, 0f, 0.1f);
        GerenciadorEfeitos.Particulas((Vector2)de + Vector2.up * 0.8f, Ciano, 10, 3f, 0.1f, -2f, 0.45f);
        GerenciadorAudio.Tocar(Som.Teleporte, 0.55f, 0.08f);
        if (friren != null) friren.Mostrar(false);
        if (rotulo != null) rotulo.enabled = false;
        yield return Esperar(0.14f);
        frirenT.position = new Vector3(x, chaoPatio, 0f);
        EfeitoSprite.Criar("magia", "teleporte", frirenT.position, Quaternion.identity, false, ORDEM_FRIREN + 2, 0f, 0.1f);
        if (friren != null) friren.Mostrar(true);
        if (rotulo != null && estado == Estado.TreinoLivre) rotulo.enabled = true;
        OlharUmaParaOutra();
        FrirenAnim("parado");
    }

    void OlharParaHeroina()
    {
        if (j == null || frirenT == null) return;
        FrirenOlhar(j.transform.position.x < frirenT.position.x ? -1 : 1);
    }

    void OlharUmaParaOutra()
    {
        if (j == null || frirenT == null) return;
        bool frirenNaDireita = frirenT.position.x >= j.transform.position.x;
        FrirenOlhar(frirenNaDireita ? -1 : 1);
        j.OlharEmCena(frirenNaDireita ? 1 : -1);
    }

    // A bola de energia da Friren: voa até a heroína, explode e joga ela longe (sobra 1 coração)
    IEnumerator EsferaNaHeroina()
    {
        if (j == null || frirenT == null) yield break;
        int lado = j.transform.position.x < frirenT.position.x ? -1 : 1;     // para onde a magia vai
        Vector2 de = (Vector2)frirenT.position + new Vector2(lado * 1.0f, 0.6f);
        GameObject go = new GameObject("Magia da Friren");
        go.transform.position = de;
        AnimadorSprite bola = AnimadorSprite.Criar(go.transform, "magia", 33, mat);
        if (bola == null || !bola.Tocar("esfera"))
        {
            if (bola != null) Destroy(bola.gameObject);
            Util2D.CriarRetangulo("Bola", go.transform, new Vector2(0.6f, 0.6f), new Color(0.5f, 0.8f, 1f), 33, Vector3.zero);
        }
        GerenciadorAudio.Tocar(Som.CorteMagico, 0.9f, 0f);
        Vector2 alvo = j.Centro;
        float rastro = 0f;
        while (true)
        {
            Vector2 p = Vector2.MoveTowards(go.transform.position, alvo, 15f * Time.deltaTime);
            go.transform.position = p;
            rastro -= Time.deltaTime;
            if (rastro <= 0f)
            {
                rastro = 0.03f;
                GerenciadorEfeitos.Particulas(p, Ciano, 2, 1.5f, 0.12f, 0f, 0.3f);
            }
            if (Vector2.Distance(p, alvo) < 0.15f) break;
            yield return null;
        }
        Destroy(go);
        // acertou!
        EfeitoSprite.Criar("magia", "impacto", alvo, Quaternion.identity, false, 34, 0f, 0.1f);
        EfeitoSprite.Criar("magia", "choque", alvo, Quaternion.identity, false, 34, 0f, 0.1f);
        GerenciadorAudio.Tocar(Som.ChoqueMagico, 0.7f, 0f);
        GerenciadorAudio.Tocar(Som.Dano, 1f, 0f);
        HUD.Flash(new Color(0.85f, 0.95f, 1f, 0.8f), 0.3f);
        CameraSeguir.Tremer(0.6f, 0.5f);
        j.VidaDeCena(1);
        j.AnimacaoDeCena("arremessada", true);
        // voa de costas e cai
        Vector2 inicio = j.transform.position;
        float altura = j.AlturaDosPes;
        float xFim = Mathf.Clamp(inicio.x + lado * 3.2f, xPatioMin - 1f, xPatioMax + 1f);
        float t = 0f;
        const float dur = 0.55f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            float x = Mathf.Lerp(inicio.x, xFim, 1f - (1f - k) * (1f - k));
            j.PosicionarEmCena(new Vector2(x, chaoPatio + altura + 1.2f * 4f * k * (1f - k)));
            yield return null;
        }
        j.PosicionarEmCena(new Vector2(xFim, chaoPatio + altura));
        GerenciadorAudio.Tocar(Som.Pouso, 1f, 0f);
        GerenciadorEfeitos.Particulas(new Vector2(xFim, chaoPatio + 0.1f), new Color(0.78f, 0.74f, 0.84f), 10, 3f, 0.12f, 6f, 0.4f, Vector2.up, 160f);
        yield return Esperar(0.35f);
        j.AnimacaoDeCena("caida");
    }

    // O corte mágico da heroína e o igualzinho da Friren se chocam no meio: a tela treme
    IEnumerator Choque()
    {
        if (j == null || frirenT == null) yield break;
        int dirH = frirenT.position.x >= j.transform.position.x ? 1 : -1;
        j.AnimacaoDeCena("magia", true);
        CorteMagico meu = CorteMagico.Lancar(j.Centro + new Vector2(dirH * 0.9f, 0.05f), dirH, 12f, 40f, 0, false);
        GerenciadorAudio.Tocar(Som.CorteMagico, 1f, 0f);
        CameraSeguir.Tremer(0.15f, 0.12f);
        yield return Esperar(0.12f);
        FrirenAnim("lancar", true);
        CorteMagico dela = CorteMagico.Lancar((Vector2)frirenT.position + new Vector2(-dirH * 1.0f, 0.55f), -dirH, 12f, 40f, 0, false);
        GerenciadorAudio.Tocar(Som.CorteMagico, 0.9f, 0.05f);
        while (meu != null && dela != null && (dela.transform.position.x - meu.transform.position.x) * dirH > 0.45f)
            yield return null;
        Vector2 meio = meu != null && dela != null ? (Vector2)(meu.transform.position + dela.transform.position) * 0.5f
                                                   : (Vector2)(j.Centro + (Vector2)frirenT.position) * 0.5f + Vector2.up * 0.4f;
        if (meu != null) Destroy(meu.gameObject);
        if (dela != null) Destroy(dela.gameObject);
        // CHOQUE!
        EfeitoSprite.Criar("magia", "choque", meio, Quaternion.identity, false, 36, 0.05f, 0.2f);
        GerenciadorAudio.Tocar(Som.ChoqueMagico, 1f, 0f);
        HUD.Flash(new Color(0.8f, 0.95f, 1f, 0.9f), 0.45f);
        GerenciadorEfeitos.Hitstop(0.12f);
        CameraSeguir.Tremer(0.75f, 1.1f);
        GerenciadorEfeitos.Particulas(meio, Color.white, 20, 10f, 0.14f, 2f, 0.6f);
        GerenciadorEfeitos.Particulas(meio, CorteMagico.Azul, 30, 7f, 0.16f, 1f, 0.8f);
        // a onda de choque empurra a heroína um pouquinho para trás
        Vector2 p0 = j.transform.position;
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.35f);
            j.PosicionarEmCena(new Vector2(p0.x - dirH * 0.6f * (1f - (1f - k) * (1f - k)), p0.y));
            yield return null;
        }
        FrirenAnim("parado");
    }

    // Vai até o suporte e pega a katana (a espada de madeira fica no lugar)
    IEnumerator PegarKatana()
    {
        if (j == null) yield break;
        float xSuporte = suporteEspadas != null ? suporteEspadas.transform.position.x : xPatioMin;
        // a câmera mostra o suporte, a heroína e a Friren
        float xH0 = j.transform.position.x, xF = frirenT != null ? frirenT.position.x : xH0;
        EnquadrarEntre(Mathf.Min(xSuporte - 1.5f, Mathf.Min(xH0, xF)), Mathf.Max(xSuporte + 1.5f, Mathf.Max(xH0, xF)), 2f, 7f);
        yield return StartCoroutine(HeroinaAndarPatio(xSuporte + 1.1f, 2.6f));
        j.OlharEmCena(-1);
        yield return Esperar(0.3f);
        j.TrocarArte("heroina", true);
        ArteCenario.Imagem comBokken = ArteCenario.Pegar("suporteMadeira5");   // a espada de madeira fica no lugar da katana
        if (suporteEspadas != null && comBokken != null) suporteEspadas.sprite = comBokken.Primeiro;
        GerenciadorAudio.Tocar(Som.Espada, 0.9f, 0f);
        GerenciadorEfeitos.Particulas(j.Centro + Vector2.up * 0.3f, new Color(1f, 0.9f, 0.6f), 14, 3f, 0.1f, -2f, 0.6f);
        HUD.MostrarMensagem("KATANA", "a sua espada de verdade", 2.4f);
        yield return Esperar(0.6f);
        OlharUmaParaOutra();
        yield return Esperar(0.5f);
    }

    // A Friren ergue o cajado: o círculo mágico, a coluna de luz e... as montanhas
    IEnumerator Teletransporte()
    {
        estado = Estado.Fim;
        finalizando = true;
        HUD.CenaPular = -1f;
        FrirenAnim("erguer", true);
        GerenciadorAudio.Tocar(Som.Magia, 0.8f, 0f);
        GameObject circ = null;
        if (j != null)
        {
            Vector3 pe = new Vector3(j.transform.position.x, chaoPatio + 0.05f, 0f);
            circ = new GameObject("Circulo Magico");
            circ.transform.position = pe;
            AnimadorSprite c = AnimadorSprite.Criar(circ.transform, "magia", 14, mat);
            if (c != null) c.Tocar("circulo");
        }
        yield return Esperar(0.9f);
        if (j != null) EfeitoSprite.Criar("magia", "teleporte", new Vector3(j.transform.position.x, chaoPatio, 0f), Quaternion.identity, false, 30, 0.1f, 0.2f);
        GerenciadorAudio.Tocar(Som.Portal, 0.7f, 0f);
        GerenciadorAudio.PararMusica(1.6f);
        HUD.Flash(new Color(0.85f, 0.97f, 1f, 1f), 0.6f);
        yield return Esperar(0.15f);
        if (j != null) j.AnimacaoDeCena("parado");
        yield return StartCoroutine(Animar(k => HUD.CenaPreto = k, 0.9f));
        if (circ != null) Destroy(circ);
        yield return Esperar(0.5f);
        IrParaAsMontanhas();
    }

    // Salva (já com a magia) e abre as Montanhas da Nevasca. Sem a cena: "CONTINUA..."
    void IrParaAsMontanhas()
    {
        DadosJogo.LiberarHabilidade(Habilidade.Magia);
        if (Salvamento.CenaExiste(cenaMontanha))
        {
            Salvamento.Salvar(cenaMontanha);
            HUD.AvisoSalvo();
            SceneManager.LoadScene(cenaMontanha);
            return;
        }
        StartCoroutine(Final(0.3f));
    }

    // Segurou E no meio do treino: pula direto para as montanhas (já sabendo a magia)
    void PularTreino()
    {
        StopAllCoroutines();
        estado = Estado.Fim;
        finalizando = true;
        HUD.CenaPular = -1f;
        HUD.MostrarMensagem("", null, 0f);
        foreach (CorteMagico c in new System.Collections.Generic.List<CorteMagico>(CorteMagico.Ativos))
            if (c != null) Destroy(c.gameObject);
        if (j != null) j.TrocarArte("heroina", true);
        GerenciadorAudio.PararMusica(0.8f);
        StartCoroutine(PularTreinoRotina());
    }

    IEnumerator PularTreinoRotina()
    {
        float preto0 = HUD.CenaPreto;
        yield return StartCoroutine(Animar(k => HUD.CenaPreto = Mathf.Lerp(preto0, 1f, k), 0.5f));
        IrParaAsMontanhas();
    }

    // Tela preta -> "CONTINUA..." -> menu (o save fica no começo do Capítulo 2)
    IEnumerator Final(float tempoPreto)
    {
        finalizando = true;
        estado = Estado.Fim;
        HUD.CenaPular = -1f;
        float preto0 = HUD.CenaPreto;
        GerenciadorAudio.PararMusica(tempoPreto + 1.5f);
        yield return StartCoroutine(Animar(k => HUD.CenaPreto = Mathf.Lerp(preto0, 1f, k), tempoPreto));
        yield return Esperar(0.6f);
        HUD.CenaTitulo = textoContinua;
        HUD.CenaSubtitulo = null;
        yield return StartCoroutine(Animar(k => HUD.CenaTituloAlfa = k, 1.5f));
        float t = 0f;
        while (t < 4f && !(t > 0.8f && Avancar()))
        {
            t += Time.deltaTime;
            yield return null;
        }
        yield return StartCoroutine(Animar(k => HUD.CenaTituloAlfa = 1f - k, 0.8f));
        Salvamento.IrParaMenu();
    }

    // Enquadra de a até b (com uma margem dos lados), sem mostrar nada além dos muros do pátio
    void EnquadrarEntre(float a, float b, float margem, float meiaMinima, bool instantaneo = false)
    {
        CameraSeguir cs = CameraSeguir.Instancia;
        if (cs == null) return;
        float meio = (a + b) * 0.5f;
        // (no máximo 9,5 blocos para cada lado: mais que isso a câmera mostraria embaixo do chão)
        float meia = Mathf.Min(Mathf.Max(meiaMinima, Mathf.Abs(b - a) * 0.5f + margem), Mathf.Min(9.5f, (patioMax.x - patioMin.x) * 0.5f));
        float x0 = meio - meia, x1 = meio + meia;
        if (x0 < patioMin.x) { x1 += patioMin.x - x0; x0 = patioMin.x; }
        if (x1 > patioMax.x) { x0 -= x1 - patioMax.x; x1 = patioMax.x; }
        cs.Enquadrar(new Vector2(x0, patioCenaMin.y), new Vector2(x1, patioCenaMax.y));
        if (instantaneo) cs.Encaixar();
    }

    // =================================================================
    //  PEÇAS
    // =================================================================
    void CriarFuton()
    {
        if (futon == null) return;
        futonBase = AnimadorSprite.Criar(futon, "futon", ORDEM_FUTON, mat);
        if (futonBase != null)
        {
            futonBase.Tocar("base");
            coberta = AnimadorSprite.Criar(futon, "futon", ORDEM_COBERTA, mat);
            Coberta(0);
        }
        else
        {
            // sem a arte: um colchão branco e uma coberta roxa
            Util2D.CriarRetangulo("Futon (sem arte)", futon, new Vector2(1.5f, 0.15f), new Color(0.9f, 0.88f, 0.92f), ORDEM_FUTON, new Vector3(-0.05f, 0.075f, 0f));
        }
    }

    // 0 = cobrindo ela deitada | 1 = no colo (sentada) | 2 = jogada de lado
    void Coberta(int estadoCoberta)
    {
        if (coberta != null) coberta.Fixar("coberta", estadoCoberta);
    }

    void CriarFriren(Vector2 pes)
    {
        GameObject go = new GameObject("Friren");
        go.transform.position = pes;
        frirenT = go.transform;
        friren = AnimadorSprite.Criar(frirenT, "maga_casa", ORDEM_FRIREN, mat);
        if (friren == null) friren = AnimadorSprite.Criar(frirenT, "maga", ORDEM_FRIREN, mat);   // sem a arte de casa: a Maga de sempre
        if (friren == null)
            Util2D.CriarRetangulo("Friren (sem arte)", frirenT, new Vector2(0.7f, 1.3f), new Color(0.2f, 0.35f, 0.65f), ORDEM_FRIREN, new Vector3(0f, 0.65f, 0f));
        rotulo = go.AddComponent<RotuloMundo>();
        rotulo.texto = nomeMaga;
        rotulo.deslocamento = new Vector2(0f, 1.6f);
        rotulo.cor = CorNomeMaga;
        rotulo.tamanho = 0.85f;
    }

    void FrirenAnim(string nome, bool reiniciar = false)
    {
        if (friren != null) friren.TocarOu(nome, "parado", reiniciar);
    }

    // a Maga é desenhada olhando para a direita
    void FrirenOlhar(int lado)
    {
        if (friren != null) friren.Virado = lado < 0;
    }

    // Altura do chão (casa, degrau, jardim ou pátio)
    float AlturaChao(float x)
    {
        if (x > xPatioMin - 4f) return chaoPatio;
        if (x <= xFimDaCasa) return chaoCasa;
        if (x <= xFimDaCasa + larguraDegrau) return chaoJardim + alturaDegrau;
        return chaoJardim;
    }

    IEnumerator FrirenAndar(float alvoX, float velocidade)
    {
        if (frirenT == null) yield break;
        FrirenOlhar(alvoX >= frirenT.position.x ? 1 : -1);
        FrirenAnim("andar");
        if (friren != null) friren.velocidade = Mathf.Clamp(velocidade / PASSO_FRIREN, 1f, 3f);
        while (Mathf.Abs(frirenT.position.x - alvoX) > 0.01f)
        {
            float x = Mathf.MoveTowards(frirenT.position.x, alvoX, velocidade * Time.deltaTime);
            frirenT.position = new Vector3(x, AlturaChao(x), 0f);
            yield return null;
        }
        if (friren != null) friren.velocidade = 1f;
        FrirenAnim("parado");
    }

    IEnumerator Pulo(Vector2 de, Vector2 para, float duracao, float altura)
    {
        FrirenOlhar(para.x >= de.x ? 1 : -1);
        FrirenAnim("parado");
        float t = 0f;
        while (t < duracao)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duracao);
            frirenT.position = Vector2.Lerp(de, para, k) + Vector2.up * (4f * altura * k * (1f - k));
            yield return null;
        }
        frirenT.position = para;
    }

    // A heroína andando na cena (sem física): vai até x pelo chão
    IEnumerator HeroinaAndar(float alvoX, float velocidade)
    {
        if (j == null) yield break;
        j.OlharEmCena(alvoX >= j.transform.position.x ? 1 : -1);
        j.AnimacaoDeCena("andar");
        float altura = j.AlturaDosPes;
        while (Mathf.Abs(j.transform.position.x - alvoX) > 0.01f)
        {
            float x = Mathf.MoveTowards(j.transform.position.x, alvoX, velocidade * Time.deltaTime);
            j.PosicionarEmCena(new Vector2(x, AlturaChao(x) + altura));
            yield return null;
        }
        j.AnimacaoDeCena("parado");
    }

    // No pátio (ela pode estar no meio de uma cena com a física desligada)
    IEnumerator HeroinaAndarPatio(float alvoX, float velocidade)
    {
        if (j == null) yield break;
        j.FisicaDeCena(false);
        j.PosicionarEmCena(new Vector2(j.transform.position.x, chaoPatio + j.AlturaDosPes));
        yield return StartCoroutine(HeroinaAndar(alvoX, velocidade));
    }

    void Respingo(Vector2 p)
    {
        GerenciadorEfeitos.Particulas(p, new Color(0.85f, 1f, 0.97f), 10, 3f, 0.08f, 9f, 0.5f, Vector2.up, 70f);
        GerenciadorEfeitos.Particulas(p, Ciano, 6, 2f, 0.1f, 6f, 0.4f, Vector2.up, 100f);
    }

    // =================================================================
    //  FALAS (letra por letra; E avança)
    // =================================================================
    IEnumerator Falar(string nome, string texto, Color corNome, string animFalar = null, string animParado = null, float letrasPorSegundo = 36f)
    {
        if (string.IsNullOrEmpty(texto)) yield break;
        if (animFalar != null) FrirenAnim(animFalar);
        yield return null;      // não usa o mesmo aperto da fala anterior
        string rodape = Controles.Nome(Acao.Interagir) + ": continuar";
        float t = 0f;
        while (true)
        {
            if (!GerenciadorJogo.Pausado) t += Time.deltaTime;
            int letras = Mathf.Min(texto.Length, Mathf.FloorToInt(t * letrasPorSegundo));
            bool completo = letras >= texto.Length;
            if (completo && animParado != null) FrirenAnim(animParado);
            string mostrar = completo ? texto : texto.Substring(0, letras) + "<color=#00000000>" + texto.Substring(letras) + "</color>";
            HUD.DialogoCena(nome, mostrar, completo ? rodape : "", corNome);
            if (Avancar())
            {
                if (!completo) t = texto.Length / letrasPorSegundo + 1f;
                else break;
            }
            yield return null;
        }
        if (animParado != null) FrirenAnim(animParado);
        yield return null;
    }

    // Fala que some sozinha (sem esperar o E): "Lute..."
    IEnumerator FalarSozinho(string nome, string texto, Color corNome, float duracao)
    {
        float t = 0f;
        while (t < duracao)
        {
            if (!GerenciadorJogo.Pausado) t += Time.deltaTime;
            int letras = Mathf.Min(texto.Length, Mathf.FloorToInt(t * 14f));
            string mostrar = letras >= texto.Length ? texto : texto.Substring(0, letras) + "<color=#00000000>" + texto.Substring(letras) + "</color>";
            HUD.DialogoCena(nome, mostrar, "", corNome);
            yield return null;
        }
    }

    static bool Avancar()
    {
        return !GerenciadorJogo.Pausado && (Controles.InteragirPressionado || Controles.PuloPressionado);
    }

    // =================================================================
    //  AJUDANTES DE TEMPO
    // =================================================================
    static IEnumerator Esperar(float segundos)
    {
        float t = 0f;
        while (t < segundos)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }

    static IEnumerator Animar(System.Action<float> passo, float duracao)
    {
        float t = 0f;
        while (t < duracao)
        {
            t += Time.deltaTime;
            passo(Mathf.Clamp01(t / duracao));
            yield return null;
        }
        passo(1f);
    }
}
