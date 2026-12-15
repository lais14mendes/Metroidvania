using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  HUD (interface na tela), desenhada com OnGUI: simples e sem dependências.
//  Mostra: vidas, pontos, gemas, relíquias, lista do treino, mensagens,
//  diálogos dos NPCs, números de dano, pausa e resultado da fase.
//  (Mais para a frente dá para trocar por um Canvas com sprites bonitos.)
// =====================================================================
public partial class HUD : MonoBehaviour   // os corações da vida ficam em HUDCoracoes.cs
{
    public static HUD Instancia { get; private set; }

    public bool mostrarControles = true;

    const float ALTURA_REF = 1080f; // tudo é desenhado como se a tela tivesse 1080 de altura

    class Mensagem
    {
        public string titulo, subtitulo;
        public Color cor;
        public float inicio, duracao;
    }

    class TextoFlutuante
    {
        public Vector3 posicao;
        public string texto;
        public Color cor;
        public float inicio, duracao, tamanho;
    }

    Mensagem mensagem;
    readonly List<TextoFlutuante> textos = new List<TextoFlutuante>();

    string dialogoNome, dialogoTexto, dialogoRodape;
    int dialogoQuadro = -10;
    float dialogoDistancia;

    GUIStyle estilo;
    float escala = 1f;
    Camera cam;

    static readonly Color CorTitulo = new Color(1f, 0.93f, 0.55f);

    // ---------- usados pela arena do chefe ----------
    public static IChefeHUD ChefeAlvo;                      // barra de vida do chefe (null = escondida)
    public static Color Tinta = new Color(0f, 0f, 0f, 0f);  // cor por cima da tela inteira (o clima vermelho)
    static Color corFlash;
    static float fimFlash, duracaoFlash;
    IChefeHUD chefeDaBarra;
    float vidaChefeMostrada = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ZerarAoIniciarJogo()
    {
        ChefeAlvo = null;
        Tinta = new Color(0f, 0f, 0f, 0f);
        fimFlash = 0f;
    }

    void Awake()
    {
        Instancia = this;
        ZerarCena();     // nenhuma cena (cutscene) começa ligada
        ZerarEscolha();
    }

    // Clarão rápido na tela (relâmpago, golpe forte...)
    public static void Flash(Color cor, float duracao)
    {
        corFlash = cor;
        duracaoFlash = Mathf.Max(0.01f, duracao);
        fimFlash = Time.unscaledTime + duracaoFlash;
    }

    void Update()
    {
        if (Controles.AjudaPressionado) mostrarControles = !mostrarControles;
        float agora = Time.unscaledTime;
        for (int i = textos.Count - 1; i >= 0; i--)
            if (agora - textos[i].inicio > textos[i].duracao) textos.RemoveAt(i);
        AtualizarCoracoes();
    }

    // =================== usado pelos outros scripts ===================
    public static void MostrarMensagem(string titulo, string subtitulo = null, float duracao = 2.5f)
    {
        MostrarMensagem(titulo, subtitulo, duracao, CorTitulo);
    }

    public static void MostrarMensagem(string titulo, string subtitulo, float duracao, Color cor)
    {
        HUD i = Instancia;
        if (i == null) return;
        Mensagem m = new Mensagem();
        m.titulo = titulo;
        m.subtitulo = subtitulo;
        m.cor = cor;
        m.inicio = Time.unscaledTime;
        m.duracao = duracao;
        i.mensagem = m;
    }

    // Texto que sobe e some (números de dano, "PARRY!", "+10"...)
    public static void Texto(Vector2 posicaoNoMundo, string texto, Color cor, float tamanho = 1f, float duracao = 0.8f)
    {
        HUD i = Instancia;
        if (i == null) return;
        TextoFlutuante t = new TextoFlutuante();
        t.posicao = new Vector3(posicaoNoMundo.x, posicaoNoMundo.y, 0f);
        t.texto = texto;
        t.cor = cor;
        t.tamanho = tamanho;
        t.duracao = duracao;
        t.inicio = Time.unscaledTime;
        i.textos.Add(t);
        if (i.textos.Count > 60) i.textos.RemoveAt(0);
    }

    // Aviso pequeno no canto: "JOGO SALVO"
    static float fimAvisoSalvo;

    public static void AvisoSalvo()
    {
        fimAvisoSalvo = Time.unscaledTime + 2.5f;
    }

    // Os NPCs chamam isto a cada quadro enquanto o jogador está perto.
    public static void Dialogo(string nome, string texto, string rodape, float distancia)
    {
        HUD i = Instancia;
        if (i == null) return;
        if (i.dialogoQuadro != Time.frameCount)
        {
            i.dialogoCorNome = CorNomePadrao;
            i.dialogoSemTraduzir = false;
        }
        if (i.dialogoQuadro == Time.frameCount && distancia >= i.dialogoDistancia) return; // mostra o NPC mais perto
        i.dialogoNome = nome;
        i.dialogoTexto = texto;
        i.dialogoRodape = rodape;
        i.dialogoDistancia = distancia;
        i.dialogoQuadro = Time.frameCount;
    }

    static readonly Color CorNomePadrao = new Color(1f, 0.85f, 0.35f);
    Color dialogoCorNome = CorNomePadrao;
    bool dialogoSemTraduzir;   // falas da cena final: o texto não tem nomes de teclas para trocar

    // Diálogo da cena final: igual ao dos NPCs, mas com a cor do nome de quem fala
    public static void DialogoCena(string nome, string texto, string rodape, Color corNome)
    {
        HUD i = Instancia;
        if (i == null) return;
        i.dialogoNome = nome;
        i.dialogoTexto = texto;
        i.dialogoRodape = rodape;
        i.dialogoDistancia = 0f;
        i.dialogoQuadro = Time.frameCount;
        i.dialogoCorNome = corNome;
        i.dialogoSemTraduzir = true;
    }

    bool DialogoVisivel
    {
        get { return Time.frameCount - dialogoQuadro <= 1 && !string.IsNullOrEmpty(dialogoTexto) && !GerenciadorJogo.Pausado; }
    }

    // =================== desenho ===================
    void OnGUI()
    {
        if (EscolhaAtiva) EscolhaMouse(Event.current);    // a escolha na porta (o mouse também escolhe)
        if (Event.current.type != EventType.Repaint) return;
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label);
            estilo.richText = true;
            estilo.wordWrap = true;
            estilo.clipping = TextClipping.Overflow;
            estilo.normal.textColor = Color.white;
        }
        escala = Screen.height / ALTURA_REF;
        if (escala <= 0f) return;
        cam = Camera.main;
        float largura = Screen.width / escala; // largura "virtual" (na escala de 1080)

        DesenharTinta(largura);
        if (!CenaAtiva) DesenharRotulos();
        DesenharTextosFlutuantes();
        DesenharFade(largura);
        DesenharCenaTela(largura);      // cena final: escurece / fica vermelha (HUDCena.cs)
        DesenharFaixas(largura);        // cena final: faixas pretas de cinema
        DesenharStatus();
        DesenharChefe(largura);
        if (!CenaAtiva) DesenharChecklist(largura);
        DesenharMensagem(largura);
        DesenharDialogo(largura);
        DesenharEscolha(largura);       // a escolha na porta (transformação do Espectro)
        if (!CenaAtiva) DesenharControles();
        DesenharPausa(largura);
        DesenharResultado(largura);
        DesenharCenaPreto(largura);     // cena final: tela preta, "CONTINUA..." e "segure para pular"
        DesenharFimDeJogo(largura);
        DesenharAvisoSalvo(largura);

        GUI.color = Color.white;
    }

    // ---------- ajudantes ----------
    // Tudo é pensado numa tela de 1080 de altura e convertido para o tamanho real aqui
    // (assim o texto fica nítido em qualquer resolução).
    Rect Real(Rect r)
    {
        return new Rect(r.x * escala, r.y * escala, r.width * escala, r.height * escala);
    }

    void Caixa(Rect r, Color cor)
    {
        GUI.color = cor;
        GUI.DrawTexture(Real(r), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Borda(Rect r, Color cor, float espessura)
    {
        Caixa(new Rect(r.x, r.y, r.width, espessura), cor);
        Caixa(new Rect(r.x, r.yMax - espessura, r.width, espessura), cor);
        Caixa(new Rect(r.x, r.y, espessura, r.height), cor);
        Caixa(new Rect(r.xMax - espessura, r.y, espessura, r.height), cor);
    }

    void Escrever(Rect r, string texto, int tamanho, Color cor, TextAnchor alinhamento, bool sombra = true, FontStyle fonte = FontStyle.Bold)
    {
        texto = Controles.Traduzir(texto);   // troca "ESPAÇO", "J", "K"... pelas teclas que o jogador escolheu
        estilo.fontSize = Mathf.Max(8, Mathf.RoundToInt(tamanho * escala));
        estilo.alignment = alinhamento;
        estilo.fontStyle = fonte;
        Rect real = Real(r);
        if (sombra)
        {
            float d = Mathf.Max(1f, 2f * escala);
            GUI.color = new Color(0f, 0f, 0f, cor.a * 0.85f);
            GUI.Label(new Rect(real.x + d, real.y + d, real.width, real.height), texto, estilo);
        }
        GUI.color = cor;
        GUI.Label(real, texto, estilo);
        GUI.color = Color.white;
    }

    // Para textos que já usam os nomes certos (não passam pela tradução)
    void EscreverSemTraduzir(Rect r, string texto, int tamanho, Color cor, TextAnchor alinhamento, bool sombra = true, FontStyle fonte = FontStyle.Bold)
    {
        estilo.fontSize = Mathf.Max(8, Mathf.RoundToInt(tamanho * escala));
        estilo.alignment = alinhamento;
        estilo.fontStyle = fonte;
        Rect real = Real(r);
        if (sombra)
        {
            float d = Mathf.Max(1f, 2f * escala);
            GUI.color = new Color(0f, 0f, 0f, cor.a * 0.85f);
            GUI.Label(new Rect(real.x + d, real.y + d, real.width, real.height), texto, estilo);
        }
        GUI.color = cor;
        GUI.Label(real, texto, estilo);
        GUI.color = Color.white;
    }

    bool MundoParaTela(Vector3 mundo, out Vector2 tela)
    {
        tela = Vector2.zero;
        if (cam == null) return false;
        Vector3 p = cam.WorldToScreenPoint(mundo);
        if (p.z < 0f) return false;
        tela = new Vector2(p.x / escala, (Screen.height - p.y) / escala);
        return true;
    }

    // ---------- partes da tela ----------
    void DesenharRotulos()
    {
        for (int i = 0; i < RotuloMundo.Todos.Count; i++)
        {
            RotuloMundo r = RotuloMundo.Todos[i];
            if (r == null || string.IsNullOrEmpty(r.texto)) continue;
            Vector3 pos = r.transform.position + new Vector3(r.deslocamento.x, r.deslocamento.y, 0f);
            Vector2 tela;
            if (!MundoParaTela(pos, out tela)) continue;
            int linhas = 1;
            for (int k = 0; k < r.texto.Length; k++) if (r.texto[k] == '\n') linhas++;
            float h = (32f * linhas + 8f) * r.tamanho;
            float w = 640f * r.tamanho;
            Escrever(new Rect(tela.x - w * 0.5f, tela.y - h * 0.5f, w, h), r.texto, Mathf.RoundToInt(24f * r.tamanho), r.cor, TextAnchor.MiddleCenter);
        }
    }

    void DesenharTextosFlutuantes()
    {
        float agora = Time.unscaledTime;
        for (int i = 0; i < textos.Count; i++)
        {
            TextoFlutuante tf = textos[i];
            float t = (agora - tf.inicio) / tf.duracao;
            if (t >= 1f) continue;
            Vector2 tela;
            if (!MundoParaTela(tf.posicao + Vector3.up * (t * 1.1f), out tela)) continue;
            float pop = t < 0.15f ? Mathf.Lerp(1.3f, 1f, t / 0.15f) : 1f;
            int tamanho = Mathf.RoundToInt(30f * tf.tamanho * pop / 2f) * 2; // tamanhos pares: menos trabalho para a fonte
            Color c = tf.cor;
            c.a = Mathf.Clamp01((1f - t) / 0.4f);
            Escrever(new Rect(tela.x - 200f, tela.y - 30f, 400f, 60f), tf.texto, tamanho, c, TextAnchor.MiddleCenter);
        }
    }

    void DesenharTinta(float largura)
    {
        DesenharVinheta(largura);   // vida baixa: bordas vermelhas
        if (Tinta.a > 0.002f) Caixa(new Rect(0f, 0f, largura, ALTURA_REF), Tinta);
        float resta = fimFlash - Time.unscaledTime;
        if (resta > 0f)
        {
            Color c = corFlash;
            c.a *= Mathf.Clamp01(resta / duracaoFlash);
            Caixa(new Rect(0f, 0f, largura, ALTURA_REF), c);
        }
    }

    // Barra de vida do chefe (em cima, no meio da tela)
    void DesenharChefe(float largura)
    {
        IChefeHUD c = ChefeAlvo;
        if (c == null || (c as Object) == null) return;
        if (!ReferenceEquals(c, chefeDaBarra))
        {
            chefeDaBarra = c;
            vidaChefeMostrada = c.FracaoVida;
        }
        float w = Mathf.Min(860f, largura - 520f);
        float x = Mathf.Max((largura - w) * 0.5f, 440f);
        w = Mathf.Min(w, largura - x - 30f);
        float y = 26f;
        Escrever(new Rect(x, y, w, 34f), c.NomeHUD + "  -  " + c.TituloHUD, 26, c.CorNome, TextAnchor.MiddleLeft);
        if (c.Fase2) Escrever(new Rect(x, y, w, 34f), c.RotuloFase2, 24, c.CorBarraFase2, TextAnchor.MiddleRight);

        float alvo = c.FracaoVida;
        vidaChefeMostrada = Mathf.MoveTowards(vidaChefeMostrada, alvo, Time.unscaledDeltaTime * 0.4f);
        if (vidaChefeMostrada < alvo) vidaChefeMostrada = alvo;

        Rect barra = new Rect(x, y + 40f, w, 26f);
        Caixa(barra, new Color(0.06f, 0.03f, 0.05f, 0.92f));
        Caixa(new Rect(x + 3f, y + 43f, (w - 6f) * vidaChefeMostrada, 20f), new Color(1f, 0.92f, 0.8f, 0.8f));
        Caixa(new Rect(x + 3f, y + 43f, (w - 6f) * alvo, 20f), c.Fase2 ? c.CorBarraFase2 : c.CorBarra);
        if (c.MarcaFase2 > 0.001f && c.MarcaFase2 < 0.999f)     // (0 = sem risquinho: ex.: a última fase do chefe)
        {
            float marca = x + 3f + (w - 6f) * c.MarcaFase2;
            Caixa(new Rect(marca - 1.5f, y + 37f, 3f, 32f), new Color(1f, 1f, 1f, 0.75f));
        }
        Color borda = c.CorNome;
        borda.a = 0.85f;
        Borda(barra, borda, 2f);
    }

    void DesenharFade(float largura)
    {
        float a = GerenciadorJogo.Escurecer;
        if (a > 0.001f) Caixa(new Rect(0f, 0f, largura, ALTURA_REF), new Color(0f, 0f, 0f, a));
    }

    void DesenharStatus()
    {
        if (CenaAtiva)
        {
            DesenharCoracoes();   // na cena só aparecem os corações (em cima da faixa de cinema)
            return;
        }
        Jogador j = Jogador.Instancia;
        float x = 36f, y = 30f;
        bool temHabilidade = DadosJogo.TemEscalada || DadosJogo.TemDash || DadosJogo.TemMagia;
        bool mostraDash = j != null && j.PodeDash;
        bool mostraMagia = j != null && j.PodeMagia;
        float alturaPainel = 186f + (temHabilidade ? 32f : 0f) + (mostraDash ? 34f : 0f) + (mostraMagia ? 34f : 0f);
        Caixa(new Rect(x - 16f, y - 14f, 380f, alturaPainel), new Color(0f, 0f, 0f, 0.35f));
        if (temHabilidade)
        {
            string habilidades = (DadosJogo.TemEscalada ? "ESCALADA  " : "") + (DadosJogo.TemDash ? "DASH  " : "") + (DadosJogo.TemMagia ? "MAGIA" : "");
            Escrever(new Rect(x, y + 172f, 360f, 30f), "HABILIDADES   " + habilidades, 22, new Color(0.6f, 1f, 0.9f), TextAnchor.MiddleLeft);
        }
        if (mostraDash)
        {
            // barrinha do dash: cheia = pronto
            float carga = j.CargaDash;
            float yb = y + (temHabilidade ? 206f : 174f);
            bool pronto = carga >= 1f;
            Escrever(new Rect(x, yb, 90f, 28f), "DASH", 22, pronto ? new Color(0.6f, 0.95f, 1f) : new Color(0.6f, 0.65f, 0.7f), TextAnchor.MiddleLeft);
            Caixa(new Rect(x + 92f, yb + 7f, 170f, 16f), new Color(0.1f, 0.12f, 0.16f, 0.9f));
            Caixa(new Rect(x + 94f, yb + 9f, 166f * carga, 12f), pronto ? new Color(0.55f, 0.95f, 1f) : new Color(0.35f, 0.5f, 0.6f));
            if (j.InvencivelPorDash) Escrever(new Rect(x + 270f, yb, 104f, 28f), "INVENCÍVEL", 16, new Color(0.6f, 0.95f, 1f), TextAnchor.MiddleLeft);
        }
        if (mostraMagia)
        {
            // energia mágica: uma barrinha por carga (cheia = dá para soltar um corte mágico)
            float ym = y + (temHabilidade ? 206f : 174f) + (mostraDash ? 34f : 0f);
            float e = j.EnergiaMagia;
            bool pronta = e >= 1f;
            Escrever(new Rect(x, ym, 90f, 28f), "MAGIA", 22, pronta ? new Color(0.62f, 0.82f, 1f) : new Color(0.6f, 0.65f, 0.7f), TextAnchor.MiddleLeft);
            for (int i = 0; i < j.cargasMagia; i++)
            {
                float cheio = Mathf.Clamp01(e - i);
                Rect r = new Rect(x + 92f + i * 58f, ym + 6f, 50f, 18f);
                Caixa(r, new Color(0.07f, 0.09f, 0.16f, 0.92f));
                Caixa(new Rect(r.x + 2f, r.y + 2f, (r.width - 4f) * cheio, r.height - 4f),
                      cheio >= 1f ? new Color(0.48f, 0.78f, 1f) : new Color(0.28f, 0.4f, 0.62f));
                if (cheio >= 1f) Caixa(new Rect(r.x + 4f, r.y + 3f, r.width - 8f, 3f), new Color(0.85f, 0.95f, 1f, 0.8f));
                Borda(r, cheio >= 1f ? new Color(0.7f, 0.9f, 1f, 0.9f) : new Color(1f, 1f, 1f, 0.25f), 1.5f);
            }
            Escrever(new Rect(x + 270f, ym, 104f, 28f), Controles.Nome(Acao.Magia), 18, new Color(0.62f, 0.82f, 1f, 0.75f), TextAnchor.MiddleLeft);
        }
        DesenharCoracoes();   // vida em corações (HUDCoracoes.cs)

        Escrever(new Rect(x, y + 76f, 360f, 32f), "PONTOS   " + DadosJogo.Pontos.ToString("0000"), 26, Color.white, TextAnchor.MiddleLeft);
        Escrever(new Rect(x, y + 108f, 360f, 32f), "GEMAS   " + DadosJogo.Gemas, 26, new Color(0.5f, 0.95f, 1f), TextAnchor.MiddleLeft);
        string reliquias = DadosJogo.ReliquiasNaFase > 0 ? DadosJogo.ReliquiasFase + "/" + DadosJogo.ReliquiasNaFase : DadosJogo.ReliquiasTotal.ToString();   // fase sem relíquias: mostra quantas você já tem
        Escrever(new Rect(x, y + 140f, 360f, 32f), "RELÍQUIAS   " + reliquias, 26, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleLeft);
    }

    void DesenharChecklist(float largura)
    {
        GerenciadorTutorial t = GerenciadorTutorial.Instancia;
        if (t == null || !t.MostrarChecklist) return;
        float w = 500f, h = 236f;
        float x = largura - w - 30f, y = 30f;
        Caixa(new Rect(x, y, w, h), new Color(0f, 0f, 0f, 0.45f));
        Escrever(new Rect(x + 20f, y + 10f, w - 40f, 36f), "TREINO (opcional)", 26, CorTitulo, TextAnchor.MiddleLeft);
        LinhaChecklist(x + 20f, y + 54f, w - 40f, "Pular", t.Pulos, t.metaPulos);
        LinhaChecklist(x + 20f, y + 94f, w - 40f, "Acertar o boneco", t.Acertos, t.metaAcertos);
        LinhaChecklist(x + 20f, y + 134f, w - 40f, "Dar parry no boneco", t.Parries, t.metaParries);
        Escrever(new Rect(x + 20f, y + 180f, w - 40f, 40f), "Siga em frente → para pular o treino", 20, new Color(0.8f, 0.8f, 0.86f), TextAnchor.MiddleLeft, true, FontStyle.Italic);
    }

    void LinhaChecklist(float x, float y, float w, string nome, int atual, int meta)
    {
        bool feito = atual >= meta;
        Rect quadrado = new Rect(x, y + 6f, 26f, 26f);
        Caixa(quadrado, new Color(1f, 1f, 1f, 0.85f));
        Caixa(new Rect(quadrado.x + 3f, quadrado.y + 3f, 20f, 20f), feito ? new Color(0.35f, 0.9f, 0.45f) : new Color(0.1f, 0.1f, 0.12f));
        Escrever(new Rect(x + 40f, y, w - 40f, 38f), nome + "   " + Mathf.Min(atual, meta) + "/" + meta, 24,
                 feito ? new Color(0.6f, 1f, 0.65f) : Color.white, TextAnchor.MiddleLeft);
    }

    void DesenharMensagem(float largura)
    {
        if (mensagem == null) return;
        float t = Time.unscaledTime - mensagem.inicio;
        if (t > mensagem.duracao)
        {
            mensagem = null;
            return;
        }
        float a = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((mensagem.duracao - t) / 0.4f);
        float sobe = (1f - Mathf.Clamp01(t / 0.25f)) * 20f;
        Color c = mensagem.cor;
        c.a = a;
        float y = 220f + sobe;
        bool temSub = !string.IsNullOrEmpty(mensagem.subtitulo);
        Caixa(new Rect(0f, y - 10f, largura, temSub ? 140f : 90f), new Color(0f, 0f, 0f, 0.35f * a));
        Escrever(new Rect(0f, y, largura, 70f), mensagem.titulo, 54, c, TextAnchor.MiddleCenter);
        if (temSub) Escrever(new Rect(0f, y + 66f, largura, 50f), mensagem.subtitulo, 28, new Color(1f, 1f, 1f, a), TextAnchor.MiddleCenter);
    }

    void DesenharDialogo(float largura)
    {
        if (!DialogoVisivel) return;
        float w = Mathf.Min(1150f, largura - 80f), h = 196f;
        float x = (largura - w) * 0.5f, y = ALTURA_REF - h - 40f;
        Rect caixa = new Rect(x, y, w, h);
        Caixa(caixa, new Color(0.05f, 0.05f, 0.09f, 0.9f));
        Borda(caixa, new Color(1f, 0.93f, 0.55f, 0.9f), 3f);
        Escrever(new Rect(x + 26f, y + 12f, w - 52f, 36f), dialogoNome, 26, dialogoCorNome, TextAnchor.MiddleLeft);
        if (dialogoSemTraduzir)
            EscreverSemTraduzir(new Rect(x + 26f, y + 52f, w - 52f, h - 92f), dialogoTexto, 27, Color.white, TextAnchor.UpperLeft, false, FontStyle.Normal);
        else
            Escrever(new Rect(x + 26f, y + 52f, w - 52f, h - 92f), dialogoTexto, 27, Color.white, TextAnchor.UpperLeft, false, FontStyle.Normal);
        if (!string.IsNullOrEmpty(dialogoRodape))
            Escrever(new Rect(x + 26f, y + h - 40f, w - 52f, 30f), dialogoRodape, 20, new Color(0.75f, 0.75f, 0.8f), TextAnchor.MiddleRight, false, FontStyle.Italic);
    }

    void DesenharControles()
    {
        if (DialogoVisivel || GerenciadorJogo.Pausado) return;
        if (!mostrarControles)
        {
            Escrever(new Rect(20f, ALTURA_REF - 44f, 400f, 30f), Controles.NomeAjuda + ": mostrar controles", 18, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleLeft);
            return;
        }
        // os nomes vêm das teclas escolhidas no menu (Controles)
        string esq = Controles.NomeCompleto(Acao.Esquerda), dir = Controles.NomeCompleto(Acao.Direita);
        string cima = Controles.Nome(Acao.Cima), baixo = Controles.Nome(Acao.Baixo);
        string atk = Controles.Nome(Acao.Atacar), pulo = Controles.Nome(Acao.Pular);
        List<string> linhas = new List<string>
        {
            "<b>" + esq + "</b>  /  <b>" + dir + "</b>    andar",
            "<b>" + Controles.NomeCompleto(Acao.Correr) + "</b>    correr",
            "<b>" + pulo + "</b>    pular (segure = mais alto)",
            "<b>" + Controles.NomeCompleto(Acao.Atacar) + "</b>    atacar (combo x3)",
            "<b>" + cima + " + " + atk + "</b>  /  <b>" + baixo + " + " + atk + "</b> no ar    ataque ↑ / ↓",
            "<b>" + Controles.NomeCompleto(Acao.Parry) + "</b>    PARRY"
        };
        if (DadosJogo.TemEscalada)
        {
            linhas.Add("Parede + direção    agarrar");
            linhas.Add("   <b>" + cima + "</b> sobe  |  <b>" + pulo + "</b> pula da parede");
        }
        if (DadosJogo.TemDash) linhas.Add("<b>" + Controles.NomeCompleto(Acao.Dash) + "</b>    DASH (invencível por 1s)");
        if (DadosJogo.TemMagia) linhas.Add("<b>" + Controles.NomeCompleto(Acao.Magia) + "</b>    MAGIA: corte mágico (quebra o gelo)");
        linhas.Add("<b>" + Controles.Nome(Acao.Interagir) + "</b>    conversar");
        linhas.Add("<b>ESC</b>  pausa      <b>" + Controles.NomeAjuda + "</b>  esconder");
        float alturaLinha = 27f;
        float h = linhas.Count * alturaLinha + 20f;
        float y = ALTURA_REF - h - 20f;
        Caixa(new Rect(16f, y, 560f, h), new Color(0f, 0f, 0f, 0.35f));
        for (int i = 0; i < linhas.Count; i++)
            EscreverSemTraduzir(new Rect(30f, y + 10f + i * alturaLinha, 540f, alturaLinha), linhas[i], 19, new Color(1f, 1f, 1f, 0.88f), TextAnchor.MiddleLeft);
    }

    void DesenharPausa(float largura)
    {
        if (!GerenciadorJogo.Pausado) return;
        Caixa(new Rect(0f, 0f, largura, ALTURA_REF), new Color(0f, 0f, 0f, 0.6f));
        Escrever(new Rect(0f, 380f, largura, 90f), "PAUSADO", 72, Color.white, TextAnchor.MiddleCenter);
        EscreverSemTraduzir(new Rect(0f, 480f, largura, 50f), "ESC: continuar        R: reiniciar a fase        M: menu principal", 30, new Color(0.85f, 0.85f, 0.9f), TextAnchor.MiddleCenter);
        EscreverSemTraduzir(new Rect(0f, 540f, largura, 40f), "(o jogo fica salvo no começo de cada fase)", 22, new Color(0.7f, 0.7f, 0.78f), TextAnchor.MiddleCenter, true, FontStyle.Italic);
    }

    void DesenharAvisoSalvo(float largura)
    {
        float resta = fimAvisoSalvo - Time.unscaledTime;
        if (resta <= 0f) return;
        float a = Mathf.Clamp01(resta / 0.5f) * Mathf.Clamp01((2.5f - resta) / 0.3f);
        EscreverSemTraduzir(new Rect(largura - 330f, ALTURA_REF - 60f, 300f, 36f), "JOGO SALVO", 22, new Color(0.6f, 1f, 0.65f, a), TextAnchor.MiddleRight);
    }

    void DesenharResultado(float largura)
    {
        GerenciadorJogo g = GerenciadorJogo.Instancia;
        if (g == null || !g.MostrandoResultado) return;
        float w = 720f, h = 480f;
        float x = (largura - w) * 0.5f, y = (ALTURA_REF - h) * 0.5f;
        Rect caixa = new Rect(x, y, w, h);
        Caixa(new Rect(0f, 0f, largura, ALTURA_REF), new Color(0f, 0f, 0f, 0.5f));
        Caixa(caixa, new Color(0.06f, 0.06f, 0.1f, 0.95f));
        Borda(caixa, new Color(1f, 0.85f, 0.3f), 4f);

        Escrever(new Rect(x, y + 30f, w, 70f), g.nomeFase + " CONCLUÍDA!", 52, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleCenter);

        int minutos = Mathf.FloorToInt(g.TempoFase / 60f);
        int segundos = Mathf.FloorToInt(g.TempoFase % 60f);
        GerenciadorTutorial t = GerenciadorTutorial.Instancia;
        string treino = t == null ? "-" : (t.Concluido ? "concluído" : "pulado");
        string[] linhas =
        {
            "Pontos:   " + DadosJogo.Pontos,
            "Gemas:   " + DadosJogo.Gemas,
            "Relíquias:   " + DadosJogo.ReliquiasFase + " de " + DadosJogo.ReliquiasNaFase,
            "Tempo:   " + minutos + ":" + segundos.ToString("00"),
            "Treino:   " + treino
        };
        for (int i = 0; i < linhas.Length; i++)
            Escrever(new Rect(x + 90f, y + 130f + i * 50f, w - 180f, 44f), linhas[i], 32, Color.white, TextAnchor.MiddleLeft);

        float pisca = (Mathf.Sin(Time.unscaledTime * 4f) + 1f) * 0.5f;
        Escrever(new Rect(x, y + h - 70f, w, 44f), "Aperte E para continuar", 28, new Color(1f, 1f, 1f, 0.5f + 0.5f * pisca), TextAnchor.MiddleCenter);
    }

    // Tela final do jogo (depois de vencer o chefe)
    void DesenharFimDeJogo(float largura)
    {
        GerenciadorJogo g = GerenciadorJogo.Instancia;
        if (g == null || !g.MostrandoFimDeJogo) return;
        Caixa(new Rect(0f, 0f, largura, ALTURA_REF), new Color(0.02f, 0.01f, 0.04f, 0.94f));
        Color ouro = new Color(1f, 0.85f, 0.3f);
        Escrever(new Rect(0f, 120f, largura, 110f), string.IsNullOrEmpty(g.tituloFinal) ? "FIM DE JOGO" : g.tituloFinal, 92, ouro, TextAnchor.MiddleCenter);
        Escrever(new Rect(0f, 240f, largura, 50f), g.mensagemFinal, 34, Color.white, TextAnchor.MiddleCenter);

        string[] linhas =
        {
            "Pontos:   " + DadosJogo.Pontos,
            "Gemas:   " + DadosJogo.Gemas,
            "Relíquias:   " + DadosJogo.ReliquiasTotal
        };
        for (int i = 0; i < linhas.Length; i++)
            Escrever(new Rect(0f, 340f + i * 50f, largura, 46f), linhas[i], 32, new Color(0.85f, 0.95f, 1f), TextAnchor.MiddleCenter);

        Caixa(new Rect(largura * 0.5f - 240f, 520f, 480f, 3f), new Color(1f, 0.85f, 0.3f, 0.6f));
        Escrever(new Rect(0f, 550f, largura, 220f), g.creditos, 28, new Color(1f, 1f, 1f, 0.85f), TextAnchor.UpperCenter, true, FontStyle.Normal);

        float pisca = (Mathf.Sin(Time.unscaledTime * 4f) + 1f) * 0.5f;
        string rodape = g.TemProximoCapitulo ? "Aperte E para continuar a história" : "Aperte E para voltar ao menu";
        Escrever(new Rect(0f, ALTURA_REF - 140f, largura, 50f), rodape, 30, new Color(1f, 1f, 1f, 0.5f + 0.5f * pisca), TextAnchor.MiddleCenter);
    }
}
