using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  JOGADOR
//  - Movimento com aceleração (andar e correr)
//  - Pulo com altura variável, "coyote time" e "buffer" (fica fluido)
//  - Combo de 3 golpes, ataque para cima e para baixo (pogo)
//  - PARRY: aperte logo antes do golpe inimigo acertar
//  - ESCALADA (Fase 2): agarrar na parede, subir, pulo de parede
//  - DASH (Fase 3): arrancada que deixa INVENCÍVEL por 1 segundo
//  - MAGIA (Capítulo 2): CORTE MÁGICO azul que voa para a frente e
//    quebra o gelo mágico. Gasta energia (3 cargas), que volta sozinha
//    devagar e mais rápido acertando inimigos com a espada
//  - VENTO: as zonas de vento empurram (Montanhas da Nevasca)
//  - Vida, invencibilidade depois do dano, empurrão (knockback)
//
//  Dica: com o jogo rodando (Play), selecione o "Jogador" na Hierarchy e
//  mude os números no Inspector para sentir a diferença na hora.
// =====================================================================
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class Jogador : MonoBehaviour, IDanificavel
{
    public static Jogador Instancia { get; private set; }

    [Header("Visual (o construtor da fase já preenche)")]
    public SpriteRenderer corpo;
    public Transform pivo;
    public Color corBase = new Color(0.55f, 0.85f, 1f);

    [Header("Movimento")]
    public float velocidadeAndar = 7f;
    public float velocidadeCorrer = 11f;
    public float aceleracaoChao = 90f;
    public float frenagemChao = 120f;
    public float aceleracaoAr = 65f;
    public float frenagemAr = 40f;

    [Header("Pulo")]
    [Tooltip("Altura máxima do pulo (em blocos)")]
    public float alturaPulo = 3.6f;
    [Tooltip("Tempo (s) para chegar no topo do pulo. Menor = pulo mais rápido")]
    public float tempoAteTopo = 0.38f;
    [Tooltip("A queda é mais rápida que a subida (deixa o pulo mais 'firme')")]
    public float multiplicadorQueda = 1.6f;
    [Tooltip("Soltar o botão cedo corta o pulo (0.5 = corta a velocidade pela metade)")]
    public float corteDoPulo = 0.5f;
    public float velocidadeMaximaQueda = 22f;
    [Tooltip("Ainda dá para pular um pouquinho depois de sair da beirada")]
    public float tempoCoyote = 0.1f;
    [Tooltip("Apertar o pulo um pouquinho antes de tocar o chão também vale")]
    public float tempoBufferPulo = 0.12f;

    [Header("Ataque")]
    public int dano = 1;
    public int danoGolpeFinal = 2;
    public float intervaloEntreGolpes = 0.22f;
    public float pausaAposCombo = 0.38f;
    public float janelaCombo = 0.55f;
    public float duracaoGolpe = 0.1f;
    public float empurraoNoInimigo = 5f;
    public float empurraoGolpeFinal = 11f;
    public float recuoAoAcertar = 3f;
    public float forcaPogo = 15f;
    public Vector2 areaGolpeLateral = new Vector2(1.7f, 1.25f);
    public Vector2 areaGolpeVertical = new Vector2(1.4f, 1.6f);

    [Header("Parry")]
    [Tooltip("Por quanto tempo o parry fica ativo depois de apertar K")]
    public float janelaParry = 0.2f;
    [Tooltip("Tempo até poder tentar o parry de novo (se você errar)")]
    public float recargaParry = 0.45f;
    [Tooltip("Ajuda: se você apertar até esse tempo DEPOIS do golpe acertar, ainda conta")]
    public float toleranciaParry = 0.07f;
    public int pontosPorParry = 25;

    [Header("Vida")]
    public int vidaMaxima = 5;
    [Tooltip("Com quantos corações a fase começa (0 = cheia). No Capítulo 2 ela acorda ainda machucada.")]
    public int vidaInicial = 0;
    public float tempoInvencivel = 1f;
    public float tempoSemControle = 0.22f;

    [Header("Aparência")]
    [Tooltip("Qual desenho usar (pasta em Resources/Sprites). heroina = com a katana | heroina_casa = em casa, sem a espada e descalça")]
    public string arteDoPersonagem = "heroina";
    [Tooltip("Sem a espada: não ataca nem faz parry (em casa, no Capítulo 2)")]
    public bool desarmada = false;

    [Header("Escalada (liberada com as Luvas de Escalada, na Fase 2)")]
    [Tooltip("Marque para testar a escalada sem precisar pegar as luvas")]
    public bool escaladaSempreLiberada = false;
    public float velocidadeEscalada = 3.5f;
    [Tooltip("Velocidade descendo devagar, agarrado na parede")]
    public float velocidadeDeslize = 2f;
    [Tooltip("Velocidade descendo segurando S")]
    public float velocidadeDeslizeRapido = 9f;
    [Tooltip("Pulo de parede: X = para longe da parede | Y = para cima")]
    public Vector2 forcaPuloParede = new Vector2(8.5f, 15.5f);
    [Tooltip("Tempo em que o pulo de parede 'manda' no movimento antes de você poder virar")]
    public float tempoImpulsoPuloParede = 0.14f;

    [Header("Dash (liberado com as Botas do Vento, na Fase 3)")]
    [Tooltip("Marque para testar o dash sem precisar pegar as botas")]
    public bool dashSempreLiberado = false;
    public float velocidadeDash = 20f;
    [Tooltip("Quanto tempo o dash empurra (0.2 s a 20 = 4 blocos)")]
    public float duracaoDash = 0.2f;
    [Tooltip("Tempo INVENCÍVEL a partir do começo do dash")]
    public float tempoInvencivelDash = 1f;
    [Tooltip("Tempo até poder dar outro dash. Deixe MAIOR que a invencibilidade, senão dá para emendar e ficar invencível para sempre")]
    public float recargaDash = 1.2f;

    [Header("Magia: CORTE MÁGICO (aprendida no treino com a Friren, no Capítulo 2)")]
    [Tooltip("Marque para testar a magia sem precisar aprender")]
    public bool magiaSempreLiberada = false;
    [Tooltip("Quantas cargas de energia mágica cabem (cada corte gasta 1)")]
    public int cargasMagia = 3;
    [Tooltip("Segundos para UMA carga voltar sozinha")]
    public float recargaMagia = 6f;
    [Tooltip("Quanto volta a cada inimigo acertado com a ESPADA (1 = uma carga inteira)")]
    public float cargaPorAcerto = 0.34f;
    public int danoMagia = 2;
    public float velocidadeMagia = 16f;
    [Tooltip("Até onde o corte voa (em blocos)")]
    public float alcanceMagia = 14f;
    [Tooltip("Tempo mínimo entre dois cortes")]
    public float intervaloMagia = 0.4f;

    // ------------------------- estado interno -------------------------
    Rigidbody2D rb;
    BoxCollider2D caixa;
    int mascaraChao, mascaraAlvos;
    float gravidadeNormal, velocidadePulo;

    int vida;
    bool vivo = true, travado;
    int direcao = 1;

    bool noChao, estavaNoChao;
    float timerCoyote, timerBufferPulo;
    bool subindoComPulo, cortarPulo;
    float ultimaVelocidadeY;
    float tempoNoChao;
    Vector3 pontoSeguro;

    enum DirecaoGolpe { Lateral, Cima, Baixo }
    DirecaoGolpe direcaoGolpe;
    float timerGolpeAtivo, timerProximoGolpe, timerCombo, timerBufferAtaque, timerRecuo;
    int indiceCombo;
    bool pogoFeito, golpeNoGelo;
    readonly HashSet<IDanificavel> atingidos = new HashSet<IDanificavel>();

    bool aparando;
    bool pesPresos;           // os pés presos no gelo (o Espectro Glacial): só dá para aparar
    float timerParry, timerRecargaParry, timerBufferParry;
    bool temDanoPendente;
    InfoDano danoPendente;
    float timerDanoPendente;

    float timerInvencivel, timerSemControle;
    float timerFlashDano, timerFlashParry, timerFlashCura;
    float timerPoeira;

    bool naParede;
    int ladoParede, ladoCoyoteParede, ladoBeirada;     // 1 = parede à direita | -1 = à esquerda
    float timerCoyoteParede, bloqueioAgarrar, timerBeirada;

    float energiaMagia, timerMagia, timerBufferMagia, timerArteMagia, timerFlashMagia;
    bool magiaNoArUsada;
    float ventoAtual;

    bool dashando, dashNoArDisponivel = true;
    int direcaoDash;
    float timerDash, timerRecargaDash, timerInvencivelDash, timerBufferDash, timerRastro, timerRastroInvencivel;

    SpriteRenderer olho, visualGolpe, visualEscudo;
    float alphaGolpe;

    // Pixel art (se as imagens estiverem no projeto; senão fica o retângulo colorido)
    AnimadorSprite arte, arteCorte;
    string animGolpe = "atacar1";
    bool reiniciarArte;
    float timerArteGolpe, timerArteDano, timerArteParry, timerArtePouso;

    static readonly Color CorPoeira = new Color(0.78f, 0.74f, 0.84f, 0.8f);

    // ------------------------- informações públicas -------------------------
    public bool Vivo { get { return vivo; } }
    public int Vida { get { return vida; } }
    public int Direcao { get { return direcao; } }
    public bool NoChao { get { return noChao; } }
    public bool NaParede { get { return naParede; } }
    public bool PodeEscalar { get { return escaladaSempreLiberada || DadosJogo.TemEscalada; } }
    public bool PodeDash { get { return dashSempreLiberado || DadosJogo.TemDash; } }
    public bool Dashando { get { return dashando; } }
    public bool Aparando { get { return aparando; } }
    public bool PesPresos { get { return pesPresos; } }
    // está no meio de um golpe de espada (ou do corte mágico)
    public bool Atacando { get { return timerGolpeAtivo > 0f || timerArteGolpe > 0f || timerArteMagia > 0f; } }
    public bool InvencivelPorDash { get { return timerInvencivelDash > 0f; } }
    public bool Invencivel { get { return timerInvencivel > 0f || timerInvencivelDash > 0f; } }
    // 0 = acabou de usar | 1 = dash pronto
    public float CargaDash { get { return recargaDash <= 0f ? 1f : 1f - Mathf.Clamp01(timerRecargaDash / recargaDash); } }
    public bool PodeMagia { get { return magiaSempreLiberada || DadosJogo.TemMagia; } }
    // 0 a cargasMagia (ex.: 2.5 = duas cargas cheias e a terceira pela metade)
    public float EnergiaMagia { get { return energiaMagia; } }
    // vento empurrando agora (blocos por segundo; negativo = para a esquerda)
    public float Vento { get { return ventoAtual; } }
    public Vector3 PontoSeguro { get { return pontoSeguro; } }

    public Vector2 Centro
    {
        get { return (Vector2)transform.position + (caixa != null ? caixa.offset : Vector2.zero); }
    }

    public Bounds Limites
    {
        get
        {
            Vector2 tamanho = caixa != null ? caixa.size + Vector2.one * (2f * caixa.edgeRadius) : new Vector2(0.8f, 1.2f);
            return new Bounds(Centro, tamanho);
        }
    }

    // ===================================================================
    void Awake()
    {
        Instancia = this;
        rb = GetComponent<Rigidbody2D>();
        caixa = GetComponent<BoxCollider2D>();
        rb.freezeRotation = true;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep; // parado em cima de uma pedra que quebra, tem que cair junto

        if (corpo == null) corpo = GetComponentInChildren<SpriteRenderer>();
        if (pivo == null && corpo != null && corpo.transform.parent != transform) pivo = corpo.transform.parent;

        mascaraChao = Util2D.MascaraDaCamada("Chao", 1);
        mascaraAlvos = LayerMask.GetMask("Inimigo", "Default");
        if (mascaraAlvos == 0) mascaraAlvos = ~0;

        CalcularFisicaDoPulo();
        vida = vidaInicial > 0 ? Mathf.Min(vidaInicial, vidaMaxima) : vidaMaxima;
        energiaMagia = cargasMagia;
        pontoSeguro = transform.position;
        CriarVisuais();
    }

    void OnValidate()
    {
        // Se você mudar a altura/tempo do pulo no Inspector durante o Play, recalcula.
        if (rb != null) CalcularFisicaDoPulo();
    }

    // Física do pulo: a gente escolhe ALTURA e TEMPO, e o código calcula gravidade e velocidade.
    void CalcularFisicaDoPulo()
    {
        float t = Mathf.Max(0.05f, tempoAteTopo);
        float gravidade = 2f * alturaPulo / (t * t);
        velocidadePulo = gravidade * t;
        float gMundo = Mathf.Abs(Physics2D.gravity.y);
        if (gMundo < 0.01f) gMundo = 9.81f;
        gravidadeNormal = gravidade / gMundo;
        rb.gravityScale = gravidadeNormal;
    }

    void CriarVisuais()
    {
        int ordem = corpo != null ? corpo.sortingOrder : 20;
        if (corpo != null)
            olho = Util2D.CriarRetangulo("Olho", corpo.transform, new Vector2(0.16f, 0.16f), new Color(0.08f, 0.1f, 0.16f), ordem + 1, Vector3.zero);
        visualGolpe = Util2D.CriarRetangulo("Golpe", transform, areaGolpeLateral, new Color(1f, 1f, 1f, 0.8f), ordem + 5, Vector3.zero);
        visualGolpe.enabled = false;
        visualEscudo = Util2D.CriarRetangulo("Escudo", transform, new Vector2(0.2f, 1.5f), new Color(0.5f, 1f, 1f, 0.75f), ordem + 6, Vector3.zero);
        visualEscudo.enabled = false;

        // A protagonista desenhada (pixel art) no lugar do retângulo
        if (corpo != null)
        {
            string chaveArte = string.IsNullOrEmpty(arteDoPersonagem) ? "heroina" : arteDoPersonagem;
            arte = AnimadorSprite.Criar(pivo != null ? pivo : transform, chaveArte, ordem, corpo.sharedMaterial);
            if (arte == null && chaveArte != "heroina") arte = AnimadorSprite.Criar(pivo != null ? pivo : transform, "heroina", ordem, corpo.sharedMaterial);
            if (arte != null)
            {
                if (pivo == null) arte.transform.localPosition = new Vector3(0f, -Limites.extents.y, 0f);
                corpo.enabled = false;
                if (olho != null) olho.enabled = false;
                Color c;
                if (CatalogoSprites.Cor(arte.Personagem, out c)) corBase = c;
                arteCorte = AnimadorSprite.Criar(transform, "efeitos", ordem + 5, corpo.sharedMaterial);
                if (arteCorte != null) arteCorte.Mostrar(false);
            }
        }
    }

    // ===================================================================
    //  UPDATE: lê os botões (roda a cada quadro)
    // ===================================================================
    void Update()
    {
        float dt = Time.deltaTime;
        AtualizarVisual(dt);
        if (!vivo || travado || GerenciadorJogo.Pausado) return;

        // "Buffer": guarda o botão apertado por um instante
        if (Controles.PuloPressionado) timerBufferPulo = tempoBufferPulo;
        if (Controles.AtaquePressionado && !desarmada) timerBufferAtaque = 0.15f;
        if (Controles.ApararPressionado && !desarmada) timerBufferParry = 0.12f;
        if (Controles.DashPressionado) timerBufferDash = 0.1f;
        if (Controles.MagiaPressionado && !desarmada) timerBufferMagia = 0.12f;
        if (pesPresos) timerBufferPulo = timerBufferAtaque = timerBufferDash = timerBufferMagia = 0f;

        // Soltou o pulo enquanto subia? Corta o pulo (pulo de altura variável)
        if (subindoComPulo && !Controles.PuloSegurado) cortarPulo = true;

        timerBufferPulo -= dt;
        timerBufferAtaque -= dt;
        timerBufferParry -= dt;
        timerProximoGolpe -= dt;
        timerCombo -= dt;
        timerRecargaParry -= dt;
        timerInvencivel -= dt;
        timerSemControle -= dt;
        timerRecuo -= dt;
        timerFlashDano -= dt;
        timerFlashParry -= dt;
        timerFlashCura -= dt;
        timerBufferDash -= dt;
        timerRecargaDash -= dt;
        timerInvencivelDash -= dt;
        timerBufferMagia -= dt;
        timerMagia -= dt;
        timerFlashMagia -= dt;

        // ---- Magia: a energia volta sozinha, devagar ----
        if (energiaMagia < cargasMagia && recargaMagia > 0f && PodeMagia)
            energiaMagia = Mathf.Min(cargasMagia, energiaMagia + dt / recargaMagia);

        // ---- Parry ----
        if (aparando)
        {
            timerParry -= dt;
            if (timerParry <= 0f) aparando = false;
        }
        if (timerBufferParry > 0f && timerRecargaParry <= 0f && timerGolpeAtivo <= 0f && timerSemControle <= 0f && !dashando)
            IniciarParry();

        // ---- Dano "pendente": dá uma ajudinha para parries um tiquinho atrasados ----
        if (temDanoPendente)
        {
            timerDanoPendente -= dt;
            if (timerDanoPendente <= 0f)
            {
                temDanoPendente = false;
                if (!Invencivel) AplicarDano(danoPendente);
            }
        }

        // ---- Ataque ----
        if (timerBufferAtaque > 0f && timerProximoGolpe <= 0f && !aparando && timerSemControle <= 0f && !dashando)
            IniciarGolpe();

        // ---- Magia (corte mágico) ----
        if (timerBufferMagia > 0f && PodeMagia && timerMagia <= 0f && !aparando && timerSemControle <= 0f && !dashando && timerGolpeAtivo <= 0f)
            TentarMagia();

        // ---- Para que lado está olhando (agarrado na parede: olha para longe dela) ----
        float h = Controles.Horizontal;
        if (pesPresos) return;
        if (dashando) direcao = direcaoDash;
        else if (naParede) direcao = -ladoParede;
        else if (Mathf.Abs(h) > 0.1f && timerGolpeAtivo <= 0f && timerSemControle <= 0f) direcao = h > 0f ? 1 : -1;
    }

    // ===================================================================
    //  FIXED UPDATE: física (roda em intervalos fixos)
    // ===================================================================
    void FixedUpdate()
    {
        if (!vivo) return;
        if (travado)
        {
            if (empurradoNaCena) FreiarEmpurrao();   // a explosão da cena jogou ela para trás
            return;
        }
        if (pesPresos)
        {
            // presa no gelo: não anda, não pula (só cai, se estiver no ar)
            Vector2 vp = rb.Velocidade();
            rb.DefinirVelocidade(new Vector2(0f, Mathf.Min(vp.y, 0f)));
            noChao = ChecarChao();
            return;
        }
        float dt = Time.fixedDeltaTime;
        Vector2 v = rb.Velocidade();

        // ---- Chão ----
        estavaNoChao = noChao;
        noChao = ChecarChao() && v.y <= 0.1f;
        if (noChao)
        {
            timerCoyote = tempoCoyote;
            subindoComPulo = false;
        }
        else
        {
            timerCoyote -= dt;
        }
        if (noChao && !estavaNoChao) AoPousar(-ultimaVelocidadeY);
        AtualizarPontoSeguro(dt);

        // ---- Dash: no chão, na parede, ou 1 vez no ar ----
        if (noChao || naParede)
        {
            dashNoArDisponivel = true;
            magiaNoArUsada = false;
        }
        ventoAtual = ZonaDeVento.ForcaEm(Centro);
        if (!dashando && timerBufferDash > 0f && PodeDash && timerRecargaDash <= 0f && timerSemControle <= 0f
            && (noChao || naParede || dashNoArDisponivel))
            IniciarDash(ref v);

        if (dashando)
        {
            MoverDash(ref v, dt);
        }
        else
        {
            // ---- Parede: agarrar, soltar, subir na beirada ----
            AtualizarParede(ref v, dt);
            if (naParede) MoverNaParede(ref v, dt);
            else MoverNormal(ref v, dt);
        }

        rb.DefinirVelocidade(v);
        ultimaVelocidadeY = v.y;

        // ---- Golpe ativo: procura inimigos dentro da área do golpe ----
        if (timerGolpeAtivo > 0f)
        {
            ChecarAcertos();
            timerGolpeAtivo -= dt;
        }

        // ---- Poeira ao correr ----
        if (noChao && Mathf.Abs(v.x) > velocidadeAndar + 0.5f)
        {
            timerPoeira -= dt;
            if (timerPoeira <= 0f)
            {
                timerPoeira = 0.07f;
                GerenciadorEfeitos.Particulas(Pes() + new Vector2(-direcao * 0.3f, 0f), CorPoeira, 1, 2f, 0.1f, 4f, 0.3f,
                                              new Vector2(-direcao, 0.6f), 40f);
            }
        }
    }

    // Andar/correr, pular e gravidade (quando NÃO está agarrado na parede)
    void MoverNormal(ref Vector2 v, float dt)
    {
        // ---- Andar / correr (com aceleração, para ficar fluido) ----
        if (timerBeirada > 0f)
        {
            // subindo na beirada: empurra para cima do bloco (a parede "come" o empurrão até os pés passarem do topo)
            timerBeirada -= dt;
            v.x = ladoBeirada * 5f;
        }
        else
        {
            float entrada = timerSemControle > 0f ? 0f : Controles.Horizontal;
            float alvo = entrada * (Controles.CorrerSegurado ? velocidadeCorrer : velocidadeAndar);
            if (aparando) alvo *= 0.5f;
            alvo += ventoAtual;       // o VENTO: contra ele você anda mais devagar; parada, ele te arrasta
            float acel;
            if (Mathf.Abs(alvo) > 0.01f) acel = noChao ? aceleracaoChao : aceleracaoAr;
            else acel = noChao ? frenagemChao : frenagemAr;
            if (timerSemControle > 0f) acel = 8f;        // levou dano: o empurrão "manda"
            else if (timerRecuo > 0f) acel = 20f;        // recuo do golpe / impulso do pulo de parede
            v.x = Mathf.MoveTowards(v.x, alvo, acel * dt);
        }

        // ---- Pulo (do chão, ou da parede logo depois de soltar dela) ----
        if (timerBufferPulo > 0f && timerSemControle <= 0f)
        {
            if (timerCoyote > 0f) Pular(ref v);
            else if (timerCoyoteParede > 0f && PodeEscalar) PuloDeParede(ladoCoyoteParede, ref v);
        }
        if (cortarPulo)
        {
            cortarPulo = false;
            if (subindoComPulo && v.y > 0f) v.y *= corteDoPulo;
            subindoComPulo = false;
        }

        // ---- Gravidade variável: flutua um pouco no topo, cai mais rápido ----
        float g = gravidadeNormal;
        if (!noChao && Controles.PuloSegurado && Mathf.Abs(v.y) < 1.2f) g *= 0.55f;
        else if (v.y < 0f) g *= multiplicadorQueda;
        rb.gravityScale = g;
        if (v.y < -velocidadeMaximaQueda) v.y = -velocidadeMaximaQueda;
    }

    void Pular(ref Vector2 v)
    {
        v.y = velocidadePulo;
        timerBufferPulo = 0f;
        timerCoyote = 0f;
        timerCoyoteParede = 0f;
        noChao = false;
        subindoComPulo = true;
        cortarPulo = false;
        if (pivo != null) pivo.localScale = new Vector3(0.78f, 1.25f, 1f);
        GerenciadorEfeitos.Particulas(Pes(), CorPoeira, 5, 3f, 0.12f, 6f, 0.3f, Vector2.up, 140f);
        GerenciadorAudio.Tocar(Som.Pulo, 0.7f, 0.05f);
        GerenciadorTutorial.RegistrarPulo();
    }

    // ===================================================================
    //  ESCALADA
    //  No ar, encostou numa parede segurando a direção dela = agarra.
    //  Agarrado: W sobe | S desce rápido | nada = desliza devagar
    //  ESPAÇO = pulo de parede | empurrar para o outro lado = solta
    //  Chegou no topo subindo = dá um impulso e sobe na beirada.
    // ===================================================================
    void AtualizarParede(ref Vector2 v, float dt)
    {
        if (bloqueioAgarrar > 0f) bloqueioAgarrar -= dt;
        if (timerCoyoteParede > 0f) timerCoyoteParede -= dt;

        if (!PodeEscalar || noChao || timerSemControle > 0f)
        {
            naParede = false;
            return;
        }

        float h = Controles.Horizontal;
        if (naParede)
        {
            bool alto = ParedeNoLado(ladoParede, 0.3f);
            bool baixo = ParedeNoLado(ladoParede, -0.3f);
            if (!alto && baixo && Controles.Vertical > 0.5f) SubirNaBeirada(ref v);
            else if (!alto && !baixo) SoltarParede();          // a parede acabou
            else if (h * ladoParede < -0.5f) SoltarParede();   // empurrou para o outro lado
        }
        else if (bloqueioAgarrar <= 0f)
        {
            int lado = h > 0.5f ? 1 : (h < -0.5f ? -1 : 0);
            // agarra quando está caindo (ou subindo devagar segurando W): assim o pulo não é cortado
            bool podeAgarrar = v.y <= 0.5f || (Controles.Vertical > 0.5f && v.y <= velocidadeEscalada);
            if (lado != 0 && podeAgarrar && ParedeNoLado(lado, 0.3f) && ParedeNoLado(lado, -0.3f)) Agarrar(lado, ref v);
        }
    }

    // Tem parede encostada nesse lado, nessa altura (em relação ao centro do corpo)?
    bool ParedeNoLado(int lado, float alturaRelativa)
    {
        Bounds b = caixa.bounds;
        Vector2 centro = new Vector2(b.center.x + lado * (b.extents.x + 0.06f), b.center.y + alturaRelativa);
        Collider2D[] encontrados = Physics2D.OverlapBoxAll(centro, new Vector2(0.1f, 0.3f), 0f, mascaraChao);
        for (int i = 0; i < encontrados.Length; i++)
            if (encontrados[i] != caixa && !encontrados[i].isTrigger) return true;
        return false;
    }

    void Agarrar(int lado, ref Vector2 v)
    {
        naParede = true;
        ladoParede = lado;
        direcao = -lado;
        subindoComPulo = false;
        cortarPulo = false;
        if (v.y > velocidadeEscalada) v.y = velocidadeEscalada;
        if (pivo != null) pivo.localScale = new Vector3(0.85f, 1.1f, 1f);
        GerenciadorAudio.Tocar(Som.Pouso, 0.35f, 0.1f);
    }

    void SoltarParede()
    {
        if (!naParede) return;
        naParede = false;
        timerCoyoteParede = 0.1f;   // ainda dá para pular da parede logo depois de soltar
        ladoCoyoteParede = ladoParede;
    }

    void MoverNaParede(ref Vector2 v, float dt)
    {
        if (timerBufferPulo > 0f)
        {
            PuloDeParede(ladoParede, ref v);
            return;
        }
        float vertical = Controles.Vertical;
        if (vertical > 0.5f) v.y = velocidadeEscalada;
        else if (vertical < -0.5f) v.y = -velocidadeDeslizeRapido;
        else v.y = Mathf.MoveTowards(v.y, -velocidadeDeslize, 60f * dt);
        v.x = ladoParede * 1f;      // continua encostado
        rb.gravityScale = 0f;

        // poeirinha ao deslizar
        if (v.y < -1.5f)
        {
            timerPoeira -= dt;
            if (timerPoeira <= 0f)
            {
                timerPoeira = 0.06f;
                Vector2 ponto = new Vector2(Centro.x + ladoParede * Limites.extents.x, Centro.y + 0.4f);
                GerenciadorEfeitos.Particulas(ponto, CorPoeira, 1, 1.5f, 0.1f, -2f, 0.3f, Vector2.up, 30f);
            }
        }
    }

    void PuloDeParede(int lado, ref Vector2 v)
    {
        naParede = false;
        timerBufferPulo = 0f;
        timerCoyoteParede = 0f;
        timerCoyote = 0f;
        v.x = -lado * forcaPuloParede.x;
        v.y = forcaPuloParede.y;
        direcao = -lado;
        subindoComPulo = true;
        cortarPulo = false;
        timerRecuo = tempoImpulsoPuloParede;
        bloqueioAgarrar = 0.1f;
        rb.gravityScale = gravidadeNormal;
        if (pivo != null) pivo.localScale = new Vector3(0.8f, 1.2f, 1f);
        Vector2 ponto = new Vector2(Centro.x + lado * Limites.extents.x, Centro.y - 0.2f);
        GerenciadorEfeitos.Particulas(ponto, CorPoeira, 5, 3f, 0.12f, 4f, 0.3f, new Vector2(-lado, 0.5f), 90f);
        GerenciadorAudio.Tocar(Som.Pulo, 0.7f, 0.05f);
    }

    // Chegou no topo da parede subindo: impulso para cima e para cima da beirada.
    void SubirNaBeirada(ref Vector2 v)
    {
        naParede = false;
        v.y = 11f;
        v.x = ladoParede * 5f;
        ladoBeirada = ladoParede;
        timerBeirada = 0.2f;
        bloqueioAgarrar = 0.25f;
        rb.gravityScale = gravidadeNormal;
        if (pivo != null) pivo.localScale = new Vector3(0.85f, 1.15f, 1f);
    }

    // ===================================================================
    //  DASH: arrancada rápida na horizontal. Fica INVENCÍVEL por um tempo
    //  (passa por tiros, inimigos e barreiras de energia). Espinhos ainda machucam!
    // ===================================================================
    void IniciarDash(ref Vector2 v)
    {
        timerBufferDash = 0f;
        float h = Controles.Horizontal;
        int dir;
        if (naParede) dir = -ladoParede;                       // da parede: sai para longe dela
        else if (Mathf.Abs(h) > 0.3f) dir = h > 0f ? 1 : -1;  // para onde estiver apertando
        else dir = direcao;                                    // ou para onde estiver olhando
        if (!noChao && !naParede) dashNoArDisponivel = false;

        naParede = false;
        timerCoyoteParede = 0f;
        timerBeirada = 0f;
        dashando = true;
        timerDash = duracaoDash;
        direcaoDash = dir;
        direcao = dir;
        timerRecargaDash = recargaDash;
        timerInvencivelDash = tempoInvencivelDash;
        temDanoPendente = false;        // o dash desvia até do golpe que já ia acertar
        timerGolpeAtivo = 0f;
        alphaGolpe = 0f;
        aparando = false;
        subindoComPulo = false;
        cortarPulo = false;

        v = new Vector2(dir * velocidadeDash, 0f);
        rb.gravityScale = 0f;
        if (pivo != null) pivo.localScale = new Vector3(1.3f, 0.75f, 1f);
        GerenciadorEfeitos.Particulas(Centro, new Color(0.6f, 0.95f, 1f, 0.9f), 8, 5f, 0.12f, 0f, 0.3f, new Vector2(-dir, 0f), 70f);
        GerenciadorAudio.Tocar(Som.Dash, 0.9f, 0.05f);
        CameraSeguir.Tremer(0.08f, 0.1f);
    }

    void MoverDash(ref Vector2 v, float dt)
    {
        timerDash -= dt;
        v = new Vector2(direcaoDash * velocidadeDash, 0f);
        rb.gravityScale = 0f;

        // rastro de "fantasmas" (a animação do dash)
        timerRastro -= dt;
        if (timerRastro <= 0f)
        {
            timerRastro = 0.03f;
            SoltarFantasma(new Color(0.5f, 0.9f, 1f, 0.55f), 0.25f);
        }

        if (timerDash <= 0f)
        {
            dashando = false;
            v.x = direcaoDash * velocidadeAndar;   // sai do dash com um pouco de embalo
            rb.gravityScale = gravidadeNormal;
        }
    }

    // Barreira de energia: empurra (e machuca), MENOS se estiver invencível pelo DASH.
    // (A invencibilidade de quando você leva dano não serve: a barreira empurra do mesmo jeito.)
    public void TocarBarreira(Bounds barreira, int danoDaBarreira)
    {
        if (!vivo || travado || InvencivelPorDash) return;
        CancelarAcoes();
        bloqueioAgarrar = 0.3f;
        if (danoDaBarreira > 0 && timerInvencivel <= 0f)
        {
            vida -= danoDaBarreira;
            timerInvencivel = tempoInvencivel;
            timerFlashDano = 0.18f;
            GerenciadorAudio.Tocar(Som.Dano);
            if (vida <= 0)
            {
                Morrer();
                return;
            }
        }
        // barreira "em pé" empurra para o lado; barreira "deitada" empurra para cima ou para baixo
        Vector2 empurrao;
        if (barreira.size.x > barreira.size.y)
            empurrao = new Vector2(rb.Velocidade().x * 0.5f, Centro.y >= barreira.center.y ? 10f : -6f);
        else
            empurrao = new Vector2(Mathf.Sign(Centro.x - barreira.center.x) * 11f, 6f);
        rb.DefinirVelocidade(empurrao);
        timerSemControle = 0.25f;
        timerArteDano = 0.22f;
        reiniciarArte = true;
        HUD.Texto(Centro + Vector2.up * 1.1f, PodeDash ? "DASH (L) para atravessar!" : "Precisa ficar INVENCÍVEL!",
                  new Color(0.6f, 0.95f, 1f), 0.85f, 0.9f);
        GerenciadorAudio.Tocar(Som.Barreira, 0.9f, 0.05f);
        CameraSeguir.Tremer(0.25f, 0.18f);
        GerenciadorEfeitos.Particulas(Centro, new Color(0.5f, 0.95f, 1f), 14, 7f, 0.14f, 4f, 0.4f);
    }

    Vector2 Pes()
    {
        Bounds b = Limites;
        return new Vector2(b.center.x, b.min.y + 0.05f);
    }

    bool ChecarChao()
    {
        Bounds b = caixa.bounds;
        Vector2 centro = new Vector2(b.center.x, b.min.y - 0.03f);
        Vector2 tamanho = new Vector2(b.size.x * 0.9f, 0.08f);
        Collider2D[] encontrados = Physics2D.OverlapBoxAll(centro, tamanho, 0f, mascaraChao);
        for (int i = 0; i < encontrados.Length; i++)
            if (encontrados[i] != caixa && !encontrados[i].isTrigger) return true;
        return false;
    }

    // Guarda o último lugar onde os DOIS pés estavam no chão (para voltar ao cair nos espinhos).
    void AtualizarPontoSeguro(float dt)
    {
        if (!noChao)
        {
            tempoNoChao = 0f;
            return;
        }
        tempoNoChao += dt;
        if (tempoNoChao < 0.2f) return;
        Bounds b = caixa.bounds;
        Collider2D esquerdo = Physics2D.Raycast(new Vector2(b.min.x + 0.02f, b.min.y + 0.05f), Vector2.down, 0.3f, mascaraChao).collider;
        Collider2D direito = Physics2D.Raycast(new Vector2(b.max.x - 0.02f, b.min.y + 0.05f), Vector2.down, 0.3f, mascaraChao).collider;
        if (ChaoFirme(esquerdo) && ChaoFirme(direito)) pontoSeguro = transform.position;
    }

    // Chão que some (plataforma que quebra) não serve de lugar seguro
    static bool ChaoFirme(Collider2D c)
    {
        return c != null && c.GetComponent<PlataformaQuebradica>() == null;
    }

    void AoPousar(float velocidadeDeQueda)
    {
        if (velocidadeDeQueda < 6f) return;
        float k = Mathf.Clamp01((velocidadeDeQueda - 6f) / 14f);
        if (pivo != null) pivo.localScale = new Vector3(1.05f + 0.25f * k, 0.95f - 0.25f * k, 1f);
        timerArtePouso = 0.1f + 0.1f * k;
        GerenciadorEfeitos.Particulas(Pes(), CorPoeira, 4 + Mathf.RoundToInt(6f * k), 3f, 0.12f, 6f, 0.3f, Vector2.up, 160f);
        GerenciadorAudio.Tocar(Som.Pouso, 0.5f + 0.5f * k, 0.08f);
    }

    // ===================================================================
    //  ATAQUE
    // ===================================================================
    void IniciarGolpe()
    {
        timerBufferAtaque = 0f;
        float vertical = Controles.Vertical;
        if (vertical > 0.5f) direcaoGolpe = DirecaoGolpe.Cima;
        else if (vertical < -0.5f && !noChao) direcaoGolpe = DirecaoGolpe.Baixo;
        else direcaoGolpe = DirecaoGolpe.Lateral;

        if (direcaoGolpe == DirecaoGolpe.Lateral) indiceCombo = timerCombo > 0f ? (indiceCombo + 1) % 3 : 0;
        else indiceCombo = 0;

        bool final = GolpeFinal();
        timerCombo = janelaCombo;
        timerProximoGolpe = final ? pausaAposCombo : intervaloEntreGolpes;
        timerGolpeAtivo = duracaoGolpe;
        atingidos.Clear();
        golpeNoGelo = false;
        pogoFeito = false;
        alphaGolpe = 1f;
        PosicionarVisualDoGolpe();
        GerenciadorAudio.Tocar(Som.Ataque, final ? 1f : 0.8f, 0.1f);
        if (final && noChao) rb.DefinirVelocidadeX(direcao * 6f); // o 3º golpe dá um passinho para a frente

        if (direcaoGolpe == DirecaoGolpe.Cima) animGolpe = "atacarCima";
        else if (direcaoGolpe == DirecaoGolpe.Baixo) animGolpe = "atacarBaixo";
        else animGolpe = indiceCombo == 0 ? "atacar1" : (indiceCombo == 1 ? "atacar2" : "atacar3");
        if (arte != null)
        {
            timerArteGolpe = Mathf.Max(0.12f, arte.Duracao(animGolpe));
            reiniciarArte = true;
            MostrarCorteArte();
        }
    }

    bool GolpeFinal()
    {
        return direcaoGolpe == DirecaoGolpe.Lateral && indiceCombo == 2;
    }

    void AreaDoGolpe(out Vector2 centro, out Vector2 tamanho)
    {
        Bounds b = Limites;
        switch (direcaoGolpe)
        {
            case DirecaoGolpe.Cima:
                tamanho = areaGolpeVertical;
                centro = new Vector2(b.center.x, b.max.y + tamanho.y * 0.5f - 0.25f);
                break;
            case DirecaoGolpe.Baixo:
                tamanho = areaGolpeVertical;
                centro = new Vector2(b.center.x, b.min.y - tamanho.y * 0.5f + 0.25f);
                break;
            default:
                tamanho = GolpeFinal() ? areaGolpeLateral * 1.2f : areaGolpeLateral;
                centro = new Vector2(b.center.x + direcao * (b.extents.x + tamanho.x * 0.5f - 0.3f), b.center.y);
                break;
        }
    }

    void PosicionarVisualDoGolpe()
    {
        if (visualGolpe == null || arte != null) return;
        Vector2 centro, tamanho;
        AreaDoGolpe(out centro, out tamanho);
        visualGolpe.transform.position = new Vector3(centro.x, centro.y, 0f);
        float inclinacao = 0f;
        if (direcaoGolpe == DirecaoGolpe.Lateral && !GolpeFinal()) inclinacao = indiceCombo == 0 ? -8f : 8f;
        visualGolpe.transform.rotation = Quaternion.Euler(0f, 0f, inclinacao * direcao);
        visualGolpe.size = tamanho;
        visualGolpe.enabled = true;
    }

    void ChecarAcertos()
    {
        Vector2 centro, tamanho;
        AreaDoGolpe(out centro, out tamanho);
        Collider2D[] encontrados = Physics2D.OverlapBoxAll(centro, tamanho, 0f, mascaraAlvos);

        bool acertou = false, quicar = false, derrotou = false, acertouInimigo = false;
        bool final = GolpeFinal();
        for (int i = 0; i < encontrados.Length; i++)
        {
            Collider2D c = encontrados[i];
            if (c == caixa) continue;

            IDanificavel alvo = c.GetComponentInParent<IDanificavel>();
            if (alvo != null && !ReferenceEquals(alvo, this))
            {
                if (atingidos.Contains(alvo)) continue;
                atingidos.Add(alvo);

                InfoDano info = new InfoDano();
                info.dano = final ? danoGolpeFinal : dano;
                info.origem = Centro;
                info.empurrao = final ? empurraoGolpeFinal : empurraoNoInimigo;
                info.golpeParaBaixo = direcaoGolpe == DirecaoGolpe.Baixo;
                alvo.ReceberDano(info);

                acertou = true;
                if (direcaoGolpe == DirecaoGolpe.Baixo) quicar = true;
                InimigoBase inimigo = alvo as InimigoBase;
                if (inimigo != null) acertouInimigo = true;
                if (inimigo != null && inimigo.Morto) derrotou = true;
                GerenciadorEfeitos.Particulas(c.ClosestPoint(Centro), Color.white, 6, 7f, 0.13f, 6f, 0.25f);
            }
            else if (direcaoGolpe == DirecaoGolpe.Baixo && c.GetComponent<Espinhos>() != null)
            {
                quicar = true; // dá para quicar nos espinhos com o ataque para baixo!
            }
        }

        // a espada só faz "tim" no gelo mágico (quem quebra é a MAGIA)
        if (!golpeNoGelo)
        {
            Collider2D[] gelos = Physics2D.OverlapBoxAll(centro, tamanho, 0f, mascaraChao);
            for (int i = 0; i < gelos.Length; i++)
            {
                BlocoDeGelo g = gelos[i].GetComponent<BlocoDeGelo>();
                if (g == null) continue;
                golpeNoGelo = true;
                g.BaterComEspada(gelos[i].ClosestPoint(Centro));
                if (direcaoGolpe == DirecaoGolpe.Lateral)
                {
                    rb.DefinirVelocidadeX(-direcao * recuoAoAcertar);
                    timerRecuo = 0.1f;
                }
                else if (direcaoGolpe == DirecaoGolpe.Baixo) quicar = true;
                break;
            }
        }

        if (acertouInimigo) GanharEnergia(cargaPorAcerto);
        if (acertou)
        {
            GerenciadorEfeitos.Hitstop(derrotou ? 0.09f : (final ? 0.075f : 0.05f));
            CameraSeguir.Tremer(final || derrotou ? 0.18f : 0.1f, 0.12f);
            if (direcaoGolpe == DirecaoGolpe.Lateral)
            {
                rb.DefinirVelocidadeX(-direcao * recuoAoAcertar);
                timerRecuo = 0.1f;
            }
        }
        if (quicar) Pogo();
    }

    void Pogo()
    {
        if (pogoFeito) return;
        pogoFeito = true;
        naParede = false;
        bloqueioAgarrar = 0.15f;
        rb.gravityScale = gravidadeNormal;
        rb.DefinirVelocidadeY(forcaPogo);
        subindoComPulo = false;
        cortarPulo = false;
        timerCoyote = 0f;
        if (pivo != null) pivo.localScale = new Vector3(0.8f, 1.2f, 1f);
        GerenciadorAudio.Tocar(Som.Pogo, 0.9f, 0.05f);
    }

    // ===================================================================
    //  PARRY
    // ===================================================================
    void IniciarParry()
    {
        timerBufferParry = 0f;
        aparando = true;
        timerParry = janelaParry;
        timerRecargaParry = recargaParry;
        GerenciadorAudio.Tocar(Som.Defesa, 0.7f, 0.05f);
        if (temDanoPendente)
        {
            temDanoPendente = false;
            ParrySucesso(danoPendente);
        }
    }

    void ParrySucesso(InfoDano info)
    {
        temDanoPendente = false;
        aparando = false;
        timerRecargaParry = 0f;   // acertou o parry? pode aparar de novo na hora
        timerInvencivel = Mathf.Max(timerInvencivel, 0.3f);
        timerFlashParry = 0.15f;

        MonoBehaviour quemAtacou = info.atacante as MonoBehaviour;
        if (quemAtacou != null) info.atacante.SerAparado(Centro);

        float lado = Mathf.Sign(Centro.x - info.origem.x);
        rb.DefinirVelocidadeX(lado * 5f);
        timerRecuo = 0.12f;

        Vector2 meio = Vector2.Lerp(Centro, info.origem, 0.5f);
        GerenciadorEfeitos.Hitstop(0.14f);
        CameraSeguir.Tremer(0.28f, 0.2f);
        GerenciadorEfeitos.Particulas(meio, Color.white, 10, 9f, 0.14f, 4f, 0.35f);
        GerenciadorEfeitos.Particulas(meio, new Color(0.5f, 1f, 1f), 14, 6f, 0.18f, 2f, 0.5f);
        GerenciadorAudio.Tocar(Som.Parry, 1f, 0.03f);
        HUD.Texto(Centro + Vector2.up * 1.1f, "PARRY!", new Color(0.55f, 1f, 1f), 1.4f, 0.9f);
        if (arte != null)
        {
            timerArteParry = Mathf.Max(0.2f, arte.Duracao("parryAcerto"));
            timerArteGolpe = 0f;
            reiniciarArte = true;
        }
        DadosJogo.AdicionarPontos(pontosPorParry);
        GerenciadorTutorial.RegistrarParry();
    }

    // ===================================================================
    //  MAGIA: o CORTE MÁGICO (F). Concentra a energia na espada e solta:
    //  um corte azul voa para a frente, atravessa os inimigos (2 de dano
    //  em cada) e quebra o GELO MÁGICO. Gasta 1 carga de energia.
    // ===================================================================
    static readonly Color CorMagia = new Color(0.45f, 0.75f, 1f);

    void TentarMagia()
    {
        timerBufferMagia = 0f;
        if (energiaMagia < 1f)
        {
            timerMagia = 0.3f;
            HUD.Texto(Centro + Vector2.up * 1.1f, "sem energia mágica...", new Color(0.55f, 0.7f, 1f), 0.75f, 0.8f);
            GerenciadorAudio.Tocar(Som.Defesa, 0.3f, 0.02f);
            GerenciadorEfeitos.Particulas(Centro + new Vector2(direcao * 0.6f, 0.1f), new Color(0.4f, 0.55f, 0.9f, 0.7f), 4, 1.5f, 0.08f, -2f, 0.3f);
            return;
        }
        energiaMagia -= 1f;
        timerMagia = intervaloMagia;
        timerArteMagia = arte != null ? Mathf.Max(0.25f, arte.Duracao(arte.Tem("magia") ? "magia" : "atacar3")) : 0.3f;
        reiniciarArte = true;
        timerArteGolpe = 0f;

        Vector2 origem = Centro + new Vector2(direcao * 0.9f, 0.05f);
        CorteMagico.Lancar(origem, direcao, velocidadeMagia, alcanceMagia, danoMagia, true);
        if (noChao)
        {
            rb.DefinirVelocidadeX(-direcao * 2.5f);   // coice
            timerRecuo = 0.1f;
        }
        else if (!magiaNoArUsada)
        {
            magiaNoArUsada = true;                     // no ar, o primeiro corte segura a queda por um instante
            Vector2 v = rb.Velocidade();
            if (v.y < 0f) rb.DefinirVelocidadeY(0f);
            subindoComPulo = false;
        }
        if (pivo != null) pivo.localScale = new Vector3(1.15f, 0.9f, 1f);
        CameraSeguir.Tremer(0.14f, 0.12f);
        GerenciadorAudio.Tocar(Som.CorteMagico, 1f, 0.04f);
        GerenciadorEfeitos.Particulas(origem, CorMagia, 10, 5f, 0.12f, 0f, 0.35f, new Vector2(direcao, 0f), 80f);
        GerenciadorEfeitos.Particulas(origem, Color.white, 5, 3f, 0.08f, 0f, 0.25f, new Vector2(direcao, 0f), 50f);
    }

    // A energia mágica volta mais rápido quando você acerta inimigos com a espada
    void GanharEnergia(float quanto)
    {
        if (!PodeMagia || energiaMagia >= cargasMagia || quanto <= 0f) return;
        int antes = Mathf.FloorToInt(energiaMagia + 0.001f);
        energiaMagia = Mathf.Min(cargasMagia, energiaMagia + quanto);
        if (Mathf.FloorToInt(energiaMagia + 0.001f) > antes)
        {
            timerFlashMagia = 0.25f;
            GerenciadorEfeitos.Particulas(Centro, CorMagia, 8, 2.5f, 0.1f, -3f, 0.5f, Vector2.up, 120f);
        }
    }

    // Enche a energia mágica (fogueiras, cenas)
    public void RecarregarMagia()
    {
        energiaMagia = cargasMagia;
    }

    // Troca o desenho da heroína (ex.: espada de madeira -> katana) e se ela pode atacar
    public void TrocarArte(string chave, bool armada)
    {
        arteDoPersonagem = chave;
        desarmada = !armada;
        if (arte != null) arte.TrocarPersonagem(chave);
        Color c;
        if (arte != null && CatalogoSprites.Cor(arte.Personagem, out c)) corBase = c;
    }

    // ===================================================================
    //  DANO E VIDA
    // ===================================================================
    public void ReceberDano(InfoDano info)
    {
        if (!vivo || travado) return;
        if (info.podeAparar && aparando)
        {
            ParrySucesso(info);
            return;
        }
        if (Invencivel) return;   // depois de levar dano, ou durante a invencibilidade do dash
        if (info.podeAparar && toleranciaParry > 0f)
        {
            if (!temDanoPendente)
            {
                temDanoPendente = true;
                danoPendente = info;
                timerDanoPendente = toleranciaParry;
            }
            return;
        }
        AplicarDano(info);
    }

    void AplicarDano(InfoDano info)
    {
        if (info.vermelho && aparando)
            HUD.Texto(Centro + Vector2.up * 1.3f, "VERMELHO não dá parry: use o DASH!", new Color(1f, 0.45f, 0.4f), 0.85f, 1.2f);
        vida -= Mathf.Max(1, info.dano);
        if (info.naoLetal && vida < 1) vida = 1;
        timerInvencivel = tempoInvencivel;
        timerFlashDano = 0.18f;
        CancelarAcoes();
        bloqueioAgarrar = 0.3f;     // o empurrão solta da parede

        float lado = Mathf.Sign(Centro.x - info.origem.x);
        float forca = info.empurrao > 0f ? info.empurrao : 8f;
        if (pesPresos) rb.DefinirVelocidade(Vector2.zero);      // presa no gelo: o golpe não empurra
        else rb.DefinirVelocidade(new Vector2(lado * forca, 7f));
        timerSemControle = tempoSemControle;
        timerArteDano = 0.3f;
        reiniciarArte = true;

        GerenciadorEfeitos.Hitstop(0.09f);
        CameraSeguir.Tremer(0.32f, 0.22f);
        GerenciadorEfeitos.Particulas(Centro, new Color(1f, 0.35f, 0.4f), 14, 7f, 0.16f, 12f, 0.5f);
        GerenciadorAudio.Tocar(Som.Dano);
        if (vida <= 0) Morrer();
    }

    // Espinhos e buracos: tira vida e volta para o último chão seguro.
    public void TocarPerigo(int danoDoPerigo)
    {
        if (!vivo || travado) return;
        CancelarAcoes();
        if (timerInvencivel <= 0f)
        {
            vida -= Mathf.Max(1, danoDoPerigo);
            timerFlashDano = 0.2f;
            GerenciadorAudio.Tocar(Som.Dano);
            CameraSeguir.Tremer(0.3f, 0.2f);
            GerenciadorEfeitos.Particulas(Centro, new Color(1f, 0.35f, 0.4f), 14, 7f, 0.16f, 12f, 0.5f);
            if (vida <= 0)
            {
                Morrer();
                return;
            }
        }
        travado = true;
        rb.DefinirVelocidade(Vector2.zero);
        rb.simulated = false;
        if (GerenciadorJogo.Instancia != null) GerenciadorJogo.Instancia.RespawnPerigo();
        else
        {
            VoltarParaLugarSeguro();
            Liberar();
        }
    }

    public void Curar(int quantidade)
    {
        if (!vivo || quantidade <= 0 || vida >= vidaMaxima) return;
        int antes = vida;
        vida = Mathf.Min(vidaMaxima, vida + quantidade);
        timerFlashCura = 0.25f;
        GerenciadorAudio.Tocar(Som.Cura);
        GerenciadorEfeitos.Particulas(Centro, new Color(0.5f, 1f, 0.6f), 12, 4f, 0.14f, -3f, 0.6f);
        HUD.Texto(Centro + Vector2.up * 0.9f, "+" + (vida - antes) + " vida", new Color(0.6f, 1f, 0.65f), 0.9f);
    }

    public void CurarTudo()
    {
        Curar(vidaMaxima - vida);
    }

    void Morrer()
    {
        vivo = false;
        vida = 0;
        CancelarAcoes();
        rb.DefinirVelocidade(Vector2.zero);
        rb.simulated = false;
        if (arte != null)
        {
            // pixel art: toca a animação de derrota em vez de sumir
            arte.Tocar("morrer", true);
            arte.Cor = Color.white;
            arte.Contorno(Color.clear);
            arte.Flash(Color.clear);
            if (arteCorte != null) arteCorte.Mostrar(false);
        }
        else MostrarVisual(false);
        GerenciadorEfeitos.Particulas(Centro, corBase, 30, 9f, 0.22f, 10f, 0.9f);
        GerenciadorEfeitos.Particulas(Centro, Color.white, 12, 6f, 0.15f, 4f, 0.5f);
        GerenciadorAudio.Tocar(Som.Morte);
        CameraSeguir.Tremer(0.45f, 0.35f);
        GerenciadorEfeitos.Hitstop(0.15f);
        if (GerenciadorJogo.Instancia != null) GerenciadorJogo.Instancia.JogadorMorreu();
    }

    // Chamado pelo GerenciadorJogo. O jogador fica travado até "Liberar()".
    public void Renascer(Vector3 posicao)
    {
        vivo = true;
        travado = true;
        pesPresos = false;
        empurradoNaCena = false;
        vida = vidaMaxima;
        energiaMagia = cargasMagia;
        rb.simulated = false;
        Teleportar(posicao);
        pontoSeguro = posicao;
        CancelarAcoes();
        MostrarVisual(true);
        timerArteDano = timerArtePouso = 0f;
        if (arte != null) arte.Tocar("parado", true);
        GerenciadorEfeitos.Particulas(Centro, corBase, 16, 5f, 0.15f, -2f, 0.5f);
        GerenciadorAudio.Tocar(Som.Surgir);
    }

    public void VoltarParaLugarSeguro()
    {
        Teleportar(pontoSeguro);
    }

    public void Liberar()
    {
        travado = false;
        rb.simulated = true;
        timerInvencivel = Mathf.Max(timerInvencivel, 1f);
    }

    // Os pés presos no gelo (a entrada do Espectro Glacial): ela não anda, não pula, não ataca: só APARA
    public void PrenderPes(bool presa)
    {
        pesPresos = presa;
        if (!presa) return;
        CancelarAcoes();
        rb.gravityScale = gravidadeNormal;
        rb.DefinirVelocidade(new Vector2(0f, Mathf.Min(0f, rb.Velocidade().y)));
    }

    // Um empurrão de fora (ex.: o pulo quebrando o gelo dos pés)
    public void Impulsionar(Vector2 velocidade)
    {
        rb.DefinirVelocidade(velocidade);
        noChao = false;
        timerCoyote = 0f;
        subindoComPulo = false;
        if (pivo != null) pivo.localScale = new Vector3(0.8f, 1.2f, 1f);
    }

    // Um empurrão durante a CENA (ex.: a explosão de ar congelante do Espectro): ela voa para trás SEM perder vida,
    // com a animação de impacto; quando pousa, desliza um pouco e para. Continua sem controle (é cena).
    bool empurradoNaCena;
    public bool EmpurradoNaCena { get { return empurradoNaCena; } }

    public void EmpurraoDeCena(Vector2 velocidade, string animacao = "dano")
    {
        rb.simulated = true;
        rb.DefinirVelocidade(velocidade);
        noChao = false;
        empurradoNaCena = true;
        AnimacaoDeCena(TemAnimacao(animacao) ? animacao : "parado", true);
    }

    void FreiarEmpurrao()
    {
        Vector2 v = rb.Velocidade();
        if (ChecarChao() && v.y <= 0.1f)
        {
            v.x = Mathf.MoveTowards(v.x, 0f, 26f * Time.fixedDeltaTime);
            if (Mathf.Abs(v.x) < 0.05f)
            {
                v.x = 0f;
                empurradoNaCena = false;
            }
        }
        rb.DefinirVelocidade(v);
    }

    public void Travar(bool valor)
    {
        travado = valor;
        if (valor)
        {
            CancelarAcoes();
            rb.DefinirVelocidade(new Vector2(0f, rb.Velocidade().y));
        }
    }

    // ===================================================================
    //  CENA (cutscene): durante a cena final quem controla a heroína é a
    //  cena: a animação, a posição, para onde ela olha e a vida.
    // ===================================================================
    string animacaoDeCena;
    Color contornoDeCena = Color.clear;
    public bool EmCena { get { return animacaoDeCena != null; } }

    // Altura do transform acima dos pés (para colocar a heroína em pé no chão)
    public float AlturaDosPes { get { return transform.position.y - Limites.min.y; } }

    public void EntrarEmCena(string animacao)
    {
        Travar(true);
        rb.DefinirVelocidade(Vector2.zero);
        contornoDeCena = Color.clear;
        AnimacaoDeCena(animacao);
    }

    public bool TemAnimacao(string nome)
    {
        return arte != null && arte.Tem(nome);
    }

    public void AnimacaoDeCena(string animacao, bool reiniciar = false)
    {
        animacaoDeCena = string.IsNullOrEmpty(animacao) ? "parado" : animacao;
        if (arte != null) arte.TocarOu(animacaoDeCena, "parado", reiniciar);
    }

    // false = a física para (a cena move a heroína na mão: flutuando pelo poder do chefe, caindo...)
    public void FisicaDeCena(bool ligada)
    {
        rb.DefinirVelocidade(Vector2.zero);
        rb.simulated = ligada;
    }

    public void PosicionarEmCena(Vector2 posicao)
    {
        transform.position = new Vector3(posicao.x, posicao.y, transform.position.z);
        rb.position = posicao;
    }

    public void OlharEmCena(int lado)
    {
        direcao = lado >= 0 ? 1 : -1;
    }

    // Brilho em volta do corpo durante a cena (ex.: o poder do chefe segurando ela no ar). Color.clear = sem brilho
    public void ContornoDeCena(Color cor)
    {
        contornoDeCena = cor;
    }

    // Muda a vida sem "levar dano" (os corações do HUD explodem/voltam sozinhos)
    public void VidaDeCena(int valor)
    {
        vida = Mathf.Clamp(valor, 1, vidaMaxima);
    }

    public void SairDaCena()
    {
        empurradoNaCena = false;
        animacaoDeCena = null;
        contornoDeCena = Color.clear;
        rb.simulated = true;
        travado = false;      // volta a controlar (sem piscar: não é um renascimento)
    }

    void Teleportar(Vector3 posicao)
    {
        transform.position = posicao;
        rb.position = posicao;
        rb.DefinirVelocidade(Vector2.zero);
    }

    void CancelarAcoes()
    {
        timerGolpeAtivo = 0f;
        alphaGolpe = 0f;
        aparando = false;
        temDanoPendente = false;
        timerBufferPulo = 0f;
        timerBufferAtaque = 0f;
        timerBufferParry = 0f;
        subindoComPulo = false;
        cortarPulo = false;
        naParede = false;
        timerCoyoteParede = 0f;
        timerBeirada = 0f;
        dashando = false;
        timerBufferDash = 0f;
        timerArteGolpe = 0f;
        timerArteParry = 0f;
        timerBufferMagia = 0f;
        timerArteMagia = 0f;
        if (arteCorte != null) arteCorte.Mostrar(false);
    }

    void MostrarVisual(bool visivel)
    {
        if (arte != null)
        {
            arte.Mostrar(visivel);
            if (corpo != null) corpo.enabled = false;
            if (olho != null) olho.enabled = false;
            if (visualGolpe != null) visualGolpe.enabled = false;
            if (visualEscudo != null) visualEscudo.enabled = false;
            if (!visivel && arteCorte != null) arteCorte.Mostrar(false);
            return;
        }
        if (corpo != null) corpo.enabled = visivel;
        if (olho != null) olho.enabled = visivel;
        if (!visivel)
        {
            if (visualGolpe != null) visualGolpe.enabled = false;
            if (visualEscudo != null) visualEscudo.enabled = false;
        }
    }

    // ===================================================================
    //  VISUAL: cor, piscar, "squash & stretch", olho, golpe e escudo
    // ===================================================================
    void AtualizarVisual(float dt)
    {
        if (arte != null)
        {
            if (vivo) AtualizarArte(dt);
            return;
        }
        if (corpo == null || !vivo) return;

        Color c = corBase;
        if (aparando) c = Color.Lerp(corBase, new Color(0.6f, 1f, 1f), 0.6f);
        if (timerFlashCura > 0f) c = Color.Lerp(corBase, new Color(0.55f, 1f, 0.6f), 0.7f);
        if (timerFlashParry > 0f) c = Color.white;
        if (timerFlashDano > 0f) c = new Color(1f, 0.35f, 0.35f);
        if (timerInvencivelDash > 0f)
        {
            // invencível pelo dash: fica azulado e transparente (sem piscar)
            c = Color.Lerp(c, new Color(0.6f, 0.95f, 1f), 0.5f);
            c.a = 0.5f;
        }
        else if (timerInvencivel > 0f && timerFlashParry <= 0f && Mathf.FloorToInt(Time.time * 16f) % 2 == 0) c.a = 0.35f;
        corpo.color = c;

        // o rastro continua (mais fraquinho) enquanto durar a invencibilidade do dash
        if (!dashando && timerInvencivelDash > 0f && rb != null && rb.Velocidade().sqrMagnitude > 4f)
        {
            timerRastroInvencivel -= dt;
            if (timerRastroInvencivel <= 0f)
            {
                timerRastroInvencivel = 0.06f;
                GerenciadorEfeitos.Fantasma(Centro, new Vector2(0.8f, 1.2f), new Color(0.5f, 0.9f, 1f, 0.28f), 0.2f);
            }
        }

        Vector3 escalaAlvo = naParede ? new Vector3(0.88f, 1.06f, 1f) : Vector3.one; // agarrado: fica "esticadinho"
        if (pivo != null) pivo.localScale = Vector3.Lerp(pivo.localScale, escalaAlvo, 1f - Mathf.Exp(-14f * dt));

        if (olho != null)
        {
            olho.transform.localPosition = new Vector3(direcao * 0.18f, 0.25f, 0f);
            Color co = olho.color;
            co.a = c.a;
            olho.color = co;
        }

        if (visualGolpe != null)
        {
            alphaGolpe = Mathf.MoveTowards(alphaGolpe, 0f, dt * 7f);
            visualGolpe.enabled = alphaGolpe > 0.01f;
            if (visualGolpe.enabled)
            {
                Vector2 centro, tamanho;
                AreaDoGolpe(out centro, out tamanho);
                visualGolpe.transform.position = new Vector3(centro.x, centro.y, 0f);
                Color cg = GolpeFinal() ? new Color(1f, 0.95f, 0.7f) : Color.white;
                cg.a = alphaGolpe * 0.85f;
                visualGolpe.color = cg;
            }
        }

        if (visualEscudo != null)
        {
            visualEscudo.enabled = aparando;
            if (aparando)
            {
                float meiaLargura = Limites.extents.x;
                visualEscudo.transform.localPosition = new Vector3(direcao * (meiaLargura + 0.15f), 0f, 0f);
            }
        }
    }

    // ===================================================================
    //  VISUAL com PIXEL ART: escolhe a animação pelo que está acontecendo
    // ===================================================================
    void AtualizarArte(float dt)
    {
        if (animacaoDeCena != null)
        {
            // na cena final quem escolhe a animação é a cena
            arte.velocidade = 1f;
            arte.TocarOu(animacaoDeCena, "parado");
            arte.Virado = direcao < 0;
            arte.Cor = Color.white;
            arte.Contorno(contornoDeCena);
            arte.Flash(Color.clear);
            if (pivo != null) pivo.localScale = Vector3.Lerp(pivo.localScale, Vector3.one, 1f - Mathf.Exp(-20f * dt));
            if (arteCorte != null && arteCorte.Visivel) arteCorte.Mostrar(false);
            return;
        }
        timerArteGolpe -= dt;
        timerArteDano -= dt;
        timerArteParry -= dt;
        timerArtePouso -= dt;
        timerArteMagia -= dt;
        Vector2 v = rb != null ? rb.Velocidade() : Vector2.zero;
        float vx = Mathf.Abs(v.x);
        float velocidadeArte = 1f;
        string nome;
        if (timerArteDano > 0f) nome = "dano";
        else if (dashando) nome = "dash";
        else if (timerArteParry > 0f) nome = "parryAcerto";
        else if (pesPresos) nome = aparando ? "aparar" : "presa";
        else if (timerArteMagia > 0f) nome = arte.Tem("magia") ? "magia" : "atacar3";
        else if (timerArteGolpe > 0f) nome = animGolpe;
        else if (aparando) nome = "aparar";
        else if (naParede) nome = v.y > 0.3f ? "escalar" : "parede";
        else if (!noChao) nome = v.y > 0.5f ? "pular" : "cair";
        else if (timerArtePouso > 0f) nome = "pouso";
        else if (vx > velocidadeAndar + 0.5f)
        {
            nome = "correr";
            velocidadeArte = Mathf.Clamp(vx / Mathf.Max(0.1f, velocidadeCorrer), 0.7f, 1.3f);
        }
        else if (vx > 0.4f)
        {
            nome = "andar";
            velocidadeArte = Mathf.Clamp(vx / Mathf.Max(0.1f, velocidadeAndar), 0.6f, 1.3f);
        }
        else nome = "parado";
        arte.velocidade = velocidadeArte;
        arte.TocarOu(nome, "parado", reiniciarArte);
        reiniciarArte = false;
        arte.Virado = direcao < 0;

        // cores: dano (vermelho), cura (verde), parry (branco), invencível (pisca / contorno azul no dash)
        Color c = Color.white;
        if (aparando) c = new Color(0.82f, 1f, 1f);
        if (timerFlashCura > 0f) c = new Color(0.7f, 1f, 0.75f);
        if (timerFlashDano > 0f) c = new Color(1f, 0.55f, 0.55f);
        Color contorno = Color.clear;
        if (timerArteMagia > 0f || timerFlashMagia > 0f) contorno = new Color(0.45f, 0.75f, 1f, 0.55f + 0.25f * Mathf.Sin(Time.time * 40f));
        if (timerInvencivelDash > 0f)
        {
            c = Color.Lerp(c, new Color(0.7f, 0.95f, 1f), 0.45f);
            c.a = 0.8f;
            contorno = new Color(0.45f, 0.95f, 1f, 0.55f + 0.3f * Mathf.Sin(Time.time * 30f));
        }
        else if (timerInvencivel > 0f && timerFlashParry <= 0f && Mathf.FloorToInt(Time.time * 16f) % 2 == 0) c.a = 0.35f;
        arte.Cor = c;
        arte.Contorno(contorno);
        if (timerFlashParry > 0f) arte.Flash(new Color(1f, 1f, 1f, 0.85f));
        else if (timerFlashDano > 0f) arte.Flash(new Color(1f, 0.25f, 0.25f, 0.45f));
        else arte.Flash(Color.clear);

        // rastro fraquinho enquanto durar a invencibilidade do dash
        if (!dashando && timerInvencivelDash > 0f && v.sqrMagnitude > 4f)
        {
            timerRastroInvencivel -= dt;
            if (timerRastroInvencivel <= 0f)
            {
                timerRastroInvencivel = 0.06f;
                SoltarFantasma(new Color(0.5f, 0.9f, 1f, 0.3f), 0.2f);
            }
        }

        // estica/amassa ("squash & stretch") volta ao normal
        if (pivo != null) pivo.localScale = Vector3.Lerp(pivo.localScale, Vector3.one, 1f - Mathf.Exp(-20f * dt));

        // o efeito do corte acompanha o golpe e some quando acaba
        if (arteCorte != null && arteCorte.Visivel)
        {
            if (arteCorte.Terminou) arteCorte.Mostrar(false);
            else PosicionarCorteArte();
        }
    }

    void MostrarCorteArte()
    {
        if (arteCorte == null) return;
        string nome;
        if (direcaoGolpe == DirecaoGolpe.Cima) nome = "corteCima";
        else if (direcaoGolpe == DirecaoGolpe.Baixo) nome = "corteBaixo";
        else nome = indiceCombo == 0 ? "corte1" : (indiceCombo == 1 ? "corte2" : "corte3");
        arteCorte.Tocar(nome, true);
        arteCorte.Virado = direcao < 0;
        arteCorte.Cor = Color.white;
        arteCorte.Mostrar(true);
        PosicionarCorteArte();
    }

    void PosicionarCorteArte()
    {
        Vector2 centro, tamanho;
        AreaDoGolpe(out centro, out tamanho);
        arteCorte.transform.position = new Vector3(centro.x, centro.y, 0f);
    }

    // "Fantasma" do dash: uma cópia do desenho (ou do retângulo) que fica para trás e some
    void SoltarFantasma(Color cor, float duracao)
    {
        if (arte != null && arte.Visivel)
        {
            Sprite s = arte.SilhuetaAtual;
            if (s != null)
            {
                Transform t = arte.transform;
                GerenciadorEfeitos.FantasmaSprite(s, t.position, t.rotation, t.lossyScale, arte.Virado, cor, duracao, arte.Ordem - 2);
                return;
            }
        }
        GerenciadorEfeitos.Fantasma(Centro, new Vector2(0.8f, 1.2f), cor, duracao);
    }
}
