using System.Collections;
using UnityEngine;

// =====================================================================
//  O ESPECTRO GLACIAL — FASE 3: A VERDADEIRA FORMA
//  (continuação do ChefeEspectro.cs: "partial class")
//  Depois da falsa vitória, a ArenaEspectro faz a cena da transformação e
//  ele volta ENORME: a coroa de cristais (um halo quebrado), os ombros de
//  cristal, as correntes, o manto rasgado e a garra. Barra de vida nova.
//
//  Brilhou AMARELO  = dá PARRY (K)
//  Brilhou VERMELHO = NÃO dá parry: pule ou passe com o DASH (L)
//
//  10. Lâmina Glacial ....... a garra varre com uma lâmina de gelo enorme
//                              (AMARELA: aparar ATORDOA)... e a segunda vira
//                              uma ONDA DE GELO que corre pelo chão (VERMELHA)
//  11. Esfera Glacial ....... concentra a energia e solta uma esfera que segue
//                              você (AMARELA: o parry devolve). Se não aparar,
//                              ela explode em estilhaços (VERMELHOS)
//  12. Lança Cristalina ..... cria a lança na garra e arremessa em linha reta
//                              (AMARELA: o parry devolve). Com pouca vida: 2 lanças
//  13. Criação de Cristais .. cristais enormes saem do chão embaixo de você
//                              (VERMELHOS) e cristais em volta dele voam (AMARELOS)
//  14. Teleporte ............ vira partículas congeladas e aparece atrás de
//                              você com a lâmina (AMARELA: aparar atordoa)
//  15. Investida ............ corre pela arena com o manto puxado para trás (VERMELHA)
//  16. Tempestade Final ..... (com metade da vida) ondas de cristais enormes
//                              na arena inteira, com buracos (VERMELHA)
// =====================================================================
public partial class ChefeEspectro
{
    [Header("Fase 3 - a verdadeira forma")]
    public int vidaFase3 = 45;
    public string tituloFase3 = "a Verdadeira Forma";
    [Tooltip("Na fase 3 tudo fica esta quantidade de vezes mais rápido")]
    public float aceleracaoFase3 = 1.45f;

    bool fase3, tempestadeLiberada;
    float barraFase3 = 1f, timerFaisca;
    Color corRevelacao = Color.white;
    AnimadorSprite base3, aura3;
    Transform pivoChao;

    // a garra para a frente (onde a esfera se forma)
    Vector2 PontoDaMagia
    {
        get { return new Vector2(transform.position.x + 1.95f * direcao, ChaoY + AlturaFlutuar + alturaExtra + bob + 1.85f); }
    }

    // ------------------------------------------------------------------ as camadas do chão (a base de cristais e o círculo mágico)
    void CriarArteFase3()
    {
        if (pivoChao != null) return;
        GameObject g = new GameObject("Pivo do Chao (fase 3)");
        g.transform.SetParent(transform, false);
        pivoChao = g.transform;
        aura3 = AnimadorSprite.Criar(pivoChao, "espectro3_fx", 10, GerenciadorEfeitos.MaterialPadrao);
        if (aura3 != null)
        {
            aura3.Tocar("aura3", true);
            aura3.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        }
        base3 = AnimadorSprite.Criar(pivoChao, "espectro3", 11, GerenciadorEfeitos.MaterialPadrao);
        if (base3 != null) base3.Tocar("base", true);
        MostrarFase3(false);
    }

    void MostrarFase3(bool v)
    {
        if (aura3 != null) aura3.Mostrar(v);
        if (base3 != null) base3.Mostrar(v);
    }

    void AtualizarFase3(float dt)
    {
        if (pivoChao != null) pivoChao.localPosition = new Vector3(0f, ChaoY - transform.position.y, 0f);
        if (base3 != null && arte != null) base3.Virado = arte.Virado;
        // faíscas de gelo subindo em volta dele
        if ((estado == Estado.Lutando || estado == Estado.Atordoado) && !sumido)
        {
            timerFaisca -= dt;
            if (timerFaisca <= 0f)
            {
                timerFaisca = 0.08f;
                Vector2 p = new Vector2(transform.position.x + Random.Range(-1.5f, 1.5f), ChaoY + Random.Range(0.2f, 2.9f));
                GerenciadorEfeitos.Particulas(p, Random.value < 0.6f ? CorGelo : Color.white, 1, 0.8f, 0.07f, -1.5f, 0.6f, Vector2.up, 40f);
            }
        }
        Color c = Color.white;
        if (estado == Estado.Revelacao) c = corRevelacao;
        else if (estado == Estado.Morto) c = new Color(1f, 1f, 1f, 1f - apagar);
        if (base3 != null) base3.Cor = c;
        if (aura3 != null) aura3.Cor = new Color(1f, 1f, 1f, estado == Estado.Revelacao ? corRevelacao.r * corRevelacao.a : c.a);
    }

    // ------------------------------------------------------------------ A CENA (chamado pela ArenaEspectro)
    // Os restos da fase 2 (a capa caída) somem devagar
    public void ApagarRestos(float duracao)
    {
        StartCoroutine(Apagando(duracao));
    }

    IEnumerator Apagando(float duracao)
    {
        float t = 0f;
        while (t < duracao)
        {
            t += Time.deltaTime;
            apagar = Mathf.Clamp01(t / duracao);
            yield return null;
        }
        apagar = 1f;
        if (estado == Estado.FalsaMorte) Mostrar(false);
    }

    // Prepara a verdadeira forma (escondida) no lugar onde ele caiu: vida nova, arte nova
    public void PrepararFase3(float x)
    {
        PararTudo();
        LimparPerigos();
        CriarArteFase3();
        fase2 = true;
        fase3 = true;
        vida = vidaFase3;
        barraFase3 = 0f;
        vel = aceleracaoFase3;
        tempestadeLiberada = false;
        ultimoAtaque = -1;
        baralho.Clear();
        estado = Estado.Revelacao;
        sumido = false;
        apagar = 0f;
        alturaExtra = alturaExtraAlvo = 0f;
        if (arena != null) x = Mathf.Clamp(x, arena.arenaMinimo.x + 2.2f, arena.arenaMaximo.x - 2.2f);
        transform.position = new Vector3(x, transform.position.y, transform.position.z);
        OlharParaJogador();
        if (arte != null)
        {
            arte.TrocarPersonagem("espectro3");
            arte.Tocar("parado", true);
            arte.Contorno(Color.clear);
            arte.Flash(Color.clear);
        }
        poseFixa = null;
        col.enabled = false;
        CorDaRevelacao(new Color(0f, 0f, 0f, 0f));
        MostrarFase3(false);
        AtualizarCaixa();
    }

    // A cor dele na revelação: preto = silhueta | o alfa = aparecendo | branco = iluminado
    public void CorDaRevelacao(Color c)
    {
        corRevelacao = c;
        Mostrar(c.a > 0.01f);
        if (arte != null) arte.Cor = c;
    }

    // os cristais do chão embaixo dele (surgindo) e o círculo mágico
    public void MostrarBaseFase3(bool surgindo)
    {
        if (base3 == null) return;
        base3.Mostrar(true);
        base3.Tocar(surgindo ? "baseSurgir" : "base", true);
        if (surgindo) StartCoroutine(BaseDepoisDeSurgir());
    }

    IEnumerator BaseDepoisDeSurgir()
    {
        while (base3 != null && base3.Atual == "baseSurgir" && !base3.Terminou) yield return null;
        if (base3 != null && base3.Atual == "baseSurgir") base3.Tocar("base", true);
    }

    public void MostrarAura(bool v)
    {
        if (aura3 != null) aura3.Mostrar(v);
    }

    // A arena escolhe a pose (a apresentação, abrindo o manto). null = volta ao normal
    public void Apresentar(string anim)
    {
        poseFixa = anim;
        if (arte != null && anim != null) arte.TocarOu(anim, "parado", true);
    }

    public bool PoseTerminou { get { return arte == null || arte.Terminou; } }

    // A barra de vida nova enchendo (0..1)
    public void EncherBarra(float k)
    {
        barraFase3 = Mathf.Clamp01(k);
    }

    // Começa a luta da fase 3 (o jogador já tem o controle)
    public void ComecarFase3()
    {
        if (!fase3 || estado == Estado.Morto) return;
        StopAllCoroutines();
        CorDaRevelacao(Color.white);
        Mostrar(true);
        MostrarFase3(true);
        if (base3 != null && base3.Atual != "base") base3.Tocar("base", true);
        col.enabled = true;
        barraFase3 = 1f;
        estado = Estado.Lutando;
        Pose(null);
        baralho.Clear();
        baralho.Add(10);   // começa pela Lâmina Glacial (mostra o parry)
        StartCoroutine(Cerebro());
    }

    // A heroína morreu na fase 3: ele espera (escondido) JÁ na verdadeira forma — a cena da transformação não repete
    public void ResetarParaFase3()
    {
        PararTudo();
        LimparPerigos();
        CriarArteFase3();
        estado = Estado.Inativo;
        fase2 = true;
        fase3 = true;
        vida = vidaFase3;
        barraFase3 = 1f;
        vel = aceleracaoFase3;
        tempestadeLiberada = false;
        ultimoAtaque = -1;
        baralho.Clear();
        sumido = false;
        alturaExtra = alturaExtraAlvo = 0f;
        apagar = 0f;
        transform.position = posInicial;
        direcao = -1;
        timerAviso = timerFlash = timerDano = 0f;
        corRevelacao = Color.white;
        poseFixa = null;
        if (arte != null)
        {
            arte.TrocarPersonagem("espectro3");
            arte.Cor = Color.white;
            arte.Tocar("parado", true);
        }
        col.enabled = true;
        Mostrar(false);
        MostrarFase3(false);
    }

    // A volta depois de morrer na fase 3: ele surge das partículas de gelo (sem a cena inteira)
    public IEnumerator SurgirFase3()
    {
        estado = Estado.Revelacao;
        OlharParaJogador();
        CorDaRevelacao(Color.white);
        MostrarBaseFase3(true);
        MostrarAura(true);
        Apresentar("teleporteSurgir");
        GerenciadorAudio.Tocar(Som.Surgir, 0.8f, 0f);
        EfeitoSprite.Criar("espectro_fx", "colunaGelo", new Vector3(transform.position.x, ChaoY, 0f), Quaternion.identity, false, 25, 0.05f, 0.25f);
        float t = 0f;
        while (!PoseTerminou && t < 1f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        Apresentar("apresentacaoFim");
        GerenciadorAudio.Tocar(Som.Rugido, 0.8f, 0f);
        CameraSeguir.Tremer(0.4f, 0.6f);
        yield return Esperar(0.9f);
        Apresentar("apresentacaoVolta");
        yield return Esperar(0.35f);
        Apresentar(null);
    }

    // ------------------------------------------------------------------ vida (a Tempestade Final com metade da vida)
    void ConferirFase3()
    {
        if (tempestadeLiberada || vida > vidaFase3 / 2) return;
        tempestadeLiberada = true;
        baralho.Insert(0, 16);
        HUD.MostrarMensagem("TEMPESTADE FINAL", "ele está furioso...", 2.4f, CorNome);
    }

    // ------------------------------------------------------------------ A DERROTA DE VERDADE: a forma física se destrói
    IEnumerator RotinaDerrota3()
    {
        alturaExtraAlvo = 0f;
        col.enabled = false;
        poseFixa = null;
        if (arte != null) arte.Tocar("morrer", true);
        if (base3 != null) base3.Tocar("baseSumir", true);
        if (aura3 != null) aura3.Mostrar(false);
        GerenciadorEfeitos.Hitstop(0.35f);
        HUD.Flash(new Color(0.8f, 0.95f, 1f, 0.9f), 0.35f);
        CameraSeguir.Tremer(0.7f, 0.8f);
        GerenciadorAudio.Tocar(Som.VozSombria, 1f, 0f);
        GerenciadorAudio.Tocar(Som.Congelar, 1f, 0f);
        if (arena != null) arena.ChefeCaindo();
        Vector2 c = CentroCorpo;
        float t = 0f;
        while (arte != null && !arte.Terminou && t < 1f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        // os fragmentos de gelo e a energia se dissipando
        if (arte != null) arte.Tocar("morrer2", true);
        GerenciadorAudio.Tocar(Som.ExplosaoGelo, 0.9f, 0f);
        GerenciadorAudio.Tocar(Som.Estilhacar, 1f, 0f);
        EfeitoSprite ex = EfeitoSprite.Criar("espectro3_fx", "explosaoGelo", c, Quaternion.identity, false, 36, 0f, 0.25f);
        if (ex != null) ex.transform.localScale = Vector3.one * 1.6f;
        for (int k = 0; k < 3; k++)
            EfeitoSprite.Criar("espectro_fx", "estilhacos", c + Random.insideUnitCircle * 1.2f, Quaternion.identity, false, 30, 0f, 0.2f);
        GerenciadorEfeitos.Particulas(c, CorGelo, 50, 12f, 0.2f, 9f, 1.1f);
        GerenciadorEfeitos.Particulas(c, Color.white, 26, 8f, 0.13f, 6f, 0.9f);
        GerenciadorEfeitos.Hitstop(0.18f);
        HUD.Flash(new Color(1f, 1f, 1f, 0.95f), 0.4f);
        CameraSeguir.Tremer(0.9f, 0.7f);
        DadosJogo.AdicionarPontos(pontosAoDerrotar);
        HUD.Texto(c + Vector2.up * 1.8f, "+" + pontosAoDerrotar, new Color(1f, 0.9f, 0.4f), 1.4f, 1.5f);
        if (arena != null) arena.ChefeDerrotado(c);
        t = 0f;
        while (t < 2.6f)
        {
            t += Time.deltaTime;
            if (Random.value < Time.deltaTime * 30f)
                GerenciadorEfeitos.Particulas(c + new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(-1.4f, 1.2f)), Random.value < 0.5f ? CorGelo : Color.white,
                                              1, 1.5f, 0.09f, -2.5f, 0.9f, Vector2.up, 40f);
            yield return null;
        }
        Mostrar(false);
        MostrarFase3(false);
    }

    // ------------------------------------------------------------------ CÉREBRO DA FASE 3
    IEnumerator CerebroFase3()
    {
        yield return StartCoroutine(Rodear(0.4f));
        while (true)
        {
            int a = ProximoAtaque3();
            ultimoAtaque = a;
            switch (a)
            {
                case 10: yield return StartCoroutine(LaminaGlacial()); break;
                case 11: yield return StartCoroutine(EsferaGlacialAtaque()); break;
                case 12: yield return StartCoroutine(LancaCristalina()); break;
                case 13: yield return StartCoroutine(CriacaoDeCristais()); break;
                case 14: yield return StartCoroutine(TeleporteGlacial()); break;
                case 15: yield return StartCoroutine(InvestidaGlacial()); break;
                default: yield return StartCoroutine(TempestadeFinal()); break;
            }
            Pose(null);
            golpeVermelho = false;
            yield return StartCoroutine(Rodear(Random.Range(0.25f, 0.5f)));
        }
    }

    int ProximoAtaque3()
    {
        if (baralho.Count == 0)
        {
            for (int i = 10; i <= 15; i++) baralho.Add(i);
            if (tempestadeLiberada) baralho.Add(16);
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

    // ------------------------------------------------------------------ 10. LÂMINA GLACIAL (+ a onda de gelo)
    IEnumerator LaminaGlacial()
    {
        yield return StartCoroutine(Aproximar(2.7f, 1.3f));
        // a 1ª: AMARELA (aparar atordoa)
        yield return StartCoroutine(Lamina(0.55f, true, false, 0.15f));
        // a 2ª: a lâmina desce até o chão e vira uma ONDA DE GELO (VERMELHA)
        yield return StartCoroutine(Lamina(0.42f, false, true, 0.65f));
    }

    IEnumerator Lamina(float preparo, bool atordoa, bool onda, float recuperacao)
    {
        OlharParaJogador();
        Pose("golpePreparar", true);
        Avisar(onda, preparo / vel);
        float total = preparo / vel, t = total;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            if (t > total * 0.4f) OlharParaJogador();
            yield return null;
        }
        Pose("golpe", true);
        Vector3 pl = new Vector3(transform.position.x + 0.9f * direcao, ChaoY + AlturaFlutuar + alturaExtra + 1.55f, 0f);
        EfeitoSprite.Criar("espectro3_fx", "laminaGlacial", pl, Quaternion.identity, direcao < 0, 26, 0f, 0.12f);
        GerenciadorAudio.Tocar(Som.GolpeInimigo, 1f, 0.05f);
        GerenciadorAudio.Tocar(Som.Espada, 0.65f, 0.1f);
        CameraSeguir.Tremer(0.15f, 0.15f);
        golpeOffset = new Vector2(2.0f, 1.55f);
        golpeTamanho = new Vector2(3.2f, 3.3f);
        golpeVermelho = onda;
        golpeAtivo = true;
        golpeConsumido = false;
        atordoaSeAparado = atordoa;
        if (onda)
        {
            float minX = arena != null ? arena.arenaMinimo.x : transform.position.x - 15f;
            float maxX = arena != null ? arena.arenaMaximo.x : transform.position.x + 15f;
            Registrar(OndaDeGelo.Criar(new Vector2(transform.position.x + 1.6f * direcao, ChaoY), direcao, 9.5f * vel, danoVermelho, minX, maxX).gameObject);
        }
        t = 0.16f;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            Mover(direcao * 6f * Time.deltaTime);
            yield return null;
        }
        golpeAtivo = false;
        golpeVermelho = false;
        golpeOffset = new Vector2(1.25f, 0.95f);
        golpeTamanho = new Vector2(2.1f, 1.9f);
        Pose("golpeRecuperar", true);
        yield return Esperar(recuperacao);
    }

    // ------------------------------------------------------------------ 11. ESFERA GLACIAL
    IEnumerator EsferaGlacialAtaque()
    {
        yield return StartCoroutine(Afastar(5f, 0.6f));
        OlharParaJogador();
        Pose("magiaPreparar", true);
        yield return Esperar(0.4f);
        Pose("magiaSegurar", true);
        EsferaGlacial e = EsferaGlacial.Criar(this, PontoDaMagia);
        Registrar(e.gameObject);
        float t = 0f, carga = 0.95f / vel;
        bool avisou = false;
        while (t < carga && e != null)
        {
            t += Time.deltaTime;
            OlharParaJogador();
            e.Segurar(PontoDaMagia);
            if (!avisou && t > carga - 0.45f / vel)
            {
                avisou = true;
                Avisar(false, 0.45f / vel);
            }
            yield return null;
        }
        Pose("magiaSoltar", true);
        if (e != null) e.Lancar(AlvoNoJogador(), 6.5f * vel, vida <= vidaFase3 / 2 ? 10 : 8);
        CameraSeguir.Tremer(0.12f, 0.15f);
        yield return Esperar(0.6f);
    }

    // ------------------------------------------------------------------ 12. LANÇA CRISTALINA
    IEnumerator LancaCristalina()
    {
        yield return StartCoroutine(Afastar(5f, 0.6f));
        int quantas = vida <= vidaFase3 / 2 ? 2 : 1;
        for (int n = 0; n < quantas; n++)
        {
            OlharParaJogador();
            Pose("lancaCriar", true);
            yield return Esperar(n == 0 ? 0.4f : 0.22f);
            Pose("lancaSegurar", true);
            lancaNaMao = ProjetilGelo.Criar(this, ProjetilGelo.Tipo.Lanca3, true, PontoDaLanca, 90f);
            Registrar(lancaNaMao.gameObject);
            float mira = (n == 0 ? 0.85f : 0.55f) / vel, t = 0f;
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
            Pose("lancaArremessar", true);
            if (lancaNaMao != null) lancaNaMao.Lancar(AlvoNoJogador(), 19f);
            lancaNaMao = null;
            CameraSeguir.Tremer(0.12f, 0.12f);
            yield return Esperar(0.3f);
        }
        Pose("golpeRecuperar", true);
        yield return Esperar(0.5f);
    }

    // ------------------------------------------------------------------ 13. CRIAÇÃO DE CRISTAIS
    IEnumerator CriacaoDeCristais()
    {
        OlharParaJogador();
        Pose("cristaisInvocar", true);
        Avisar(true, 0.6f / vel);
        GerenciadorAudio.Tocar(Som.VozSombria, 0.6f, 0f);
        yield return Esperar(0.45f);
        Pose("cristaisSegurar", true);
        // 1) os cristais enormes saem do chão: embaixo dela, depois dos lados (VERMELHOS)
        Jogador j = Jogador.Instancia;
        float px = j != null ? j.Centro.x : transform.position.x + 3f * direcao;
        for (int k = 0; k < 3; k++)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                if (k == 0 && s > 0) continue;
                float x = px + (k == 0 ? 0f : s * 1.9f * k);
                if (!DentroDaArena(x, 0.8f)) continue;
                Registrar(EstacaDeGelo.CriarGrande(new Vector2(x, ChaoY), 0.65f / vel, 0.5f, danoVermelho).gameObject);
            }
            GerenciadorAudio.Tocar(Som.CristalSobe, 0.7f, 0.1f);
            yield return Esperar(0.32f);
        }
        // 2) cristais em volta dele, que voam um por um (AMARELOS: o parry devolve)
        cristaisNaMao.Clear();
        int n = 6;
        for (int k = 0; k < n; k++)
        {
            ProjetilGelo c = ProjetilGelo.Criar(this, ProjetilGelo.Tipo.Cristal, true, Orbita(k, n, 0f), 360f * k / n);
            cristaisNaMao.Add(c);
            Registrar(c.gameObject);
        }
        float giro = 0f, t = 0f;
        while (t < 0.7f / vel)
        {
            t += Time.deltaTime;
            giro += Time.deltaTime * 150f;
            Girar(n, giro);
            yield return null;
        }
        for (int k = 0; k < n; k++)
        {
            ProjetilGelo c = cristaisNaMao[k];
            OlharParaJogador();
            if (c != null) c.Lancar(AlvoNoJogador(), 14f * vel);
            float espera = 0.28f / vel;
            while (espera > 0f)
            {
                espera -= Time.deltaTime;
                giro += Time.deltaTime * 150f;
                Girar(n, giro);
                yield return null;
            }
        }
        cristaisNaMao.Clear();
        Pose("golpeRecuperar", true);
        yield return Esperar(0.55f);
    }

    // ------------------------------------------------------------------ 14. TELEPORTE
    IEnumerator TeleporteGlacial()
    {
        OlharParaJogador();
        Pose("teleporteSumir", true);
        GerenciadorAudio.Tocar(Som.Congelar, 0.7f, 0.05f);
        GerenciadorAudio.Tocar(Som.Teleporte, 0.6f, 0.05f);
        float t = 0f;
        while (arte != null && !arte.Terminou && t < 0.7f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        sumido = true;
        Mostrar(false);
        MostrarFase3(false);
        col.enabled = false;
        GerenciadorEfeitos.Particulas(CentroCorpo, CorGelo, 24, 5f, 0.12f, -3f, 0.8f, Vector2.up, 120f);
        yield return Esperar(0.4f);
        // reaparece atrás dela (ou do outro lado, se atrás não couber)
        Jogador j = Jogador.Instancia;
        float x = transform.position.x;
        if (j != null)
        {
            float atras = -j.Direcao;
            x = j.Centro.x + atras * 2.6f;
            if (!DentroDaArena(x, 1.6f)) x = j.Centro.x - atras * 2.6f;
            if (arena != null) x = Mathf.Clamp(x, arena.arenaMinimo.x + 1.6f, arena.arenaMaximo.x - 1.6f);
        }
        EfeitoSprite col1 = EfeitoSprite.Criar("espectro_fx", "colunaGelo", new Vector3(x, ChaoY, 0f), Quaternion.identity, false, 25, 0.05f, 0.25f);
        if (col1 != null) col1.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
        GerenciadorAudio.Tocar(Som.Surgir, 0.8f, 0.05f);
        yield return Esperar(0.25f);
        transform.position = new Vector3(x, transform.position.y, transform.position.z);
        OlharParaJogador();
        sumido = false;
        col.enabled = true;
        Mostrar(true);
        MostrarFase3(true);
        Pose("teleporteSurgir", true);
        yield return Esperar(0.3f);
        // a lâmina na hora (AMARELA: aparar atordoa)
        yield return StartCoroutine(Lamina(0.32f, true, false, 0.55f));
    }

    // ------------------------------------------------------------------ 15. INVESTIDA (correndo)
    IEnumerator InvestidaGlacial()
    {
        OlharParaJogador();
        Pose("correr", true);
        Avisar(true, 0.6f / vel);
        yield return Esperar(0.6f);
        investindo = true;
        GerenciadorAudio.Tocar(Som.Dash, 1f, 0.05f);
        GerenciadorAudio.Tocar(Som.VozSombria, 0.4f, 0.1f);
        float limite = 2.4f, rastro = 0f;
        while (limite > 0f)
        {
            limite -= Time.deltaTime;
            Mover(direcao * 12.5f * vel * Time.deltaTime);
            rastro -= Time.deltaTime;
            if (rastro <= 0f)
            {
                rastro = 0.04f;
                Sprite sil = arte != null && arte.Visivel ? arte.SilhuetaAtual : null;
                if (sil != null)
                    GerenciadorEfeitos.FantasmaSprite(sil, arte.transform.position, Quaternion.identity, arte.transform.lossyScale, direcao < 0,
                                                      new Color(0.4f, 0.55f, 1f, 0.4f), 0.25f, 11);
                // o gelo que fica para trás
                GerenciadorEfeitos.Particulas(new Vector2(transform.position.x - direcao * 1.2f, ChaoY + Random.Range(0.2f, 2.4f)), CorGelo, 2, 2f, 0.1f, 3f, 0.5f);
            }
            if (!DentroDaArena(transform.position.x + direcao * 1.4f, 0f)) break;
            yield return null;
        }
        investindo = false;
        GerenciadorAudio.Tocar(Som.Pouso, 1f, 0f);
        CameraSeguir.Tremer(0.35f, 0.25f);
        GerenciadorEfeitos.Particulas(CentroCorpo + new Vector2(direcao * 0.8f, 0f), CorGelo, 18, 7f, 0.14f, 8f, 0.55f);
        Pose(null);
        yield return Esperar(0.8f);    // cansado: hora de bater nele!
    }

    // ------------------------------------------------------------------ 16. TEMPESTADE FINAL (com metade da vida)
    IEnumerator TempestadeFinal()
    {
        float meio = arena != null ? (arena.arenaMinimo.x + arena.arenaMaximo.x) * 0.5f : transform.position.x;
        float t = 0f;
        while (Mathf.Abs(transform.position.x - meio) > 0.1f && t < 1.2f)
        {
            t += Time.deltaTime;
            Mover(Mathf.Clamp(meio - transform.position.x, -1f, 1f) * velocidade * 2.5f * vel * Time.deltaTime);
            yield return null;
        }
        alturaExtraAlvo = 1.4f;
        if (arena != null) arena.CameraAberta(true);
        OlharParaJogador();
        Pose("cristaisInvocar", true);
        Avisar(true, 0.8f / vel);
        GerenciadorAudio.Tocar(Som.VozSombria, 0.7f, 0f);
        GerenciadorAudio.Tocar(Som.Vento, 0.9f, 0f);
        CameraSeguir.Tremer(0.25f, 0.8f);
        yield return Esperar(0.5f);
        Pose("cristaisSegurar", true);
        yield return Esperar(0.3f);
        float esquerda = arena != null ? arena.arenaMinimo.x + 0.8f : transform.position.x - 12f;
        float direita = arena != null ? arena.arenaMaximo.x - 0.8f : transform.position.x + 12f;
        for (int onda = 0; onda < 3; onda++)
        {
            float b1 = Random.Range(esquerda + 1.8f, Mathf.Lerp(esquerda, direita, 0.42f));
            float b2 = Random.Range(Mathf.Lerp(esquerda, direita, 0.58f), direita - 1.8f);
            Jogador j = Jogador.Instancia;
            if (onda == 0 && j != null)
            {
                if (j.Centro.x < meio) b1 = Mathf.Clamp(j.Centro.x + Random.Range(-1.5f, 1.5f), esquerda + 1.4f, meio - 1.5f);
                else b2 = Mathf.Clamp(j.Centro.x + Random.Range(-1.5f, 1.5f), meio + 1.5f, direita - 1.4f);
            }
            for (float x = esquerda; x <= direita + 0.01f; x += 1.75f)
            {
                if (Mathf.Abs(x - b1) < 1.6f || Mathf.Abs(x - b2) < 1.6f) continue;
                Registrar(EstacaDeGelo.CriarGrande(new Vector2(x, ChaoY), 0.95f / vel, 0.45f, danoVermelho).gameObject);
            }
            GerenciadorAudio.Tocar(Som.CristalSobe, 0.8f, 0.1f);
            yield return Esperar(1.55f);
        }
        alturaExtraAlvo = 0f;
        if (arena != null) arena.CameraAberta(false);
        Pose("golpeRecuperar", true);
        yield return Esperar(0.9f);    // cansado
    }
}
