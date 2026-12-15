using System.Collections;
using UnityEngine;

// =====================================================================
//  A ARENA DO 1º COMANDANTE — o ESPECTRO GLACIAL
//  Quando a heroína entra:
//   1. uma parede de gelo fecha a saída, o chão da arena começa a
//      CONGELAR e entra uma música de TENSÃO;
//   2. sobe uma NEBLINA... e aparecem DOIS OLHOS (os dele);
//   3. a neblina se dissipa rápido e começa a música de TERROR e AÇÃO;
//   4. o gelo prende os PÉS dela. Ele cria a LANÇA DE GELO e mira:
//      a única saída é o PARRY (ela não consegue fazer mais nada);
//   5. com o parry a lança volta nele, ela pula quebrando o gelo e a
//      luta começa. (Errou? Perde 1 coração e ele arremessa de novo.)
//  Se ela morrer, tudo volta como era (e a entrada fica mais curta).
//  Quando a fase 2 acaba vem a FALSA VITÓRIA, a porta, os cristais e a
//  VERDADEIRA FORMA (a fase 3): isso está no ArenaEspectroFase3.cs.
//  Na vitória: o gelo derrete, a nevasca acalma e... "CONTINUA...".
//  (A história para aqui por enquanto: "Continuar" no menu volta para o
//  começo das Montanhas, e dá para lutar com ele de novo.)
//  As falas ficam aqui (dá para mudar no Inspector, no objeto "Arena do Espectro").
// =====================================================================
public partial class ArenaEspectro : MonoBehaviour
{
    static readonly Color CorNomeHeroina = new Color(1f, 0.62f, 0.38f);
    static readonly Color CorGelo = new Color(0.62f, 0.86f, 1f);
    static readonly Color Amarelo = new Color(1f, 0.85f, 0.2f);

    public ChefeEspectro chefe;

    [Header("Arena (lado de dentro)")]
    public Vector2 arenaMinimo = new Vector2(272f, 15f);   // chão (y) e parede de gelo (x)
    public Vector2 arenaMaximo = new Vector2(300f, 27f);   // altura e parede da direita (x)
    [Tooltip("Passando deste x (e com os pés no chão), a cena começa")]
    public float xGatilho = 275f;

    [Header("Objetos (o construtor da fase preenche)")]
    [Tooltip("A parede de gelo que sobe e fecha a saída")]
    public GameObject paredeGelo;
    public Nevasca nevasca;

    [Header("Falas")]
    public string nomeHeroina = "Heroína";
    [TextArea(1, 3)] public string falaHeroina = "...ele está aqui.";
    [TextArea(1, 3)] public string falaEspectro = "Mais uma alma perdida na nevasca.";
    [TextArea(1, 3)] public string falaPresa = "Meus pés...! O gelo prendeu os meus pés!";
    [TextArea(1, 3)] public string falaFase2 = "Despertem... cristais.";
    [TextArea(1, 3)] public string falaDerrota = "O gelo... se parte...";
    public string textoContinua = "CONTINUA...";
    public string subtituloContinua = "o 1º comandante caiu... mas a nevasca continua";

    enum Estado { Esperando, Intro, Luta, Transformacao, Vitoria, Fim }
    Estado estado = Estado.Esperando;
    bool jaViuIntro;
    float ventoAntes;
    ChaoCongelando chao;
    NeblinaArena neblina;
    readonly System.Collections.Generic.List<GameObject> itensCriados = new System.Collections.Generic.List<GameObject>();
    AnimadorSprite olhos, gelosPes;
    Transform paredeVisual;
    Vector3 paredeVisualPos;

    void Awake()
    {
        if (chefe != null) chefe.arena = this;
        if (paredeGelo != null)
        {
            if (paredeGelo.transform.childCount > 0)
            {
                paredeVisual = paredeGelo.transform.GetChild(0);
                paredeVisualPos = paredeVisual.localPosition;
                SpriteRenderer sr = paredeVisual.GetComponent<SpriteRenderer>();
                if (sr != null && ArteCenario.Aplicar(sr, "geloMagico6", SpriteDrawMode.Tiled)) sr.color = Color.white;
            }
            paredeGelo.SetActive(false);
        }
        if (nevasca != null) ventoAntes = nevasca.ventoBase;
    }

    void Start()
    {
        GerenciadorAudio.PrepararMusicas(TrilhaCena.Tensao, TrilhaCena.Espectro, TrilhaCena.EspectroFuria, TrilhaCena.Porta, TrilhaCena.EspectroVerdadeiro);
    }

    void OnEnable()
    {
        GerenciadorJogo.AoRenascer += Resetar;
    }

    void OnDisable()
    {
        GerenciadorJogo.AoRenascer -= Resetar;
        if (ReferenceEquals(HUD.ChefeAlvo, chefe)) HUD.ChefeAlvo = null;
    }

    void Update()
    {
        if (estado != Estado.Esperando) return;
        Jogador j = Jogador.Instancia;
        if (j == null || !j.Vivo || GerenciadorJogo.Pausado || j.transform.position.x < xGatilho) return;
        if (!j.NoChao) return;
        // morreu na fase 3? a cena da transformação não repete: volta direto para a verdadeira forma
        if (transformacaoVista) StartCoroutine(EntradaFase3());
        else StartCoroutine(Entrada(jaViuIntro));
    }

    // =================================================================
    //  A ENTRADA
    // =================================================================
    IEnumerator Entrada(bool curta)
    {
        estado = Estado.Intro;
        Jogador j = Jogador.Instancia;
        j.EntrarEmCena("parado");
        j.OlharEmCena(1);
        HUD.CenaAtiva = true;
        HUD.CenaPular = -1f;
        if (HUD.Instancia != null) HUD.Instancia.mostrarControles = false;
        StartCoroutine(Animar(k => HUD.CenaFaixas = k, 0.6f));
        Enquadrar(QuadroDaEntrada());

        // 1) a parede de gelo fecha a saída, o chão congela, a música de tensão
        GerenciadorAudio.MusicaDeCena(TrilhaCena.Tensao, curta ? 0.8f : 2f);
        StartCoroutine(SubirParede());
        if (chao == null) chao = ChaoCongelando.Criar(arenaMinimo.x, arenaMaximo.x, arenaMinimo.y, 5);
        chao.Congelar(curta ? 1f : 2.8f);
        GerenciadorAudio.Tocar(Som.Congelar, 0.9f, 0f);
        if (nevasca != null) StartCoroutine(Animar(k => nevasca.ventoBase = Mathf.Lerp(ventoAntes, -9f, k), 2.5f));
        GerenciadorAudio.Tocar(Som.Vento, 0.8f, 0f);
        yield return Esperar(curta ? 0.6f : 1.4f);

        if (!curta)
        {
            // 2) a neblina sobe... e aparecem os olhos dele
            neblina = NeblinaArena.Criar(arenaMinimo + new Vector2(1f, 0f), arenaMaximo - new Vector2(1f, 0f), 12, 36);
            neblina.Subir(2f);
            GerenciadorAudio.Tocar(Som.Vento, 0.6f, 0.05f);
            yield return Esperar(2.2f);
            Vector2 o = chefe.PosicaoOlhos;
            Enquadrar(new Rect(o.x - 6.2f, o.y - 3.5f, 12.4f, 7f));
            yield return Esperar(0.9f);
            CriarOlhos(o);
            GerenciadorAudio.Tocar(Som.VozSombria, 0.7f, 0f);
            CameraSeguir.Tremer(0.15f, 0.8f);
            yield return Esperar(1.8f);
            Enquadrar(QuadroDaEntrada());
            yield return StartCoroutine(Falar(nomeHeroina, falaHeroina, CorNomeHeroina));

            // 3) a neblina se dissipa rápido... música de terror e ação
            neblina.Dissipar(0.6f);
            GerenciadorAudio.MusicaDeCena(TrilhaCena.Espectro, 0.25f);
            GerenciadorAudio.Tocar(Som.Vento, 1f, 0f);
            GerenciadorAudio.Tocar(Som.Rugido, 0.7f, 0f);
            HUD.Flash(new Color(0.7f, 0.85f, 1f, 0.55f), 0.35f);
            CameraSeguir.Tremer(0.45f, 0.5f);
            chefe.Revelar();
            ApagarOlhos();
            HUD.MostrarMensagem(chefe.nome, chefe.titulo, 2.6f, chefe.CorNome);
            yield return Esperar(0.9f);
            yield return StartCoroutine(FalarSozinho(chefe.nome, falaEspectro, 2.2f));
        }
        else
        {
            GerenciadorAudio.MusicaDeCena(TrilhaCena.Espectro, 0.4f);
            chefe.Revelar();
            HUD.Flash(new Color(0.7f, 0.85f, 1f, 0.45f), 0.3f);
            GerenciadorAudio.Tocar(Som.Rugido, 0.6f, 0f);
            HUD.MostrarMensagem(chefe.nome, chefe.titulo, 1.8f, chefe.CorNome);
            yield return Esperar(0.6f);
        }

        // 4) o gelo prende os pés dela
        CriarGeloNosPes(j);
        j.AnimacaoDeCena(j.TemAnimacao("presa") ? "presa" : "parado");
        GerenciadorAudio.Tocar(Som.Congelar, 1f, 0f);
        GerenciadorAudio.Tocar(Som.GeloQuebra, 0.4f, 0.1f);
        if (!curta) yield return StartCoroutine(FalarSozinho(nomeHeroina, falaPresa, 1.8f, CorNomeHeroina));
        else yield return Esperar(0.4f);

        // a LANÇA: só o parry salva
        HUD.ChefeAlvo = chefe;
        while (true)
        {
            Coroutine lanca = chefe.StartCoroutine(chefe.LancaDaEntrada(curta ? 1.1f : 1.5f, 10f));
            yield return Esperar(0.5f);
            // ela volta a mexer... só que presa: só dá para APARAR
            if (j.EmCena) j.SairDaCena();
            j.PrenderPes(true);
            HUD.CenaAtiva = false;
            float faixas = HUD.CenaFaixas;   // (na 2ª tentativa as faixas já sumiram)
            if (faixas > 0f) StartCoroutine(Animar(k => HUD.CenaFaixas = faixas * (1f - k), 0.4f));
            HUD.MostrarMensagem("APARE A LANÇA!", Controles.Nome(Acao.Parry) + ": PARRY na hora em que ela chegar", 2.6f, Amarelo);
            // espera ele soltar a lança...
            ProjetilGelo l = null;
            float limite = 6f;
            while (l == null && limite > 0f)
            {
                limite -= Time.deltaTime;
                l = chefe.UltimaLanca;
                yield return null;
            }
            // ...e a lança acertar alguém: ela (ou a parede) ou voltar nele com o parry
            bool aparou = false;
            limite = 4f;
            while (limite > 0f)
            {
                limite -= Time.deltaTime;
                if (chefe.LancaFoiAparada)
                {
                    aparou = true;
                    break;
                }
                if (l == null || l.Terminou) break;
                yield return null;
            }
            if (!j.Vivo) yield break;   // morreu: o renascer reinicia tudo
            yield return lanca;
            if (aparou)
            {
                limite = 1.5f;
                while (l != null && !l.Terminou && limite > 0f)
                {
                    limite -= Time.deltaTime;
                    yield return null;
                }
                break;
            }
            // errou: perdeu um coração e ele arremessa de novo
            HUD.MostrarMensagem("Ela não consegue sair do gelo!", "APARE a lança: " + Controles.Nome(Acao.Parry), 2.2f, Amarelo);
            yield return Esperar(0.9f);
        }

        // 5) ela pula quebrando o gelo... e a luta começa
        QuebrarGeloDosPes(j);
        j.PrenderPes(false);
        j.Impulsionar(new Vector2(0f, 11.5f));
        HUD.Texto(j.Centro + Vector2.up * 1.1f, "LIVRE!", CorGelo, 1.1f, 0.9f);
        if (HUD.Instancia != null) HUD.Instancia.mostrarControles = false;
        CameraDaLuta();
        yield return Esperar(0.35f);
        chefe.ComecarLuta();
        estado = Estado.Luta;
        jaViuIntro = true;
    }

    // a arena inteira (a vitória e a Tempestade Congelante)
    Rect QuadroDaArena()
    {
        return new Rect(arenaMinimo.x - 1f, arenaMinimo.y - 1.6f, arenaMaximo.x - arenaMinimo.x + 2f, arenaMaximo.y - arenaMinimo.y + 2.8f);
    }

    // a entrada: ela (perto da parede de gelo) e ele (na frente do arco), no zoom de sempre
    Rect QuadroDaEntrada()
    {
        float tam = CameraSeguir.Instancia != null && CameraSeguir.Instancia.TamanhoNormal > 0f ? CameraSeguir.Instancia.TamanhoNormal : 6.5f;
        float alt = tam * 2f, larg = alt * 16f / 9f;
        float x0 = arenaMinimo.x - 1f;
        if (chefe != null) x0 = Mathf.Max(x0, Mathf.Min(arenaMinimo.x + 2f, chefe.transform.position.x + 2.5f - larg));
        return new Rect(x0, arenaMinimo.y - 1.6f, larg, alt);
    }

    // a câmera de sempre (segue a heroína), sem sair da arena (na fase 3, um pouco mais aberta: ele é enorme)
    void CameraDaLuta()
    {
        if (CameraSeguir.Instancia == null) return;
        Rect r = QuadroDaArena();
        CameraSeguir.Instancia.LimitarArea(r.min, r.max, transformacaoVista ? TamanhoLuta3 : CameraSeguir.Instancia.TamanhoNormal);
    }

    // a Tempestade Congelante pega a arena toda: a câmera se afasta para mostrar tudo
    public void CameraAberta(bool aberta)
    {
        if (estado != Estado.Luta) return;
        if (aberta) Enquadrar(QuadroDaArena());
        else CameraDaLuta();
    }

    static void Enquadrar(Rect r)
    {
        if (CameraSeguir.Instancia != null) CameraSeguir.Instancia.Enquadrar(r.min, r.max);
    }

    IEnumerator SubirParede()
    {
        if (paredeGelo == null) yield break;
        paredeGelo.SetActive(true);
        GerenciadorAudio.Tocar(Som.Rachar, 0.9f, 0f);
        CameraSeguir.Tremer(0.35f, 0.5f);
        Collider2D c = paredeGelo.GetComponent<Collider2D>();
        Vector2 baixo = c != null ? new Vector2(c.bounds.center.x, c.bounds.min.y) : (Vector2)paredeGelo.transform.position;
        GerenciadorEfeitos.Particulas(baixo + Vector2.up * 0.3f, CorGelo, 18, 6f, 0.13f, 10f, 0.6f, Vector2.up, 70f);
        if (paredeVisual == null) yield break;
        float altura = c != null ? c.bounds.size.y : 10f;
        float t = 0f;
        while (t < 0.45f)
        {
            t += Time.deltaTime;
            paredeVisual.localPosition = Vector3.Lerp(paredeVisualPos - new Vector3(0f, altura, 0f), paredeVisualPos, Mathf.SmoothStep(0f, 1f, t / 0.45f));
            yield return null;
        }
        paredeVisual.localPosition = paredeVisualPos;
    }

    void AbrirParede(bool comEfeito)
    {
        if (paredeGelo == null || !paredeGelo.activeSelf) return;
        if (comEfeito)
        {
            Collider2D c = paredeGelo.GetComponent<Collider2D>();
            Vector2 meio = c != null ? (Vector2)c.bounds.center : (Vector2)paredeGelo.transform.position;
            for (int i = 0; i < 6; i++)
                GerenciadorEfeitos.Particulas(meio + new Vector2(0f, Random.Range(-4f, 4f)), CorGelo, 8, 6f, 0.14f, 12f, 0.8f);
            GerenciadorAudio.Tocar(Som.GeloQuebra, 1f, 0f);
        }
        paredeGelo.SetActive(false);
        if (paredeVisual != null) paredeVisual.localPosition = paredeVisualPos;
    }

    void CriarOlhos(Vector2 pos, float escala = 2.4f)
    {
        ApagarOlhos();
        GameObject g = new GameObject("Olhos na Neblina");
        g.transform.position = pos;
        g.transform.localScale = new Vector3(escala, escala, 1f);
        olhos = AnimadorSprite.Criar(g.transform, "espectro_fx", 38, GerenciadorEfeitos.MaterialPadrao);
        if (olhos != null) olhos.Tocar("olhosAbrir", true);
        StartCoroutine(OlhosPiscando());
    }

    IEnumerator OlhosPiscando()
    {
        while (olhos != null && !olhos.Terminou) yield return null;
        if (olhos != null) olhos.Tocar("olhos", true);
    }

    void ApagarOlhos()
    {
        if (olhos != null) Destroy(olhos.transform.parent.gameObject);
        olhos = null;
    }

    void CriarGeloNosPes(Jogador j)
    {
        ApagarGeloDosPes();
        GameObject g = new GameObject("Gelo nos Pes");
        Vector2 pes = new Vector2(j.transform.position.x, j.Limites.min.y);
        g.transform.position = pes;
        gelosPes = AnimadorSprite.Criar(g.transform, "espectro_fx", 26, GerenciadorEfeitos.MaterialPadrao);
        if (gelosPes != null) gelosPes.Tocar("pesCongelar", true);
        else Util2D.CriarRetangulo("Gelo", g.transform, new Vector2(0.7f, 0.3f), new Color(0.6f, 0.85f, 1f, 0.9f), 26, new Vector3(0f, 0.15f, 0f));
        GerenciadorEfeitos.Particulas(pes + Vector2.up * 0.2f, CorGelo, 14, 3f, 0.1f, 2f, 0.6f, Vector2.up, 140f);
        StartCoroutine(GeloPresoDepois());
    }

    IEnumerator GeloPresoDepois()
    {
        while (gelosPes != null && gelosPes.Atual == "pesCongelar" && !gelosPes.Terminou) yield return null;
        if (gelosPes != null && gelosPes.Atual == "pesCongelar") gelosPes.Tocar("pesPresos", true);
    }

    void QuebrarGeloDosPes(Jogador j)
    {
        Vector2 pes = new Vector2(j.transform.position.x, j.Limites.min.y);
        if (gelosPes != null)
        {
            Transform g = gelosPes.transform.parent;
            gelosPes.Tocar("pesQuebrar", true);
            Destroy(g.gameObject, 1f);
            gelosPes = null;
        }
        GerenciadorEfeitos.Particulas(pes + Vector2.up * 0.25f, CorGelo, 22, 7f, 0.13f, 14f, 0.6f, Vector2.up, 150f);
        GerenciadorEfeitos.Particulas(pes + Vector2.up * 0.25f, Color.white, 10, 5f, 0.09f, 10f, 0.4f, Vector2.up, 120f);
        GerenciadorAudio.Tocar(Som.GeloQuebra, 1f, 0f);
        CameraSeguir.Tremer(0.25f, 0.2f);
    }

    void ApagarGeloDosPes()
    {
        if (gelosPes != null) Destroy(gelosPes.transform.parent.gameObject);
        gelosPes = null;
    }

    // =================================================================
    //  CHAMADOS PELO ESPECTRO
    // =================================================================
    public void ChefeEntrouNaFase2()
    {
        GerenciadorAudio.MusicaDeCena(TrilhaCena.EspectroFuria, 0.6f);
        HUD.Flash(new Color(0.8f, 0.95f, 1f, 0.7f), 0.3f);
        HUD.MostrarMensagem("DESPERTAR GLACIAL", "ele ficou mais rápido... e aprendeu golpes novos!", 3f, new Color(0.6f, 0.9f, 1f));
        if (chefe != null) StartCoroutine(FalarSozinho(chefe.nome, falaFase2, 1.8f));
        if (chao != null) chao.CongelarJa();
        // dois corações caem para ajudar
        float meio = (arenaMinimo.x + arenaMaximo.x) * 0.5f;
        itensCriados.Add(Coletavel.Criar(Coletavel.Tipo.Coracao, new Vector2(meio - 9f, arenaMinimo.y + 0.8f)).gameObject);
        itensCriados.Add(Coletavel.Criar(Coletavel.Tipo.Coracao, new Vector2(meio + 9f, arenaMinimo.y + 0.8f)).gameObject);
    }

    public void ChefeCaindo()
    {
        if (chefe == null) return;
        if (transformacaoVista) StartCoroutine(FalarSozinho(chefe.nome, falaDerrota3, 2.6f, CorVerdadeira));
        else StartCoroutine(FalarSozinho(chefe.nome, falaDerrota, 2.2f));
    }

    public void ChefeDerrotado(Vector2 posicao)
    {
        if (estado == Estado.Vitoria || estado == Estado.Fim) return;
        estado = Estado.Vitoria;
        StartCoroutine(Vitoria());
    }

    IEnumerator Vitoria()
    {
        HUD.ChefeAlvo = null;
        GerenciadorAudio.PararMusica(2f);
        if (estrutura != null) estrutura.Quebrar();
        estrutura = null;
        StartCoroutine(Animar(k => PortalAlfa(0.5f * (1f - k)), 2.5f));
        yield return Esperar(1.3f);
        GerenciadorAudio.Tocar(Som.Sucesso, 1f, 0f);
        string nome = chefe != null ? chefe.nome : "O COMANDANTE";
        HUD.MostrarMensagem("VITÓRIA!", nome + " foi derrotado!", 4f, new Color(1f, 0.85f, 0.3f));
        // o gelo derrete, a parede se quebra e a nevasca acalma
        Enquadrar(QuadroDaArena());
        if (chao != null) chao.Derreter(3f);
        AbrirParede(true);
        if (neblina != null) neblina.Dissipar(2f);
        if (nevasca != null)
        {
            float de = nevasca.ventoBase;
            StartCoroutine(Animar(k => nevasca.ventoBase = Mathf.Lerp(de, ventoAntes, k), 3f));
        }
        yield return Esperar(4.5f);
        yield return StartCoroutine(Continua());
    }

    // Fim do que existe por enquanto: tela preta -> "CONTINUA..." -> menu
    IEnumerator Continua()
    {
        estado = Estado.Fim;
        Jogador j = Jogador.Instancia;
        if (j != null)
        {
            j.EntrarEmCena("parado");
            j.FisicaDeCena(false);
        }
        HUD.CenaAtiva = true;
        HUD.CenaPular = -1f;
        yield return StartCoroutine(Animar(k => HUD.CenaFaixas = k, 0.6f));
        yield return StartCoroutine(Animar(k => HUD.CenaPreto = k, 1.6f));
        yield return Esperar(0.6f);
        HUD.CenaTitulo = textoContinua;
        HUD.CenaSubtitulo = subtituloContinua;
        yield return StartCoroutine(Animar(k => HUD.CenaTituloAlfa = k, 1.5f));
        float t = 0f;
        while (t < 5f && !(t > 0.8f && Avancar()))
        {
            t += Time.deltaTime;
            yield return null;
        }
        yield return StartCoroutine(Animar(k => HUD.CenaTituloAlfa = 1f - k, 0.8f));
        Salvamento.IrParaMenu();
    }

    // =================================================================
    //  ELA MORREU: tudo volta como era antes da luta
    // =================================================================
    void Resetar()
    {
        if (estado != Estado.Intro && estado != Estado.Luta && estado != Estado.Transformacao) return;
        StopAllCoroutines();
        // a cena da transformação só acontece UMA vez por batalha: depois dela, ele espera já na verdadeira forma
        if (chefe != null)
        {
            if (transformacaoVista) chefe.ResetarParaFase3();
            else chefe.Resetar();
        }
        if (estrutura != null) estrutura.Sumir();
        estrutura = null;
        ApagarPortal();
        if (HUD.EscolhaAtiva) HUD.ZerarEscolha();
        HUD.CenaEscuro = 0f;
        ApagarOlhos();
        ApagarGeloDosPes();
        if (neblina != null) neblina.Apagar();
        neblina = null;
        if (chao != null) chao.Zerar();
        for (int i = 0; i < itensCriados.Count; i++)
            if (itensCriados[i] != null) Destroy(itensCriados[i]);
        itensCriados.Clear();
        AbrirParede(false);
        if (nevasca != null) nevasca.ventoBase = ventoAntes;
        HUD.ChefeAlvo = null;
        HUD.CenaAtiva = false;
        HUD.CenaFaixas = 0f;
        GerenciadorAudio.VoltarMusicaDaFase(1.2f);
        if (CameraSeguir.Instancia != null) CameraSeguir.Instancia.Restaurar(false);
        jaViuIntro = true;
        estado = Estado.Esperando;
    }

    // =================================================================
    //  FALAS
    // =================================================================
    // Fala com a caixa de diálogo (E / pulo avança)
    IEnumerator Falar(string nome, string texto, Color corNome, float letrasPorSegundo = 30f)
    {
        if (string.IsNullOrEmpty(texto)) yield break;
        yield return null;
        string rodape = Controles.Nome(Acao.Interagir) + ": continuar";
        float t = 0f;
        while (true)
        {
            if (!GerenciadorJogo.Pausado) t += Time.deltaTime;
            int letras = Mathf.Min(texto.Length, Mathf.FloorToInt(t * letrasPorSegundo));
            bool completo = letras >= texto.Length;
            string mostrar = completo ? texto : texto.Substring(0, letras) + "<color=#00000000>" + texto.Substring(letras) + "</color>";
            HUD.DialogoCena(nome, mostrar, completo ? rodape : "", corNome);
            if (Avancar())
            {
                if (!completo) t = texto.Length / letrasPorSegundo + 1f;
                else break;
            }
            yield return null;
        }
        yield return null;
    }

    // Fala que some sozinha (no meio da ação)
    IEnumerator FalarSozinho(string nome, string texto, float duracao, Color? cor = null)
    {
        if (string.IsNullOrEmpty(texto)) yield break;
        float t = 0f;
        Color c = cor ?? new Color(0.62f, 0.86f, 1f);
        while (t < duracao)
        {
            if (!GerenciadorJogo.Pausado) t += Time.deltaTime;
            int letras = Mathf.Min(texto.Length, Mathf.FloorToInt(t * 32f));
            string mostrar = letras >= texto.Length ? texto : texto.Substring(0, letras) + "<color=#00000000>" + texto.Substring(letras) + "</color>";
            HUD.DialogoCena(nome, mostrar, "", c);
            yield return null;
        }
    }

    static bool Avancar()
    {
        return !GerenciadorJogo.Pausado && (Controles.InteragirPressionado || Controles.PuloPressionado);
    }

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
