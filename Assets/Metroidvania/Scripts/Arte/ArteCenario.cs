using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  ARTE DO CENÁRIO: carrega as imagens de Resources/Cenario (uma vez só)
//  e monta os sprites com o pivô, as bordas (9-slice) e os quadros de
//  animação que estão no CatalogoCenario.
// =====================================================================
public static class ArteCenario
{
    public const float PPU = CatalogoCenario.PPU;

    public class Imagem
    {
        public Texture2D textura;
        public CatalogoCenario.Peca peca;
        public Sprite[] quadros;
        Color32[] pixels;

        public int Largura { get { return textura.width / Mathf.Max(1, peca.quadros); } }
        public int Altura { get { return textura.height; } }
        public int LarguraTextura { get { return textura.width; } }

        // pixels da imagem inteira (de baixo para cima), lidos só quando precisa
        public Color32[] Pixels
        {
            get
            {
                if (pixels == null) pixels = textura.GetPixels32();
                return pixels;
            }
        }

        public Sprite Primeiro { get { return quadros != null && quadros.Length > 0 ? quadros[0] : null; } }
    }

    static Dictionary<string, CatalogoCenario.Peca> catalogo;
    static readonly Dictionary<string, Imagem> cache = new Dictionary<string, Imagem>();

    public static Imagem Pegar(string nome)
    {
        if (string.IsNullOrEmpty(nome)) return null;
        Imagem im;
        if (cache.TryGetValue(nome, out im)) return im;
        if (catalogo == null)
        {
            catalogo = new Dictionary<string, CatalogoCenario.Peca>();
            foreach (CatalogoCenario.Peca p in CatalogoCenario.Pecas) catalogo[p.nome] = p;
        }
        im = null;
        CatalogoCenario.Peca peca;
        if (catalogo.TryGetValue(nome, out peca))
        {
            Texture2D t = Resources.Load<Texture2D>("Cenario/" + nome);
            if (t != null)
            {
                t.filterMode = FilterMode.Point;
                t.wrapMode = TextureWrapMode.Clamp;
                im = new Imagem();
                im.textura = t;
                im.peca = peca;
                int n = Mathf.Max(1, peca.quadros);
                int w = t.width / n, h = t.height;
                Vector2 pivo = new Vector2(peca.pivoX / (float)w, peca.pivoY / (float)h);
                Vector4 borda = new Vector4(peca.bordaE, peca.bordaB, peca.bordaD, peca.bordaC);
                im.quadros = new Sprite[n];
                for (int i = 0; i < n; i++)
                {
                    Sprite s = Sprite.Create(t, new Rect(i * w, 0, w, h), pivo, PPU, 0, SpriteMeshType.FullRect, borda);
                    s.name = n > 1 ? nome + "_" + i : nome;
                    im.quadros[i] = s;
                }
            }
        }
        cache[nome] = im;
        return im;
    }

    public static bool Existe(string nome)
    {
        return Pegar(nome) != null;
    }

    // Troca o desenho de um SpriteRenderer (e anima, se tiver vários quadros)
    public static bool Aplicar(SpriteRenderer sr, string nome, SpriteDrawMode modo, float fps = 0f)
    {
        Imagem im = Pegar(nome);
        if (sr == null || im == null) return false;
        Vector2 tamanho = sr.size;
        sr.sprite = im.Primeiro;
        sr.drawMode = modo;
        if (modo != SpriteDrawMode.Simple)
        {
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = tamanho;
        }
        Animar(sr, im, fps);
        return true;
    }

    public static void Animar(SpriteRenderer sr, Imagem im, float fps = 0f)
    {
        if (sr == null || im == null || im.quadros.Length <= 1) return;
        LadrilhoAnimado la = sr.GetComponent<LadrilhoAnimado>();
        if (la == null) la = sr.gameObject.AddComponent<LadrilhoAnimado>();
        la.Montar(sr, im.quadros, fps > 0f ? fps : Mathf.Max(1f, im.peca.fps), false);
    }
}
