using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  "ASSA" OS BLOCOS DA FASE (chão, paredes, plataformas) numa imagem:
//   - textura do material alinhada ao MUNDO (blocos vizinhos emendam)
//   - escurece com a profundidade (longe do ar = mais escuro)
//   - contorno/bisel só nos lados EXPOSTOS (que não encostam em outro
//     bloco) e o topo especial (grama, musgo, ferrugem, mármore) com
//     pontas arredondadas nas quinas.
//  Só muda o DESENHO: a colisão e o tamanho do bloco continuam iguais.
//  (A mesma lógica está no script Python de prévia, cen_assar.py.)
// =====================================================================
public static class AssadorDeBlocos
{
    public class Bloco
    {
        public int x0, y0, x1, y1;          // em pixels do mundo (32 por bloco)
        public string material, topo;
        public bool estatico;
    }

    public struct Trecho
    {
        public int a, b;
        public Trecho(int a, int b) { this.a = a; this.b = b; }
    }

    public struct Caixa
    {
        public int x0, y0, x1, y1;
    }

    const int M = CatalogoCenario.MARGEM;
    const int GRANDE = 10000000;

    public static int Px(float v)
    {
        return Mathf.FloorToInt(v * CatalogoCenario.PPU + 0.5f);
    }

    public static Bloco Novo(float x0, float y0, float x1, float y1, string material, string topo, bool estatico)
    {
        Bloco b = new Bloco();
        b.x0 = Px(x0); b.y0 = Px(y0); b.x1 = Px(x1); b.y1 = Px(y1);
        b.material = material;
        b.topo = topo;
        b.estatico = estatico;
        return b;
    }

    public static Caixa CaixaDa(List<Bloco> estaticos)
    {
        Caixa c = new Caixa();
        c.x0 = GRANDE; c.y0 = GRANDE; c.x1 = -GRANDE; c.y1 = -GRANDE;
        foreach (Bloco b in estaticos)
        {
            c.x0 = Mathf.Min(c.x0, b.x0); c.y0 = Mathf.Min(c.y0, b.y0);
            c.x1 = Mathf.Max(c.x1, b.x1); c.y1 = Mathf.Max(c.y1, b.y1);
        }
        return c;
    }

    static bool Contem(Bloco c, int gx, int gy)
    {
        return c.x0 <= gx && gx < c.x1 && c.y0 <= gy && gy < c.y1;
    }

    static bool Solido(List<Bloco> estaticos, int gx, int gy, Bloco ignorar)
    {
        foreach (Bloco c in estaticos)
            if (c != ignorar && Contem(c, gx, gy)) return true;
        return false;
    }

    static int Mod(int v, int n)
    {
        int r = v % n;
        return r < 0 ? r + n : r;
    }

    // ------------------------------------------------------------------
    //  Lados expostos
    // ------------------------------------------------------------------
    static List<Trecho> Subtrair(int a, int b, List<Trecho> cobertos)
    {
        List<Trecho> livres = new List<Trecho>();
        livres.Add(new Trecho(a, b));
        foreach (Trecho c in cobertos)
        {
            List<Trecho> novos = new List<Trecho>();
            foreach (Trecho l in livres)
            {
                if (c.b <= l.a || c.a >= l.b) { novos.Add(l); continue; }
                if (c.a > l.a) novos.Add(new Trecho(l.a, c.a));
                if (c.b < l.b) novos.Add(new Trecho(c.b, l.b));
            }
            livres = novos;
        }
        List<Trecho> res = new List<Trecho>();
        foreach (Trecho l in livres) if (l.b - l.a >= 2) res.Add(l);
        return res;
    }

    public static void Expostos(Bloco b, List<Bloco> estaticos, Caixa caixa,
                                out List<Trecho> cima, out List<Trecho> baixo, out List<Trecho> esq, out List<Trecho> dir)
    {
        // o que fica fora da caixa da fase conta como coberto (ninguém vê)
        List<Bloco> outros = new List<Bloco>();
        foreach (Bloco c in estaticos) if (c != b) outros.Add(c);
        outros.Add(Caixote(-GRANDE, -GRANDE, caixa.x0, GRANDE));
        outros.Add(Caixote(caixa.x1, -GRANDE, GRANDE, GRANDE));
        outros.Add(Caixote(-GRANDE, -GRANDE, GRANDE, caixa.y0));
        outros.Add(Caixote(-GRANDE, caixa.y1, GRANDE, GRANDE));

        List<Trecho> cob = new List<Trecho>();
        foreach (Bloco c in outros)
            if (c.y0 <= b.y1 && b.y1 < c.y1 && c.x0 < b.x1 && c.x1 > b.x0) cob.Add(new Trecho(Mathf.Max(b.x0, c.x0), Mathf.Min(b.x1, c.x1)));
        cima = Subtrair(b.x0, b.x1, cob);

        cob = new List<Trecho>();
        foreach (Bloco c in outros)
            if (c.y0 <= b.y0 - 1 && b.y0 - 1 < c.y1 && c.x0 < b.x1 && c.x1 > b.x0) cob.Add(new Trecho(Mathf.Max(b.x0, c.x0), Mathf.Min(b.x1, c.x1)));
        baixo = Subtrair(b.x0, b.x1, cob);

        cob = new List<Trecho>();
        foreach (Bloco c in outros)
            if (c.x0 <= b.x0 - 1 && b.x0 - 1 < c.x1 && c.y0 < b.y1 && c.y1 > b.y0) cob.Add(new Trecho(Mathf.Max(b.y0, c.y0), Mathf.Min(b.y1, c.y1)));
        esq = Subtrair(b.y0, b.y1, cob);

        cob = new List<Trecho>();
        foreach (Bloco c in outros)
            if (c.x0 <= b.x1 && b.x1 < c.x1 && c.y0 < b.y1 && c.y1 > b.y0) cob.Add(new Trecho(Mathf.Max(b.y0, c.y0), Mathf.Min(b.y1, c.y1)));
        dir = Subtrair(b.y0, b.y1, cob);
    }

    static Bloco Caixote(int x0, int y0, int x1, int y1)
    {
        Bloco c = new Bloco();
        c.x0 = x0; c.y0 = y0; c.x1 = x1; c.y1 = y1;
        return c;
    }

    // ------------------------------------------------------------------
    //  Profundidade: distância até o "ar" numa grade grossa (células de
    //  4 px) que cobre a fase inteira (calculada UMA vez, com a máscara
    //  de chanfro). Fora da caixa da fase conta como sólido.
    // ------------------------------------------------------------------
    public class Mundo
    {
        public List<Bloco> estaticos;
        public Caixa caixa;
        public float[] dist;
        public int gx0, gy0, nx, ny;
        public float[] fator;      // fator de escurecer por distância (em pixels inteiros)
    }

    public static Mundo Preparar(List<Bloco> estaticos)
    {
        Mundo m = new Mundo();
        m.estaticos = estaticos;
        m.caixa = CaixaDa(estaticos);
        int C = CatalogoCenario.CELULA;
        Caixa cx = m.caixa;
        m.gx0 = cx.x0 - C; m.gy0 = cx.y0 - C;
        m.nx = (cx.x1 - cx.x0 + 2 * C + C - 1) / C;
        m.ny = (cx.y1 - cx.y0 + 2 * C + C - 1) / C;
        int nx = m.nx, ny = m.ny;
        const float INF = 1e9f;
        bool[] sol = new bool[nx * ny];
        for (int j = 0; j < ny; j++)
        {
            int Y = m.gy0 + j * C + C / 2;
            for (int i = 0; i < nx; i++)
            {
                int X = m.gx0 + i * C + C / 2;
                sol[j * nx + i] = X < cx.x0 || X >= cx.x1 || Y < cx.y0 || Y >= cx.y1;
            }
        }
        foreach (Bloco b in estaticos)
        {
            int i0 = Mathf.Max(0, (b.x0 - m.gx0 - C / 2 + C - 1) / C), i1 = Mathf.Min(nx - 1, (b.x1 - 1 - m.gx0 - C / 2) / C);
            int j0 = Mathf.Max(0, (b.y0 - m.gy0 - C / 2 + C - 1) / C), j1 = Mathf.Min(ny - 1, (b.y1 - 1 - m.gy0 - C / 2) / C);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++) sol[j * nx + i] = true;
        }
        float[] d = new float[nx * ny];
        for (int k = 0; k < d.Length; k++) d[k] = sol[k] ? INF : 0f;
        const float DG = 1.41421356f;
        for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                int k = j * nx + i;
                float v = d[k];
                if (v == 0f) continue;
                if (i > 0) v = Mathf.Min(v, d[k - 1] + 1f);
                if (j > 0)
                {
                    v = Mathf.Min(v, d[k - nx] + 1f);
                    if (i > 0) v = Mathf.Min(v, d[k - nx - 1] + DG);
                    if (i < nx - 1) v = Mathf.Min(v, d[k - nx + 1] + DG);
                }
                d[k] = v;
            }
        for (int j = ny - 1; j >= 0; j--)
            for (int i = nx - 1; i >= 0; i--)
            {
                int k = j * nx + i;
                float v = d[k];
                if (v == 0f) continue;
                if (i < nx - 1) v = Mathf.Min(v, d[k + 1] + 1f);
                if (j < ny - 1)
                {
                    v = Mathf.Min(v, d[k + nx] + 1f);
                    if (i < nx - 1) v = Mathf.Min(v, d[k + nx + 1] + DG);
                    if (i > 0) v = Mathf.Min(v, d[k + nx - 1] + DG);
                }
                d[k] = v;
            }
        for (int k = 0; k < d.Length; k++) d[k] = Mathf.Min(d[k], 100000f) * C;
        m.dist = d;
        // tabela: distância (px inteiros) -> fator
        m.fator = new float[256];
        for (int i = 0; i < 256; i++)
        {
            float s = Mathf.Clamp01((i - 10f) / 110f);
            m.fator[i] = 1f - CatalogoCenario.ESCURO_MAX * (s * s * (3f - 2f * s));
        }
        return m;
    }

    // ------------------------------------------------------------------
    //  Composição (alfa) — magenta (255,0,255) = apagar
    // ------------------------------------------------------------------
    static void Por(Color32[] dst, int i, Color32 s)
    {
        if (s.a == 0) return;
        if (s.a > 127 && s.r == 255 && s.g == 0 && s.b == 255)
        {
            dst[i] = new Color32(0, 0, 0, 0);
            return;
        }
        if (s.a == 255)
        {
            dst[i] = s;
            return;
        }
        Color32 d = dst[i];
        int sa = s.a, da = d.a * (255 - sa) / 255;
        int oa = sa + da;
        if (oa == 0) return;
        dst[i] = new Color32((byte)((s.r * sa + d.r * da) / oa), (byte)((s.g * sa + d.g * da) / oa),
                             (byte)((s.b * sa + d.b * da) / oa), (byte)oa);
    }

    class Tela
    {
        public Color32[] px;
        public int w, h, ox, oy;   // ox, oy = pixel do mundo do canto de baixo/esquerda
    }

    static void ColarFaixaH(Tela t, ArteCenario.Imagem im, int a, int c, int gyBase)
    {
        Color32[] src = im.Pixels;
        int w = im.Largura, h = im.Altura, tw = im.LarguraTextura;
        for (int r = 0; r < h; r++)
        {
            int cy = gyBase + r - t.oy;
            if (cy < 0 || cy >= t.h) continue;
            for (int gx = a; gx < c; gx++)
            {
                int cx = gx - t.ox;
                if (cx < 0 || cx >= t.w) continue;
                Por(t.px, cy * t.w + cx, src[r * tw + Mod(gx, w)]);
            }
        }
    }

    static void ColarFaixaV(Tela t, ArteCenario.Imagem im, int a, int c, int gxBase)
    {
        Color32[] src = im.Pixels;
        int w = im.Largura, h = im.Altura, tw = im.LarguraTextura;
        for (int gy = a; gy < c; gy++)
        {
            int cy = gy - t.oy;
            if (cy < 0 || cy >= t.h) continue;
            int r = Mod(gy, h);
            for (int k = 0; k < w; k++)
            {
                int cx = gxBase + k - t.ox;
                if (cx < 0 || cx >= t.w) continue;
                Por(t.px, cy * t.w + cx, src[r * tw + k]);
            }
        }
    }

    static void Colar(Tela t, ArteCenario.Imagem im, int gx0, int gy0)
    {
        Color32[] src = im.Pixels;
        int w = im.Largura, h = im.Altura, tw = im.LarguraTextura;
        for (int r = 0; r < h; r++)
        {
            int cy = gy0 + r - t.oy;
            if (cy < 0 || cy >= t.h) continue;
            for (int k = 0; k < w; k++)
            {
                int cx = gx0 + k - t.ox;
                if (cx < 0 || cx >= t.w) continue;
                Por(t.px, cy * t.w + cx, src[r * tw + k]);
            }
        }
    }

    // ------------------------------------------------------------------
    //  Assar um bloco. Retorna os pixels (de baixo para cima), o tamanho
    //  e o pixel do mundo do canto de baixo/esquerda.
    // ------------------------------------------------------------------
    public static Color32[] Assar(Bloco b, Mundo mundo, out int largura, out int altura, out int ox, out int oy)
    {
        largura = altura = ox = oy = 0;
        List<Bloco> estaticos = mundo.estaticos;
        Caixa caixa = mundo.caixa;
        ArteCenario.Imagem corpo = ArteCenario.Pegar(b.material + "_corpo");
        if (corpo == null) return null;
        ArteCenario.Imagem cima = ArteCenario.Pegar(b.material + "_cima");
        ArteCenario.Imagem baixo = ArteCenario.Pegar(b.material + "_baixo");
        ArteCenario.Imagem esq = ArteCenario.Pegar(b.material + "_esq");
        ArteCenario.Imagem dir = ArteCenario.Pegar(b.material + "_dir");
        ArteCenario.Imagem topo = null, pontaE = null, pontaD = null;
        if (!string.IsNullOrEmpty(b.topo))
        {
            topo = ArteCenario.Pegar(b.topo + "_topo");
            pontaE = ArteCenario.Pegar(b.topo + "_pontaE");
            pontaD = ArteCenario.Pegar(b.topo + "_pontaD");
        }
        int W = b.x1 - b.x0, H = b.y1 - b.y0;
        Tela t = new Tela();
        t.w = W + 2 * M; t.h = H + 2 * M;
        t.ox = b.x0 - M; t.oy = b.y0 - M;
        t.px = new Color32[t.w * t.h];

        // 1) corpo alinhado ao mundo + profundidade (tabelas por coluna/linha: rápido)
        Color32[] src = corpo.Pixels;
        int T = corpo.Largura, TH = corpo.Altura, TW = corpo.LarguraTextura;
        float C = CatalogoCenario.CELULA;
        float[] dist = mundo.dist;
        int nx = mundo.nx, ny = mundo.ny;
        int[] colTex = new int[W], ix = new int[W];
        float[] tx = new float[W];
        for (int i = 0; i < W; i++)
        {
            int gx = b.x0 + i;
            colTex[i] = Mod(gx, T);
            float fx = (gx + 0.5f - mundo.gx0) / C - 0.5f;
            ix[i] = Mathf.Clamp(Mathf.FloorToInt(fx), 0, nx - 2);
            tx[i] = Mathf.Clamp01(fx - ix[i]);
        }
        float[] fator = mundo.fator;
        for (int j = 0; j < H; j++)
        {
            int gy = b.y0 + j;
            int linha = Mod(gy, TH) * TW;
            float fy = (gy + 0.5f - mundo.gy0) / C - 0.5f;
            int iy = Mathf.Clamp(Mathf.FloorToInt(fy), 0, ny - 2);
            float ty = Mathf.Clamp01(fy - iy);
            int r0 = iy * nx, r1 = r0 + nx;
            int destino = (j + M) * t.w + M;
            for (int i = 0; i < W; i++)
            {
                Color32 c = src[linha + colTex[i]];
                int k = ix[i];
                float a0 = dist[r0 + k] + (dist[r0 + k + 1] - dist[r0 + k]) * tx[i];
                float a1 = dist[r1 + k] + (dist[r1 + k + 1] - dist[r1 + k]) * tx[i];
                int d = (int)(a0 + (a1 - a0) * ty);
                float f = fator[d < 0 ? 0 : (d > 255 ? 255 : d)];
                t.px[destino + i] = new Color32((byte)(c.r * f), (byte)(c.g * f), (byte)(c.b * f), c.a);
            }
        }

        // 2) lados e baixo (só onde está exposto)
        List<Trecho> lc, lb, le, ld;
        Expostos(b, estaticos, caixa, out lc, out lb, out le, out ld);
        if (esq != null) foreach (Trecho s in le) ColarFaixaV(t, esq, s.a, s.b, b.x0);
        if (dir != null) foreach (Trecho s in ld) ColarFaixaV(t, dir, s.a, s.b, b.x1 - dir.Largura);
        if (baixo != null) foreach (Trecho s in lb) ColarFaixaH(t, baixo, s.a, s.b, b.y0 - CatalogoCenario.BAIXO_FORA);

        // 3) topo (especial com pontas, ou o simples do material)
        foreach (Trecho s in lc)
        {
            if (topo == null)
            {
                if (cima != null) ColarFaixaH(t, cima, s.a, s.b, b.y1 - CatalogoCenario.CIMA_DENTRO);
                continue;
            }
            bool livreE = s.a == b.x0 && !Solido(estaticos, s.a - 1, b.y1, b) && !Solido(estaticos, s.a - 1, b.y1 - 1, b);
            bool livreD = s.b == b.x1 && !Solido(estaticos, s.b, b.y1, b) && !Solido(estaticos, s.b, b.y1 - 1, b);
            int ia = s.a + (livreE ? CatalogoCenario.PONTA_DENTRO : 0);
            int ic = s.b - (livreD ? CatalogoCenario.PONTA_DENTRO : 0);
            if (ic > ia) ColarFaixaH(t, topo, ia, ic, b.y1 - CatalogoCenario.TOPO_DENTRO);
            int yPonta = b.y1 - CatalogoCenario.TOPO_DENTRO - CatalogoCenario.PONTA_DESCE;
            if (livreE && pontaE != null) Colar(t, pontaE, s.a - CatalogoCenario.PONTA_FORA, yPonta);
            if (livreD && pontaD != null) Colar(t, pontaD, s.b - CatalogoCenario.PONTA_DENTRO, yPonta);
        }

        largura = t.w; altura = t.h; ox = t.ox; oy = t.oy;
        return t.px;
    }

    // ------------------------------------------------------------------
    //  Transforma os pixels em sprites (em pedaços de até 2048 px) como
    //  filhos de "pai", na posição certa do mundo.
    // ------------------------------------------------------------------
    public static List<SpriteRenderer> CriarSprites(Color32[] px, int largura, int altura, int ox, int oy, Transform pai,
                                                    Material material, int ordem, int camada, string nome)
    {
        const int MAX = 2048;
        List<SpriteRenderer> res = new List<SpriteRenderer>();
        for (int y0 = 0; y0 < altura; y0 += MAX)
            for (int x0 = 0; x0 < largura; x0 += MAX)
            {
                int w = Mathf.Min(MAX, largura - x0), h = Mathf.Min(MAX, altura - y0);
                Color32[] parte = px;
                if (w != largura || h != altura)
                {
                    parte = new Color32[w * h];
                    for (int j = 0; j < h; j++)
                        System.Array.Copy(px, (y0 + j) * largura + x0, parte, j * w, w);
                }
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.name = nome;
                tex.SetPixels32(parte);
                tex.Apply(false, true);
                Sprite s = Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.zero, ArteCenario.PPU, 0, SpriteMeshType.FullRect);
                s.name = nome;
                GameObject go = new GameObject(nome);
                go.transform.SetParent(pai, false);
                go.transform.position = new Vector3((ox + x0) / ArteCenario.PPU, (oy + y0) / ArteCenario.PPU, pai.position.z);
                go.transform.rotation = Quaternion.identity;
                go.layer = pai.gameObject.layer;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = s;
                if (material != null) sr.sharedMaterial = material;
                sr.sortingLayerID = camada;
                sr.sortingOrder = ordem;
                res.Add(sr);
            }
        return res;
    }

    // Um sprite só (para objetos que mexem, como a plataforma que quebra), com o pivô no centro do bloco
    public static Sprite SpriteUnico(Color32[] px, int largura, int altura, string nome)
    {
        Texture2D tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.name = nome;
        tex.SetPixels32(px);
        tex.Apply(false, true);
        Vector2 pivo = new Vector2(0.5f, 0.5f);
        Sprite s = Sprite.Create(tex, new Rect(0, 0, largura, altura), pivo, ArteCenario.PPU, 0, SpriteMeshType.FullRect);
        s.name = nome;
        return s;
    }
}
