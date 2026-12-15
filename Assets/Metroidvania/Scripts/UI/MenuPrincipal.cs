using UnityEngine;

// =====================================================================
//  MENU PRINCIPAL (tela inicial)
//  Continuar (do save) | Novo Jogo (recomeça do zero) | Controles (trocar
//  as teclas) | Sair. Funciona com mouse, teclado e controle.
//  Atrás do menu: a protagonista andando pelo campo (com o cenário e a
//  música da Fase 1). Desenhado com OnGUI, como o HUD.
// =====================================================================
public class MenuPrincipal : MonoBehaviour
{
    [Header("Textos (dá para editar aqui)")]
    public string titulo = "METROIDVANIA";
    public string subtitulo = "Um jogo de Lais Mendes";
    public string rodape = "UNIFECAF  ·  Game Development";

    [Header("Cena de fundo")]
    [Tooltip("Velocidade da câmera (e da protagonista) andando pelo campo")]
    public float velocidade = 2.4f;
    public float xInicio = 0f, xFim = 120f;
    public Material materialSprites;

    enum Tela { Principal, ConfirmarNovo, Controles }
    enum Item { Continuar, NovoJogo, Controles, Sair }

    const float ALTURA_REF = 1080f;
    static readonly Color Ouro = new Color(1f, 0.85f, 0.35f);
    static readonly Color Claro = new Color(1f, 0.96f, 0.85f);

    Tela tela = Tela.Principal;
    Item[] itens;
    int selecionado;
    int selConfirmar = 1;            // 0 = sim, 1 = não (começa no "não", por segurança)
    // tela de controles: linha (ação, ou as 2 linhas de botões no fim) e coluna (tecla 1 ou 2)
    int linha, coluna;
    bool esperandoTecla, esperandoSoltar;
    string aviso;
    float fimAviso;

    GUIStyle estilo;
    float escala = 1f, largura = 1920f;
    float escuro = 1f;               // fade (1 = tela preta)
    bool saindo;
    string cenaDestino;

    Vector2 ultimoMouse;
    bool mouseMexeu;

    Camera cam;
    Transform heroi;
    AnimadorSprite arte;

    void Start()
    {
        Time.timeScale = 1f;
        cam = Camera.main;
        MontarItens();
        selecionado = 0;
        // protagonista andando (pixel art; se não tiver as imagens, fica só o cenário)
        GameObject h = new GameObject("Protagonista (menu)");
        heroi = h.transform;
        arte = AnimadorSprite.Criar(heroi, "heroina", 20, materialSprites);
        if (arte != null) arte.Tocar("andar", true);
        if (cam != null) cam.transform.position = new Vector3(xInicio, 2.5f, -10f);
    }

    void MontarItens()
    {
        itens = Salvamento.Existe
            ? new Item[] { Item.Continuar, Item.NovoJogo, Item.Controles, Item.Sair }
            : new Item[] { Item.NovoJogo, Item.Controles, Item.Sair };
    }

    string TextoItem(Item i)
    {
        switch (i)
        {
            case Item.Continuar: return "CONTINUAR";
            case Item.NovoJogo: return "NOVO JOGO";
            case Item.Controles: return "CONTROLES";
            default: return "SAIR";
        }
    }

    // ------------------------------------------------------------------
    void Update()
    {
        // fundo: câmera e protagonista andando (volta ao começo com um fade)
        if (cam != null)
        {
            Vector3 p = cam.transform.position;
            p.x += velocidade * Time.unscaledDeltaTime;
            if (p.x > xFim) p.x = xInicio;
            cam.transform.position = p;
            if (heroi != null) heroi.position = new Vector3(p.x - 5.5f, 0f, 0f);
        }

        if (saindo)
        {
            escuro = Mathf.MoveTowards(escuro, 1f, Time.unscaledDeltaTime * 2.2f);
            if (escuro >= 1f && cenaDestino != null)
            {
                string c = cenaDestino;
                cenaDestino = null;
                if (c == "continuar") Salvamento.Continuar();
                else Salvamento.NovoJogo();
            }
            return;
        }
        escuro = Mathf.MoveTowards(escuro, 0f, Time.unscaledDeltaTime * 1.5f);

        switch (tela)
        {
            case Tela.Principal: AtualizarPrincipal(); break;
            case Tela.ConfirmarNovo: AtualizarConfirmar(); break;
            case Tela.Controles: AtualizarControles(); break;
        }
    }

    void Tocar(Som s)
    {
        GerenciadorAudio.Tocar(s, 0.7f, 0f);
    }

    void AtualizarPrincipal()
    {
        if (Controles.MenuCima) { selecionado = (selecionado + itens.Length - 1) % itens.Length; Tocar(Som.Pouso); }
        if (Controles.MenuBaixo) { selecionado = (selecionado + 1) % itens.Length; Tocar(Som.Pouso); }
        if (Controles.MenuConfirmar) Escolher(itens[selecionado]);
    }

    void Escolher(Item i)
    {
        Tocar(Som.Coleta);
        switch (i)
        {
            case Item.Continuar:
                Sair("continuar");
                break;
            case Item.NovoJogo:
                if (Salvamento.Existe) { tela = Tela.ConfirmarNovo; selConfirmar = 1; }
                else Sair("novo");
                break;
            case Item.Controles:
                tela = Tela.Controles;
                linha = 0; coluna = 0;
                esperandoTecla = false;
                break;
            default:
#if UNITY_EDITOR
                MostrarAviso("(no editor o SAIR não fecha nada: pare o Play)");
#else
                Application.Quit();
#endif
                break;
        }
    }

    void Sair(string destino)
    {
        saindo = true;
        cenaDestino = destino;
    }

    void AtualizarConfirmar()
    {
        if (Controles.MenuEsquerda || Controles.MenuDireita || Controles.MenuCima || Controles.MenuBaixo) selConfirmar = 1 - selConfirmar;
        if (Controles.MenuVoltar) { tela = Tela.Principal; return; }
        if (Controles.MenuConfirmar) Confirmar(selConfirmar == 0);
    }

    void Confirmar(bool sim)
    {
        Tocar(Som.Coleta);
        if (sim) Sair("novo");
        else tela = Tela.Principal;
    }

    // ------------------------- tela de controles -------------------------
    int LinhasControles { get { return Controles.NumAcoes + 1; } }   // ações + linha de botões

    void AtualizarControles()
    {
        if (esperandoTecla)
        {
            if (esperandoSoltar)
            {
                if (!Controles.AlgumaTeclaSegurada()) esperandoSoltar = false;
                return;
            }
            if (Controles.CancelarPressionado)
            {
                esperandoTecla = false;
                return;
            }
            KeyCode k = Controles.TeclaApertadaAgora();
            if (k != KeyCode.None) DefinirTecla(k);
            return;
        }
        if (Controles.MenuVoltar) { tela = Tela.Principal; Tocar(Som.Pouso); return; }
        if (Controles.MenuCima) linha = (linha + LinhasControles - 1) % LinhasControles;
        if (Controles.MenuBaixo) linha = (linha + 1) % LinhasControles;
        if (Controles.MenuEsquerda || Controles.MenuDireita) coluna = 1 - coluna;
        if (Controles.ApagarPressionado && linha < Controles.NumAcoes)
        {
            Controles.Definir((Acao)linha, coluna, KeyCode.None);
            Tocar(Som.Pouso);
        }
        if (Controles.MenuConfirmar) Ativar(linha, coluna);
    }

    void Ativar(int l, int c)
    {
        if (l < Controles.NumAcoes)
        {
            esperandoTecla = true;
            esperandoSoltar = true;      // espera soltar o ENTER / clique antes de ouvir a tecla nova
            linha = l; coluna = c;
            Tocar(Som.Coleta);
        }
        else if (c == 0)
        {
            Controles.RestaurarPadrao();
            MostrarAviso("Teclas padrão restauradas!");
            Tocar(Som.Sucesso);
        }
        else
        {
            tela = Tela.Principal;
            Tocar(Som.Pouso);
        }
    }

    void DefinirTecla(KeyCode k)
    {
        Acao a = (Acao)linha;
        int tirou = Controles.Definir(a, coluna, k);
        esperandoTecla = false;
        Tocar(Som.Checkpoint);
        if (tirou >= 0)
            MostrarAviso(Controles.NomeTecla(k) + " saiu de \"" + Controles.NomeDaAcao((Acao)tirou) + "\" (escolha outra tecla para lá)");
        else
            MostrarAviso(Controles.NomeDaAcao(a) + ": " + Controles.NomeTecla(k));
    }

    void MostrarAviso(string t)
    {
        aviso = t;
        fimAviso = Time.unscaledTime + 3.5f;
    }

    // ==================================================================
    //  DESENHO
    // ==================================================================
    void OnGUI()
    {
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
        largura = Screen.width / escala;
        Event e = Event.current;
        Vector2 mouse = e.mousePosition / escala;
        bool clique = e.type == EventType.MouseDown && e.button == 0 && !saindo;
        bool desenhar = e.type == EventType.Repaint;
        // o mouse só muda a seleção quando ele se mexe (senão atrapalha quem usa as setas)
        if (desenhar)
        {
            float dx = mouse.x - ultimoMouse.x, dy = mouse.y - ultimoMouse.y;
            mouseMexeu = dx * dx + dy * dy > 4f;
            ultimoMouse = mouse;
        }

        if (desenhar)
        {
            // escurece um pouco as laterais para o texto ler bem
            Caixa(new Rect(0f, 0f, largura, ALTURA_REF), new Color(0.02f, 0.02f, 0.05f, 0.25f));
        }

        if (tela == Tela.Principal) DesenharPrincipal(mouse, clique, desenhar);
        else if (tela == Tela.ConfirmarNovo) DesenharConfirmar(mouse, clique, desenhar);
        else DesenharControles(mouse, clique, desenhar);

        if (desenhar)
        {
            if (!string.IsNullOrEmpty(aviso) && Time.unscaledTime < fimAviso)
            {
                float a = Mathf.Clamp01((fimAviso - Time.unscaledTime) / 0.5f);
                Escrever(new Rect(0f, ALTURA_REF - 70f, largura, 40f), aviso, 24, new Color(0.65f, 1f, 0.7f, a), TextAnchor.MiddleCenter);
            }
            if (escuro > 0.001f) Caixa(new Rect(0f, 0f, largura, ALTURA_REF), new Color(0f, 0f, 0f, escuro));
        }
        if (clique) e.Use();
    }

    void DesenharPrincipal(Vector2 mouse, bool clique, bool desenhar)
    {
        if (desenhar)
        {
            float pulsa = (Mathf.Sin(Time.unscaledTime * 1.6f) + 1f) * 0.5f;
            Escrever(new Rect(0f, 120f, largura, 140f), titulo, 104, Color.Lerp(Ouro, Claro, pulsa * 0.35f), TextAnchor.MiddleCenter);
            Escrever(new Rect(0f, 260f, largura, 50f), subtitulo, 32, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter, true, FontStyle.Italic);
            Escrever(new Rect(0f, ALTURA_REF - 46f, largura, 36f), rodape, 20, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleCenter, true, FontStyle.Normal);
        }
        float w = 520f, h = 74f, y0 = 420f;
        float x = (largura - w) * 0.5f;
        for (int i = 0; i < itens.Length; i++)
        {
            Rect r = new Rect(x, y0 + i * (h + 16f), w, h);
            if (r.Contains(mouse) && !saindo)
            {
                if (selecionado != i && desenhar && mouseMexeu) selecionado = i;
                if (clique) { selecionado = i; Escolher(itens[i]); }
            }
            if (!desenhar) continue;
            bool sel = i == selecionado;
            Caixa(r, sel ? new Color(0.12f, 0.1f, 0.2f, 0.92f) : new Color(0.05f, 0.05f, 0.1f, 0.72f));
            Borda(r, sel ? Ouro : new Color(1f, 1f, 1f, 0.25f), sel ? 4f : 2f);
            string t = TextoItem(itens[i]);
            if (sel) t = "›  " + t + "  ‹";
            Escrever(new Rect(r.x, r.y + (itens[i] == Item.Continuar ? -10f : 0f), r.width, r.height), t, 38, sel ? Ouro : Color.white, TextAnchor.MiddleCenter);
            if (itens[i] == Item.Continuar)
                Escrever(new Rect(r.x, r.y + 38f, r.width, 30f), Salvamento.NomeFaseSalva + "   ·   " + Salvamento.GemasSalvas + " gemas   ·   " + Salvamento.PontosSalvos + " pontos",
                         20, new Color(0.75f, 0.9f, 1f), TextAnchor.MiddleCenter, true, FontStyle.Normal);
        }
        if (desenhar)
            Escrever(new Rect(0f, y0 + itens.Length * (h + 16f) + 20f, largura, 34f),
                     "↑ ↓  escolher     ENTER  confirmar     (ou use o mouse)", 20, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter, true, FontStyle.Normal);
    }

    void DesenharConfirmar(Vector2 mouse, bool clique, bool desenhar)
    {
        float w = 900f, h = 340f;
        float x = (largura - w) * 0.5f, y = (ALTURA_REF - h) * 0.5f;
        if (desenhar)
        {
            Caixa(new Rect(x, y, w, h), new Color(0.05f, 0.04f, 0.1f, 0.95f));
            Borda(new Rect(x, y, w, h), new Color(1f, 0.55f, 0.45f), 4f);
            Escrever(new Rect(x, y + 30f, w, 60f), "COMEÇAR DO ZERO?", 46, new Color(1f, 0.7f, 0.6f), TextAnchor.MiddleCenter);
            Escrever(new Rect(x + 40f, y + 100f, w - 80f, 90f),
                     "O jogo salvo (" + Salvamento.NomeFaseSalva + ", " + Salvamento.GemasSalvas + " gemas) vai ser apagado\ne você recomeça na Fase 1, sem as habilidades.",
                     26, Color.white, TextAnchor.MiddleCenter, true, FontStyle.Normal);
        }
        string[] op = { "SIM, RECOMEÇAR", "NÃO, VOLTAR" };
        for (int i = 0; i < 2; i++)
        {
            Rect r = new Rect(x + 60f + i * 410f, y + h - 110f, 370f, 70f);
            if (r.Contains(mouse))
            {
                if (desenhar && mouseMexeu) selConfirmar = i;
                if (clique) Confirmar(i == 0);
            }
            if (!desenhar) continue;
            bool sel = selConfirmar == i;
            Caixa(r, sel ? new Color(0.16f, 0.1f, 0.18f, 1f) : new Color(0.08f, 0.07f, 0.12f, 1f));
            Borda(r, sel ? Ouro : new Color(1f, 1f, 1f, 0.25f), sel ? 4f : 2f);
            Escrever(r, op[i], 30, sel ? Ouro : Color.white, TextAnchor.MiddleCenter);
        }
    }

    void DesenharControles(Vector2 mouse, bool clique, bool desenhar)
    {
        int n = Controles.NumAcoes;
        float w = Mathf.Min(1300f, largura - 80f);
        float x = (largura - w) * 0.5f;
        float y0 = 150f, hl = 58f;
        float colNome = w * 0.44f, colTecla = (w - colNome - 30f) * 0.5f;
        if (desenhar)
        {
            Caixa(new Rect(x - 20f, 40f, w + 40f, ALTURA_REF - 80f), new Color(0.03f, 0.03f, 0.07f, 0.9f));
            Escrever(new Rect(0f, 50f, largura, 70f), "CONTROLES", 56, Ouro, TextAnchor.MiddleCenter);
            Escrever(new Rect(x + colNome, y0 - 40f, colTecla, 34f), "TECLA", 22, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
            Escrever(new Rect(x + colNome + colTecla + 30f, y0 - 40f, colTecla, 34f), "ALTERNATIVA", 22, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
        }
        for (int i = 0; i < n; i++)
        {
            Acao a = (Acao)i;
            float y = y0 + i * hl;
            bool semTecla = Controles.SemTecla(a);
            if (desenhar)
                Escrever(new Rect(x + 10f, y, colNome - 10f, hl - 8f), Controles.NomeDaAcao(a) + (semTecla ? "  <color=#ff7060>(sem tecla!)</color>" : ""),
                         26, Color.white, TextAnchor.MiddleLeft, true, FontStyle.Normal);
            for (int c = 0; c < 2; c++)
            {
                Rect r = new Rect(x + colNome + c * (colTecla + 30f), y + 4f, colTecla, hl - 12f);
                if (r.Contains(mouse) && !esperandoTecla)
                {
                    if (desenhar && mouseMexeu) { linha = i; coluna = c; }
                    if (clique) Ativar(i, c);
                }
                if (!desenhar) continue;
                bool sel = linha == i && coluna == c;
                bool ouvindo = sel && esperandoTecla;
                Caixa(r, ouvindo ? new Color(0.3f, 0.22f, 0.05f, 0.95f) : (sel ? new Color(0.14f, 0.12f, 0.24f, 0.95f) : new Color(0.08f, 0.08f, 0.13f, 0.9f)));
                Borda(r, sel ? Ouro : new Color(1f, 1f, 1f, 0.2f), sel ? 3f : 1.5f);
                string t = ouvindo ? "aperte uma tecla..." : Controles.NomeTecla(Controles.Tecla(a, c));
                Escrever(r, t, ouvindo ? 22 : 28, ouvindo ? Ouro : Color.white, TextAnchor.MiddleCenter);
            }
        }
        // botões
        float yb = y0 + n * hl + 18f;
        string[] botoes = { "RESTAURAR PADRÃO", "VOLTAR" };
        for (int c = 0; c < 2; c++)
        {
            Rect r = new Rect(x + colNome + c * (colTecla + 30f), yb, colTecla, 60f);
            if (r.Contains(mouse) && !esperandoTecla)
            {
                if (desenhar && mouseMexeu) { linha = n; coluna = c; }
                if (clique) Ativar(n, c);
            }
            if (!desenhar) continue;
            bool sel = linha == n && coluna == c;
            Caixa(r, sel ? new Color(0.14f, 0.12f, 0.24f, 0.95f) : new Color(0.08f, 0.08f, 0.13f, 0.9f));
            Borda(r, sel ? Ouro : new Color(1f, 1f, 1f, 0.25f), sel ? 3f : 1.5f);
            Escrever(r, botoes[c], 26, sel ? Ouro : Color.white, TextAnchor.MiddleCenter);
        }
        if (desenhar)
        {
            string ajuda = esperandoTecla
                ? "Aperte a tecla (ou botão do mouse) para \"" + Controles.NomeDaAcao((Acao)linha) + "\"      ESC: cancelar"
                : "Setas: escolher     ENTER ou clique: trocar     DELETE: apagar     ESC: voltar";
            Escrever(new Rect(0f, yb + 74f, largura, 34f), ajuda, 22, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter, true, FontStyle.Normal);
            Escrever(new Rect(0f, yb + 108f, largura, 30f),
                     "Fixas: ESC pausa  ·  F1 controles na tela  ·  Controle (joystick): A pula, X ataca, B parry, RB magia, RT dash, Y conversa",
                     18, new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleCenter, true, FontStyle.Normal);
            Escrever(new Rect(0f, yb + 136f, largura, 30f), "Os mestres do treino e as placas mostram as teclas que você escolher aqui.",
                     18, new Color(0.7f, 1f, 0.75f, 0.7f), TextAnchor.MiddleCenter, true, FontStyle.Italic);
        }
    }

    // ------------------------- ajudantes de desenho -------------------------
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

    void Borda(Rect r, Color cor, float esp)
    {
        Caixa(new Rect(r.x, r.y, r.width, esp), cor);
        Caixa(new Rect(r.x, r.yMax - esp, r.width, esp), cor);
        Caixa(new Rect(r.x, r.y, esp, r.height), cor);
        Caixa(new Rect(r.xMax - esp, r.y, esp, r.height), cor);
    }

    void Escrever(Rect r, string texto, int tamanho, Color cor, TextAnchor alinhamento, bool sombra = true, FontStyle fonte = FontStyle.Bold)
    {
        estilo.fontSize = Mathf.Max(8, Mathf.RoundToInt(tamanho * escala));
        estilo.alignment = alinhamento;
        estilo.fontStyle = fonte;
        Rect real = Real(r);
        if (sombra)
        {
            float d = Mathf.Max(1f, 3f * escala);
            GUI.color = new Color(0f, 0f, 0f, cor.a * 0.9f);
            GUI.Label(new Rect(real.x + d, real.y + d, real.width, real.height), texto, estilo);
        }
        GUI.color = cor;
        GUI.Label(real, texto, estilo);
        GUI.color = Color.white;
    }
}
