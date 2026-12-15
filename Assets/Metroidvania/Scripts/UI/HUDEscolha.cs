using UnityEngine;

// =====================================================================
//  HUD - A ESCOLHA NA PORTA  (continuação do HUD.cs: "partial class")
//  Na transformação do Espectro Glacial a câmera mostra a porta gigante
//  e aparecem duas opções:
//    ENTRAR ...... vermelha, com sangue escorrendo, pulsando, com
//                  detalhes vermelhos em volta (ameaçadora)
//    AINDA NÃO ... branca, simples
//  Quem decide quando aparece e lê a escolha é a ArenaEspectro (as setas
//  ou o mouse escolhem; ENTER / ESPAÇO / E / o botão A confirmam).
// =====================================================================
public partial class HUD
{
    public static bool EscolhaAtiva;              // as opções estão na tela
    public static float EscolhaAlfa;              // 0..1 (aparecendo / sumindo)
    public static int EscolhaSelecionada;         // 0 = ENTRAR | 1 = AINDA NÃO
    public static int EscolhaConfirmada = -1;     // a opção escolhida (pisca); -1 = nenhuma ainda
    public static int EscolhaCliqueMouse = -1;    // o mouse clicou numa opção (a cena lê e volta para -1)
    public static string EscolhaTextoEntrar = "ENTRAR";
    public static string EscolhaTextoAindaNao = "AINDA NÃO";

    static readonly Color SangueEscuro = new Color(0.32f, 0f, 0.02f);
    static readonly Color Sangue = new Color(0.72f, 0.03f, 0.04f);
    static readonly Color SangueVivo = new Color(0.95f, 0.1f, 0.08f);
    static Texture2D texBrilhoEscolha;
    readonly Rect[] caixasEscolha = new Rect[2];
    static Vector2 ultimoMouseEscolha = new Vector2(-1f, -1f);

    public static void ZerarEscolha()
    {
        EscolhaAtiva = false;
        EscolhaAlfa = 0f;
        EscolhaSelecionada = 0;
        EscolhaConfirmada = -1;
        EscolhaCliqueMouse = -1;
        ultimoMouseEscolha = new Vector2(-1f, -1f);
    }

    static float Fracao(float x) { return x - Mathf.Floor(x); }

    // ---------- o mouse: passar por cima escolhe, clicar confirma ----------
    void EscolhaMouse(Event e)
    {
        if (!EscolhaAtiva || EscolhaAlfa < 0.6f || EscolhaConfirmada >= 0 || e == null) return;
        float esc = Screen.height / ALTURA_REF;
        if (esc <= 0f) return;
        Vector2 m = e.mousePosition / esc;
        if (e.type == EventType.MouseDown)
        {
            if (e.button != 0) return;
            for (int i = 0; i < 2; i++)
            {
                if (!caixasEscolha[i].Contains(m)) continue;
                EscolhaSelecionada = i;
                EscolhaCliqueMouse = i;
                e.Use();
                return;
            }
            return;
        }
        if (e.type != EventType.Repaint) return;
        // passar o mouse por cima escolhe — só quando o mouse MEXE (parado em cima não atrapalha as setas)
        bool mexeu = ultimoMouseEscolha.x > -0.5f && (m - ultimoMouseEscolha).sqrMagnitude > 4f;
        ultimoMouseEscolha = m;
        if (!mexeu) return;
        for (int i = 0; i < 2; i++)
            if (caixasEscolha[i].Contains(m)) EscolhaSelecionada = i;
    }

    // ---------- o desenho ----------
    void DesenharEscolha(float largura)
    {
        if (!EscolhaAtiva && EscolhaAlfa <= 0.002f) return;
        float a = Mathf.Clamp01(EscolhaAlfa);
        float t = Time.unscaledTime;
        float cx = largura * 0.5f + Mathf.Min(360f, largura * 0.2f);

        // ENTRAR: a caixa vermelha (pulsando), os detalhes em volta e o sangue escorrendo
        bool selEntrar = EscolhaSelecionada == 0;
        bool piscaEntrar = EscolhaConfirmada == 0 && Fracao(t * 10f) < 0.5f;
        float pulso = 0.5f + 0.5f * Mathf.Sin(t * (selEntrar ? 5.2f : 3f));
        float aE = a * (EscolhaConfirmada == 1 ? 0.35f : 1f);
        Rect cE = new Rect(cx - 190f, 420f, 380f, 96f);
        caixasEscolha[0] = cE;
        // o brilho vermelho atrás
        DesenharBrilhoEscolha(new Rect(cE.x - 70f, cE.y - 50f, cE.width + 140f, cE.height + 100f),
                              new Color(0.85f, 0.02f, 0.02f, aE * (selEntrar ? 0.32f + 0.18f * pulso : 0.16f)));
        Caixa(cE, new Color(0.12f, 0f, 0.01f, 0.82f * aE));
        Caixa(new Rect(cE.x + 4f, cE.y + 4f, cE.width - 8f, cE.height - 8f), new Color(0.24f, 0.01f, 0.03f, 0.55f * aE));
        Color bordaE = Color.Lerp(Sangue, SangueVivo, selEntrar ? pulso : 0.2f);
        bordaE.a = aE;
        Borda(cE, bordaE, selEntrar ? 3f : 2f);
        DetalhesDeSangue(cE, aE, selEntrar, t);
        GotasDeSangue(cE, aE, t);
        // o texto: brilho vermelho em volta + o vermelho por cima (cresce um pouquinho no pulso)
        int tamE = Mathf.RoundToInt(52f + (selEntrar ? 4f * pulso : 0f));
        Rect rt = new Rect(cE.x, cE.y - 2f, cE.width, cE.height);
        Color brilhoTexto = new Color(0.6f, 0f, 0f, 0.55f * aE);
        for (int k = 0; k < 4; k++)
        {
            Vector2 d = new Vector2(k < 2 ? (k == 0 ? -3f : 3f) : 0f, k >= 2 ? (k == 2 ? -3f : 3f) : 0f);
            EscreverSemTraduzir(new Rect(rt.x + d.x, rt.y + d.y, rt.width, rt.height), EscolhaTextoEntrar, tamE, brilhoTexto, TextAnchor.MiddleCenter, false);
        }
        Color corE = piscaEntrar ? new Color(1f, 0.85f, 0.8f, aE) : Color.Lerp(new Color(0.8f, 0.05f, 0.05f, aE), new Color(1f, 0.16f, 0.1f, aE), selEntrar ? pulso : 0.3f);
        EscreverSemTraduzir(rt, EscolhaTextoEntrar, tamE, corE, TextAnchor.MiddleCenter, true);
        if (selEntrar && EscolhaConfirmada < 0) Seta(new Vector2(cE.x - 34f, cE.center.y), new Color(0.95f, 0.1f, 0.08f, aE), t);

        // AINDA NÃO: branco, simples
        bool selNao = EscolhaSelecionada == 1;
        bool piscaNao = EscolhaConfirmada == 1 && Fracao(t * 10f) < 0.5f;
        float aN = a * (EscolhaConfirmada == 0 ? 0.35f : 1f);
        Rect cN = new Rect(cx - 150f, 548f, 300f, 66f);
        caixasEscolha[1] = cN;
        if (selNao) Caixa(cN, new Color(1f, 1f, 1f, 0.07f * aN));
        Color corN = piscaNao ? new Color(0.7f, 0.9f, 1f, aN) : new Color(1f, 1f, 1f, aN * (selNao ? 1f : 0.72f));
        EscreverSemTraduzir(cN, EscolhaTextoAindaNao, 38, corN, TextAnchor.MiddleCenter, true);
        if (selNao)
        {
            Caixa(new Rect(cN.x + 60f, cN.yMax - 8f, cN.width - 120f, 2f), new Color(1f, 1f, 1f, 0.75f * aN));
            if (EscolhaConfirmada < 0) Seta(new Vector2(cN.x + 14f, cN.center.y), new Color(1f, 1f, 1f, aN), t);
        }

        // a dica dos botões
        if (EscolhaConfirmada < 0)
            Escrever(new Rect(cx - 260f, 636f, 520f, 30f), "SETAS  escolher        ENTER / " + Controles.Nome(Acao.Interagir) + "  confirmar", 20, new Color(0.85f, 0.85f, 0.9f, 0.7f * a), TextAnchor.MiddleCenter);
    }

    // uma setinha ▶ que balança
    void Seta(Vector2 c, Color cor, float t)
    {
        float dx = Mathf.Sin(t * 6f) * 4f;
        for (int k = 0; k < 9; k++)
        {
            float h = 18f - k * 2f;
            Caixa(new Rect(c.x - 8f + k * 2f + dx, c.y - h * 0.5f, 2f, h), cor);
        }
    }

    // os detalhes vermelhos em volta: cantos com espinhos e respingos
    void DetalhesDeSangue(Rect r, float a, bool sel, float t)
    {
        Color c = sel ? SangueVivo : Sangue;
        c.a = a;
        Color e = SangueEscuro;
        e.a = a * 0.9f;
        float[] xs = { r.x, r.xMax };
        float[] ys = { r.y, r.yMax };
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
            {
                float sx = i == 0 ? -1f : 1f, sy = j == 0 ? -1f : 1f;
                float x = xs[i], y = ys[j];
                // o canto em L, grosso
                Caixa(new Rect(x - (sx < 0 ? 10f : -4f) - 4f, y - 2f, 14f, 4f), c);
                Caixa(new Rect(x - 2f, y - (sy < 0 ? 10f : -4f) - 4f, 4f, 14f), c);
                // os espinhos (para fora, na diagonal)
                for (int k = 1; k <= 5; k++)
                    Caixa(new Rect(x + sx * (4f + k * 3f) - 1.5f, y + sy * (4f + k * 3f) - 1.5f, 3f, 3f), k < 4 ? c : e);
                for (int k = 1; k <= 3; k++)
                {
                    Caixa(new Rect(x + sx * (10f + k * 4f) - 1f, y - 1f, 2f, 2f), e);
                    Caixa(new Rect(x - 1f, y + sy * (10f + k * 4f) - 1f, 2f, 2f), e);
                }
            }
        // a linha do meio, em cima, com um losango
        float mx = r.center.x;
        for (int k = 0; k < 6; k++)
            Caixa(new Rect(mx - k * 2f - 1f, r.y - 14f + k * 2f, 2f + k * 4f, 2f), c);
        // respingos fixos em volta
        uint s = 12345u;
        for (int k = 0; k < 16; k++)
        {
            s = s * 1664525u + 1013904223u;
            float u = (s >> 8) / 16777216f;
            s = s * 1664525u + 1013904223u;
            float v = (s >> 8) / 16777216f;
            float px = r.x - 24f + u * (r.width + 48f);
            float py = v < 0.5f ? r.y - 8f - v * 30f : r.yMax + 6f + (v - 0.5f) * 30f;
            float tam = 2f + (k % 3) * 1.5f;
            Caixa(new Rect(px, py, tam, tam), k % 2 == 0 ? c : e);
        }
    }

    // o sangue escorrendo da caixa: gotas que crescem devagar, pingam e caem
    void GotasDeSangue(Rect r, float a, float t)
    {
        float[] posicoes = { 0.12f, 0.27f, 0.38f, 0.55f, 0.66f, 0.81f, 0.9f };
        for (int i = 0; i < posicoes.Length; i++)
        {
            float x = r.x + r.width * posicoes[i];
            float per = 2.2f + (i % 3) * 0.6f;
            float u = Fracao(t / per + i * 0.37f);
            float largura = (i % 2 == 0) ? 4f : 3f;
            float comp = 6f + 30f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.75f)) * (0.6f + 0.4f * ((i * 7) % 5) / 4f);
            Color c = Color.Lerp(SangueEscuro, Sangue, 0.6f);
            c.a = a;
            Caixa(new Rect(x - largura * 0.5f, r.yMax, largura, comp), c);
            // a gota na ponta (mais grossa e mais viva)
            Color cv = Sangue;
            cv.a = a;
            Caixa(new Rect(x - largura * 0.5f - 1.5f, r.yMax + comp - 2f, largura + 3f, 6f), cv);
            // pingou: a gota cai e some
            if (u > 0.75f)
            {
                float q = (u - 0.75f) / 0.25f;
                Color cg = SangueVivo;
                cg.a = a * (1f - q);
                Caixa(new Rect(x - 2.5f, r.yMax + comp + 6f + q * q * 90f, 5f, 7f), cg);
            }
        }
    }

    void DesenharBrilhoEscolha(Rect r, Color cor)
    {
        if (texBrilhoEscolha == null)
        {
            const int n = 64;
            texBrilhoEscolha = new Texture2D(n, n, TextureFormat.RGBA32, false);
            texBrilhoEscolha.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f));
                }
            texBrilhoEscolha.SetPixels32(px);
            texBrilhoEscolha.Apply();
        }
        GUI.color = cor;
        GUI.DrawTexture(Real(r), texBrilhoEscolha);
        GUI.color = Color.white;
    }
}
