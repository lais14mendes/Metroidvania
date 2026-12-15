using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  ARENA DO CHEFE
//  Quando o jogador entra: o portão fecha, a música ACELERA, o cenário
//  fica VERMELHO e o chefe pula lá do alto e cai em pé, dizendo:
//  "Sua jornada acaba aqui."
//  Se o jogador morrer, tudo volta ao normal (e a luta recomeça ao entrar).
// =====================================================================
public class ArenaChefe : MonoBehaviour
{
    public Chefe chefe;

    [Header("Arena (lado de dentro das paredes)")]
    public Vector2 arenaMinimo = new Vector2(31f, 0f);   // chão (y) e parede esquerda (x)
    public Vector2 arenaMaximo = new Vector2(59f, 15f);  // teto (y) e parede direita (x)
    [Tooltip("Quando o jogador passar deste X, a luta começa")]
    public float xGatilho = 34f;
    [Tooltip("Onde o chefe cai quando pula do trono")]
    public Vector2 pontoPouso = new Vector2(50f, 0f);

    [Header("Objetos (o construtor da fase já preenche)")]
    public GameObject portao;   // fecha atrás do jogador
    public GameObject trono;    // desaba quando o chefe pula
    public GameObject saida;    // aparece quando o chefe é derrotado
    public Transform fundo;     // camadas do fundo (ficam vermelhas)

    [Header("Clima da luta")]
    public Color corCeuLuta = new Color(0.22f, 0.03f, 0.05f);
    public Color corCeuFase2 = new Color(0.34f, 0.02f, 0.04f);
    public Color tintaTela = new Color(0.95f, 0.08f, 0.05f, 0.12f);

    [Header("Falas do chefe")]
    public string falaIntro = "Sua jornada acaba aqui.";
    public string falaDeNovo = "Voltou? Então caia de novo!";
    public string falaFase2 = "Chega de brincadeira!";
    public string falaDerrota = "Impossível... o trovão... perdeu...";

    [Header("Cena final (depois da vitória: a porta quebra e a cena começa)")]
    [Tooltip("Desligue para a porta terminar o jogo direto, sem a cena final")]
    public bool usarCenaFinal = true;
    public string nomeVilao = "???";
    public string nomeMaga = "Maga";
    public string nomeHeroina = "Heroína";
    [TextArea(2, 4)] public string vilao1 = "Fulgor... você me decepcionou. Mesmo com o pouco poder que te dei, você deveria ser capaz de vencer um ser tão tolo como esse.";
    [TextArea(2, 4)] public string vilao2 = "Mas tudo bem. Deixa que eu resolvo.";
    [TextArea(2, 4)] public string maga1 = "Não deixarei você fazer o que quiser no meu território.";
    [TextArea(2, 4)] public string vilao3 = "Que droga... você sempre aparece nas piores horas. Não quero perder tempo com você agora. Por ora, vou me retirar.";
    [TextArea(2, 4)] public string maga2 = "Você está bem? Essa foi por pouco.";
    [TextArea(2, 4)] public string heroina1 = "Sim... obrigada. Quem era ele? E quem é você?";
    [TextArea(2, 4)] public string maga3 = "Eu explicarei tudo para você, mas antes precisamos cuidar de você...";
    [TextArea(2, 4)] public string magaFinal = "Você finalmente chegou.";
    public string textoContinua = "CONTINUA...";
    public string tituloFimCapitulo = "FIM DO CAPÍTULO 1";

    enum Estado { Esperando, Intro, Luta, Vitoria }
    Estado estado = Estado.Esperando;
    bool jaViuIntro;
    float clima, alvoClima, proximoRelampago;
    Camera cam;
    Color ceuOriginal;
    SpriteRenderer[] spritesFundo = new SpriteRenderer[0];
    Color[] coresFundo = new Color[0];
    readonly List<GameObject> itensCriados = new List<GameObject>();

    void Awake()
    {
        cam = Camera.main;
        if (cam != null) ceuOriginal = cam.backgroundColor;
        CapturarFundo();
        if (portao != null) portao.SetActive(false);
        if (saida != null) saida.SetActive(false);
        if (chefe != null) chefe.arena = this;
    }

    void Start()
    {
        CapturarFundo();   // pega de novo (a arte do cenário pode ter trocado/criado peças no fundo)
    }

    // Guarda as cores originais do fundo (para pintar de vermelho na luta e voltar depois)
    public void CapturarFundo()
    {
        if (fundo == null || clima > 0f) return;
        spritesFundo = fundo.GetComponentsInChildren<SpriteRenderer>(true);
        coresFundo = new Color[spritesFundo.Length];
        for (int i = 0; i < spritesFundo.Length; i++) coresFundo[i] = spritesFundo[i].color;
    }

    void OnEnable()
    {
        GerenciadorJogo.AoRenascer += Resetar;
    }

    void OnDisable()
    {
        GerenciadorJogo.AoRenascer -= Resetar;
        HUD.ChefeAlvo = null;
        HUD.Tinta = new Color(0f, 0f, 0f, 0f);
    }

    void Update()
    {
        Jogador j = Jogador.Instancia;
        if (estado == Estado.Esperando && j != null && j.Vivo && j.Centro.x > xGatilho && !GerenciadorJogo.Pausado)
            StartCoroutine(RotinaIntro());
        AtualizarClima(Time.deltaTime);
    }

    // ------------------------- ENTRADA DO CHEFE -------------------------
    IEnumerator RotinaIntro()
    {
        estado = Estado.Intro;
        Jogador j = Jogador.Instancia;
        if (j != null) j.Travar(true);
        if (HUD.Instancia != null) HUD.Instancia.mostrarControles = false; // a lista de controles cobriria a arena (H mostra de novo)

        // o portão fecha atrás do jogador
        if (portao != null)
        {
            portao.SetActive(true);
            StartCoroutine(AnimarPortao());
        }
        GerenciadorAudio.Tocar(Som.Pouso, 1f, 0f);
        CameraSeguir.Tremer(0.3f, 0.25f);

        // a música acelera e o cenário fica vermelho
        GerenciadorAudio.MusicaDoChefe(1);
        alvoClima = 1f;
        HUD.Flash(new Color(1f, 0.25f, 0.2f, 0.35f), 0.3f);
        if (CameraSeguir.Instancia != null)
            CameraSeguir.Instancia.Enquadrar(arenaMinimo - new Vector2(1f, 1.2f), arenaMaximo + new Vector2(1f, 1f));
        yield return new WaitForSeconds(jaViuIntro ? 0.5f : 1.2f);

        // ele pula lá de cima e cai em pé
        if (chefe != null) yield return chefe.StartCoroutine(chefe.Intro(pontoPouso));

        // "Sua jornada acaba aqui."
        if (chefe != null) yield return StartCoroutine(Falar(chefe.nome, jaViuIntro ? falaDeNovo : falaIntro, jaViuIntro ? 1.5f : 2.6f));
        if (chefe != null) HUD.MostrarMensagem(chefe.nome, chefe.titulo, 2.4f, new Color(1f, 0.45f, 0.35f));
        HUD.ChefeAlvo = chefe;
        yield return new WaitForSeconds(0.5f);

        if (j != null) j.Liberar();
        if (chefe != null) chefe.ComecarLuta();
        estado = Estado.Luta;
        jaViuIntro = true;
    }

    IEnumerator AnimarPortao()
    {
        if (portao.transform.childCount == 0) yield break;
        Transform v = portao.transform.GetChild(0);
        Vector3 fim = Vector3.zero;
        float altura = 3.6f;
        float t = 0f;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            v.localPosition = Vector3.Lerp(new Vector3(0f, -altura, 0f), fim, t / 0.3f);
            yield return null;
        }
        v.localPosition = fim;
    }

    // Mostra a fala na caixa de diálogo, letra por letra
    IEnumerator Falar(string nome, string texto, float duracao)
    {
        float t = 0f, digitar = Mathf.Min(0.9f, texto.Length * 0.035f);
        while (t < duracao)
        {
            t += Time.deltaTime;
            int letras = Mathf.Clamp(Mathf.CeilToInt(texto.Length * (t / digitar)), 0, texto.Length);
            HUD.Dialogo(nome, texto.Substring(0, letras), "", 0f);
            yield return null;
        }
    }

    // ------------------------- CHAMADOS PELO CHEFE -------------------------
    public void TronoDesaba()
    {
        if (trono == null || !trono.activeSelf) return;
        Collider2D c = trono.GetComponent<Collider2D>();
        Vector2 centro = c != null ? (Vector2)c.bounds.center : (Vector2)trono.transform.position;
        GerenciadorEfeitos.Particulas(centro, new Color(0.5f, 0.45f, 0.55f), 26, 6f, 0.2f, 14f, 0.8f);
        GerenciadorAudio.Tocar(Som.Quebrar, 1f, 0f);
        trono.SetActive(false);
    }

    public void ChefeEntrouNaFase2()
    {
        alvoClima = 2f;
        GerenciadorAudio.MusicaDoChefe(2);
        HUD.Flash(new Color(1f, 1f, 1f, 0.7f), 0.3f);
        HUD.MostrarMensagem("FÚRIA DO TROVÃO", "ele ficou mais rápido... e aprendeu golpes novos!", 3f, new Color(1f, 0.35f, 0.3f));
        if (chefe != null) StartCoroutine(Falar(chefe.nome, falaFase2, 1.8f));
        // dois corações caem para ajudar
        float meio = (arenaMinimo.x + arenaMaximo.x) * 0.5f;
        itensCriados.Add(Coletavel.Criar(Coletavel.Tipo.Coracao, new Vector2(meio - 8f, arenaMinimo.y + 0.8f)).gameObject);
        itensCriados.Add(Coletavel.Criar(Coletavel.Tipo.Coracao, new Vector2(meio + 8f, arenaMinimo.y + 0.8f)).gameObject);
    }

    public void ChefeCaindo()
    {
        if (chefe != null) StartCoroutine(Falar(chefe.nome, falaDerrota, 2.2f));
    }

    public void ChefeDerrotado(Vector2 posicao)
    {
        estado = Estado.Vitoria;
        StartCoroutine(RotinaVitoria(posicao));
    }

    IEnumerator RotinaVitoria(Vector2 posicao)
    {
        HUD.ChefeAlvo = null;
        GerenciadorAudio.MusicaDoChefe(-1);
        yield return new WaitForSeconds(0.6f);
        alvoClima = 0f;
        GerenciadorAudio.Tocar(Som.Sucesso, 1f, 0f);
        string nome = chefe != null ? chefe.nome : "O CHEFE";
        HUD.MostrarMensagem("VITÓRIA!", nome + " foi derrotado!", 4f, new Color(1f, 0.85f, 0.3f));
        float x = Mathf.Clamp(posicao.x, arenaMinimo.x + 1f, arenaMaximo.x - 1f);
        Coletavel.Criar(Coletavel.Tipo.Reliquia, new Vector2(x, arenaMinimo.y + 1.3f));
        yield return new WaitForSeconds(2f);
        if (saida != null)
        {
            saida.SetActive(true);
            PortaSaida porta = saida.GetComponent<PortaSaida>();
            if (usarCenaFinal && porta != null)
            {
                // chegou perto da porta: ela quebra e começa a cena final
                porta.quebraAoChegarPerto = true;
                porta.aoQuebrar = () => CenaFinal.Comecar(this, porta);
            }
            GerenciadorEfeitos.Particulas((Vector2)saida.transform.position + Vector2.up * 1.5f, new Color(0.75f, 0.6f, 1f), 30, 6f, 0.18f, 0f, 0.8f);
            GerenciadorAudio.Tocar(Som.Surgir, 1f, 0f);
        }
        if (portao != null) portao.SetActive(false);
        if (CameraSeguir.Instancia != null) CameraSeguir.Instancia.Restaurar(false);
        HUD.MostrarMensagem("A SAÍDA APARECEU!", "pegue a relíquia do trovão e siga para a porta", 3.5f);
        yield return new WaitForSeconds(1f);
        if (CenaFinal.Instancia == null) GerenciadorAudio.MusicaDoChefe(0);   // a cena final deixa sem música
    }

    // ------------------------- O JOGADOR MORREU -------------------------
    void Resetar()
    {
        if (estado != Estado.Intro && estado != Estado.Luta) return;
        StopAllCoroutines();
        if (chefe != null) chefe.Resetar();
        if (portao != null) portao.SetActive(false);
        if (trono != null) trono.SetActive(true);
        for (int i = 0; i < itensCriados.Count; i++)
            if (itensCriados[i] != null) Destroy(itensCriados[i]);
        itensCriados.Clear();
        clima = alvoClima = 0f;
        AtualizarClima(0f);
        HUD.ChefeAlvo = null;
        GerenciadorAudio.MusicaDoChefe(0);
        if (CameraSeguir.Instancia != null) CameraSeguir.Instancia.Restaurar(true);
        estado = Estado.Esperando;
        jaViuIntro = true;
    }

    // ------------------------- CLIMA (vermelho) -------------------------
    void AtualizarClima(float dt)
    {
        clima = Mathf.MoveTowards(clima, alvoClima, dt / 1.2f);
        float vermelho = Mathf.Clamp01(clima);
        float furia = Mathf.Clamp01(clima - 1f);
        if (cam != null) cam.backgroundColor = Color.Lerp(Color.Lerp(ceuOriginal, corCeuLuta, vermelho), corCeuFase2, furia);
        for (int i = 0; i < spritesFundo.Length; i++)
            if (spritesFundo[i] != null) spritesFundo[i].color = Color.Lerp(coresFundo[i], Tingir(coresFundo[i]), vermelho);

        Color tinta = tintaTela;
        tinta.a = tintaTela.a * vermelho + 0.05f * furia + (furia > 0f ? 0.03f * (0.5f + 0.5f * Mathf.Sin(Time.time * 3f)) : 0f);
        HUD.Tinta = tinta;

        // relâmpagos de vez em quando
        if (estado == Estado.Luta && vermelho > 0.5f && Time.time > proximoRelampago)
        {
            proximoRelampago = Time.time + Random.Range(3f, 7f);
            HUD.Flash(new Color(1f, 0.95f, 0.95f, 0.16f), 0.12f);
            GerenciadorAudio.Tocar(Som.Trovao, 0.3f, 0.15f);
        }
    }

    static Color Tingir(Color c)
    {
        return new Color(Mathf.Min(1f, c.r * 1.3f + 0.1f), c.g * 0.35f, c.b * 0.35f, c.a);
    }
}
