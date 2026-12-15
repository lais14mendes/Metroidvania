using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  O CHEFE: FULGOR, o Cavaleiro do Trovão (espada de trovão)
//
//  Brilhou AMARELO  = dá PARRY (K)
//  Brilhou VERMELHO = NÃO dá parry: só a invencibilidade do DASH (L) salva
//
//  FASE 1 (vida cheia até a metade) - 4 ataques:
//   0. Corte Duplo ........ 2 espadadas AMARELAS. Aparar a 2ª deixa ele ATORDOADO
//   1. Espada do Trovão ... joga a espada (AMARELA: dá parry), se TELEPORTA
//                            até ela e explode em raios (VERMELHO: dash!)
//   2. Investida Rubra .... atravessa a arena correndo (VERMELHA: dash através dele)
//   3. Orbes do Trovão .... bolas de energia AMARELAS: o parry devolve nele
//  FASE 2 (da metade para baixo): os mesmos 4, mais rápidos, e mais 2:
//   4. Prisão de Trovão ... duas paredes de raio fecham a arena (VERMELHAS)
//   5. Fúria Relâmpago .... 2 espadadas AMARELAS e uma onda de trovão VERMELHA
// =====================================================================
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class Chefe : MonoBehaviour, IDanificavel, IAparavel, IChefeHUD
{
    public static Chefe Instancia { get; private set; }

    public static readonly Color Amarelo = new Color(1f, 0.85f, 0.2f);
    public static readonly Color Vermelho = new Color(1f, 0.18f, 0.15f);
    static readonly Color CorAtordoado = new Color(0.45f, 0.65f, 1f);
    static readonly Color CorTrovao = new Color(0.65f, 0.95f, 1f);

    [Header("Quem é")]
    public string nome = "FULGOR";
    public string titulo = "o Cavaleiro do Trovão";

    [Header("Vida")]
    public int vidaMaxima = 40;
    [Tooltip("Com quanto de vida (fração) ele entra na fase 2. 0.5 = metade")]
    [Range(0.1f, 0.9f)] public float vidaParaFase2 = 0.5f;

    [Header("Dano")]
    [Tooltip("Golpes AMARELOS (dá parry)")]
    public int danoAmarelo = 1;
    [Tooltip("Golpes VERMELHOS (só o dash salva)")]
    public int danoVermelho = 2;
    public int danoContato = 1;
    public int pontosAoDerrotar = 1000;

    [Header("Ritmo")]
    public float velocidadeAndar = 3.5f;
    [Tooltip("Na fase 2 tudo fica esta quantidade de vezes mais rápido")]
    public float aceleracaoFase2 = 1.35f;
    public float tempoAtordoado = 1.6f;
    public float gravidade = 4.5f;

    [Header("Arena (o construtor da fase preenche)")]
    public ArenaChefe arena;

    [Header("Partes visuais (o construtor da fase preenche)")]
    public Transform visual;       // vira para os lados
    public Transform pivo;         // nos pés: amassa e estica
    public SpriteRenderer corpo;
    public SpriteRenderer aura;    // brilho atrás do corpo nos avisos
    public SpriteRenderer olho;
    public Transform maoEspada;    // pivô da espada (gira nos golpes)
    public SpriteRenderer lamina;
    public SpriteRenderer brilhoLamina;
    public Color corBase = new Color(0.34f, 0.32f, 0.48f);

    enum Estado { Inativo, Intro, Lutando, Atordoado, Transicao, Morto }
    Estado estado = Estado.Inativo;

    Rigidbody2D rb;
    BoxCollider2D col;
    int mascaraChao;
    int vida;
    bool fase2;
    float vel = 1f;          // 1 na fase 1, "aceleracaoFase2" na fase 2
    int direcao = -1;
    bool noChao;
    Vector3 posInicial;

    // espadada em andamento (o dano é conferido no FixedUpdate)
    bool golpeAtivo, golpeConsumido, golpeAmarelo, atordoaSeAparado;
    int golpeDano;
    static readonly Vector2 GolpeCentro = new Vector2(1.3f, 0.1f);
    static readonly Vector2 GolpeTamanho = new Vector2(2.6f, 2.2f);

    bool investindo;
    Color corAviso = Amarelo;
    float timerAviso, timerFlash, timerCorte;
    float anguloEspada, anguloEspadaAlvo, giroEspada = 900f;
    bool espadaNaMao = true;
    Color corLamina = Color.white;
    SpriteRenderer corte;

    // Pixel art (se as imagens existirem; senão ficam as peças retangulares)
    AnimadorSprite arte, arteCorte;
    float timerPouso;

    readonly List<int> baralho = new List<int>();
    AuraRaios raiosTras, raiosFrente;
    float forcaRaios;
    bool avisoEhVermelho;
    int ultimoAtaque = -1;
    readonly List<GameObject> perigos = new List<GameObject>();
    EspadaArremessada espadaVoando;

    // posições da espada (graus; 0 = apontando para a frente)
    const float Repouso = -40f, Erguida = 115f, Golpe = -75f, Acima = 90f, Recuada = 160f, Estocada = 0f, Cravada = -90f, Apontando = 8f;

    // ------------------------- informações públicas -------------------------
    public int Vida { get { return vida; } }
    public float FracaoVida { get { return vidaMaxima > 0 ? Mathf.Clamp01(vida / (float)vidaMaxima) : 0f; } }
    public bool Fase2 { get { return fase2; } }
    public bool Derrotado { get { return estado == Estado.Morto; } }
    // barra de vida (HUD)
    public string NomeHUD { get { return nome; } }
    public string TituloHUD { get { return titulo; } }
    public float MarcaFase2 { get { return vidaParaFase2; } }
    public string RotuloFase2 { get { return "FÚRIA"; } }
    public Color CorBarra { get { return new Color(0.86f, 0.24f, 0.2f); } }
    public Color CorBarraFase2 { get { return new Color(1f, 0.16f, 0.12f); } }
    public Color CorNome { get { return new Color(1f, 0.82f, 0.45f); } }
    // Onde o corpo caído está (os pés do desenho)
    public Vector2 PosicaoDoCorpo { get { return arte != null ? (Vector2)arte.transform.position : (Vector2)transform.position; } }
    bool corpoCaido;
    float apagarCorpo;
    public Vector2 Centro { get { return (Vector2)transform.position + (col != null ? col.offset : Vector2.zero); } }

    void Awake()
    {
        Instancia = this;
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<BoxCollider2D>();
        rb.freezeRotation = true;
        rb.gravityScale = gravidade;
        mascaraChao = Util2D.MascaraDaCamada("Chao", 1);
        posInicial = transform.position;
        vida = vidaMaxima;
        if (lamina != null) corLamina = lamina.color;
        anguloEspada = anguloEspadaAlvo = Repouso;
        corte = Util2D.CriarRetangulo("Corte", transform, new Vector2(2.8f, 0.55f), new Color(1f, 1f, 1f, 0f), 22, Vector3.zero);

        // FULGOR desenhado (pixel art) no lugar das peças retangulares
        if (pivo != null)
        {
            Material mat = corpo != null ? corpo.sharedMaterial : GerenciadorEfeitos.MaterialPadrao;
            int ordem = corpo != null ? corpo.sortingOrder : 10;
            arte = AnimadorSprite.Criar(pivo, "fulgor", ordem, mat);
            if (arte != null)
            {
                arte.virarSozinho = false;   // quem vira para os lados é o "Visual" (escala -1)
                if (visual != null)
                {
                    SpriteRenderer[] pecas = visual.GetComponentsInChildren<SpriteRenderer>(true);
                    for (int i = 0; i < pecas.Length; i++)
                        if (!pecas[i].transform.IsChildOf(arte.transform)) pecas[i].enabled = false;
                }
                arteCorte = AnimadorSprite.Criar(transform, "efeitos", 22, mat);
                if (arteCorte != null) arteCorte.Mostrar(false);
                // AURA DE RAIOS da investida (no lugar do retângulo listrado). Ela cobre a MESMA área que
                // machuca (1.9 x 3.8, ver ChecarInvestida). Uma camada atrás do corpo (com brilho e raios
                // por dentro) e outra na frente (só alguns raios cruzando por cima).
                Vector2 corpoAura = new Vector2(1.9f, 3.8f);
                Vector3 meioCorpo = new Vector3(0f, corpoAura.y * 0.5f, 0f);
                raiosTras = AuraRaios.Criar(arte.transform, meioCorpo, AuraRaios.Modo.Aura, corpoAura, 0.9f, Vermelho, ordem - 2, mat);
                raiosTras.arcos = 7;
                raiosFrente = AuraRaios.Criar(arte.transform, meioCorpo, AuraRaios.Modo.Aura, corpoAura, 0.9f, Vermelho, ordem + 5, mat);
                raiosFrente.comBrilho = false;
                raiosFrente.arcos = 2;
                raiosFrente.rabichos = 1;
                raiosFrente.raiosDentro = 1;
                raiosTras.intensidade = raiosFrente.intensidade = 0f;
            }
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (timerAviso > 0f) timerAviso -= dt;
        if (timerFlash > 0f) timerFlash -= dt;
        if (timerCorte > 0f) timerCorte -= dt;
        AtualizarVisual(dt);
    }

    void FixedUpdate()
    {
        if (estado == Estado.Inativo || estado == Estado.Morto || !rb.simulated) return; // (no teleporte ele some)
        noChao = ChecarChao();
        Jogador j = Jogador.Instancia;
        if (j == null || !j.Vivo) return;
        if (golpeAtivo && !golpeConsumido) ChecarGolpe(j);
        if (investindo) ChecarInvestida(j);
        else if (estado == Estado.Lutando) ChecarContato(j);
    }

    // =================================================================
    //  CONTROLE DA LUTA (chamado pela ArenaChefe)
    // =================================================================

    // Cena de entrada: pula lá do alto e cai em pé no chão da arena
    public IEnumerator Intro(Vector2 pontoPouso)
    {
        estado = Estado.Intro;
        direcao = pontoPouso.x < transform.position.x ? -1 : 1;
        anguloEspadaAlvo = Acima;
        if (pivo != null) pivo.localScale = new Vector3(1.15f, 0.85f, 1f);
        GerenciadorEfeitos.Particulas(Centro, CorTrovao, 12, 4f, 0.14f, 0f, 0.4f);
        yield return new WaitForSeconds(0.55f);
        Coroutine salto = StartCoroutine(SaltarPara(pontoPouso, 2f));
        yield return new WaitForSeconds(0.12f);
        if (arena != null) arena.TronoDesaba();
        yield return salto;
        // pousa com um trovão
        ExplosaoTrovao.RaioVisual(new Vector2(transform.position.x, ChaoY()), AlturaArena());
        GerenciadorAudio.Tocar(Som.Trovao, 1f, 0f);
        CameraSeguir.Tremer(0.55f, 0.45f);
        HUD.Flash(new Color(1f, 1f, 1f, 0.55f), 0.2f);
        if (pivo != null) pivo.localScale = new Vector3(1.35f, 0.7f, 1f);
        GerenciadorEfeitos.Particulas(new Vector2(transform.position.x, ChaoY() + 0.1f), CorTrovao, 24, 8f, 0.16f, 6f, 0.5f, Vector2.up, 160f);
        yield return new WaitForSeconds(0.35f);
        OlharParaJogador();
        anguloEspadaAlvo = Apontando;
    }

    public void ComecarLuta()
    {
        if (estado == Estado.Morto) return;
        StopAllCoroutines();
        estado = Estado.Lutando;
        anguloEspadaAlvo = Repouso;
        baralho.Clear();
        baralho.Add(0); // começa pelo Corte Duplo (ensina o parry)
        StartCoroutine(Cerebro());
    }

    // O jogador morreu: tudo volta como era antes da luta
    public void Resetar()
    {
        PararTudo();
        LimparPerigos();
        estado = Estado.Inativo;
        vida = vidaMaxima;
        fase2 = false;
        vel = 1f;
        if (arte != null) arte.TrocarPersonagem("fulgor");
        timerPouso = 0f;
        if (arteCorte != null) arteCorte.Mostrar(false);
        baralho.Clear();
        ultimoAtaque = -1;
        rb.simulated = true;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = gravidade;
        rb.DefinirVelocidade(Vector2.zero);
        rb.position = posInicial;
        transform.position = posInicial;
        col.enabled = true;
        MostrarCorpo(true);
        MostrarEspada(true);
        direcao = -1;
        anguloEspada = anguloEspadaAlvo = Repouso;
        timerFlash = timerAviso = timerCorte = 0f;
        if (visual != null) visual.localPosition = Vector3.zero;
    }

    // =================================================================
    //  CÉREBRO: escolhe e executa os ataques
    // =================================================================
    IEnumerator Cerebro()
    {
        yield return StartCoroutine(Rodear(0.4f));
        while (true)
        {
            int a = ProximoAtaque();
            ultimoAtaque = a;
            switch (a)
            {
                case 0: yield return StartCoroutine(CorteDuplo()); break;
                case 1: yield return StartCoroutine(EspadaDoTrovao()); break;
                case 2: yield return StartCoroutine(InvestidaRubra()); break;
                case 3: yield return StartCoroutine(OrbesDoTrovao()); break;
                case 4: yield return StartCoroutine(PrisaoDeTrovao()); break;
                default: yield return StartCoroutine(FuriaRelampago()); break;
            }
            anguloEspadaAlvo = Repouso;
            yield return StartCoroutine(Rodear(fase2 ? Random.Range(0.25f, 0.5f) : Random.Range(0.55f, 0.95f)));
        }
    }

    // "Baralho" de ataques: todos aparecem antes de repetir
    int ProximoAtaque()
    {
        if (baralho.Count == 0)
        {
            int total = fase2 ? 6 : 4;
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
        // jogador lá no alto (agarrado na parede)? prefere um ataque que alcança
        int escolha = 0;
        Jogador j = Jogador.Instancia;
        if (j != null && j.Limites.min.y > ChaoY() + 2.5f)
        {
            for (int i = 0; i < baralho.Count; i++)
                if (baralho[i] != 0 && baralho[i] != 5) { escolha = i; break; }
        }
        int a = baralho[escolha];
        baralho.RemoveAt(escolha);
        return a;
    }

    // Entre um ataque e outro: chega perto ou se afasta um pouco
    IEnumerator Rodear(float duracao)
    {
        float t = duracao;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            Jogador j = Jogador.Instancia;
            if (j != null)
            {
                float dx = j.Centro.x - Centro.x;
                OlharPara(dx);
                float dist = Mathf.Abs(dx);
                float alvo = 0f;
                if (dist > 4.5f) alvo = Mathf.Sign(dx) * velocidadeAndar * vel;
                else if (dist < 2f) alvo = -Mathf.Sign(dx) * velocidadeAndar * 0.6f * vel;
                rb.DefinirVelocidadeX(Mathf.MoveTowards(rb.Velocidade().x, alvo, 40f * Time.deltaTime));
            }
            yield return null;
        }
        rb.DefinirVelocidadeX(0f);
    }

    // =================================================================
    //  ATAQUE 0: CORTE DUPLO (amarelo)
    // =================================================================
    IEnumerator CorteDuplo()
    {
        yield return StartCoroutine(Aproximar(2.3f, 1.2f));
        yield return StartCoroutine(Espadada(true, 0.45f, 6f, false, 0.22f));
        yield return StartCoroutine(Aproximar(2.6f, 0.35f));
        yield return StartCoroutine(Espadada(true, 0.34f, 8f, true, 0.6f));
    }

    // =================================================================
    //  ATAQUE 1: ESPADA DO TROVÃO (amarelo, depois vermelho)
    //  Joga a espada em você (PARRY rebate), se teleporta até ela e explode
    // =================================================================
    IEnumerator EspadaDoTrovao()
    {
        OlharParaJogador();
        rb.DefinirVelocidadeX(0f);
        anguloEspadaAlvo = Acima;
        Avisar(false, 0.6f / vel);
        yield return StartCoroutine(Esperar(0.6f));

        Jogador j = Jogador.Instancia;
        OlharParaJogador();
        Vector2 mao = arte != null ? PontaDaArte() - new Vector2(0f, 1f) : (maoEspada != null ? (Vector2)maoEspada.position : Centro);
        Vector2 alvo = j != null ? j.Centro : Centro + new Vector2(direcao * 5f, 0f);
        espadaVoando = EspadaArremessada.Lancar(mao, alvo, 15f * vel, danoAmarelo, arena);
        MostrarEspada(false);
        GerenciadorAudio.Tocar(Som.Espada, 1f, 0.05f);
        if (pivo != null) pivo.localScale = new Vector3(1.15f, 0.88f, 1f);

        float limite = 3f;
        while (espadaVoando != null && !espadaVoando.Cravada && limite > 0f)
        {
            limite -= Time.deltaTime;
            yield return null;
        }
        yield return StartCoroutine(Esperar(0.22f));

        // TELEPORTA até a espada
        Vector2 destino = espadaVoando != null ? espadaVoando.PontoNoChao : new Vector2(transform.position.x, ChaoY());
        yield return StartCoroutine(Teleportar(destino));
        if (espadaVoando != null)
        {
            espadaVoando.Recolher();
            espadaVoando = null;
        }
        MostrarEspada(true);
        OlharParaJogador();

        // EXPLOSÃO DE TROVÃO (vermelha)
        anguloEspadaAlvo = Acima;
        Avisar(true, 0.55f / vel);
        ExplosaoTrovao e = ExplosaoTrovao.Criar(new Vector2(transform.position.x, ChaoY()), new Vector2(8.6f, 4.6f), 0.55f / vel, 0.2f, danoVermelho, true);
        Registrar(e.gameObject);
        yield return StartCoroutine(Esperar(0.55f));
        anguloEspadaAlvo = Cravada;
        if (pivo != null) pivo.localScale = new Vector3(1.25f, 0.8f, 1f);
        yield return StartCoroutine(Esperar(0.85f)); // cansado: hora de bater nele!
    }

    // =================================================================
    //  ATAQUE 2: INVESTIDA RUBRA (vermelho)
    //  Corre de uma ponta à outra. Alta demais para pular: dash através dele!
    // =================================================================
    IEnumerator InvestidaRubra()
    {
        OlharParaJogador();
        rb.DefinirVelocidadeX(0f);
        anguloEspadaAlvo = Recuada;
        if (pivo != null) pivo.localScale = new Vector3(1.2f, 0.82f, 1f);
        Avisar(true, 0.65f / vel);
        yield return StartCoroutine(Esperar(0.65f));

        investindo = true;
        anguloEspadaAlvo = Estocada;
        GerenciadorAudio.Tocar(Som.Dash, 1f, 0.05f);
        float limite = 2.2f, rastro = 0f;
        while (limite > 0f)
        {
            limite -= Time.deltaTime;
            rb.DefinirVelocidadeX(direcao * 20f * vel);
            rastro -= Time.deltaTime;
            if (rastro <= 0f)
            {
                rastro = 0.03f;
                Sprite sil = arte != null && arte.Visivel ? arte.SilhuetaAtual : null;
                if (sil != null)
                    GerenciadorEfeitos.FantasmaSprite(sil, arte.transform.position, Quaternion.identity, arte.transform.lossyScale, false,
                                                      new Color(1f, 0.25f, 0.2f, 0.45f), 0.22f, 9);
                else
                    GerenciadorEfeitos.Fantasma(new Vector2(Centro.x, ChaoY() + 1.9f), new Vector2(1.9f, 3.8f), new Color(1f, 0.25f, 0.2f, 0.3f), 0.22f);
            }
            if (BateuNaParede()) break;
            yield return null;
        }
        investindo = false;
        rb.DefinirVelocidadeX(0f);
        CameraSeguir.Tremer(0.4f, 0.25f);
        GerenciadorAudio.Tocar(Som.Pouso, 1f, 0f);
        GerenciadorEfeitos.Particulas(Centro + new Vector2(direcao * 0.6f, 0f), new Color(1f, 0.6f, 0.4f), 16, 7f, 0.16f, 8f, 0.5f);
        if (pivo != null) pivo.localScale = new Vector3(0.8f, 1.15f, 1f);
        anguloEspadaAlvo = Repouso;
        yield return StartCoroutine(Esperar(0.9f)); // tonto depois de bater na parede
    }

    // =================================================================
    //  ATAQUE 3: ORBES DO TROVÃO (amarelo)
    //  Bolas de energia: o parry devolve nele (2 de dano cada!)
    // =================================================================
    IEnumerator OrbesDoTrovao()
    {
        OlharParaJogador();
        rb.DefinirVelocidadeX(0f);
        Jogador j = Jogador.Instancia;
        if (j != null && Mathf.Abs(j.Centro.x - Centro.x) < 3f) yield return StartCoroutine(SaltoParaTras());

        anguloEspadaAlvo = Acima;
        Avisar(false, 0.45f / vel);
        yield return StartCoroutine(Esperar(0.45f));
        int quantos = fase2 ? 5 : 3;
        for (int i = 0; i < quantos; i++)
        {
            j = Jogador.Instancia;
            OlharParaJogador();
            Vector2 origem = PontaDaEspada();
            Vector2 alvo = j != null ? j.Centro : origem + new Vector2(direcao, 0f);
            Vector2 dir = (alvo - origem).normalized;
            Projetil p = Projetil.Disparar(origem, dir * 8.5f * vel, this, true, danoAmarelo, 0.3f, 0.55f, Amarelo);
            if (arte != null) p.UsarArte(Projetil.Arte.Orbe);
            else Util2D.CriarRetangulo("Miolo", p.transform, new Vector2(0.24f, 0.24f), Color.white, 31, Vector3.zero);
            Registrar(p.gameObject);
            if (pivo != null) pivo.localScale = new Vector3(1.1f, 0.92f, 1f);
            yield return StartCoroutine(Esperar(0.5f));
        }
        anguloEspadaAlvo = Repouso;
        yield return StartCoroutine(Esperar(0.6f));
    }

    // =================================================================
    //  ATAQUE 4 (FASE 2): PRISÃO DE TROVÃO (vermelho)
    //  Flutua no alto e fecha a arena com duas paredes de raio
    // =================================================================
    IEnumerator PrisaoDeTrovao()
    {
        Vector2 meio = new Vector2(MeioDaArenaX(), ChaoY() + 7.5f);
        yield return StartCoroutine(VoarPara(meio, 0.55f / vel));
        anguloEspadaAlvo = Acima;
        Avisar(true, 0.6f / vel);
        float esquerda = (arena != null ? arena.arenaMinimo.x : transform.position.x - 13f) + 0.45f;
        float direita = (arena != null ? arena.arenaMaximo.x : transform.position.x + 13f) - 0.45f;
        float centro = (esquerda + direita) * 0.5f;
        float velParede = 5.5f * vel;
        float aviso = 0.6f / vel;
        float topo = ChaoY() + AlturaArena();
        Registrar(ParedeTrovao.Criar(esquerda, centro - 0.35f, ChaoY(), topo, velParede, aviso, danoVermelho).gameObject);
        Registrar(ParedeTrovao.Criar(direita, centro + 0.35f, ChaoY(), topo, velParede, aviso, danoVermelho).gameObject);
        float t = aviso + (centro - esquerda) / velParede + 0.25f;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            rb.MovePosition(meio + Vector2.up * Mathf.Sin(Time.time * 4f) * 0.15f);
            yield return null;
        }
        // desce com tudo
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = gravidade;
        rb.DefinirVelocidade(new Vector2(0f, -18f));
        float limite = 1.5f;
        yield return new WaitForSeconds(0.05f);
        while (!noChao && limite > 0f)
        {
            limite -= Time.deltaTime;
            yield return null;
        }
        Pousar(0.35f);
        anguloEspadaAlvo = Repouso;
        yield return StartCoroutine(Esperar(0.8f));
    }

    // =================================================================
    //  ATAQUE 5 (FASE 2): FÚRIA RELÂMPAGO (amarelo, amarelo, VERMELHO)
    // =================================================================
    IEnumerator FuriaRelampago()
    {
        yield return StartCoroutine(Aproximar(2.4f, 1f));
        yield return StartCoroutine(Espadada(true, 0.32f, 7f, false, 0.12f));
        yield return StartCoroutine(Aproximar(2.6f, 0.25f));
        yield return StartCoroutine(Espadada(true, 0.26f, 8f, false, 0.12f));

        // crava a espada no chão: uma ONDA DE TROVÃO corre pelo chão
        OlharParaJogador();
        anguloEspadaAlvo = Acima;
        Avisar(true, 0.5f / vel);
        yield return StartCoroutine(Esperar(0.5f));
        anguloEspadaAlvo = Cravada;
        if (pivo != null) pivo.localScale = new Vector3(1.25f, 0.8f, 1f);
        CameraSeguir.Tremer(0.35f, 0.25f);
        GerenciadorAudio.Tocar(Som.Trovao, 0.9f, 0.05f);
        float x0 = Centro.x + direcao * 0.9f;
        float xFim = direcao > 0 ? (arena != null ? arena.arenaMaximo.x - 0.3f : x0 + 20f)
                                 : (arena != null ? arena.arenaMinimo.x + 0.3f : x0 - 20f);
        Registrar(ParedeTrovao.Criar(x0, xFim, ChaoY(), ChaoY() + 4.4f, 15f * vel, 0f, danoVermelho).gameObject);
        yield return StartCoroutine(Esperar(1f)); // depois da fúria ele cansa
    }

    // =================================================================
    //  PEDAÇOS DOS ATAQUES
    // =================================================================

    // Aviso antes do golpe: AMARELO = dá parry | VERMELHO = só o dash
    void Avisar(bool vermelho, float duracao)
    {
        corAviso = vermelho ? Vermelho : Amarelo;
        avisoEhVermelho = vermelho;
        timerAviso = duracao;
        GerenciadorAudio.Tocar(vermelho ? Som.AvisoVermelho : Som.Aviso, vermelho ? 0.9f : 0.8f, 0f);
        HUD.Texto(Centro + Vector2.up * 1.5f, vermelho ? "!!" : "!", corAviso, vermelho ? 1.6f : 1.35f, Mathf.Max(0.5f, duracao + 0.15f));
        GerenciadorEfeitos.Particulas(Centro, corAviso, vermelho ? 12 : 6, 4f, 0.14f, -2f, 0.4f);
    }

    // Uma espadada: aviso -> avança golpeando -> recupera
    IEnumerator Espadada(bool amarelo, float preparo, float avanco, bool atordoa, float recuperacao)
    {
        OlharParaJogador();
        anguloEspadaAlvo = Erguida;
        giroEspada = 900f;
        Avisar(!amarelo, preparo / vel);
        float total = preparo / vel, t = total;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            if (t > total * 0.4f) OlharParaJogador(); // no fim do aviso ele já não vira mais
            Frear(40f);
            yield return null;
        }

        anguloEspada = Erguida;
        anguloEspadaAlvo = Golpe;
        giroEspada = 2400f;
        rb.DefinirVelocidadeX(direcao * avanco);
        golpeAtivo = true;
        golpeConsumido = false;
        golpeAmarelo = amarelo;
        atordoaSeAparado = atordoa;
        golpeDano = amarelo ? danoAmarelo : danoVermelho;
        MostrarCorte(amarelo ? new Color(1f, 0.95f, 0.6f) : new Color(1f, 0.55f, 0.5f));
        GerenciadorAudio.Tocar(Som.GolpeInimigo, 0.9f, 0.05f);
        t = 0.12f;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            yield return null;
        }
        golpeAtivo = false;
        giroEspada = 900f;
        t = recuperacao / vel;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            Frear(30f);
            yield return null;
        }
    }

    void MostrarCorte(Color cor)
    {
        if (arteCorte != null)
        {
            arteCorte.transform.localPosition = new Vector3(GolpeCentro.x * direcao, GolpeCentro.y, 0f);
            arteCorte.Virado = direcao < 0;
            arteCorte.Cor = cor;
            arteCorte.Tocar("corteFulgor", true);
            arteCorte.Mostrar(true);
            return;
        }
        if (corte == null) return;
        timerCorte = 0.14f;
        corte.transform.localPosition = new Vector3(GolpeCentro.x * direcao, GolpeCentro.y, 0f);
        corte.transform.localRotation = Quaternion.Euler(0f, 0f, -18f * direcao);
        corte.color = cor;
    }

    IEnumerator Aproximar(float distancia, float tempoMaximo)
    {
        float t = tempoMaximo / vel;
        while (t > 0f)
        {
            Jogador j = Jogador.Instancia;
            if (j == null) break;
            float dx = j.Centro.x - Centro.x;
            OlharPara(dx);
            if (Mathf.Abs(dx) <= distancia) break;
            rb.DefinirVelocidadeX(direcao * velocidadeAndar * 2.2f * vel);
            t -= Time.deltaTime;
            yield return null;
        }
        rb.DefinirVelocidadeX(0f);
    }

    IEnumerator SaltoParaTras()
    {
        rb.DefinirVelocidade(new Vector2(-direcao * 7f, 12f));
        GerenciadorAudio.Tocar(Som.Pulo, 0.8f, 0.05f);
        yield return new WaitForSeconds(0.15f);
        float limite = 1.2f;
        while (!noChao && limite > 0f)
        {
            limite -= Time.deltaTime;
            yield return null;
        }
        rb.DefinirVelocidadeX(0f);
    }

    IEnumerator Teleportar(Vector2 destinoNoChao)
    {
        Vector2 antes = Centro;
        ExplosaoTrovao.RaioVisual(new Vector2(antes.x, ChaoY()), AlturaArena());
        GerenciadorEfeitos.Particulas(antes, CorTrovao, 18, 7f, 0.16f, 0f, 0.4f);
        GerenciadorAudio.Tocar(Som.Teleporte, 0.9f, 0.05f);
        MostrarCorpo(false);
        rb.DefinirVelocidade(Vector2.zero);
        rb.simulated = false; // sumiu: não dá para acertar nem encostar nele
        yield return StartCoroutine(Esperar(0.14f));

        float x = destinoNoChao.x;
        if (arena != null) x = Mathf.Clamp(x, arena.arenaMinimo.x + 0.7f, arena.arenaMaximo.x - 0.7f);
        Vector2 pos = new Vector2(x, destinoNoChao.y + col.size.y * 0.5f - col.offset.y + 0.02f);
        rb.position = pos;
        transform.position = pos;
        rb.simulated = true;
        MostrarCorpo(true);
        ExplosaoTrovao.RaioVisual(new Vector2(x, ChaoY()), AlturaArena());
        GerenciadorEfeitos.Particulas(Centro, CorTrovao, 18, 7f, 0.16f, 0f, 0.4f);
        GerenciadorAudio.Tocar(Som.Trovao, 0.6f, 0.1f);
        CameraSeguir.Tremer(0.25f, 0.15f);
    }

    // Pulo calculado para cair exatamente no ponto
    IEnumerator SaltarPara(Vector2 alvoNoChao, float alturaExtra)
    {
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = gravidade;
        float g = Mathf.Abs(Physics2D.gravity.y) * gravidade;
        float pes = col.bounds.min.y;
        float topo = Mathf.Max(pes, alvoNoChao.y) + alturaExtra;
        float vy = Mathf.Sqrt(2f * g * Mathf.Max(0.1f, topo - pes));
        float tempoTotal = vy / g + Mathf.Sqrt(2f * Mathf.Max(0.1f, topo - alvoNoChao.y) / g);
        float vx = (alvoNoChao.x - transform.position.x) / tempoTotal;
        OlharPara(vx);
        rb.DefinirVelocidade(new Vector2(vx, vy));
        GerenciadorAudio.Tocar(Som.Pulo, 0.9f, 0.05f);
        yield return new WaitForSeconds(0.1f);
        float limite = tempoTotal + 1f;
        while (limite > 0f)
        {
            limite -= Time.deltaTime;
            if (noChao && rb.Velocidade().y <= 0.1f) break;
            rb.DefinirVelocidadeX(vx);
            yield return null;
        }
        Pousar(0.3f);
    }

    // Sobe flutuando até um ponto (sem gravidade)
    IEnumerator VoarPara(Vector2 alvo, float duracao)
    {
        rb.DefinirVelocidade(Vector2.zero);
        rb.bodyType = RigidbodyType2D.Kinematic;
        Vector2 inicio = transform.position;
        GerenciadorAudio.Tocar(Som.Pulo, 0.9f, 0.05f);
        float t = 0f;
        while (t < duracao)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / duracao);
            rb.MovePosition(Vector2.Lerp(inicio, alvo, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 1.2f);
            yield return null;
        }
    }

    void Pousar(float tremor)
    {
        rb.DefinirVelocidadeX(0f);
        timerPouso = 0.3f;
        if (pivo != null) pivo.localScale = new Vector3(1.3f, 0.75f, 1f);
        GerenciadorAudio.Tocar(Som.Pouso, 1f, 0f);
        CameraSeguir.Tremer(tremor, 0.2f);
        GerenciadorEfeitos.Particulas(new Vector2(transform.position.x, ChaoY() + 0.05f), new Color(0.8f, 0.8f, 0.9f), 14, 6f, 0.14f, 8f, 0.4f);
    }

    IEnumerator Esperar(float segundos) // já fica mais curto na fase 2
    {
        float t = segundos / vel;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            yield return null;
        }
    }

    // =================================================================
    //  DANO NO JOGADOR
    // =================================================================
    void ChecarGolpe(Jogador j)
    {
        Vector2 c = Centro + new Vector2(GolpeCentro.x * direcao, GolpeCentro.y);
        if (!Util2D.Sobrepoe(new Bounds(c, GolpeTamanho), j.Limites)) return;
        golpeConsumido = true;
        j.ReceberDano(Info(golpeDano, golpeAmarelo, 8f)); // se ele aparar, chama SerAparado()
    }

    void ChecarInvestida(Jogador j)
    {
        // corpo + raios em volta: alto demais para pular por cima
        Bounds area = new Bounds(new Vector3(Centro.x, ChaoY() + 1.9f, 0f), new Vector3(1.9f, 3.8f, 0f));
        if (Util2D.Sobrepoe(area, j.Limites, -0.05f)) j.ReceberDano(Info(danoVermelho, false, 11f));
    }

    void ChecarContato(Jogador j)
    {
        if (danoContato <= 0 || j.Invencivel) return;
        if (Util2D.Sobrepoe(col.bounds, j.Limites, -0.12f)) j.ReceberDano(Info(danoContato, false, 9f));
    }

    InfoDano Info(int dano, bool amarelo, float empurrao)
    {
        InfoDano info = new InfoDano();
        info.dano = dano;
        info.origem = Centro;
        info.empurrao = empurrao;
        info.podeAparar = amarelo;
        info.vermelho = !amarelo && dano >= danoVermelho;
        info.atacante = amarelo ? this : null;
        return info;
    }

    // =================================================================
    //  O JOGADOR APAROU UMA ESPADADA AMARELA
    // =================================================================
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
        // só desviou o golpe: ele recua, mas continua atacando
        rb.DefinirVelocidadeX(-direcao * 6f);
        if (pivo != null) pivo.localScale = new Vector3(0.88f, 1.1f, 1f);
        GerenciadorEfeitos.Particulas(Centro + new Vector2(direcao * 0.8f, 0.3f), Color.white, 8, 6f, 0.12f, 3f, 0.3f);
    }

    void Atordoar()
    {
        PararTudo();
        estado = Estado.Atordoado;
        StartCoroutine(RotinaAtordoado());
    }

    IEnumerator RotinaAtordoado()
    {
        rb.DefinirVelocidade(new Vector2(-direcao * 7f, 4f));
        HUD.Texto(Centro + Vector2.up * 1.5f, "ATORDOADO!", CorAtordoado, 1.2f, 1.1f);
        GerenciadorAudio.Tocar(Som.Aviso, 0.6f, 0f);
        float t = tempoAtordoado / vel;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            Frear(30f);
            if (Random.value < Time.deltaTime * 6f)
                GerenciadorEfeitos.Particulas(Centro + Vector2.up * 1.1f, CorAtordoado, 1, 1.5f, 0.12f, -1f, 0.5f);
            yield return null;
        }
        estado = Estado.Lutando;
        StartCoroutine(Cerebro());
    }

    // =================================================================
    //  O JOGADOR ACERTOU O CHEFE
    // =================================================================
    public void ReceberDano(InfoDano info)
    {
        if (estado == Estado.Inativo || estado == Estado.Intro || estado == Estado.Morto) return;
        Vector2 c = Centro;
        if (estado == Estado.Transicao)
        {
            GerenciadorAudio.Tocar(Som.Defesa, 0.8f, 0.05f);
            GerenciadorEfeitos.Particulas(c, CorTrovao, 6, 5f, 0.12f, 3f, 0.3f);
            HUD.Texto(c + Vector2.up * 1.3f, "IMUNE", new Color(0.7f, 0.9f, 1f), 0.8f, 0.6f);
            return;
        }
        bool atordoado = estado == Estado.Atordoado;
        int dano = Mathf.Max(1, info.dano) * (atordoado ? 2 : 1);
        vida = Mathf.Max(0, vida - dano);
        timerFlash = 0.1f;
        GerenciadorAudio.Tocar(Som.Acerto, 0.9f, 0.08f);
        GerenciadorEfeitos.Particulas(c, new Color(0.8f, 0.95f, 1f), 8, 6f, 0.13f, 6f, 0.3f);
        HUD.Texto(c + new Vector2(Random.Range(-0.4f, 0.4f), 1.2f), atordoado ? dano + "!" : dano.ToString(),
                  atordoado ? new Color(0.55f, 0.8f, 1f) : Color.white, atordoado ? 1.2f : 0.9f, 0.7f);
        if (pivo != null) pivo.localScale = new Vector3(1.12f, 0.9f, 1f);

        if (vida <= 0) Derrotar();
        else if (!fase2 && vida <= Mathf.CeilToInt(vidaMaxima * vidaParaFase2)) EntrarFase2();
    }

    // =================================================================
    //  FASE 2
    // =================================================================
    void EntrarFase2()
    {
        PararTudo();
        LimparPerigos();
        fase2 = true;
        vel = aceleracaoFase2;
        estado = Estado.Transicao;
        if (arte != null) arte.TrocarPersonagem("fulgor2");   // fase 2: detalhes vermelhos
        StartCoroutine(RotinaFase2());
    }

    IEnumerator RotinaFase2()
    {
        yield return StartCoroutine(SaltarPara(new Vector2(MeioDaArenaX(), ChaoY()), 3f));
        anguloEspadaAlvo = Acima;
        if (pivo != null) pivo.localScale = new Vector3(1.25f, 0.75f, 1f);
        GerenciadorAudio.Tocar(Som.Rugido, 1f, 0f);
        CameraSeguir.Tremer(0.5f, 0.6f);
        if (arena != null) arena.ChefeEntrouNaFase2();
        for (int i = 0; i < 5; i++)
        {
            ExplosaoTrovao.RaioVisual(new Vector2(transform.position.x + Random.Range(-7f, 7f), ChaoY()), AlturaArena());
            GerenciadorAudio.Tocar(Som.Trovao, 0.55f, 0.1f);
            yield return new WaitForSeconds(0.25f);
        }
        yield return new WaitForSeconds(0.8f);
        anguloEspadaAlvo = Repouso;
        baralho.Clear();
        baralho.Add(4); // mostra logo os golpes novos
        baralho.Add(5);
        estado = Estado.Lutando;
        StartCoroutine(Cerebro());
    }

    // =================================================================
    //  DERROTA
    // =================================================================
    void Derrotar()
    {
        PararTudo();
        LimparPerigos();
        estado = Estado.Morto;
        StartCoroutine(RotinaDerrota());
    }

    IEnumerator RotinaDerrota()
    {
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = gravidade;
        rb.DefinirVelocidade(new Vector2(0f, 3f));
        GerenciadorEfeitos.Hitstop(0.3f);
        HUD.Flash(new Color(1f, 1f, 1f, 0.8f), 0.25f);
        CameraSeguir.Tremer(0.6f, 0.6f);
        GerenciadorAudio.Tocar(Som.Rugido, 1f, 0f);
        if (arena != null) arena.ChefeCaindo();
        float t = 2.2f, proxima = 0f;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            proxima -= Time.deltaTime;
            if (visual != null) visual.localPosition = new Vector3(Random.Range(-0.08f, 0.08f), 0f, 0f);
            if (proxima <= 0f)
            {
                proxima = 0.22f;
                Vector2 p = Centro + Random.insideUnitCircle * 0.9f;
                GerenciadorEfeitos.Particulas(p, Random.value < 0.5f ? CorTrovao : Color.white, 12, 6f, 0.15f, 2f, 0.45f);
                GerenciadorAudio.Tocar(Som.MorteInimigo, 0.7f, 0.15f);
                CameraSeguir.Tremer(0.25f, 0.15f);
            }
            yield return null;
        }
        // explosão final
        Vector2 c = Centro;
        GerenciadorEfeitos.Particulas(c, CorTrovao, 40, 11f, 0.22f, 2f, 0.9f);
        GerenciadorEfeitos.Particulas(c, Color.white, 24, 8f, 0.18f, 0f, 0.7f);
        GerenciadorEfeitos.Particulas(c, corBase, 30, 9f, 0.2f, 8f, 0.9f);
        ExplosaoTrovao.RaioVisual(new Vector2(c.x, ChaoY()), AlturaArena());
        GerenciadorAudio.Tocar(Som.Trovao, 1f, 0f);
        GerenciadorEfeitos.Hitstop(0.2f);
        HUD.Flash(new Color(1f, 1f, 1f, 0.9f), 0.35f);
        CameraSeguir.Tremer(0.7f, 0.5f);
        if (visual != null) visual.localPosition = Vector3.zero;
        // o CORPO fica caído no chão, onde ele foi derrotado (a cena final fala com ele)
        if (arte == null) MostrarCorpo(false);
        corpoCaido = true;
        col.enabled = false;
        rb.simulated = false;
        DadosJogo.AdicionarPontos(pontosAoDerrotar);
        HUD.Texto(c + Vector2.up * 1.5f, "+" + pontosAoDerrotar, new Color(1f, 0.9f, 0.4f), 1.4f, 1.5f);
        if (arena != null) arena.ChefeDerrotado(c);
    }

    // =================================================================
    //  AJUDANTES
    // =================================================================
    void PararTudo()
    {
        StopAllCoroutines();
        golpeAtivo = false;
        investindo = false;
        timerAviso = 0f;
        rb.simulated = true;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = gravidade;
        if (espadaVoando != null)
        {
            espadaVoando.Recolher();
            espadaVoando = null;
        }
        MostrarEspada(true);
        MostrarCorpo(true);
        anguloEspadaAlvo = Repouso;
        giroEspada = 900f;
    }

    void Registrar(GameObject perigo)
    {
        perigos.RemoveAll(p => p == null);
        perigos.Add(perigo);
    }

    void LimparPerigos()
    {
        for (int i = 0; i < perigos.Count; i++)
            if (perigos[i] != null) Destroy(perigos[i]);
        perigos.Clear();
    }

    bool ChecarChao()
    {
        Bounds b = col.bounds;
        return Physics2D.OverlapBox(new Vector2(b.center.x, b.min.y - 0.04f), new Vector2(b.size.x * 0.85f, 0.08f), 0f, mascaraChao) != null;
    }

    bool BateuNaParede()
    {
        Bounds b = col.bounds;
        float x = direcao > 0 ? b.max.x + 0.08f : b.min.x - 0.08f;
        return Physics2D.OverlapBox(new Vector2(x, b.center.y), new Vector2(0.12f, b.size.y * 0.6f), 0f, mascaraChao) != null;
    }

    float ChaoY()
    {
        if (arena != null) return arena.arenaMinimo.y;
        return transform.position.y - col.size.y * 0.5f;
    }

    float AlturaArena()
    {
        return arena != null ? arena.arenaMaximo.y - arena.arenaMinimo.y : 12f;
    }

    float MeioDaArenaX()
    {
        return arena != null ? (arena.arenaMinimo.x + arena.arenaMaximo.x) * 0.5f : transform.position.x;
    }

    void OlharPara(float dx)
    {
        if (Mathf.Abs(dx) > 0.05f) direcao = dx > 0f ? 1 : -1;
    }

    void OlharParaJogador()
    {
        Jogador j = Jogador.Instancia;
        if (j != null) OlharPara(j.Centro.x - Centro.x);
    }

    void Frear(float forca)
    {
        rb.DefinirVelocidadeX(Mathf.MoveTowards(rb.Velocidade().x, 0f, forca * Time.deltaTime));
    }

    Vector2 PontaDaEspada()
    {
        if (arte != null) return PontaDaArte();
        if (maoEspada == null) return Centro + Vector2.up;
        return maoEspada.TransformPoint(new Vector3(2.1f, 0f, 0f));
    }

    void MostrarEspada(bool mostrar)
    {
        espadaNaMao = mostrar;
        if (arte != null) return;   // na pixel art, a pose "sem espada" cuida disso
        if (maoEspada == null) return;
        SpriteRenderer[] partes = maoEspada.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < partes.Length; i++) partes[i].enabled = mostrar;
    }

    void MostrarCorpo(bool mostrar)
    {
        if (arte != null)
        {
            arte.Mostrar(mostrar);
            if (aura != null) aura.enabled = mostrar;
            return;
        }
        if (visual != null)
        {
            SpriteRenderer[] partes = visual.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < partes.Length; i++) partes[i].enabled = mostrar;
            if (mostrar && !espadaNaMao) MostrarEspada(false);
        }
        if (aura != null) aura.enabled = mostrar;
    }

    void AtualizarVisual(float dt)
    {
        if (visual != null) visual.localScale = new Vector3(direcao, 1f, 1f);
        if (pivo != null) pivo.localScale = Vector3.Lerp(pivo.localScale, Vector3.one, 12f * dt);
        if (maoEspada != null)
        {
            anguloEspada = Mathf.MoveTowardsAngle(anguloEspada, anguloEspadaAlvo, giroEspada * dt);
            maoEspada.localRotation = Quaternion.Euler(0f, 0f, anguloEspada);
        }

        float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 32f);
        Color c = fase2 ? Color.Lerp(corBase, new Color(0.55f, 0.24f, 0.3f), 0.35f) : corBase;
        if (estado == Estado.Atordoado) c = Color.Lerp(c, CorAtordoado, 0.6f + 0.2f * Mathf.Sin(Time.time * 20f));
        if (estado == Estado.Transicao) c = Color.Lerp(c, Color.white, 0.3f + 0.3f * Mathf.Sin(Time.time * 30f));
        if (timerAviso > 0f) c = Color.Lerp(c, corAviso, 0.45f + 0.4f * pulso);
        if (timerFlash > 0f) c = Color.white;
        if (corpo != null) corpo.color = c;

        if (aura != null)
        {
            Color a = corAviso;
            if (investindo)
            {
                a = Vermelho;
                a.a = raiosTras != null ? 0f : 0.5f + 0.2f * pulso;   // com a aura de raios, o retângulo some
                aura.size = new Vector2(1.9f, 3.8f);
                aura.transform.position = new Vector3(Centro.x, ChaoY() + 1.9f, 0f);
            }
            else
            {
                a.a = timerAviso > 0f && arte == null ? 0.2f + 0.35f * pulso : 0f;   // com a pixel art, o aviso é o contorno
                aura.size = new Vector2(1.7f, 2.4f);
                aura.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            }
            aura.color = a;
        }

        // aura de raios: forte na investida e mais fraca nos avisos VERMELHOS (só o dash salva)
        if (raiosTras != null)
        {
            bool avisoVermelho = timerAviso > 0f && avisoEhVermelho && estado != Estado.Morto;
            float alvo = investindo ? 1f : (avisoVermelho ? 0.5f : 0f);
            forcaRaios = Mathf.MoveTowards(forcaRaios, alvo, dt * (alvo > forcaRaios ? 8f : 4f));
            raiosTras.intensidade = forcaRaios;
            raiosFrente.intensidade = forcaRaios;
        }

        if (lamina != null) lamina.color = timerAviso > 0f ? Color.Lerp(corLamina, corAviso, 0.5f + 0.5f * pulso) : corLamina;
        if (brilhoLamina != null)
        {
            Color b = timerAviso > 0f ? corAviso : CorTrovao;
            b.a = 0.25f + 0.2f * Mathf.Sin(Time.time * 17f);
            brilhoLamina.color = b;
        }
        if (olho != null) olho.color = fase2 ? new Color(1f, 0.35f, 0.3f) : new Color(0.75f, 0.97f, 1f);

        if (corte != null)
        {
            Color k = corte.color;
            k.a = timerCorte > 0f ? (timerCorte / 0.14f) * 0.8f : 0f;
            corte.color = k;
        }

        if (espadaNaMao && estado != Estado.Morto && estado != Estado.Inativo && Random.value < dt * (fase2 ? 10f : 5f))
            GerenciadorEfeitos.Particulas(PontaDaEspada(), CorTrovao, 1, 2f, 0.08f, 0f, 0.25f);

        if (arte != null) AtualizarArte(dt);
    }

    // ===================================================================
    //  PIXEL ART: escolhe o desenho pela posição da espada e pelo estado
    // ===================================================================
    // Onde fica a ponta da espada em cada desenho (unidades, a partir dos pés, olhando para a direita).
    // Serve para as faíscas e os orbes saírem do lugar certo.
    Vector2 PontaDaArte()
    {
        Vector2 o;
        switch (arte.Atual)
        {
            case "parado": case "andar": o = new Vector2(1.15f, 2.05f); break;
            case "pular": o = new Vector2(1.53f, 1.94f); break;
            case "cair": o = new Vector2(1.74f, 1.79f); break;
            case "erguer": o = new Vector2(-1.12f, 2.54f); break;
            case "acima": o = new Vector2(0.02f, 2.9f); break;
            case "furia": o = new Vector2(-0.33f, 2.87f); break;
            case "recuar": o = new Vector2(-1.79f, 1.09f); break;
            case "estocada": case "investida": o = new Vector2(2.07f, 0.9f); break;
            case "apontar": o = new Vector2(1.89f, 1.25f); break;
            case "golpe": o = new Vector2(1.29f, 0.05f); break;
            case "pouso": o = new Vector2(0.55f, 0.05f); break;
            case "cravar": o = new Vector2(0.2f, 0.05f); break;
            case "atordoado": o = new Vector2(0.09f, 0.05f); break;
            default: o = new Vector2(0.6f, 1.5f); break;
        }
        Vector3 pes = arte.transform.position;
        return new Vector2(pes.x + o.x * direcao, pes.y + o.y);
    }

    string PoseDaArte()
    {
        if (estado == Estado.Morto) return "morrer";
        if (estado == Estado.Atordoado) return "atordoado";
        if (!espadaNaMao) return "semEspada";
        bool voando = rb != null && rb.bodyType != RigidbodyType2D.Dynamic;
        if (!noChao && !voando && estado != Estado.Inativo) return rb.Velocidade().y > 0.5f ? "pular" : "cair";
        if (estado == Estado.Transicao) return "furia";
        if (investindo) return "investida";
        if (timerPouso > 0f) return "pouso";
        float alvo = anguloEspadaAlvo;
        if (alvo == Erguida) return "erguer";
        if (alvo == Golpe) return "golpe";
        if (alvo == Acima) return "acima";
        if (alvo == Recuada) return "recuar";
        if (alvo == Estocada) return "estocada";
        if (alvo == Cravada) return "cravar";
        if (alvo == Apontando) return "apontar";
        return rb != null && Mathf.Abs(rb.Velocidade().x) > 0.3f ? "andar" : "parado";
    }

    void AtualizarArte(float dt)
    {
        if (timerPouso > 0f) timerPouso -= dt;
        string pose = PoseDaArte();
        arte.TocarOu(pose, "parado");
        arte.velocidade = pose == "andar" ? Mathf.Clamp(Mathf.Abs(rb.Velocidade().x) / velocidadeAndar, 0.7f, 2.2f) : 1f;

        float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 32f);
        Color c = Color.white, contorno = Color.clear, flash = Color.clear, flashLamina = Color.clear;
        if (estado == Estado.Atordoado)
        {
            c = Color.Lerp(new Color(0.6f, 0.7f, 1f), Color.white, 0.4f + 0.3f * Mathf.Sin(Time.time * 20f));
            contorno = new Color(CorAtordoado.r, CorAtordoado.g, CorAtordoado.b, 0.6f);
        }
        if (estado == Estado.Transicao) flash = new Color(1f, 1f, 1f, 0.25f + 0.25f * Mathf.Sin(Time.time * 30f));
        // AVISO: o contorno e a LÂMINA acendem: amarelo = dá parry | vermelho = só o dash
        if (timerAviso > 0f || investindo)
        {
            Color av = investindo ? Vermelho : corAviso;
            contorno = new Color(av.r, av.g, av.b, 0.55f + 0.45f * pulso);
            flashLamina = new Color(av.r, av.g, av.b, 0.55f + 0.35f * pulso);
        }
        if (timerFlash > 0f) flash = new Color(1f, 1f, 1f, 0.85f);
        if (corpoCaido)
        {
            // o corpo vai perdendo a cor (sem vida)
            apagarCorpo = Mathf.MoveTowards(apagarCorpo, 1f, dt * 0.5f);
            c = Color.Lerp(Color.white, new Color(0.55f, 0.55f, 0.66f), apagarCorpo);
            contorno = Color.clear;
            flashLamina = Color.clear;
        }
        arte.Cor = c;
        arte.Contorno(contorno);
        arte.Flash(flash);
        arte.FlashLamina(flashLamina);
        if (arteCorte != null && arteCorte.Visivel && arteCorte.Terminou) arteCorte.Mostrar(false);
    }
}
