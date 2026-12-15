using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// =====================================================================
//  GERENCIADOR DO JOGO
//  Checkpoint, morte e renascimento, queda em buracos/espinhos,
//  pausa, fim da fase e o save automático (começo de cada fase).
// =====================================================================
[DefaultExecutionOrder(-200)]
public class GerenciadorJogo : MonoBehaviour
{
    public static GerenciadorJogo Instancia { get; private set; }
    public static bool Pausado { get; private set; }
    public static float Escurecer { get; private set; } // 0 = normal | 1 = tela preta
    // Avisa quem precisar quando o jogador renasce no checkpoint (ex.: a arena do chefe se reinicia)
    public static event System.Action AoRenascer;

    [Header("Fase")]
    public string nomeFase = "FASE 1";
    public string subtituloFase = "O Treinamento";
    [Tooltip("Nome da cena da próxima fase (precisa estar na lista de cenas do Build)")]
    public string proximaCena = "Fase2";
    public int reliquiasNaFase = 3;
    [Tooltip("Se o jogador cair abaixo desta altura, volta para o último lugar seguro")]
    public float limiteQuedaY = -8f;

    [Header("Habilidades garantidas nesta fase")]
    [Tooltip("Marque nas fases que vêm DEPOIS de pegar as luvas (assim dá para testar a fase direto)")]
    public bool comecarComEscalada = false;
    [Tooltip("Marque nas fases que vêm DEPOIS de pegar as botas do dash")]
    public bool comecarComDash = false;
    [Tooltip("Marque nas fases que vêm DEPOIS do treino de magia com a Friren (Capítulo 2)")]
    public bool comecarComMagia = false;

    [Header("Fim do jogo (só na última fase)")]
    public bool ultimaFase = false;
    public string mensagemFinal = "Obrigado por jogar!";
    [Tooltip("Título da tela final (a cena final troca para \"FIM DO CAPÍTULO 1\")")]
    public string tituloFinal = "FIM DE JOGO";
    [TextArea(2, 6)]
    public string creditos = "Um jogo de Lais Mendes\nUNIFECAF  -  Game Development\nArte e sons gerados por código";
    [Tooltip("Depois da tela final, o jogo continua nesta cena (o próximo capítulo). Vazio = volta para o menu")]
    public string cenaDoProximoCapitulo = "Capitulo2";

    [Header("Cenário")]
    [Tooltip("Qual arte de cenário usar: 0 = pelo nome da cena (Fase1 a Fase4) | 5 = a casa da fonte termal | 6 = as Montanhas da Nevasca (Capítulo 2)")]
    public int temaDoCenario = 0;

    Vector3 checkpoint;
    bool emTransicao;
    bool faseConcluida;
    float tempoFase;

    public bool MostrandoResultado { get; private set; }
    public bool MostrandoFimDeJogo { get; private set; }
    // true = a tela final leva para o próximo capítulo (e não para o menu)
    public bool TemProximoCapitulo
    {
        get
        {
            return Salvamento.CenaExiste(cenaDoProximoCapitulo) && cenaDoProximoCapitulo != SceneManager.GetActiveScene().name;
        }
    }
    public float TempoFase { get { return tempoFase; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ZerarAoIniciarJogo()
    {
        Pausado = false;
        Escurecer = 0f;
    }

    void Awake()
    {
        Instancia = this;
        Pausado = false;
        Time.timeScale = 1f;
        Escurecer = 1f;

        // Jogador e inimigos se atravessam (o dano é calculado por código, não por colisão)
        int camadaJogador = LayerMask.NameToLayer("Jogador");
        int camadaInimigo = LayerMask.NameToLayer("Inimigo");
        if (camadaJogador >= 0 && camadaInimigo >= 0) Physics2D.IgnoreLayerCollision(camadaJogador, camadaInimigo, true);
        if (camadaInimigo >= 0) Physics2D.IgnoreLayerCollision(camadaInimigo, camadaInimigo, true);
    }

    void Start()
    {
        if (comecarComEscalada) DadosJogo.TemEscalada = true;
        if (comecarComDash) DadosJogo.TemDash = true;
        if (comecarComMagia) DadosJogo.TemMagia = true;
        DadosJogo.IniciarFase(reliquiasNaFase);
        // save automático: o começo desta fase vira o ponto do "Continuar" no menu
        Salvamento.Salvar(SceneManager.GetActiveScene().name);
        HUD.AvisoSalvo();
        if (Jogador.Instancia != null) checkpoint = Jogador.Instancia.transform.position;
        StartCoroutine(Clarear(0.7f));
        HUD.MostrarMensagem(nomeFase, subtituloFase, 3.2f);
    }

    void Update()
    {
        if (!faseConcluida && !Pausado) tempoFase += Time.deltaTime;

        if (Controles.PausaPressionado && !MostrandoResultado && !emTransicao) AlternarPausa();
        if (Pausado && Controles.ReiniciarPressionado) ReiniciarFase();
        if (Pausado && Controles.MenuPressionado) VoltarAoMenu();

        Jogador j = Jogador.Instancia;
        if (j != null && j.Vivo && !emTransicao && j.transform.position.y < limiteQuedaY) j.TocarPerigo(1);
    }

    public void AlternarPausa()
    {
        Pausado = !Pausado;
        Time.timeScale = Pausado ? 0f : 1f;
    }

    public void ReiniciarFase()
    {
        Pausado = false;
        Time.timeScale = 1f;
        DadosJogo.ReiniciarFase();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Menu de pausa -> menu principal (o progresso fica salvo no começo da fase)
    public void VoltarAoMenu()
    {
        Pausado = false;
        Salvamento.IrParaMenu();
    }

    public static void DefinirCheckpoint(Vector3 posicao)
    {
        if (Instancia != null) Instancia.checkpoint = posicao;
    }

    // ------------------------- MORTE -------------------------
    public void JogadorMorreu()
    {
        if (!emTransicao) StartCoroutine(RotinaMorte());
    }

    IEnumerator RotinaMorte()
    {
        emTransicao = true;
        yield return new WaitForSecondsRealtime(0.9f);
        HUD.MostrarMensagem("Você caiu...", "Voltando para o último checkpoint", 2f, new Color(1f, 0.55f, 0.55f));
        yield return StartCoroutine(Escurecendo(0.5f));
        Jogador j = Jogador.Instancia;
        if (j != null) j.Renascer(checkpoint);
        if (AoRenascer != null) AoRenascer();
        if (CameraSeguir.Instancia != null) CameraSeguir.Instancia.Encaixar();
        yield return new WaitForSecondsRealtime(0.3f);
        yield return StartCoroutine(Clarear(0.5f));
        if (j != null) j.Liberar();
        emTransicao = false;
    }

    // ------------------------- ESPINHOS / BURACOS -------------------------
    // O jogador volta para o último chão seguro (como em Hollow Knight).
    public void RespawnPerigo()
    {
        if (!emTransicao) StartCoroutine(RotinaPerigo());
    }

    IEnumerator RotinaPerigo()
    {
        emTransicao = true;
        yield return new WaitForSecondsRealtime(0.15f);
        yield return StartCoroutine(Escurecendo(0.18f));
        Jogador j = Jogador.Instancia;
        if (j != null) j.VoltarParaLugarSeguro();
        if (CameraSeguir.Instancia != null) CameraSeguir.Instancia.Encaixar();
        yield return new WaitForSecondsRealtime(0.1f);
        yield return StartCoroutine(Clarear(0.25f));
        if (j != null) j.Liberar();
        emTransicao = false;
    }

    // ------------------------- FIM DA FASE -------------------------
    public void ConcluirFase()
    {
        if (faseConcluida) return;
        faseConcluida = true;
        StartCoroutine(RotinaFimDeFase());
    }

    IEnumerator RotinaFimDeFase()
    {
        Jogador j = Jogador.Instancia;
        if (j != null) j.Travar(true);
        GerenciadorAudio.Tocar(Som.Reliquia, 1f, 0f);
        yield return new WaitForSecondsRealtime(0.6f);
        MostrandoResultado = true;
        yield return new WaitForSecondsRealtime(0.6f);
        while (!Controles.InteragirPressionado && !Controles.PuloPressionado) yield return null;
        MostrandoResultado = false;

        if (ultimaFase)
        {
            yield return new WaitForSecondsRealtime(0.2f);
            yield return StartCoroutine(RotinaFimDeJogo());
            yield break;
        }

        if (!string.IsNullOrEmpty(proximaCena) && Application.CanStreamedLevelBeLoaded(proximaCena))
        {
            Salvamento.Salvar(proximaCena);   // já salva a próxima fase (se fechar o jogo agora, continua dela)
            HUD.AvisoSalvo();
            yield return StartCoroutine(Escurecendo(0.6f));
            SceneManager.LoadScene(proximaCena);
        }
        else
        {
            HUD.MostrarMensagem("A próxima fase ainda está em construção!", "Por enquanto, explore à vontade.", 3f);
            if (j != null) j.Liberar();
        }
    }

    // A cena final chama isto no fim: vai direto para a tela final (créditos)
    public void TerminarJogo()
    {
        if (MostrandoFimDeJogo) return;
        faseConcluida = true;
        StartCoroutine(RotinaFimDeJogo());
    }

    // FIM DE JOGO: tela final com os créditos, depois vai para o próximo capítulo (ou volta para o menu)
    IEnumerator RotinaFimDeJogo()
    {
        Jogador j = Jogador.Instancia;
        if (j != null) j.Travar(true);
        MostrandoFimDeJogo = true;
        GerenciadorAudio.Tocar(Som.Sucesso, 1f, 0f);
        yield return new WaitForSecondsRealtime(1.2f);
        while (!Controles.InteragirPressionado && !Controles.PuloPressionado) yield return null;
        yield return StartCoroutine(Escurecendo(0.8f));
        MostrandoFimDeJogo = false;
        if (TemProximoCapitulo)
        {
            // fim do capítulo: a história continua no próximo, com tudo o que você conquistou
            Salvamento.Salvar(cenaDoProximoCapitulo);
            SceneManager.LoadScene(cenaDoProximoCapitulo);
            yield break;
        }
        Salvamento.Apagar();          // zerou o jogo: o próximo começa do início
        DadosJogo.ZerarTudo();
        Salvamento.IrParaMenu();
    }

    // ------------------------- FADE (tela preta) -------------------------
    IEnumerator Escurecendo(float duracao)
    {
        float inicio = Escurecer, t = 0f;
        while (t < duracao)
        {
            t += Time.unscaledDeltaTime;
            Escurecer = Mathf.Lerp(inicio, 1f, t / duracao);
            yield return null;
        }
        Escurecer = 1f;
    }

    IEnumerator Clarear(float duracao)
    {
        float inicio = Escurecer, t = 0f;
        while (t < duracao)
        {
            t += Time.unscaledDeltaTime;
            Escurecer = Mathf.Lerp(inicio, 0f, t / duracao);
            yield return null;
        }
        Escurecer = 0f;
    }
}
