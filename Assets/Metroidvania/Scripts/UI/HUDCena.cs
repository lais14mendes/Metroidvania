using UnityEngine;

// =====================================================================
//  HUD - CENA (cutscene)  (continuação do HUD.cs: "partial class")
//  O que a cena final pede para a tela: faixas pretas de cinema,
//  escurecer, ficar vermelha, tela preta com "CONTINUA..." e o aviso
//  "Segure E para pular". Quem mexe nesses valores é o CenaFinal.cs.
// =====================================================================
public partial class HUD
{
    public static bool CenaAtiva;
    public static float CenaFaixas;          // 0..1 faixas pretas em cima e embaixo
    public static float CenaEscuro;          // 0..1 a tela escurece (mais forte nas bordas)
    public static float CenaVermelho;        // 0..1 a tela fica vermelha
    public static float CenaPreto;           // 0..1 tela preta (no fim)
    public static string CenaTitulo;         // texto grande no meio (ex.: "CONTINUA...")
    public static string CenaSubtitulo;
    public static float CenaTituloAlfa;
    public static float CenaPular = -1f;     // progresso do "segure para pular" (-1 = escondido)
    public static float RitmoCoracao = 1f;   // 1 = normal | maior = o coração bate mais devagar
    public static bool CoracaoMudo;          // true = o coração para de tocar

    static Texture2D texEscuroBorda;

    public static void ZerarCena()
    {
        CenaAtiva = false;
        CenaFaixas = CenaEscuro = CenaVermelho = CenaPreto = CenaTituloAlfa = 0f;
        CenaTitulo = CenaSubtitulo = null;
        CenaPular = -1f;
        RitmoCoracao = 1f;
        CoracaoMudo = false;
    }

    // Escuro e vermelho por cima do jogo (embaixo da caixa de diálogo)
    void DesenharCenaTela(float largura)
    {
        if (!CenaAtiva) return;
        Rect tela = new Rect(0f, 0f, largura, ALTURA_REF);
        if (CenaEscuro > 0.002f)
        {
            Caixa(tela, new Color(0f, 0f, 0f, CenaEscuro * 0.5f));
            if (texEscuroBorda == null) texEscuroBorda = TexturaBordaEscura();
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(CenaEscuro * 1.15f));
            GUI.DrawTexture(Real(tela), texEscuroBorda);
            GUI.color = Color.white;
        }
        if (CenaVermelho > 0.002f)
        {
            Caixa(tela, new Color(0.55f, 0f, 0.04f, CenaVermelho * 0.45f));
            GarantirTexturas();
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(CenaVermelho * 1.2f));
            GUI.DrawTexture(Real(tela), texVinheta);
            GUI.color = Color.white;
        }
    }

    // Faixas pretas de cinema (entram deslizando)
    void DesenharFaixas(float largura)
    {
        if (CenaFaixas <= 0.002f) return;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(CenaFaixas));
        float h = 96f * k;
        Caixa(new Rect(0f, 0f, largura, h), Color.black);
        Caixa(new Rect(0f, ALTURA_REF - h, largura, h), Color.black);
    }

    // Tela preta do fim, o título "CONTINUA..." e o aviso de pular
    void DesenharCenaPreto(float largura)
    {
        if (CenaPreto > 0.002f) Caixa(new Rect(0f, 0f, largura, ALTURA_REF), new Color(0f, 0f, 0f, Mathf.Clamp01(CenaPreto)));
        if (!string.IsNullOrEmpty(CenaTitulo) && CenaTituloAlfa > 0.002f)
        {
            Color ouro = new Color(1f, 0.85f, 0.3f, CenaTituloAlfa);
            EscreverSemTraduzir(new Rect(0f, ALTURA_REF * 0.5f - 80f, largura, 120f), CenaTitulo, 92, ouro, TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(CenaSubtitulo))
                EscreverSemTraduzir(new Rect(0f, ALTURA_REF * 0.5f + 40f, largura, 50f), CenaSubtitulo, 30,
                                    new Color(1f, 1f, 1f, CenaTituloAlfa * 0.8f), TextAnchor.MiddleCenter, true, FontStyle.Italic);
        }
        if (CenaAtiva && CenaPular >= 0f && !GerenciadorJogo.Pausado)
        {
            float w = 380f, x = largura - w - 30f, y = 26f;
            string texto = "Segure " + Controles.Nome(Acao.Interagir) + " para pular a cena";
            EscreverSemTraduzir(new Rect(x, y, w, 30f), texto, 20, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleRight, true, FontStyle.Normal);
            if (CenaPular > 0.001f)
            {
                Caixa(new Rect(x + w - 220f, y + 34f, 220f, 6f), new Color(1f, 1f, 1f, 0.2f));
                Caixa(new Rect(x + w - 220f, y + 34f, 220f * Mathf.Clamp01(CenaPular), 6f), new Color(1f, 0.85f, 0.35f, 0.95f));
            }
        }
    }

    // Preto nas bordas, transparente no meio
    static Texture2D TexturaBordaEscura()
    {
        const int W = 64, H = 64;
        Color32[] px = new Color32[W * H];
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float nx = (x + 0.5f) / W * 2f - 1f, ny = (y + 0.5f) / H * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny) / 1.3f;
                float a = Mathf.Clamp01((d - 0.3f) / 0.7f);
                a = a * a * (3f - 2f * a) * 0.95f;
                px[y * W + x] = new Color32(0, 0, 0, (byte)(a * 255f));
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
