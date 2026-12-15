using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  O 1º COMANDANTE: o ESPECTRO GLACIAL (capítulo 2, Montanhas da Nevasca)
//  A arte é recortada das artes de conceito do projeto. Ele flutua.
//
//  Brilhou AMARELO  = dá PARRY (K)
//  Brilhou VERMELHO = NÃO dá parry: pule ou passe com o DASH (L)
//
//  FASE 1 — "Forma Original" (vida cheia até a metade):
//   0. Lança de Gelo ........... cria a lança em cima da garra, mira e
//                                 arremessa (AMARELA: o parry devolve nele, 3 de dano)
//   1. Golpe Glacial ........... 2 garradas com a meia-lua de gelo (AMARELAS).
//                                 Aparar a 2ª deixa ele ATORDOADO
//   2. Estacas de Gelo ......... estacas saem do chão, uma atrás da outra,
//                                 indo até você (VERMELHAS)
//   3. Deslocamento Sombrio .... atravessa a arena voando (VERMELHO)
//  FASE 2 — "Despertar Glacial" (da metade para baixo): cristais enormes
//  nas costas, mais rápido, e mais 3 ataques:
//   4. Estilhaço ............... vira gelo, se despedaça e aparece ATRÁS
//                                 de você com uma garrada (AMARELA: atordoa)
//   5. Cristais Flutuantes ..... cristais giram em volta dele e voam um
//                                 por um (AMARELOS: o parry devolve)
//   6. Tempestade Congelante ... estacas na arena inteira, em ondas, com
//                                 buracos para escapar (VERMELHAS)
//  Conforme ele perde vida na fase 2, os cristais das costas QUEBRAM
//  (40%, 30% e 20%). No fim, ele se despedaça... e parece que acabou.
//  FASE 3 — "A Verdadeira Forma" (ChefeEspectroFase3.cs): a ArenaEspectro
//  faz a cena (a porta, os cristais, a explosão) e ele volta enorme, com
//  a coroa de cristais, as correntes e a garra. Barra de vida nova e os
//  ataques novos: Lâmina Glacial (+ onda de gelo), Esfera Glacial, Lança
//  Cristalina, Criação de Cristais, Teleporte, Investida e, com metade
//  da vida, a Tempestade Final.
// =====================================================================
public partial class ChefeEspectro : MonoBehaviour, IDanificavel, IAparavel, IChefeHUD
{
    public static ChefeEspectro Instancia { get; private set; }

    public static readonly Color Amarelo = new Color(1f, 0.85f, 0.2f);
    public static readonly Color Vermelho = new Color(1f, 0.18f, 0.15f);
    static readonly Color CorAtordoado = new Color(0.45f, 0.65f, 1f);
    static readonly Color CorGelo = new Color(0.62f, 0.86f, 1f);
    static readonly string[] Conjuntos = { "espectro2", "espectro2b", "espectro2c", "espectro2d" };

    [Header("Quem é")]
    public string nome = "ESPECTRO GLACIAL";
    public string titulo = "o 1º Comandante";

    [Header("Vida")]
    public int vidaMaxima = 50;
    [Range(0.1f, 0.9f)] public float vidaParaFase2 = 0.5f;
    [Tooltip("Com quanto de vida (fração) os cristais das costas quebram (fase 2)")]
    public float[] quebraDosCristais = { 0.4f, 0.3f, 0.2f };

    [Header("Dano")]
    public int danoAmarelo = 1;
    public int danoVermelho = 2;
    public int danoContato = 1;
    [Tooltip("Dano da lança de gelo quando o parry devolve ela nele")]
    public int danoLancaRefletida = 3;
    public int danoCristalRefletido = 2;
    public int pontosAoDerrotar = 1500;

    [Header("Ritmo")]
    public float velocidade = 3.2f;
    [Tooltip("Na fase 2 tudo fica esta quantidade de vezes mais rápido")]
    public float aceleracaoFase2 = 1.3f;
    public float tempoAtordoado = 1.8f;
    [Tooltip("Quanto ele flutua acima do chão")]
    public float alturaFlutuar = 0.12f;

    [Header("Arena (o construtor da fase preenche)")]
    public ArenaEspectro arena;

    // FalsaMorte = a fase 2 acabou (a cena da transformação) | Revelacao = a verdadeira forma aparecendo (a arena controla)
    enum Estado { Inativo, Intro, Lutando, Atordoado, Transicao, FalsaMorte, Revelacao, Morto }
    Estado estado = Estado.Inativo;

    BoxCollider2D col;
    Rigidbody2D rb;
    Transform pivo;
    AnimadorSprite arte;
    SpriteRenderer reserva;
    int vida;
    bool fase2, sumido, investindo, golpeAtivo, golpeConsumido, atordoaSeAparado, golpeVermelho;
    // a área do golpe na frente dele: (quanto na frente, altura do meio) e o tamanho
    Vector2 golpeOffset = new Vector2(1.25f, 0.95f), golpeTamanho = new Vector2(2.1f, 1.9f);
    float vel = 1f, alturaExtra, alturaExtraAlvo, bob;
    int direcao = -1, estagioCristais = -1, ultimoAtaque = -1;
    Vector3 posInicial;
    string poseFixa;
    Color corAviso = Amarelo;
    float timerAviso, timerFlash, timerDano, apagar;
    bool avisoVermelho;
    readonly List<int> baralho = new List<int>();
    readonly List<GameObject> perigos = new List<GameObject>();
    readonly List<ProjetilGelo> cristaisNaMao = new List<ProjetilGelo>();
    ProjetilGelo lancaNaMao;

    // ------------------------- informações -------------------------
    public int Vida { get { return vida; } }
    public float FracaoVida
    {
        get
        {
            if (fase3) return vidaFase3 > 0 ? Mathf.Clamp01(vida / (float)vidaFase3) * barraFase3 : 0f;
            return vidaMaxima > 0 ? Mathf.Clamp01(vida / (float)vidaMaxima) : 0f;
        }
    }
    public bool Fase2 { get { return fase2 || fase3; } }
    public bool Fase3 { get { return fase3; } }
    public bool Derrotado { get { return estado == Estado.Morto; } }
    public bool Lutando { get { return estado == Estado.Lutando || estado == Estado.Atordoado || estado == Estado.Transicao; } }
    public string NomeHUD { get { return nome; } }
    public string TituloHUD { get { return fase3 ? tituloFase3 : titulo; } }
    public float MarcaFase2 { get { return fase3 ? 0f : vidaParaFase2; } }
    public string RotuloFase2 { get { return fase3 ? "FASE FINAL" : "DESPERTAR GLACIAL"; } }
    public Color CorBarra { get { return new Color(0.36f, 0.62f, 1f); } }
    public Color CorBarraFase2 { get { return fase3 ? new Color(0.62f, 0.5f, 1f) : new Color(0.55f, 0.9f, 1f); } }
    public Color CorNome { get { return fase3 ? new Color(0.82f, 0.78f, 1f) : new Color(0.72f, 0.9f, 1f); } }

    float ChaoY { get { return arena != null ? arena.arenaMinimo.y : posInicial.y; } }
    // a caixa do corpo (onde os golpes acertam) — na fase 2 ele é maior, e na fase 3 é enorme
    Vector2 TamanhoCorpo
    {
        get { return fase3 ? new Vector2(1.5f, 2.75f) : fase2 ? new Vector2(0.95f, 1.75f) : new Vector2(0.85f, 1.5f); }
    }
    public Vector2 CentroCorpo
    {
        get
        {
            Vector2 t = TamanhoCorpo;
            return new Vector2(transform.position.x + 0.05f * direcao, ChaoY + AlturaFlutuar + alturaExtra + 0.1f + t.y * 0.5f);
        }
    }
    public Bounds Limites { get { return new Bounds(CentroCorpo, TamanhoCorpo); } }
    // onde ficam os olhos (a aparição na neblina)
    public Vector2 PosicaoOlhos
    {
        get
        {
            if (fase3) return new Vector2(transform.position.x - 0.02f * direcao, ChaoY + AlturaFlutuar + alturaExtra + bob + 2.41f);
            return new Vector2(transform.position.x + (fase2 ? 0.25f : 0.35f) * direcao, ChaoY + alturaFlutuar + (fase2 ? 1.67f : 1.45f));
        }
    }
    // em cima da garra levantada (onde a lança nasce)
    Vector2 PontoDaLanca
    {
        get
        {
            Vector2 o = fase3 ? new Vector2(1.2f, 3.05f) : fase2 ? new Vector2(0.24f, 2.6f) : new Vector2(0.16f, 2.3f);
            return new Vector2(transform.position.x + o.x * direcao, ChaoY + AlturaFlutuar + alturaExtra + bob + o.y);
        }
    }
    // a verdadeira forma flutua mais alto
    float AlturaFlutuar { get { return fase3 ? alturaFlutuar + 0.1f : alturaFlutuar; } }

    void Awake()
    {
        Instancia = this;
        posInicial = transform.position;
        col = GetComponent<BoxCollider2D>();
        if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
        col.isTrigger = true;           // ele flutua: não esbarra em nada, só leva golpe
        rb = GetComponent<Rigidbody2D>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        vida = vidaMaxima;

        GameObject p = new GameObject("Pivo da Arte");
        p.transform.SetParent(transform, false);
        pivo = p.transform;
        arte = AnimadorSprite.Criar(pivo, "espectro", 12, GerenciadorEfeitos.MaterialPadrao);
        if (arte == null)
            reserva = Util2D.CriarRetangulo("Corpo (sem arte)", pivo, new Vector2(0.9f, 1.6f), new Color(0.16f, 0.2f, 0.42f), 12, new Vector3(0f, 0.85f, 0f));
        AtualizarCaixa();
        Mostrar(false);   // ele só aparece na entrada (a neblina se abre)
    }

    void AtualizarCaixa()
    {
        if (col == null) return;
        Vector2 t = TamanhoCorpo;
        col.size = t;
        col.offset = new Vector2(0.05f * direcao, AlturaFlutuar + alturaExtra + 0.1f + t.y * 0.5f + (ChaoY - transform.position.y));
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (timerAviso > 0f) timerAviso -= dt;
        if (timerFlash > 0f) timerFlash -= dt;
        if (timerDano > 0f) timerDano -= dt;
        alturaExtra = Mathf.MoveTowards(alturaExtra, alturaExtraAlvo, dt * 3f);
        bob = estado == Estado.Morto || estado == Estado.FalsaMorte ? 0f : Mathf.Sin(Time.time * (fase3 ? 1.7f : 2.3f)) * (fase3 ? 0.07f : 0.05f);
        if (pivo != null) pivo.localPosition = new Vector3(0f, ChaoY - transform.position.y + AlturaFlutuar + alturaExtra + bob, 0f);
        AtualizarCaixa();
        AtualizarArte(dt);
        if (fase3) AtualizarFase3(dt);

        Jogador j = Jogador.Instancia;
        if (j == null || !j.Vivo || estado == Estado.Inativo || estado == Estado.Morto || sumido) return;
        if (golpeAtivo && !golpeConsumido) ChecarGolpe(j);
        if (investindo) ChecarInvestida(j);
        else if (estado == Estado.Lutando) ChecarContato(j);
    }

    // =================================================================
    //  CONTROLE (chamado pela ArenaEspectro)
    // =================================================================
    public void Mostrar(bool v)
    {
        if (arte != null) arte.Mostrar(v);
        if (reserva != null) reserva.enabled = v;
    }

    // a aparição: ele surge (a neblina se abriu)
    public void Revelar()
    {
        Mostrar(true);
        estado = Estado.Intro;
        OlharParaJogador();
        Pose(null);
        if (arte != null) arte.Tocar("parado", true);
    }

    // Lança da entrada: ela fica presa no gelo e só pode APARAR.
    // mira = quanto tempo ele mira antes de soltar | rapidez = velocidade da lança
    public IEnumerator LancaDaEntrada(float mira, float rapidez)
    {
        estado = Estado.Intro;
        UltimaLanca = null;
        LancaFoiAparada = false;
        OlharParaJogador();
        Pose("levantar", true);
        yield return Esperar(0.45f);
        Pose("segurar", true);
        lancaNaMao = ProjetilGelo.Criar(this, ProjetilGelo.Tipo.Lanca, fase2, PontoDaLanca, 90f);
        Registrar(lancaNaMao.gameObject);
        float t = 0f;
        bool avisou = false;
        while (t < mira && lancaNaMao != null)
        {
            t += Time.deltaTime;
            OlharParaJogador();
            lancaNaMao.Segurar(PontoDaLanca, t < 0.35f ? 90f : AnguloParaJogador(PontoDaLanca));
            if (!avisou && t > mira - 0.55f)
            {
                avisou = true;
                Avisar(false, 0.55f);
            }
            yield return null;
        }
        Pose("arremessar", true);
        if (lancaNaMao != null) lancaNaMao.Lancar(AlvoNoJogador(), rapidez);
        UltimaLanca = lancaNaMao;
        lancaNaMao = null;
        yield return Esperar(0.3f);
        Pose("pos", true);
        yield return Esperar(0.45f);
        Pose(null);
    }

    public ProjetilGelo UltimaLanca { get; private set; }
    // a lança da entrada foi aparada? (a lança some quando acerta ele: a arena pergunta aqui)
    public bool LancaFoiAparada { get; private set; }

    public void LancaAparada(ProjetilGelo l)
    {
        if (l != null && l == UltimaLanca) LancaFoiAparada = true;
    }

    public void ComecarLuta()
    {
        if (estado == Estado.Morto) return;
        StopAllCoroutines();
        Mostrar(true);
        estado = Estado.Lutando;
        Pose(null);
        baralho.Clear();
        baralho.Add(1);   // começa pelo Golpe Glacial (ensina o parry que atordoa)
        StartCoroutine(Cerebro());
    }

    // O jogador morreu: tudo volta como era antes da luta (e ele some de novo)
    public void Resetar()
    {
        PararTudo();
        LimparPerigos();
        estado = Estado.Inativo;
        vida = vidaMaxima;
        fase2 = false;
        fase3 = false;
        barraFase3 = 1f;
        MostrarFase3(false);
        vel = 1f;
        estagioCristais = -1;
        ultimoAtaque = -1;
        baralho.Clear();
        sumido = false;
        alturaExtra = alturaExtraAlvo = 0f;
        apagar = 0f;
        transform.position = posInicial;
        direcao = -1;
        timerAviso = timerFlash = timerDano = 0f;
        if (arte != null)
        {
            arte.TrocarPersonagem("espectro");
            arte.Cor = Color.white;
            arte.Tocar("parado", true);
        }
        col.enabled = true;
        Mostrar(false);
    }

    // =================================================================
    //  CÉREBRO: escolhe e executa os ataques
    // =================================================================
    IEnumerator Cerebro()
    {
        if (fase3)
        {
            yield return StartCoroutine(CerebroFase3());
            yield break;
        }
        yield return StartCoroutine(Rodear(0.5f));
        while (true)
        {
            int a = ProximoAtaque();
            ultimoAtaque = a;
            switch (a)
            {
                case 0: yield return StartCoroutine(LancaDeGelo()); break;
                case 1: yield return StartCoroutine(GolpeGlacial()); break;
                case 2: yield return StartCoroutine(EstacasDeGelo()); break;
                case 3: yield return StartCoroutine(DeslocamentoSombrio()); break;
                case 4: yield return StartCoroutine(Estilhaco()); break;
                case 5: yield return StartCoroutine(CristaisFlutuantes()); break;
                default: yield return StartCoroutine(TempestadeCongelante()); break;
            }
            Pose(null);
            yield return StartCoroutine(Rodear(fase2 ? Random.Range(0.3f, 0.6f) : Random.Range(0.6f, 1f)));
        }
    }

    // "Baralho" de ataques: todos aparecem antes de repetir
    int ProximoAtaque()
    {
        if (baralho.Count == 0)
        {
            int total = fase2 ? 7 : 4;
            for (int i = 0; i < total; i++) baralho.Add(i);
            for (int i = baralho.Count - 1; i > 0; i--)
            {
                int k = Random.Range(0, i + 1);
                int tmp = baralho[i]; baralho[i] = baralho[k]; baralho[k] = tmp;
            }
            if (baralho.Count > 1 && baralho[0] == ultimoAtaque)
            {
                int tmp = baralho[0]; baralho[0] = baralho[1]; baralho[1] = tmp;
            }
        }
        int a = baralho[0];
        baralho.RemoveAt(0);
        return a;
    }

    // Entre um ataque e outro: flutua, chegando perto ou se afastando um pouco
    IEnumerator Rodear(float duracao)
    {
        float t = duracao;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            Jogador j = Jogador.Instancia;
            if (j != null)
            {
                float dx = j.Centro.x - transform.position.x;
                OlharPara(dx);
                float dist = Mathf.Abs(dx);
                float alvo = 0f;
                if (dist > (fase3 ? 6.5f : 5f)) alvo = Mathf.Sign(dx) * velocidade * vel;
                else if (dist < (fase3 ? 3f : 2.2f)) alvo = -Mathf.Sign(dx) * velocidade * 0.7f * vel;
                Mover(alvo * Time.deltaTime);
            }
            yield return null;
        }
    }

    // =================================================================
    //  ATAQUE 0: LANÇA DE GELO (amarela: o parry devolve)
    // =================================================================
    IEnumerator LancaDeGelo()
    {
        yield return StartCoroutine(Afastar(4.5f, 0.7f));
        int quantas = fase2 ? 2 : 1;
        for (int n = 0; n < quantas; n++)
        {
            OlharParaJogador();
            Pose("levantar", true);
            yield return Esperar(n == 0 ? 0.35f : 0.2f);
            Pose("segurar", true);
            lancaNaMao = ProjetilGelo.Criar(this, ProjetilGelo.Tipo.Lanca, fase2, PontoDaLanca, 90f);
            Registrar(lancaNaMao.gameObject);
            float mira = (n == 0 ? 0.9f : 0.6f) / vel, t = 0f;
            bool avisou = false;
            while (t < mira && lancaNaMao != null)
            {
                t += Time.deltaTime;
                OlharParaJogador();
                lancaNaMao.Segurar(PontoDaLanca, t < 0.25f / vel ? 90f : AnguloParaJogador(PontoDaLanca));
                if (!avisou && t > mira - 0.4f / vel)
                {
                    avisou = true;
                    Avisar(false, 0.4f / vel);
                }
                yield return null;
            }
            Pose("arremessar", true);
            if (lancaNaMao != null) lancaNaMao.Lancar(AlvoNoJogador(), fase2 ? 16f : 12.5f);
            lancaNaMao = null;
            yield return Esperar(0.25f);
        }
        Pose("pos", true);
        yield return Esperar(0.6f);
    }

    // =================================================================
    //  ATAQUE 1: GOLPE GLACIAL (amarelo; aparar a 2ª garrada atordoa)
    // =================================================================
    IEnumerator GolpeGlacial()
    {
        yield return StartCoroutine(Aproximar(1.9f, 1.4f));
        yield return StartCoroutine(Garrada(0.45f, false, 0.2f));
        yield return StartCoroutine(Aproximar(2.1f, 0.35f));
        yield return StartCoroutine(Garrada(0.36f, true, 0.6f));
    }

    IEnumerator Garrada(float preparo, bool atordoa, float recuperacao)
    {
        OlharParaJogador();
        Pose("golpePreparar", true);
        Avisar(false, preparo / vel);
        float total = preparo / vel, t = total;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            if (t > total * 0.4f) OlharParaJogador();
            yield return null;
        }
        Pose("golpe", true);
        // a meia-lua de gelo na frente da garra
        Vector3 pm = new Vector3(transform.position.x + 0.45f * direcao, ChaoY + alturaFlutuar + alturaExtra + 0.95f, 0f);
        EfeitoSprite.Criar("espectro_fx", "golpeGlacial", pm, Quaternion.identity, direcao < 0, 26, 0f, 0.12f);
        GerenciadorAudio.Tocar(Som.GolpeInimigo, 0.9f, 0.05f);
        GerenciadorAudio.Tocar(Som.Espada, 0.5f, 0.1f);
        golpeAtivo = true;
        golpeConsumido = false;
        atordoaSeAparado = atordoa;
        t = 0.14f;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            Mover(direcao * 5f * Time.deltaTime);
            yield return null;
        }
        golpeAtivo = false;
        yield return Esperar(recuperacao);
    }

    // =================================================================
    //  ATAQUE 2: ESTACAS DE GELO (vermelhas: pule ou passe com o dash)
    // =================================================================
    IEnumerator EstacasDeGelo()
    {
        OlharParaJogador();
        Pose("estacasPreparar", true);
        Avisar(true, 0.55f / vel);
        yield return Esperar(0.55f);
        Pose("estacas", true);
        GerenciadorAudio.Tocar(Som.Rugido, 0.35f, 0.1f);
        CameraSeguir.Tremer(0.2f, 0.25f);
        int n = fase2 ? 7 : 5;
        float passo = 1.55f;
        float x = transform.position.x + direcao * 1.3f;
        for (int k = 0; k < n; k++)
        {
            if (!DentroDaArena(x, 0.5f)) break;
            EstacaDeGelo e = EstacaDeGelo.Criar(new Vector2(x, ChaoY), 0.42f / vel, 0.45f, danoVermelho);
            Registrar(e.gameObject);
            x += direcao * passo;
            yield return Esperar(0.13f);
        }
        yield return Esperar(0.7f);
    }

    // =================================================================
    //  ATAQUE 3: DESLOCAMENTO SOMBRIO (vermelho: atravessa a arena)
    // =================================================================
    IEnumerator DeslocamentoSombrio()
    {
        OlharParaJogador();
        Pose("parado", true);
        Avisar(true, 0.65f / vel);
        yield return Esperar(0.65f);
        investindo = true;
        Pose("deslocar", true);
        GerenciadorAudio.Tocar(Som.Dash, 1f, 0.05f);
        GerenciadorAudio.Tocar(Som.VozSombria, 0.35f, 0.1f);
        float limite = 2.4f, rastro = 0f;
        while (limite > 0f)
        {
            limite -= Time.deltaTime;
            Mover(direcao * 15f * vel * Time.deltaTime);
            rastro -= Time.deltaTime;
            if (rastro <= 0f)
            {
                rastro = 0.035f;
                Sprite sil = arte != null && arte.Visivel ? arte.SilhuetaAtual : null;
                if (sil != null)
                    GerenciadorEfeitos.FantasmaSprite(sil, arte.transform.position, Quaternion.identity, arte.transform.lossyScale, direcao < 0,
                                                      new Color(0.35f, 0.5f, 1f, 0.45f), 0.25f, 11);
            }
            if (!DentroDaArena(transform.position.x + direcao * 0.9f, 0f)) break;
            yield return null;
        }
        investindo = false;
        GerenciadorAudio.Tocar(Som.Pouso, 0.8f, 0f);
        CameraSeguir.Tremer(0.3f, 0.2f);
        GerenciadorEfeitos.Particulas(CentroCorpo + new Vector2(direcao * 0.5f, 0f), CorGelo, 14, 6f, 0.13f, 8f, 0.5f);
        Pose("parado", true);
        yield return Esperar(0.75f);    // cansado: hora de bater nele!
    }

    // =================================================================
    //  ATAQUE 4 (FASE 2): ESTILHAÇO — vira gelo, se despedaça e aparece atrás de você
    // =================================================================
    IEnumerator Estilhaco()
    {
        OlharParaJogador();
        Pose("estilhacar", true);
        GerenciadorAudio.Tocar(Som.Congelar, 0.8f, 0.05f);
        yield return Esperar(0.32f);
        // se despedaça (some: não dá para acertar)
        GerenciadorAudio.Tocar(Som.Estilhacar, 1f, 0.05f);
        EfeitoSprite.Criar("espectro_fx", "estilhacos", CentroCorpo, Quaternion.identity, false, 30, 0f, 0.15f);
        GerenciadorEfeitos.Particulas(CentroCorpo, CorGelo, 22, 8f, 0.14f, 6f, 0.6f);
        CameraSeguir.Tremer(0.25f, 0.2f);
        float t = 0f;
        while (arte != null && !arte.Terminou && t < 0.8f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        sumido = true;
        Mostrar(false);
        col.enabled = false;
        yield return Esperar(0.35f);

        // aparece ATRÁS dela
        Jogador j = Jogador.Instancia;
        float x = transform.position.x;
        if (j != null)
        {
            float atras = -j.Direcao;
            x = j.Centro.x + atras * 1.7f;
            if (!DentroDaArena(x, 0.9f)) x = j.Centro.x - atras * 1.7f;
            x = Mathf.Clamp(x, arena != null ? arena.arenaMinimo.x + 0.9f : x, arena != null ? arena.arenaMaximo.x - 0.9f : x);
        }
        EfeitoSprite.Criar("espectro_fx", "colunaGelo", new Vector3(x, ChaoY, 0f), Quaternion.identity, false, 25, 0.05f, 0.25f);
        GerenciadorAudio.Tocar(Som.Surgir, 0.8f, 0.05f);
        yield return Esperar(0.22f);
        transform.position = new Vector3(x, transform.position.y, transform.position.z);
        OlharParaJogador();
        sumido = false;
        col.enabled = true;
        Mostrar(true);
        Pose("reaparecer", true);
        GerenciadorEfeitos.Particulas(CentroCorpo, CorGelo, 14, 5f, 0.12f, 4f, 0.45f);
        yield return Esperar(0.25f);
        yield return StartCoroutine(Garrada(0.32f, true, 0.55f));
    }

    // =================================================================
    //  ATAQUE 5 (FASE 2): CRISTAIS FLUTUANTES (amarelos: o parry devolve)
    // =================================================================
    IEnumerator CristaisFlutuantes()
    {
        yield return StartCoroutine(Afastar(4f, 0.6f));
        OlharParaJogador();
        Pose("cristais", true);
        Avisar(false, 0.6f / vel);
        cristaisNaMao.Clear();
        int n = 5;
        for (int k = 0; k < n; k++)
        {
            ProjetilGelo c = ProjetilGelo.Criar(this, ProjetilGelo.Tipo.Cristal, true, Orbita(k, n, 0f), 360f * k / n);
            cristaisNaMao.Add(c);
            Registrar(c.gameObject);
        }
        float giro = 0f, t = 0f;
        while (t < 0.85f / vel)
        {
            t += Time.deltaTime;
            giro += Time.deltaTime * 140f;
            Girar(n, giro);
            yield return null;
        }
        for (int k = 0; k < n; k++)
        {
            ProjetilGelo c = cristaisNaMao[k];
            OlharParaJogador();
            if (c != null) c.Lancar(AlvoNoJogador(), 13f * vel);
            float espera = 0.34f / vel;
            while (espera > 0f)
            {
                espera -= Time.deltaTime;
                giro += Time.deltaTime * 140f;
                Girar(n, giro);
                yield return null;
            }
        }
        cristaisNaMao.Clear();
        Pose("pos", true);
        yield return Esperar(0.5f);
    }

    Vector2 Orbita(int k, int n, float giro)
    {
        float a = (360f * k / n + giro) * Mathf.Deg2Rad;
        Vector2 c = CentroCorpo + new Vector2(0f, fase3 ? 0.45f : 0.25f);
        return c + new Vector2(Mathf.Cos(a) * (fase3 ? 2.1f : 1.35f), Mathf.Sin(a) * (fase3 ? 1.55f : 1.0f));
    }

    void Girar(int n, float giro)
    {
        for (int k = 0; k < cristaisNaMao.Count; k++)
        {
            ProjetilGelo c = cristaisNaMao[k];
            if (c == null) continue;
            Vector2 p = Orbita(k, n, giro);
            c.Segurar(p, AnguloParaJogador(p));
        }
    }

    // =================================================================
    //  ATAQUE 6 (FASE 2): TEMPESTADE CONGELANTE (vermelha, com buracos para escapar)
    // =================================================================
    IEnumerator TempestadeCongelante()
    {
        float meio = arena != null ? (arena.arenaMinimo.x + arena.arenaMaximo.x) * 0.5f : transform.position.x;
        // flutua até o meio da arena e sobe um pouco (fica por cima das estacas)
        float t = 0f;
        while (Mathf.Abs(transform.position.x - meio) > 0.1f && t < 1.2f)
        {
            t += Time.deltaTime;
            Mover(Mathf.Clamp(meio - transform.position.x, -1f, 1f) * velocidade * 2.5f * vel * Time.deltaTime);
            yield return null;
        }
        alturaExtraAlvo = 1.6f;
        if (arena != null) arena.CameraAberta(true);
        OlharParaJogador();
        Pose("tempestade", true);
        Avisar(true, 0.8f / vel);
        GerenciadorAudio.Tocar(Som.VozSombria, 0.6f, 0f);
        GerenciadorAudio.Tocar(Som.Vento, 0.8f, 0f);
        CameraSeguir.Tremer(0.2f, 0.8f);
        yield return Esperar(0.8f);
        float esquerda = arena != null ? arena.arenaMinimo.x + 0.7f : transform.position.x - 12f;
        float direita = arena != null ? arena.arenaMaximo.x - 0.7f : transform.position.x + 12f;
        for (int onda = 0; onda < 3; onda++)
        {
            // dois buracos (lugares sem estaca) em cada onda, em lugares diferentes
            float b1 = Random.Range(esquerda + 1.5f, Mathf.Lerp(esquerda, direita, 0.45f));
            float b2 = Random.Range(Mathf.Lerp(esquerda, direita, 0.55f), direita - 1.5f);
            Jogador j = Jogador.Instancia;
            if (onda == 0 && j != null)
            {
                // a primeira onda deixa um buraco perto dela (dá tempo de entender)
                if (j.Centro.x < meio) b1 = Mathf.Clamp(j.Centro.x + Random.Range(-2f, 2f), esquerda + 1.2f, meio - 1f);
                else b2 = Mathf.Clamp(j.Centro.x + Random.Range(-2f, 2f), meio + 1f, direita - 1.2f);
            }
            for (float x = esquerda; x <= direita + 0.01f; x += 1.45f)
            {
                if (Mathf.Abs(x - b1) < 1.35f || Mathf.Abs(x - b2) < 1.35f) continue;
                EstacaDeGelo e = EstacaDeGelo.Criar(new Vector2(x, ChaoY), 0.9f / vel, 0.4f, danoVermelho);
                Registrar(e.gameObject);
            }
            GerenciadorAudio.Tocar(Som.Congelar, 0.6f, 0.1f);
            yield return Esperar(1.5f);
        }
        alturaExtraAlvo = 0f;
        if (arena != null) arena.CameraAberta(false);
        Pose("pos", true);
        yield return Esperar(0.9f);   // cansado
    }

    // =================================================================
    //  PEDAÇOS DOS ATAQUES
    // =================================================================
    void Avisar(bool vermelho, float duracao)
    {
        corAviso = vermelho ? Vermelho : Amarelo;
        avisoVermelho = vermelho;
        timerAviso = duracao;
        GerenciadorAudio.Tocar(vermelho ? Som.AvisoVermelho : Som.Aviso, vermelho ? 0.9f : 0.8f, 0f);
        HUD.Texto(CentroCorpo + Vector2.up * (fase3 ? 2.0f : 1.25f), vermelho ? "!!" : "!", corAviso, vermelho ? 1.6f : 1.35f, Mathf.Max(0.5f, duracao + 0.15f));
        GerenciadorEfeitos.Particulas(CentroCorpo, corAviso, vermelho ? 12 : 6, 4f, 0.13f, -2f, 0.4f);
    }

    IEnumerator Aproximar(float distancia, float tempoMaximo)
    {
        float t = tempoMaximo / vel;
        while (t > 0f)
        {
            Jogador j = Jogador.Instancia;
            if (j == null) break;
            float dx = j.Centro.x - transform.position.x;
            OlharPara(dx);
            if (Mathf.Abs(dx) <= distancia) break;
            Mover(direcao * velocidade * 2.3f * vel * Time.deltaTime);
            t -= Time.deltaTime;
            yield return null;
        }
    }

    IEnumerator Afastar(float distancia, float tempoMaximo)
    {
        float t = tempoMaximo / vel;
        while (t > 0f)
        {
            Jogador j = Jogador.Instancia;
            if (j == null) break;
            float dx = j.Centro.x - transform.position.x;
            OlharPara(dx);
            if (Mathf.Abs(dx) >= distancia) break;
            float antes = transform.position.x;
            Mover(-Mathf.Sign(dx) * velocidade * 1.8f * vel * Time.deltaTime);
            if (Mathf.Abs(transform.position.x - antes) < 0.0001f) break;   // encostou na parede
            t -= Time.deltaTime;
            yield return null;
        }
    }

    IEnumerator Esperar(float segundos)   // na fase 2 fica mais curto
    {
        float t = segundos / vel;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            yield return null;
        }
    }

    void Mover(float dx)
    {
        float x = transform.position.x + dx;
        float margem = fase3 ? 1.6f : 0.8f;     // a verdadeira forma é bem mais larga
        if (arena != null) x = Mathf.Clamp(x, arena.arenaMinimo.x + margem, arena.arenaMaximo.x - margem);
        transform.position = new Vector3(x, transform.position.y, transform.position.z);
    }

    bool DentroDaArena(float x, float margem)
    {
        if (arena == null) return true;
        return x > arena.arenaMinimo.x + margem && x < arena.arenaMaximo.x - margem;
    }

    Vector2 AlvoNoJogador()
    {
        Jogador j = Jogador.Instancia;
        return j != null ? j.Centro : CentroCorpo + new Vector2(direcao * 5f, 0f);
    }

    float AnguloParaJogador(Vector2 de)
    {
        Vector2 d = AlvoNoJogador() - de;
        return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
    }

    void OlharPara(float dx)
    {
        if (Mathf.Abs(dx) > 0.05f) direcao = dx > 0f ? 1 : -1;
    }

    void OlharParaJogador()
    {
        Jogador j = Jogador.Instancia;
        if (j != null) OlharPara(j.Centro.x - transform.position.x);
    }

    // =================================================================
    //  DANO NO JOGADOR
    // =================================================================
    void ChecarGolpe(Jogador j)
    {
        Vector2 c = new Vector2(transform.position.x + golpeOffset.x * direcao, ChaoY + AlturaFlutuar + alturaExtra + golpeOffset.y);
        if (!Util2D.Sobrepoe(new Bounds(c, new Vector3(golpeTamanho.x, golpeTamanho.y, 0.1f)), j.Limites)) return;
        golpeConsumido = true;
        if (golpeVermelho) j.ReceberDano(Info(danoVermelho, false, 11f));
        else j.ReceberDano(Info(danoAmarelo, true, 8f));   // se ela aparar, chama SerAparado()
    }

    void ChecarInvestida(Jogador j)
    {
        Bounds area = Limites;
        area.Expand(new Vector3(0.3f, 0.1f, 0f));
        if (Util2D.Sobrepoe(area, j.Limites, -0.05f)) j.ReceberDano(Info(danoVermelho, false, 11f));
    }

    void ChecarContato(Jogador j)
    {
        if (danoContato <= 0 || j.Invencivel) return;
        if (Util2D.Sobrepoe(Limites, j.Limites, -0.15f)) j.ReceberDano(Info(danoContato, false, 9f));
    }

    InfoDano Info(int dano, bool amarelo, float empurrao)
    {
        InfoDano info = new InfoDano();
        info.dano = dano;
        info.origem = CentroCorpo;
        info.empurrao = empurrao;
        info.podeAparar = amarelo;
        info.vermelho = !amarelo && dano >= danoVermelho;
        info.atacante = amarelo ? this : null;
        return info;
    }

    // ELA APAROU UMA GARRADA AMARELA
    public void SerAparado(Vector2 posicaoDeQuemAparou)
    {
        if (estado != Estado.Lutando) return;
        golpeAtivo = false;
        golpeConsumido = true;
        if (atordoaSeAparado)
        {
            Atordoar();
            return;
        }
        Mover(-direcao * 0.6f);
        GerenciadorEfeitos.Particulas(CentroCorpo + new Vector2(direcao * 0.6f, 0.2f), Color.white, 8, 6f, 0.12f, 3f, 0.3f);
    }

    void Atordoar()
    {
        PararTudo();
        estado = Estado.Atordoado;
        StartCoroutine(RotinaAtordoado());
    }

    IEnumerator RotinaAtordoado()
    {
        Pose("atordoado", true);
        HUD.Texto(CentroCorpo + Vector2.up * 1.2f, "ATORDOADO!", CorAtordoado, 1.2f, 1.1f);
        GerenciadorAudio.Tocar(Som.Aviso, 0.6f, 0f);
        float empurra = 0.25f, t = tempoAtordoado / vel;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            if (empurra > 0f)
            {
                empurra -= Time.deltaTime;
                Mover(-direcao * 4f * Time.deltaTime);
            }
            if (Random.value < Time.deltaTime * 6f)
                GerenciadorEfeitos.Particulas(CentroCorpo + Vector2.up * 0.9f, CorAtordoado, 1, 1.5f, 0.12f, -1f, 0.5f);
            yield return null;
        }
        Pose(null);
        estado = Estado.Lutando;
        StartCoroutine(Cerebro());
    }

    // =================================================================
    //  ELA ACERTOU O ESPECTRO
    // =================================================================
    public void ReceberDano(InfoDano info)
    {
        if (estado == Estado.Inativo || estado == Estado.Morto || estado == Estado.FalsaMorte || estado == Estado.Revelacao || sumido) return;
        Vector2 c = CentroCorpo;
        if (estado == Estado.Transicao)
        {
            GerenciadorAudio.Tocar(Som.Defesa, 0.8f, 0.05f);
            GerenciadorEfeitos.Particulas(c, CorGelo, 6, 5f, 0.12f, 3f, 0.3f);
            HUD.Texto(c + Vector2.up * 1.1f, "IMUNE", new Color(0.7f, 0.9f, 1f), 0.8f, 0.6f);
            return;
        }
        bool atordoado = estado == Estado.Atordoado;
        int dano = Mathf.Max(1, info.dano) * (atordoado ? 2 : 1);
        vida = Mathf.Max(0, vida - dano);
        timerFlash = 0.1f;
        GerenciadorAudio.Tocar(Som.Acerto, 0.9f, 0.08f);
        GerenciadorEfeitos.Particulas(c, CorGelo, 9, 6f, 0.12f, 6f, 0.35f);
        HUD.Texto(c + new Vector2(Random.Range(-0.4f, 0.4f), 1.05f), atordoado ? dano + "!" : dano.ToString(),
                  atordoado ? new Color(0.55f, 0.8f, 1f) : Color.white, atordoado ? 1.2f : 0.9f, 0.7f);
        if ((estado == Estado.Lutando || estado == Estado.Intro) && poseFixa == null) timerDano = 0.25f;

        if (vida <= 0) Derrotar();
        else if (fase3) ConferirFase3();
        else if (!fase2 && vida <= Mathf.CeilToInt(vidaMaxima * vidaParaFase2)) EntrarFase2();
        else if (fase2) ConferirCristais(true);
    }

    // =================================================================
    //  OS CRISTAIS DAS COSTAS (fase 2): quebram com 40%, 30% e 20% da vida
    // =================================================================
    void ConferirCristais(bool comEfeito)
    {
        int estagio = 0;
        for (int i = 0; i < quebraDosCristais.Length; i++)
            if (FracaoVida <= quebraDosCristais[i]) estagio = i + 1;
        estagio = Mathf.Clamp(estagio, 0, Conjuntos.Length - 1);
        if (estagio <= estagioCristais) return;
        estagioCristais = estagio;
        if (arte != null) arte.TrocarPersonagem(Conjuntos[estagio]);
        if (!comEfeito || estagio == 0) return;
        Vector2 costas = CentroCorpo + new Vector2(-0.15f * direcao, 0.75f);
        EfeitoSprite.Criar("espectro_fx", "estilhacos", costas, Quaternion.identity, false, 30, 0f, 0.15f);
        GerenciadorEfeitos.Particulas(costas, CorGelo, 18, 7f, 0.13f, 10f, 0.6f, Vector2.up, 200f);
        GerenciadorEfeitos.Particulas(costas, Color.white, 8, 5f, 0.09f, 8f, 0.4f);
        GerenciadorAudio.Tocar(Som.Estilhacar, 0.9f, 0.05f);
        GerenciadorEfeitos.Hitstop(0.08f);
        CameraSeguir.Tremer(0.3f, 0.25f);
        HUD.Texto(costas + Vector2.up * 0.9f, "os cristais racharam!", new Color(0.7f, 0.95f, 1f), 0.85f, 1.1f);
    }

    // =================================================================
    //  FASE 2: DESPERTAR GLACIAL
    // =================================================================
    void EntrarFase2()
    {
        PararTudo();
        LimparPerigos();
        fase2 = true;
        vel = aceleracaoFase2;
        estado = Estado.Transicao;
        StartCoroutine(RotinaFase2());
    }

    IEnumerator RotinaFase2()
    {
        alturaExtraAlvo = 0f;
        // vai um pouco para o meio (para caber a erupção de cristais)
        float meio = arena != null ? Mathf.Clamp(transform.position.x, arena.arenaMinimo.x + 4f, arena.arenaMaximo.x - 4f) : transform.position.x;
        float t = 0f;
        while (Mathf.Abs(transform.position.x - meio) > 0.05f && t < 0.6f)
        {
            t += Time.deltaTime;
            Mover(Mathf.Clamp(meio - transform.position.x, -1f, 1f) * 6f * Time.deltaTime);
            yield return null;
        }
        OlharParaJogador();
        if (arte != null) arte.TrocarPersonagem("espectro2");
        estagioCristais = 0;
        Pose("transformar", true);
        GerenciadorAudio.Tocar(Som.VozSombria, 0.8f, 0f);
        GerenciadorAudio.Tocar(Som.Congelar, 1f, 0f);
        if (arena != null) arena.ChefeEntrouNaFase2();
        yield return new WaitForSeconds(0.35f);
        // o chão congela, os cristais surgem... e ele se transforma
        EfeitoSprite e = EfeitoSprite.Criar("espectro_fx", "erupcaoSubir", new Vector3(transform.position.x, ChaoY, 0f), Quaternion.identity, false, 27, 0.6f, 0.01f);
        GerenciadorAudio.Tocar(Som.Estaca, 1f, 0f);
        GerenciadorAudio.Tocar(Som.Rugido, 0.9f, 0f);
        CameraSeguir.Tremer(0.6f, 0.9f);
        HUD.Flash(new Color(0.75f, 0.9f, 1f, 0.75f), 0.35f);
        GerenciadorEfeitos.Particulas(CentroCorpo, CorGelo, 30, 9f, 0.16f, 6f, 0.9f);
        yield return new WaitForSeconds(0.9f);
        if (e != null) Destroy(e.gameObject);
        EfeitoSprite.Criar("espectro_fx", "erupcaoQuebrar", new Vector3(transform.position.x, ChaoY, 0f), Quaternion.identity, false, 27, 0.05f, 0.2f);
        GerenciadorAudio.Tocar(Som.Estilhacar, 0.9f, 0f);
        yield return new WaitForSeconds(0.6f);
        baralho.Clear();
        baralho.Add(4);    // mostra logo os golpes novos
        baralho.Add(5);
        baralho.Add(6);
        estado = Estado.Lutando;
        Pose(null);
        StartCoroutine(Cerebro());
    }

    // =================================================================
    //  DERROTA: o último cristal quebra... e ele se despedaça
    // =================================================================
    void Derrotar()
    {
        PararTudo();
        LimparPerigos();
        if (!fase3)
        {
            // a fase 2 acabou... e parece que ele morreu (a ArenaEspectro faz a cena da transformação)
            estado = Estado.FalsaMorte;
            StartCoroutine(RotinaFalsaMorte());
            return;
        }
        estado = Estado.Morto;
        StartCoroutine(RotinaDerrota3());
    }

    // A FALSA MORTE (o fim da fase 2): o último cristal quebra e ele se despedaça, igualzinho a uma derrota.
    // A capa caída fica no chão... e a ArenaEspectro começa a cena da transformação.
    IEnumerator RotinaFalsaMorte()
    {
        alturaExtraAlvo = 0f;
        col.enabled = false;
        if (arte != null)
        {
            arte.TrocarPersonagem("espectro2d");
            arte.Tocar("morrer", true);
        }
        GerenciadorEfeitos.Hitstop(0.3f);
        HUD.Flash(new Color(0.8f, 0.95f, 1f, 0.85f), 0.3f);
        CameraSeguir.Tremer(0.6f, 0.6f);
        GerenciadorAudio.Tocar(Som.VozSombria, 1f, 0f);
        if (arena != null) arena.ChefeCaindo();
        Vector2 c = CentroCorpo;
        yield return new WaitForSeconds(0.4f);
        GerenciadorAudio.Tocar(Som.Congelar, 1f, 0f);
        yield return new WaitForSeconds(0.25f);
        // se despedaça
        GerenciadorAudio.Tocar(Som.Estilhacar, 1f, 0f);
        GerenciadorAudio.Tocar(Som.GeloQuebra, 1f, 0f);
        EfeitoSprite.Criar("espectro_fx", "estilhacos", c, Quaternion.identity, false, 30, 0f, 0.2f);
        GerenciadorEfeitos.Particulas(c, CorGelo, 40, 10f, 0.18f, 9f, 1f);
        GerenciadorEfeitos.Particulas(c, Color.white, 20, 7f, 0.12f, 6f, 0.8f);
        GerenciadorEfeitos.Hitstop(0.15f);
        HUD.Flash(new Color(1f, 1f, 1f, 0.9f), 0.35f);
        CameraSeguir.Tremer(0.7f, 0.5f);
        // (sem pontos e sem "vitória": a heroína só ACHA que acabou)
        if (arena != null) arena.ChefeCaiuNaFase2(new Vector2(transform.position.x, ChaoY));
    }

    // =================================================================
    //  AJUDANTES
    // =================================================================
    void PararTudo()
    {
        StopAllCoroutines();
        if (arena != null && alturaExtraAlvo > 0f) arena.CameraAberta(false);
        alturaExtraAlvo = 0f;
        golpeAtivo = false;
        investindo = false;
        timerAviso = 0f;
        sumido = false;
        if (col != null) col.enabled = true;
        Mostrar(true);
        if (fase3 && pivoChao != null) MostrarFase3(true);
        if (lancaNaMao != null)
        {
            lancaNaMao.Quebrar();
            lancaNaMao = null;
        }
        for (int i = 0; i < cristaisNaMao.Count; i++)
            if (cristaisNaMao[i] != null) cristaisNaMao[i].Quebrar();
        cristaisNaMao.Clear();
    }

    void Registrar(GameObject perigo)
    {
        perigos.RemoveAll(p => p == null);
        perigos.Add(perigo);
    }

    public void LimparPerigos()
    {
        for (int i = 0; i < perigos.Count; i++)
            if (perigos[i] != null) Destroy(perigos[i]);
        perigos.Clear();
    }

    // Pose fixa (o ataque escolhe) | null = parado/andando sozinho
    void Pose(string nome, bool reiniciar = false)
    {
        poseFixa = nome;
        if (arte != null && nome != null) arte.TocarOu(nome, "parado", reiniciar);
    }

    float xAntes;

    void AtualizarArte(float dt)
    {
        float vx = dt > 0f ? (transform.position.x - xAntes) / dt : 0f;
        xAntes = transform.position.x;
        if (reserva != null)
        {
            Color rc = new Color(0.16f, 0.2f, 0.42f);
            if (timerAviso > 0f) rc = Color.Lerp(rc, corAviso, 0.6f);
            if (timerFlash > 0f) rc = Color.white;
            reserva.color = rc;
        }
        if (arte == null) return;
        arte.Virado = direcao < 0;
        if (estado != Estado.Morto && estado != Estado.FalsaMorte && estado != Estado.Revelacao)
        {
            string nome;
            if (estado == Estado.Atordoado) nome = "atordoado";
            else if (poseFixa != null) nome = poseFixa;
            else if (timerDano > 0f) nome = "dano";
            else nome = Mathf.Abs(vx) > 0.4f ? (fase3 && Mathf.Abs(vx) > 5f ? "correr" : "andar") : "parado";
            if (poseFixa == null || estado == Estado.Atordoado) arte.TocarOu(nome, "parado");
        }

        float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 32f);
        Color c = Color.white, contorno = Color.clear, flash = Color.clear;
        if (estado == Estado.Atordoado)
        {
            c = Color.Lerp(new Color(0.65f, 0.75f, 1f), Color.white, 0.4f + 0.3f * Mathf.Sin(Time.time * 20f));
            contorno = new Color(CorAtordoado.r, CorAtordoado.g, CorAtordoado.b, 0.6f);
        }
        if (estado == Estado.Transicao) flash = new Color(0.85f, 0.95f, 1f, 0.2f + 0.2f * Mathf.Sin(Time.time * 30f));
        if (timerAviso > 0f || investindo)
        {
            Color av = investindo ? Vermelho : corAviso;
            contorno = new Color(av.r, av.g, av.b, 0.55f + 0.45f * pulso);
        }
        if (timerFlash > 0f) flash = new Color(1f, 1f, 1f, 0.85f);
        if (estado == Estado.Morto || estado == Estado.FalsaMorte) c.a = 1f - apagar;
        if (estado == Estado.Revelacao) c = corRevelacao;
        arte.Cor = c;
        arte.Contorno(contorno);
        arte.Flash(flash);
    }
}
