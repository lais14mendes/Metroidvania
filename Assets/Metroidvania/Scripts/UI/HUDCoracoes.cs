using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  HUD - CORAÇÕES DA VIDA  (continuação do HUD.cs: "partial class")
//  Cada vida é um coração em pixel art.
//  - Levou dano: o coração treme, fica branco e EXPLODE em pedacinhos,
//    deixando o espaço vazio (só o contorno).
//  - Curou / renasceu: o coração volta "pulando".
//  - Ficou com 1 coração só: as bordas da tela ficam vermelhas e toca
//    um coração batendo (tum-tum). O coração que sobrou pulsa junto.
// =====================================================================
public partial class HUD
{
    const float CORACAO_X = 36f, CORACAO_Y = 32f;
    const float CORACAO_LARGURA = 52f, CORACAO_ALTURA = 48f;   // 13 x 12 pixels, cada pixel = 4x4
    const float CORACAO_ESPACO = 58f;
    const float T_TREMER = 0.14f;        // tempo tremendo/branco antes de estourar
    const float T_VOLTAR = 0.35f;        // tempo do coração "pulando" de volta
    const float INTERVALO_BATIDA = 0.95f;
    const float GRAVIDADE_PEDACOS = 1100f;

    // X = contorno | R = vermelho | L = vermelho claro | W = brilho | D = sombra | . = transparente
    static readonly string[] DesenhoCoracao =
    {
        "..XXX...XXX..",
        ".XLLRX.XRRRX.",
        "XLWWLRXRRRRDX",
        "XLWLRRRRRRRDX",
        "XLLRRRRRRRRDX",
        "XRRRRRRRRRRDX",
        ".XRRRRRRRRDX.",
        "..XRRRRRRDX..",
        "...XRRRRDX...",
        "....XRRDX....",
        ".....XDX.....",
        "......X......",
    };

    static readonly Color CorContornoCheio = new Color(0.2f, 0.03f, 0.07f);
    static readonly Color CorVermelho = new Color(0.93f, 0.16f, 0.27f);
    static readonly Color CorVermelhoClaro = new Color(1f, 0.47f, 0.52f);
    static readonly Color CorSombra = new Color(0.6f, 0.06f, 0.16f);
    static readonly Color CorContornoVazio = new Color(0.42f, 0.18f, 0.22f, 0.95f);
    static readonly Color CorDentroVazio = new Color(0.1f, 0.04f, 0.07f, 0.7f);

    static Texture2D texCheio, texVazio, texBranco, texVinheta;

    class EstadoCoracao
    {
        public float inicio = -99f;   // quando a animação começou (tempo real)
        public bool perdeu;           // true = explodindo | false = voltando
        public bool estourou;         // os pedacinhos já foram criados
    }

    class Pedaco
    {
        public Vector2 inicio, velocidade;
        public Color cor;
        public float nasceu, duracao, tamanho;
    }

    readonly List<EstadoCoracao> coracoes = new List<EstadoCoracao>();
    readonly List<Pedaco> pedacos = new List<Pedaco>();
    int vidaVista = -1;
    bool vidaBaixa;
    float proximaBatida, ultimaBatida = -99f, vinheta;

    // ------------------------- lógica (chamada no Update do HUD) -------------------------
    void AtualizarCoracoes()
    {
        float agora = Time.unscaledTime;
        for (int i = pedacos.Count - 1; i >= 0; i--)
            if (agora - pedacos[i].nasceu > pedacos[i].duracao) pedacos.RemoveAt(i);

        Jogador j = Jogador.Instancia;
        if (j == null)
        {
            vidaVista = -1;
            vidaBaixa = false;
            vinheta = 0f;
            return;
        }
        int max = Mathf.Max(1, j.vidaMaxima);
        int vida = Mathf.Clamp(j.Vida, 0, max);
        while (coracoes.Count < max) coracoes.Add(new EstadoCoracao());

        if (vidaVista < 0 || vidaVista > max) vidaVista = vida;   // primeira vez: sem animação
        if (vida < vidaVista)
        {
            // perdeu vida: os corações da direita explodem (um logo depois do outro)
            for (int i = vida; i < vidaVista; i++)
            {
                EstadoCoracao e = coracoes[i];
                e.inicio = agora + (vidaVista - 1 - i) * 0.07f;
                e.perdeu = true;
                e.estourou = false;
            }
        }
        else if (vida > vidaVista)
        {
            // curou: os corações voltam da esquerda para a direita
            for (int i = vidaVista; i < vida; i++)
            {
                EstadoCoracao e = coracoes[i];
                e.inicio = agora + (i - vidaVista) * 0.08f;
                e.perdeu = false;
                e.estourou = true;
            }
        }
        vidaVista = vida;

        for (int i = 0; i < coracoes.Count; i++)
        {
            EstadoCoracao e = coracoes[i];
            if (e.perdeu && !e.estourou && agora >= e.inicio + T_TREMER)
            {
                e.estourou = true;
                Estourar(i);
            }
        }

        // ---- vida baixa: tum-tum ----
        GerenciadorJogo g = GerenciadorJogo.Instancia;
        bool telaParada = GerenciadorJogo.Pausado || (g != null && (g.MostrandoResultado || g.MostrandoFimDeJogo));
        bool baixa = vida == 1 && max > 1 && j.Vivo;
        if (baixa && !vidaBaixa) proximaBatida = Time.time + 0.3f;   // acabou de ficar com 1: começa a bater
        vidaBaixa = baixa;
        // Time.time para no pause, então o coração para de bater junto
        if (baixa && !telaParada && !CoracaoMudo && Time.time >= proximaBatida)
        {
            GerenciadorAudio.Tocar(Som.Coracao, 1f, 0f);
            ultimaBatida = Time.time;
            proximaBatida = Time.time + INTERVALO_BATIDA * Mathf.Max(0.3f, RitmoCoracao);   // a cena final deixa mais lento
        }
        vinheta = Mathf.MoveTowards(vinheta, baixa ? 1f : 0f, Time.unscaledDeltaTime * (baixa ? 1.6f : 0.9f));
    }

    // 0..1: forte na batida ("tum") e na segunda batida ("tum"), depois some
    float PulsoCoracao()
    {
        float t = Time.time - ultimaBatida;
        if (t < 0f || t > 0.9f) return 0f;
        float tum1 = Mathf.Exp(-t * 11f);
        float t2 = t - 0.24f;
        float tum2 = t2 > 0f ? 0.75f * Mathf.Exp(-t2 * 11f) : 0f;
        return Mathf.Clamp01(Mathf.Max(tum1, tum2));
    }

    static Rect RetanguloCoracao(int i)
    {
        return new Rect(CORACAO_X + i * CORACAO_ESPACO, CORACAO_Y, CORACAO_LARGURA, CORACAO_ALTURA);
    }

    // O coração estoura em pedacinhos quadrados (que caem com gravidade) + faíscas brancas
    void Estourar(int i)
    {
        Vector2 c = RetanguloCoracao(i).center;
        float agora = Time.unscaledTime;
        Color[] cores = { CorVermelho, CorVermelho, CorVermelhoClaro, CorSombra, Color.white };
        const int N = 16;
        for (int k = 0; k < N; k++)
        {
            float ang = (k / (float)N) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            Pedaco p = new Pedaco();
            p.inicio = c + dir * Random.Range(4f, 14f);
            p.velocidade = dir * Random.Range(160f, 400f) + new Vector2(0f, -140f);   // y para baixo na tela: -140 = um pulinho para cima
            p.cor = cores[Random.Range(0, cores.Length)];
            p.tamanho = Random.value < 0.6f ? 8f : 4f;
            p.nasceu = agora;
            p.duracao = Random.Range(0.45f, 0.75f);
            pedacos.Add(p);
        }
        for (int k = 0; k < 8; k++)
        {
            float ang = (k / 8f) * Mathf.PI * 2f + 0.39f;
            Pedaco p = new Pedaco();
            p.inicio = c;
            p.velocidade = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 520f;
            p.cor = new Color(1f, 0.95f, 0.85f);
            p.tamanho = 4f;
            p.nasceu = agora;
            p.duracao = 0.18f;
            pedacos.Add(p);
        }
        if (pedacos.Count > 200) pedacos.RemoveRange(0, pedacos.Count - 200);
        GerenciadorAudio.Tocar(Som.Quebrar, 0.35f, 0.15f);
    }

    // ------------------------- desenho -------------------------
    void DesenharCoracoes()
    {
        Jogador j = Jogador.Instancia;
        GarantirTexturas();
        int max = j != null ? Mathf.Max(1, j.vidaMaxima) : 5;
        int vida = j != null ? Mathf.Clamp(j.Vida, 0, max) : 0;
        float agora = Time.unscaledTime;
        float pulso = vidaBaixa ? PulsoCoracao() : 0f;

        for (int i = 0; i < max; i++)
        {
            Rect r = RetanguloCoracao(i);
            EstadoCoracao e = i < coracoes.Count ? coracoes[i] : null;
            float t = e != null ? agora - e.inicio : 99f;

            // 1) explodindo: treme e vai ficando branco (ainda cheio)
            if (e != null && e.perdeu && t < T_TREMER)
            {
                if (t < 0f)
                {
                    DesenharCoracao(texCheio, r, 1f, Vector2.zero, Color.white);   // esperando a vez dele
                    continue;
                }
                float k = t / T_TREMER;
                Vector2 tremor = new Vector2(Random.Range(-3f, 3f), Random.Range(-3f, 3f)) * k;
                float s = 1f + 0.35f * k;
                DesenharCoracao(texCheio, r, s, tremor, Color.white);
                DesenharCoracao(texBranco, r, s, tremor, new Color(1f, 1f, 1f, k));
                continue;
            }

            if (i < vida)
            {
                // 2) cheio (talvez voltando com um pulinho)
                float s = 1f, branco = 0f;
                if (e != null && !e.perdeu && t < T_VOLTAR)
                {
                    if (t < 0f)
                    {
                        DesenharCoracao(texVazio, r, 1f, Vector2.zero, Color.white);
                        continue;
                    }
                    float k = t / T_VOLTAR;
                    s = Pulinho(k);
                    branco = 1f - k;
                }
                if (vidaBaixa && i == vida - 1) s *= 1f + 0.2f * pulso;   // o último coração bate junto com o som
                DesenharCoracao(texCheio, r, s, Vector2.zero, Color.white);
                if (branco > 0f) DesenharCoracao(texBranco, r, s, Vector2.zero, new Color(1f, 1f, 1f, branco * 0.8f));
            }
            else
            {
                // 3) vazio (logo depois de estourar ele "assenta" no lugar)
                float s = 1f;
                if (e != null && e.perdeu && t < T_TREMER + 0.3f)
                    s = Mathf.Lerp(0.4f, 1f, VoltaComMola((t - T_TREMER) / 0.3f));
                DesenharCoracao(texVazio, r, s, Vector2.zero, Color.white);
            }
        }

        // pedacinhos voando
        for (int i = 0; i < pedacos.Count; i++)
        {
            Pedaco p = pedacos[i];
            float t = agora - p.nasceu;
            if (t < 0f || t > p.duracao) continue;
            Vector2 pos = p.inicio + p.velocidade * t + new Vector2(0f, 0.5f * GRAVIDADE_PEDACOS * t * t);
            float k = t / p.duracao;
            Color c = p.cor;
            c.a *= 1f - k * k;
            float tam = p.tamanho * (1f - 0.4f * k);
            Caixa(new Rect(pos.x - tam * 0.5f, pos.y - tam * 0.5f, tam, tam), c);
        }
    }

    void DesenharCoracao(Texture2D tex, Rect r, float escalaCoracao, Vector2 deslocamento, Color cor)
    {
        if (tex == null) return;
        float w = r.width * escalaCoracao, h = r.height * escalaCoracao;
        Rect q = new Rect(r.center.x - w * 0.5f + deslocamento.x, r.center.y - h * 0.5f + deslocamento.y, w, h);
        GUI.color = cor;
        GUI.DrawTexture(Real(q), tex);
        GUI.color = Color.white;
    }

    // Bordas vermelhas da tela (vida baixa), pulsando com o coração
    void DesenharVinheta(float largura)
    {
        if (vinheta <= 0.002f) return;
        GarantirTexturas();
        float pulso = PulsoCoracao();
        Rect tela = new Rect(0f, 0f, largura, ALTURA_REF);
        GUI.color = new Color(1f, 1f, 1f, vinheta * (0.55f + 0.45f * pulso));
        GUI.DrawTexture(Real(tela), texVinheta);
        GUI.color = Color.white;
        Caixa(tela, new Color(0.65f, 0f, 0.05f, vinheta * (0.03f + 0.04f * pulso)));   // um tom vermelho bem leve na tela toda
    }

    // 0 -> 1.25 -> 1 (o coração "pula" de volta)
    static float Pulinho(float k)
    {
        k = Mathf.Clamp01(k);
        if (k < 0.6f) return Mathf.Lerp(0f, 1.25f, k / 0.6f);
        return Mathf.Lerp(1.25f, 1f, (k - 0.6f) / 0.4f);
    }

    // passa um pouquinho do fim e volta (efeito "mola")
    static float VoltaComMola(float k)
    {
        k = Mathf.Clamp01(k);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float u = k - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    // ------------------------- texturas (criadas por código) -------------------------
    static void GarantirTexturas()
    {
        if (texCheio != null) return;
        texCheio = TexturaCoracao(0);
        texVazio = TexturaCoracao(1);
        texBranco = TexturaCoracao(2);
        texVinheta = TexturaVinheta();
    }

    // tipo 0 = cheio | 1 = vazio | 2 = silhueta branca (para o clarão)
    static Texture2D TexturaCoracao(int tipo)
    {
        int h = DesenhoCoracao.Length, w = DesenhoCoracao[0].Length;
        Color32[] px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            string linha = DesenhoCoracao[h - 1 - y];   // a textura começa de baixo
            for (int x = 0; x < w; x++)
            {
                char ch = linha[x];
                Color c = new Color(0f, 0f, 0f, 0f);
                if (ch != '.')
                {
                    if (tipo == 2) c = Color.white;
                    else if (tipo == 1) c = ch == 'X' ? CorContornoVazio : CorDentroVazio;
                    else
                    {
                        switch (ch)
                        {
                            case 'X': c = CorContornoCheio; break;
                            case 'L': c = CorVermelhoClaro; break;
                            case 'W': c = Color.white; break;
                            case 'D': c = CorSombra; break;
                            default: c = CorVermelho; break;
                        }
                    }
                }
                px[y * w + x] = c;
            }
        }
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Point;       // pixel art: sem borrar
        t.wrapMode = TextureWrapMode.Clamp;
        t.SetPixels32(px);
        t.Apply(false, true);
        return t;
    }

    // Transparente no meio e vermelho nas bordas
    static Texture2D TexturaVinheta()
    {
        const int W = 64, H = 64;
        Color32[] px = new Color32[W * H];
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float nx = (x + 0.5f) / W * 2f - 1f, ny = (y + 0.5f) / H * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny) / 1.25f;
                float a = Mathf.Clamp01((d - 0.45f) / 0.55f);
                a = a * a * (3f - 2f * a) * 0.62f;
                px[y * W + x] = new Color(0.78f, 0.02f, 0.06f, a);
            }
        }
        Texture2D t = new Texture2D(W, H, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.SetPixels32(px);
        t.Apply(false, true);
        return t;
    }
}
