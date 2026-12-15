using UnityEngine;

// =====================================================================
//  BASE DE TODOS OS INIMIGOS
//  Vida, reação aos golpes (piscar, empurrão), atordoamento depois de
//  levar PARRY, dano por encostar e um GOLPE com aviso amarelo.
//
//  Linguagem visual do jogo:
//    brilhou AMARELO = vai atacar e o golpe PODE levar parry
//    ficou AZUL      = atordoado: leva o dobro de dano
// =====================================================================
public abstract class InimigoBase : MonoBehaviour, IDanificavel, IAparavel
{
    [Header("Vida e recompensa")]
    public int vidaMaxima = 3;
    public int pontosAoMorrer = 50;
    public int gemasAoMorrer = 2;

    [Header("Movimento")]
    [Tooltip("-1 = começa andando para a esquerda | 1 = para a direita")]
    public int direcaoInicial = -1;

    [Header("Dano por encostar")]
    public int danoContato = 1;

    [Header("Reação aos golpes")]
    [Tooltip("1 = normal. Maior = é empurrado menos")]
    public float peso = 1f;
    public float tempoAtingido = 0.2f;
    public float tempoAtordoado = 1.4f;
    public float multiplicadorDanoAtordoado = 2f;

    [Header("Golpe com aviso amarelo (pode levar parry)")]
    public bool temGolpe = false;
    public float golpePreparo = 0.55f;
    public float golpeDuracao = 0.15f;
    public float golpeRecuperacao = 0.6f;
    public Vector2 golpeDeslocamento = new Vector2(1f, 0f);
    public Vector2 golpeTamanho = new Vector2(1.5f, 1.2f);
    public int golpeDano = 1;
    public bool golpeNaoLetal = false;
    [Tooltip("Impulso para a frente no momento do golpe (0 = não se mexe)")]
    public float golpeAvanco = 0f;

    [Header("Visual (o construtor da fase já preenche)")]
    public SpriteRenderer corpo;
    public Transform pivo;
    public Color corBase = new Color(0.9f, 0.3f, 0.35f);

    protected static readonly Color CorAviso = new Color(1f, 0.85f, 0.15f);
    protected static readonly Color CorAtordoado = new Color(0.45f, 0.55f, 1f);

    protected Rigidbody2D rb;
    protected Collider2D col;
    protected int vida;
    protected int direcao = -1;
    protected bool morto;
    protected bool noChao = true;
    protected bool voador;          // inimigos voadores freiam também na vertical
    protected bool golpeCorpoACorpo = true;  // false = o "golpe" é um tiro (não tem área de acerto no corpo)
    protected float timerAtingido, timerAtordoado, timerFlash;
    protected int mascaraChao;

    protected enum EstadoGolpe { Nenhum, Preparando, Ativo, Recuperando }
    protected EstadoGolpe estadoGolpe = EstadoGolpe.Nenhum;
    protected float timerGolpe;
    bool golpeAcertou;

    SpriteRenderer olho, visualGolpe;

    // ---- pixel art (se as imagens existirem; senão fica o retângulo colorido) ----
    protected AnimadorSprite arte;
    // Nome do desenho em Resources/Sprites (cada tipo de inimigo diz o seu)
    protected virtual string ChaveSprite { get { return null; } }
    // Onde o desenho fica pendurado (padrão: no "pivô", nos pés)
    protected virtual Transform PaiDaArte { get { return pivo != null ? pivo : transform; } }

    public bool Morto { get { return morto; } }
    public bool Atordoado { get { return timerAtordoado > 0f; } }
    public bool Ocupado { get { return estadoGolpe != EstadoGolpe.Nenhum; } }
    public int Vida { get { return vida; } }

    protected Vector2 CentroCorpo
    {
        get { return col != null && col.enabled ? (Vector2)col.bounds.center : (Vector2)transform.position; }
    }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        if (rb != null) rb.freezeRotation = true;
        if (corpo == null) corpo = GetComponentInChildren<SpriteRenderer>();
        if (pivo == null && corpo != null && corpo.transform.parent != transform) pivo = corpo.transform.parent;
        vida = vidaMaxima;
        direcao = direcaoInicial >= 0 ? 1 : -1;
        mascaraChao = Util2D.MascaraDaCamada("Chao", 1);

        if (corpo != null)
        {
            olho = Util2D.CriarRetangulo("Olho", corpo.transform, new Vector2(0.17f, 0.17f), new Color(1f, 0.95f, 0.8f), corpo.sortingOrder + 1, Vector3.zero);
            visualGolpe = Util2D.CriarRetangulo("Golpe", transform, golpeTamanho, new Color(1f, 0.75f, 0.2f, 0.75f), corpo.sortingOrder + 2, Vector3.zero);
            visualGolpe.enabled = false;

            string chave = ChaveSprite;
            if (!string.IsNullOrEmpty(chave))
            {
                arte = AnimadorSprite.Criar(PaiDaArte, chave, corpo.sortingOrder, corpo.sharedMaterial);
                if (arte != null)
                {
                    if (pivo == null && PaiDaArte == transform && col != null)
                        arte.transform.localPosition = new Vector3(0f, -col.bounds.extents.y, 0f);
                    EsconderVisualAntigo();
                    Color c;
                    if (CatalogoSprites.Cor(chave, out c)) corBase = c;
                }
            }
        }
    }

    // Com a pixel art, os retângulos antigos (corpo, olho, área do golpe) ficam escondidos
    protected void EsconderVisualAntigo()
    {
        if (arte == null) return;
        if (corpo != null) corpo.enabled = false;
        if (olho != null) olho.enabled = false;
        if (visualGolpe != null) visualGolpe.enabled = false;
    }

    protected virtual void Update()
    {
        if (morto) return;
        float dt = Time.deltaTime;
        if (timerFlash > 0f) timerFlash -= dt;
        AtualizarVisual(dt);
    }

    protected virtual void FixedUpdate()
    {
        if (morto) return;
        float dt = Time.fixedDeltaTime;
        noChao = ChecarChao();
        if (timerAtingido > 0f) timerAtingido -= dt;
        if (timerAtordoado > 0f) timerAtordoado -= dt;

        AtualizarGolpe(dt);

        if (timerAtingido > 0f || Atordoado) Frear(dt, 18f);
        else if (estadoGolpe == EstadoGolpe.Nenhum) Comportamento(dt);

        // durante o golpe quem acerta é o golpe (que pode levar parry), não o "encostar"
        if (danoContato > 0 && !Atordoado && estadoGolpe != EstadoGolpe.Ativo) ChecarContato();
    }

    // Cada tipo de inimigo escreve aqui o seu jeito de agir (a "IA").
    protected abstract void Comportamento(float dt);

    // ------------------------- ajudantes de movimento -------------------------
    protected bool ChecarChao()
    {
        if (rb == null || col == null) return true;
        Bounds b = col.bounds;
        return Physics2D.OverlapBox(new Vector2(b.center.x, b.min.y - 0.04f), new Vector2(b.size.x * 0.8f, 0.08f), 0f, mascaraChao) != null;
    }

    protected void Frear(float dt, float forca)
    {
        if (rb == null || rb.bodyType != RigidbodyType2D.Dynamic) return;
        Vector2 v = rb.Velocidade();
        v.x = Mathf.MoveTowards(v.x, 0f, forca * dt);
        if (voador && !Atordoado) v.y = Mathf.MoveTowards(v.y, 0f, forca * dt); // atordoado: deixa cair
        rb.DefinirVelocidade(v);
    }

    protected void Mover(float velocidade)
    {
        if (rb != null) rb.DefinirVelocidadeX(direcao * velocidade);
    }

    protected void Virar()
    {
        direcao = -direcao;
    }

    protected void OlharPara(float dx)
    {
        if (Mathf.Abs(dx) > 0.05f) direcao = dx > 0f ? 1 : -1;
    }

    protected bool ParedeAFrente()
    {
        if (col == null) return false;
        Bounds b = col.bounds;
        Vector2 origem = new Vector2(b.center.x + direcao * (b.extents.x - 0.05f), b.center.y);
        return Physics2D.Raycast(origem, new Vector2(direcao, 0f), 0.2f, mascaraChao).collider != null;
    }

    protected bool ChaoAFrente()
    {
        if (col == null) return true;
        Bounds b = col.bounds;
        Vector2 origem = new Vector2(b.center.x + direcao * (b.extents.x + 0.15f), b.min.y + 0.05f);
        return Physics2D.Raycast(origem, Vector2.down, 0.5f, mascaraChao).collider != null;
    }

    // ------------------------- GOLPE -------------------------
    protected void ComecarGolpe()
    {
        if (!temGolpe || morto || Ocupado || Atordoado) return;
        estadoGolpe = EstadoGolpe.Preparando;
        timerGolpe = golpePreparo;
        GerenciadorAudio.Tocar(Som.Aviso, 0.8f, 0.02f);
        Vector2 topo = col != null ? new Vector2(col.bounds.center.x, col.bounds.max.y + 0.3f) : (Vector2)transform.position;
        GerenciadorEfeitos.Particulas(topo, CorAviso, 6, 3f, 0.12f, 0f, 0.35f);
    }

    void AtualizarGolpe(float dt)
    {
        switch (estadoGolpe)
        {
            case EstadoGolpe.Preparando:
                timerGolpe -= dt;
                Frear(dt, 30f);
                if (timerGolpe <= 0f)
                {
                    estadoGolpe = EstadoGolpe.Ativo;
                    timerGolpe = golpeDuracao;
                    golpeAcertou = false;
                    AoAtivarGolpe();
                    GerenciadorAudio.Tocar(Som.GolpeInimigo);
                }
                break;

            case EstadoGolpe.Ativo:
                timerGolpe -= dt;
                if (!golpeAcertou && golpeCorpoACorpo) ChecarAcertoDoGolpe();
                if (timerGolpe <= 0f)
                {
                    estadoGolpe = EstadoGolpe.Recuperando;
                    timerGolpe = golpeRecuperacao;
                }
                break;

            case EstadoGolpe.Recuperando:
                timerGolpe -= dt;
                Frear(dt, 30f);
                if (timerGolpe <= 0f)
                {
                    estadoGolpe = EstadoGolpe.Nenhum;
                    AoTerminarGolpe();
                }
                break;
        }
    }

    protected virtual void AoTerminarGolpe() { }

    // O instante em que o golpe sai (depois do aviso amarelo). Padrão: um impulso para a frente.
    protected virtual void AoAtivarGolpe()
    {
        if (golpeAvanco > 0f && rb != null && rb.bodyType == RigidbodyType2D.Dynamic) rb.DefinirVelocidadeX(direcao * golpeAvanco);
    }

    Bounds AreaDoGolpe()
    {
        Vector2 centro = CentroCorpo + new Vector2(golpeDeslocamento.x * direcao, golpeDeslocamento.y);
        return new Bounds(centro, golpeTamanho);
    }

    void ChecarAcertoDoGolpe()
    {
        Jogador j = Jogador.Instancia;
        if (j == null || !j.Vivo) return;
        if (!Util2D.Sobrepoe(AreaDoGolpe(), j.Limites)) return;

        golpeAcertou = true;
        InfoDano info = new InfoDano();
        info.dano = golpeDano;
        info.origem = CentroCorpo;
        info.empurrao = 9f;
        info.podeAparar = true;
        info.naoLetal = golpeNaoLetal;
        info.atacante = this;
        j.ReceberDano(info);
    }

    void ChecarContato()
    {
        Jogador j = Jogador.Instancia;
        if (j == null || !j.Vivo || col == null) return;
        if (!Util2D.Sobrepoe(col.bounds, j.Limites, -0.08f)) return;

        InfoDano info = new InfoDano();
        info.dano = danoContato;
        info.origem = CentroCorpo;
        info.empurrao = 8f;
        info.podeAparar = false;
        j.ReceberDano(info);
    }

    // ------------------------- LEVAR DANO -------------------------
    public virtual void ReceberDano(InfoDano info)
    {
        if (morto) return;
        bool critico = Atordoado;
        int danoFinal = critico ? Mathf.CeilToInt(info.dano * multiplicadorDanoAtordoado) : info.dano;
        vida -= danoFinal;
        timerFlash = 0.09f;
        timerAtingido = tempoAtingido;
        if (pivo != null) pivo.localScale = new Vector3(1.25f, 0.8f, 1f);

        Vector2 centro = CentroCorpo;
        float lado = Mathf.Sign(centro.x - info.origem.x);
        if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
        {
            float vy = info.golpeParaBaixo ? -3f : 3f;
            rb.DefinirVelocidade(new Vector2(lado * info.empurrao / Mathf.Max(0.1f, peso), vy));
        }

        GerenciadorEfeitos.Particulas(centro, corBase, 7, 6f, 0.15f, 14f, 0.4f, new Vector2(lado, 0.4f), 120f);
        GerenciadorAudio.Tocar(Som.Acerto, 1f, 0.1f);
        HUD.Texto(centro + Vector2.up * 0.6f, critico ? "CRÍTICO " + danoFinal : danoFinal.ToString(),
                  critico ? new Color(1f, 0.85f, 0.3f) : Color.white, critico ? 1.2f : 0.9f);

        AoReceberDano(info);
        if (vida <= 0)
        {
            vida = 0;
            Morrer();
        }
    }

    protected virtual void AoReceberDano(InfoDano info) { }

    // ------------------------- LEVAR PARRY -------------------------
    public virtual void SerAparado(Vector2 posicaoDeQuemAparou)
    {
        if (morto) return;
        estadoGolpe = EstadoGolpe.Nenhum;
        timerAtordoado = tempoAtordoado;
        timerAtingido = 0f;
        Vector2 centro = CentroCorpo;
        float lado = Mathf.Sign(centro.x - posicaoDeQuemAparou.x);
        if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
            rb.DefinirVelocidade(new Vector2(lado * 6f / Mathf.Max(0.1f, peso), 2f));
        HUD.Texto(centro + Vector2.up * 1.1f, "ATORDOADO!", CorAtordoado, 1f, 1.1f);
        AoSerAparado();
    }

    protected virtual void AoSerAparado() { }

    // ------------------------- MORRER -------------------------
    protected virtual void Morrer()
    {
        morto = true;
        estadoGolpe = EstadoGolpe.Nenhum;
        Vector2 centro = CentroCorpo;
        GerenciadorEfeitos.Particulas(centro, corBase, 24, 9f, 0.22f, 14f, 0.7f);
        GerenciadorEfeitos.Particulas(centro, Color.white, 10, 6f, 0.14f, 6f, 0.35f);
        GerenciadorAudio.Tocar(Som.MorteInimigo);
        CameraSeguir.Tremer(0.22f, 0.18f);
        CriarEfeitoMorte();
        if (pontosAoMorrer > 0)
        {
            DadosJogo.AdicionarPontos(pontosAoMorrer);
            HUD.Texto(centro + Vector2.up, "+" + pontosAoMorrer, new Color(1f, 0.93f, 0.55f), 1.1f);
        }
        for (int i = 0; i < gemasAoMorrer; i++)
            Coletavel.SoltarGema(centro, new Vector2(Random.Range(-4f, 4f), Random.Range(6f, 10f)));
        Destroy(gameObject);
    }

    // O desenho "caindo derrotado" fica um pouquinho no lugar (o inimigo em si já sumiu)
    protected void CriarEfeitoMorte()
    {
        if (arte == null || !arte.Tem("morrer")) return;
        Transform t = arte.transform;
        EfeitoSprite.Criar(arte.Personagem, "morrer", t.position, t.rotation, arte.Virado, arte.Ordem, 0.45f, 0.35f);
    }

    // ------------------------- VISUAL -------------------------
    void AtualizarVisual(float dt)
    {
        if (corpo == null) return;
        if (arte != null)
        {
            AtualizarArte(dt);
            return;
        }

        Color c = corBase;
        Vector3 escalaAlvo = Vector3.one;
        if (Atordoado)
        {
            float p = (Mathf.Sin(Time.time * 18f) + 1f) * 0.5f;
            c = Color.Lerp(CorAtordoado, Color.white, p * 0.35f);
        }
        else if (estadoGolpe == EstadoGolpe.Preparando)
        {
            // AVISO: vai ficando amarelo e "carrega" o golpe
            float progresso = 1f - Mathf.Clamp01(timerGolpe / Mathf.Max(0.01f, golpePreparo));
            c = Color.Lerp(corBase, CorAviso, Mathf.Clamp01(progresso * 2f));
            if (timerGolpe < 0.12f) c = Color.Lerp(CorAviso, Color.white, 0.55f);
            escalaAlvo = new Vector3(1f - 0.12f * progresso, 1f + 0.1f * progresso, 1f);
        }
        if (timerFlash > 0f) c = Color.white;
        corpo.color = c;

        if (pivo != null) pivo.localScale = Vector3.Lerp(pivo.localScale, escalaAlvo, 1f - Mathf.Exp(-16f * dt));

        if (olho != null)
        {
            Vector2 tam = corpo.size;
            olho.transform.localPosition = new Vector3(direcao * tam.x * 0.25f, tam.y * 0.2f, 0f);
            olho.color = Atordoado ? new Color(0.3f, 0.3f, 0.5f) : new Color(1f, 0.95f, 0.8f);
        }

        if (visualGolpe != null)
        {
            bool ativo = estadoGolpe == EstadoGolpe.Ativo && golpeCorpoACorpo;
            visualGolpe.enabled = ativo;
            if (ativo)
            {
                Bounds a = AreaDoGolpe();
                visualGolpe.transform.position = new Vector3(a.center.x, a.center.y, 0f);
                visualGolpe.size = golpeTamanho;
            }
        }
    }

    // ------------------------- VISUAL com PIXEL ART -------------------------
    protected virtual void AtualizarArte(float dt)
    {
        string nome = AnimacaoAtual();
        if (!arte.Tocar(nome)) arte.TocarOu(Reserva(nome), "parado");
        float vx = rb != null ? Mathf.Abs(rb.Velocidade().x) : 0f;
        arte.velocidade = nome == "andar" ? Mathf.Clamp(vx / 2.2f, 0.6f, 1.8f) : 1f;
        arte.Virado = direcao < 0;

        // AVISO amarelo (vai atacar: dá parry!) | azul = atordoado | branco = levou golpe
        Color c = Color.white, contorno = Color.clear, flash = Color.clear;
        Vector3 escalaAlvo = Vector3.one;
        if (Atordoado)
        {
            float p = (Mathf.Sin(Time.time * 18f) + 1f) * 0.5f;
            c = Color.Lerp(new Color(0.62f, 0.72f, 1f), Color.white, p * 0.5f);
            contorno = new Color(CorAtordoado.r, CorAtordoado.g, CorAtordoado.b, 0.55f);
        }
        else if (estadoGolpe == EstadoGolpe.Preparando)
        {
            float progresso = 1f - Mathf.Clamp01(timerGolpe / Mathf.Max(0.01f, golpePreparo));
            float pulso = 0.75f + 0.25f * Mathf.Sin(Time.time * 30f);
            contorno = new Color(CorAviso.r, CorAviso.g, CorAviso.b, Mathf.Clamp01(0.4f + progresso * 1.2f) * pulso);
            c = Color.Lerp(Color.white, new Color(1f, 0.93f, 0.6f), progresso * 0.6f);
            if (timerGolpe < 0.1f) flash = new Color(1f, 0.95f, 0.6f, 0.55f);
            escalaAlvo = new Vector3(1f - 0.06f * progresso, 1f + 0.05f * progresso, 1f);
        }
        if (timerFlash > 0f) flash = new Color(1f, 1f, 1f, 0.9f);
        arte.Cor = c;
        arte.Contorno(contorno);
        arte.Flash(flash);
        if (pivo != null && AmassarArte) pivo.localScale = Vector3.Lerp(pivo.localScale, escalaAlvo, 1f - Mathf.Exp(-16f * dt));
    }

    protected virtual bool AmassarArte { get { return true; } }

    // Qual animação combina com o que o inimigo está fazendo agora
    protected virtual string AnimacaoAtual()
    {
        if (Atordoado) return "tonto";
        if (timerAtingido > 0f) return "dano";
        switch (estadoGolpe)
        {
            case EstadoGolpe.Preparando: return "preparar";
            case EstadoGolpe.Ativo: return "atacar";
            case EstadoGolpe.Recuperando: return "recuperar";
        }
        float vx = rb != null ? Mathf.Abs(rb.Velocidade().x) : 0f;
        return vx > 0.25f ? "andar" : "parado";
    }

    // Se o desenho não tiver a animação pedida, usa uma parecida
    static string Reserva(string nome)
    {
        switch (nome)
        {
            case "recuperar": return "atacar";
            case "tonto": return "dano";
            default: return "parado";
        }
    }
}
