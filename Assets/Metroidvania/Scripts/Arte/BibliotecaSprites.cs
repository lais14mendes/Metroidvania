using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  BIBLIOTECA DE SPRITES
//  Carrega as tiras PNG de Resources/Sprites/<personagem>/<animação>.png,
//  corta cada uma em quadros (o tamanho de cada quadro está no
//  CatalogoSprites) e guarda tudo para não carregar duas vezes.
//
//  Também cria, só quando alguém pede, duas versões BRANCAS de cada quadro:
//   - silhueta: para o personagem "piscar" branco quando leva um golpe
//   - contorno: 2 pixels mais gorda, para o brilho de AVISO (amarelo/vermelho)
// =====================================================================
public class AnimSprite
{
    public string nome;
    public float fps = 10f;
    public bool loop = true;
    public Sprite[] quadros;

    internal Texture2D textura;
    internal CatalogoSprites.Animacao dados;
    Sprite[] silhuetas, contornos;
    bool tentouDerivar;

    public int Quadros { get { return quadros != null ? quadros.Length : 0; } }
    public float Duracao { get { return fps > 0f ? Quadros / fps : 0f; } }

    public Sprite[] Silhuetas { get { Derivar(); return silhuetas; } }
    public Sprite[] Contornos { get { Derivar(); return contornos; } }

    void Derivar()
    {
        if (tentouDerivar) return;
        tentouDerivar = true;
        Texture2D sil, cont;
        if (BibliotecaSprites.CriarBrancos(textura, dados, out sil, out cont))
        {
            silhuetas = BibliotecaSprites.Fatiar(sil, dados, nome + "_silhueta");
            contornos = BibliotecaSprites.Fatiar(cont, dados, nome + "_contorno");
        }
    }
}

public static class BibliotecaSprites
{
    public const float PIXELS_POR_UNIDADE = 32f;

    static readonly Dictionary<string, Dictionary<string, AnimSprite>> cache = new Dictionary<string, Dictionary<string, AnimSprite>>();

    // Limpa a memória quando o jogo começa (útil com "Enter Play Mode" rápido da Unity)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Zerar()
    {
        cache.Clear();
    }

    // Todas as animações de um personagem (ou null se as imagens não existirem)
    public static Dictionary<string, AnimSprite> Carregar(string personagem)
    {
        if (string.IsNullOrEmpty(personagem)) return null;
        Dictionary<string, AnimSprite> animacoes;
        if (cache.TryGetValue(personagem, out animacoes)) return animacoes;

        animacoes = new Dictionary<string, AnimSprite>();
        CatalogoSprites.Animacao[] todas = CatalogoSprites.Todas;
        for (int i = 0; i < todas.Length; i++)
        {
            CatalogoSprites.Animacao e = todas[i];
            if (e.personagem != personagem) continue;
            Texture2D tex = Resources.Load<Texture2D>("Sprites/" + personagem + "/" + e.nome);
            if (tex == null) continue;
            tex.filterMode = FilterMode.Point;      // pixel art: sem borrar
            tex.wrapMode = TextureWrapMode.Clamp;
            AnimSprite a = new AnimSprite();
            a.nome = e.nome;
            a.fps = e.fps;
            a.loop = e.loop;
            a.textura = tex;
            a.dados = e;
            a.quadros = Fatiar(tex, e, personagem + "_" + e.nome);
            if (a.quadros != null && a.quadros.Length > 0) animacoes[e.nome] = a;
        }
        if (animacoes.Count == 0)
        {
            Debug.LogWarning("Sem as imagens de '" + personagem + "' em Resources/Sprites: usando os quadrados coloridos.");
            animacoes = null;
        }
        cache[personagem] = animacoes;
        return animacoes;
    }

    // Corta a tira em quadros do mesmo tamanho, com o pivô (pés) certinho
    public static Sprite[] Fatiar(Texture2D tex, CatalogoSprites.Animacao e, string nome)
    {
        if (tex == null || e.largura <= 0 || e.altura <= 0) return null;
        int n = Mathf.Max(1, e.quadros);
        int cabem = Mathf.Max(1, tex.width / e.largura);
        if (n > cabem) n = cabem;   // se a imagem foi trocada por uma menor, não quebra
        Sprite[] s = new Sprite[n];
        Vector2 pivo = new Vector2(e.pivoX / (float)e.largura, e.pivoY / (float)e.altura);
        float altura = Mathf.Min(e.altura, tex.height);
        float ppu = PIXELS_POR_UNIDADE * Mathf.Max(1f, CatalogoSprites.Escala(e.personagem));   // mais pixels, mesmo tamanho no jogo
        for (int k = 0; k < n; k++)
        {
            Rect r = new Rect(k * e.largura, 0f, e.largura, altura);
            s[k] = Sprite.Create(tex, r, pivo, ppu, 0, SpriteMeshType.FullRect);
            s[k].name = nome + "_" + k;
        }
        return s;
    }

    // Cria as versões brancas (silhueta e contorno). Precisa da opção "Read/Write" na imagem
    // (o pacote já vem assim). Se não der, o jogo segue sem o brilho.
    public static bool CriarBrancos(Texture2D tex, CatalogoSprites.Animacao e, out Texture2D silhueta, out Texture2D contorno)
    {
        silhueta = null;
        contorno = null;
        if (tex == null) return false;
        Color32[] px;
        try
        {
            px = tex.GetPixels32();
        }
        catch (System.Exception)
        {
            Debug.LogWarning("A imagem " + e.personagem + "/" + e.nome + " não está com Read/Write ligado: sem brilho de aviso.");
            return false;
        }
        int w = tex.width, h = tex.height;
        if (px == null || px.Length != w * h) return false;

        Color32[] sil = new Color32[px.Length];
        Color32[] cont = new Color32[px.Length];
        bool[] cheio = new bool[px.Length];
        for (int i = 0; i < px.Length; i++)
        {
            byte a = px[i].a;
            sil[i] = new Color32(255, 255, 255, a);
            cheio[i] = a > 8;
        }
        int larg = Mathf.Max(1, e.largura);
        // contorno com a mesma grossura no jogo, mesmo para quem tem o dobro de pixels
        int esc = Mathf.Max(1, Mathf.RoundToInt(CatalogoSprites.Escala(e.personagem)));
        int alcance = 2 * esc;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (cheio[i])
                {
                    cont[i] = new Color32(255, 255, 255, 255);
                    continue;
                }
                // distância até o pixel cheio mais perto (só dentro do mesmo quadro)
                int inicioQuadro = (x / larg) * larg, fimQuadro = Mathf.Min(w, inicioQuadro + larg);
                int melhor = 99;
                for (int dy = -alcance; dy <= alcance; dy++)
                {
                    int yy = y + dy;
                    if (yy < 0 || yy >= h) continue;
                    for (int dx = -alcance; dx <= alcance; dx++)
                    {
                        int xx = x + dx;
                        if (xx < inicioQuadro || xx >= fimQuadro) continue;
                        int d = Mathf.Abs(dx) + Mathf.Abs(dy);
                        if (d < melhor && d <= alcance && cheio[yy * w + xx]) melhor = d;
                    }
                }
                byte alfa = melhor <= esc ? (byte)255 : (melhor <= alcance ? (byte)120 : (byte)0);
                cont[i] = new Color32(255, 255, 255, alfa);
            }
        }
        silhueta = NovaTextura(w, h, sil, e.nome + "_silhueta");
        contorno = NovaTextura(w, h, cont, e.nome + "_contorno");
        return true;
    }

    static Texture2D NovaTextura(int w, int h, Color32[] px, string nome)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.name = nome;
        t.filterMode = FilterMode.Point;
        t.wrapMode = TextureWrapMode.Clamp;
        t.SetPixels32(px);
        t.Apply(false, true);   // true = libera a cópia na memória do processador
        return t;
    }
}
