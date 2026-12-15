using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  AURA DE RAIOS (pixel art feita por código)
//  Desenha raios de verdade (zigue-zague, com miolo claro e brilho
//  colorido) numa textura pequena, redesenhada ~20 vezes por segundo,
//  então os raios "estalam" e mudam o tempo todo.
//
//  Modo AURA:  raios correndo em volta de uma área (a investida do chefe:
//              a área que machuca), brilho dentro dela, raios estalando
//              por dentro e "rabichos" saindo para trás.
//  Modo CAMPO: raios estalando dentro de uma área (aviso da explosão).
//
//  Quem usa só mexe em "intensidade" (0 = apagada, 1 = forte).
// =====================================================================
public class AuraRaios : MonoBehaviour
{
    public enum Modo { Aura, Campo }

    const int PPU = 32;   // mesmo tamanho de pixel do resto do jogo

    [Range(0f, 1f)] public float intensidade = 1f;
    public Color cor = new Color(1f, 0.18f, 0.15f);
    public bool comBrilho = true;    // brilho em volta do corpo (camada de trás)
    public int arcos = 5;            // quantos raios por desenho
    public int rabichos = 2;         // raios saindo para trás (modo Aura)
    public int raiosDentro = 3;      // raios estalando dentro da área (modo Aura)
    public float fps = 20f;

    Modo modo;
    Vector2 tamanho;                 // Aura: tamanho do corpo | Campo: tamanho da área
    int W, H;
    float cx, cy, rx, ry;            // centro e meia-largura/meia-altura da área (em pixels)
    Color32[] px;
    float[] halo;
    Texture2D tex;
    SpriteRenderer sr;
    float relogio;
    readonly List<Vector2> pontos = new List<Vector2>();

    // pai = quem a aura acompanha | posLocal = centro | margem = espaço em volta (unidades)
    public static AuraRaios Criar(Transform pai, Vector3 posLocal, Modo modo, Vector2 tamanho, float margem, Color cor, int ordem, Material material)
    {
        GameObject go = new GameObject(modo == Modo.Aura ? "Aura de Raios" : "Campo de Raios");
        if (pai != null)
        {
            go.layer = pai.gameObject.layer;
            go.transform.SetParent(pai, false);
        }
        go.transform.localPosition = posLocal;
        AuraRaios a = go.AddComponent<AuraRaios>();
        a.modo = modo;
        a.cor = cor;
        a.tamanho = tamanho;
        a.W = Mathf.Max(4, Mathf.CeilToInt((tamanho.x + margem * 2f) * PPU));
        a.H = Mathf.Max(4, Mathf.CeilToInt((tamanho.y + margem * 2f) * PPU));
        a.cx = a.W * 0.5f;
        a.cy = a.H * 0.5f;
        a.rx = tamanho.x * 0.5f * PPU;
        a.ry = tamanho.y * 0.5f * PPU;
        a.px = new Color32[a.W * a.H];
        a.tex = new Texture2D(a.W, a.H, TextureFormat.RGBA32, false);
        a.tex.filterMode = FilterMode.Point;      // pixel art: sem borrar
        a.tex.wrapMode = TextureWrapMode.Clamp;
        a.sr = go.AddComponent<SpriteRenderer>();
        a.sr.sprite = Sprite.Create(a.tex, new Rect(0f, 0f, a.W, a.H), new Vector2(0.5f, 0.5f), PPU);
        if (material != null) a.sr.sharedMaterial = material;
        a.sr.sortingOrder = ordem;
        if (modo == Modo.Aura) a.PrepararHalo();
        a.Redesenhar();
        return a;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bool ligada = intensidade > 0.01f;
        sr.enabled = ligada;
        if (!ligada || dt <= 0f) return;      // apagada, pausa ou "hitstop": congela
        relogio += dt;
        if (relogio < 1f / fps) return;
        relogio = 0f;
        Redesenhar();
    }

    void OnDestroy()
    {
        if (tex != null) Destroy(tex);
    }

    // ------------------------------------------------------------------
    void Redesenhar()
    {
        System.Array.Clear(px, 0, px.Length);
        float k = Mathf.Clamp01(intensidade);
        if (modo == Modo.Aura) DesenharAura(k);
        else DesenharCampo(k);
        tex.SetPixels32(px);
        tex.Apply(false, false);
    }

    // Borda da área: um "retângulo de cantos redondos" (superelipse), para mostrar a área de verdade
    Vector2 Borda(float ang, float escala)
    {
        float c = Mathf.Cos(ang), sn = Mathf.Sin(ang);
        float x = Mathf.Sign(c) * Mathf.Sqrt(Mathf.Abs(c));
        float y = Mathf.Sign(sn) * Mathf.Sqrt(Mathf.Abs(sn));
        return new Vector2(cx + x * rx * escala, cy + y * ry * escala);
    }

    void DesenharAura(float k)
    {
        // 1) brilho em volta do corpo (em faixas, com pontilhado: cara de pixel art)
        if (comBrilho && halo != null)
        {
            float pisca = (0.7f + 0.3f * Random.value) * k;
            for (int i = 0; i < px.Length; i++)
            {
                float a = halo[i];
                if (a > 0f) px[i] = Cor(cor, a * pisca);
            }
        }
        // 2) arcos de raio correndo em volta do corpo
        int n = Mathf.Max(1, Mathf.RoundToInt(arcos * Mathf.Lerp(0.4f, 1f, k)));
        for (int i = 0; i < n; i++)
        {
            float a0 = Random.Range(0f, Mathf.PI * 2f);
            float abertura = Random.Range(0.6f, 1.8f);
            float r = Random.Range(0.94f, 1.1f);
            int passos = Mathf.Max(3, Mathf.RoundToInt(abertura * 9f));
            pontos.Clear();
            for (int s = 0; s <= passos; s++)
            {
                float ang = a0 + abertura * s / passos;
                float rr = r + Random.Range(-0.08f, 0.08f);
                pontos.Add(Borda(ang, rr));
            }
            Raio(pontos, k);
        }
        // 3) raios estalando DENTRO da área (de cima a baixo: "não dá para pular por cima")
        int dentro = Mathf.RoundToInt(raiosDentro * k);
        for (int i = 0; i < dentro; i++)
        {
            Vector2 p = new Vector2(cx + Random.Range(-0.8f, 0.8f) * rx, cy + Random.Range(-0.9f, 0.9f) * ry);
            float ang = (Random.value < 0.5f ? 90f : 270f) + Random.Range(-35f, 35f);
            float a = ang * Mathf.Deg2Rad;
            Galho(p, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), Random.Range(14f, 34f), 0.75f * k, true);
        }
        // 4) rabichos: raios saindo para TRÁS (o desenho vira junto com o chefe)
        for (int i = 0; i < rabichos; i++)
        {
            float ang = Mathf.PI + Random.Range(-0.9f, 0.9f);
            Vector2 p = Borda(ang, 1f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            Galho(p, dir, Random.Range(10f, 26f) * Mathf.Lerp(0.6f, 1f, k), k, true);
        }
        // 5) faíscas soltas
        int faiscas = Mathf.RoundToInt(10 * k);
        Color32 c = Cor(Color.Lerp(Color.white, cor, 0.25f), k);
        for (int i = 0; i < faiscas; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            Vector2 f = Borda(ang, Random.Range(1.06f, 1.3f));
            Pintar(Mathf.RoundToInt(f.x), Mathf.RoundToInt(f.y), c, true);
        }
    }

    void DesenharCampo(float k)
    {
        int n = Mathf.RoundToInt(2 + arcos * k);
        for (int i = 0; i < n; i++)
        {
            Vector2 p = new Vector2(Random.Range(2f, W - 2f), Random.Range(2f, H - 2f));
            float ang = (Random.value < 0.5f ? 90f : 270f) + Random.Range(-55f, 55f);
            float a = ang * Mathf.Deg2Rad;
            Galho(p, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), Random.Range(10f, 18f + 40f * k), Mathf.Lerp(0.55f, 1f, k), true);
        }
    }

    // Raio "andando" numa direção, com curvas tortas (e às vezes um galho)
    void Galho(Vector2 inicio, Vector2 dir, float comprimento, float forca, bool podeRamificar)
    {
        pontos.Clear();
        pontos.Add(inicio);
        Vector2 p = inicio;
        float andou = 0f;
        Vector2 meio = inicio, dirMeio = dir;
        while (andou < comprimento)
        {
            float passo = Random.Range(3f, 6f);
            float giro = Random.Range(-38f, 38f) * Mathf.Deg2Rad;
            Vector2 d = new Vector2(dir.x * Mathf.Cos(giro) - dir.y * Mathf.Sin(giro), dir.x * Mathf.Sin(giro) + dir.y * Mathf.Cos(giro));
            p += d * passo;
            andou += passo;
            pontos.Add(p);
            if (andou < comprimento * 0.55f) { meio = p; dirMeio = d; }
        }
        Raio(pontos, forca);
        if (podeRamificar && Random.value < 0.5f)
        {
            float lado = Random.value < 0.5f ? 1f : -1f;
            float g = lado * Random.Range(30f, 60f) * Mathf.Deg2Rad;
            Vector2 d2 = new Vector2(dirMeio.x * Mathf.Cos(g) - dirMeio.y * Mathf.Sin(g), dirMeio.x * Mathf.Sin(g) + dirMeio.y * Mathf.Cos(g));
            Galho(meio, d2, comprimento * 0.45f, forca * 0.8f, false);
        }
    }

    // Desenha a linha do raio: primeiro o brilho colorido (grosso), depois o miolo claro (1 pixel)
    void Raio(List<Vector2> pts, float forca)
    {
        if (pts.Count < 2) return;
        Color32 brilhoFraco = Cor(Color.Lerp(cor, Color.black, 0.25f), 0.45f * forca);
        Color32 brilho = Cor(cor, 0.9f * forca);
        Color32 miolo = Cor(Color.Lerp(Color.white, cor, 0.18f), forca);
        for (int i = 1; i < pts.Count; i++) Linha(pts[i - 1], pts[i], brilhoFraco, 2, false);
        for (int i = 1; i < pts.Count; i++) Linha(pts[i - 1], pts[i], brilho, 1, false);
        for (int i = 1; i < pts.Count; i++) Linha(pts[i - 1], pts[i], miolo, 0, true);
    }

    // Bresenham com "pincel" quadrado de raio r (r = 2 vira um losango, mais redondinho)
    void Linha(Vector2 a, Vector2 b, Color32 c, int r, bool sobrescrever)
    {
        int x0 = Mathf.RoundToInt(a.x), y0 = Mathf.RoundToInt(a.y);
        int x1 = Mathf.RoundToInt(b.x), y1 = Mathf.RoundToInt(b.y);
        int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
        int erro = dx + dy;
        int guarda = 0;
        while (guarda++ < 4096)
        {
            for (int oy = -r; oy <= r; oy++)
                for (int ox = -r; ox <= r; ox++)
                    if (Mathf.Abs(ox) + Mathf.Abs(oy) <= r + (r > 1 ? 0 : 1))
                        Pintar(x0 + ox, y0 + oy, c, sobrescrever);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * erro;
            if (e2 >= dy) { erro += dy; x0 += sx; }
            if (e2 <= dx) { erro += dx; y0 += sy; }
        }
    }

    void Pintar(int x, int y, Color32 c, bool sobrescrever)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        int i = y * W + x;
        if (sobrescrever || px[i].a < c.a) px[i] = c;
    }

    static Color32 Cor(Color c, float alfa)
    {
        return new Color32((byte)(Mathf.Clamp01(c.r) * 255f), (byte)(Mathf.Clamp01(c.g) * 255f), (byte)(Mathf.Clamp01(c.b) * 255f),
                           (byte)(Mathf.Clamp01(alfa) * 255f));
    }

    // Brilho: preenche a área (fraquinho) e faz um halo na borda que some para fora.
    // 3 faixas + pontilhado: cara de pixel art.
    void PrepararHalo()
    {
        halo = new float[W * H];
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                float d = Mathf.Sqrt(Mathf.Sqrt(dx * dx * dx * dx + dy * dy * dy * dy));   // superelipse
                float a = d < 0.8f ? 0.26f : d < 1f ? 0.26f + (d - 0.8f) / 0.2f * 0.24f : Mathf.Exp(-(d - 1f) * 6f) * 0.5f;
                float pont = ((x & 1) == (y & 1)) ? 0.03f : -0.03f;   // pontilhado xadrez
                a += pont;
                float faixa = a > 0.4f ? 0.5f : a > 0.3f ? 0.38f : a > 0.2f ? 0.27f : a > 0.08f ? 0.12f : 0f;
                halo[y * W + x] = faixa;
            }
        }
    }
}
