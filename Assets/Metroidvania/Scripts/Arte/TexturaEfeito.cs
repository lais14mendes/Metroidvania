using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  TEXTURA DOS EFEITOS (pixel art em cima dos retângulos)
//  Pega um retângulo que já existe (com o tamanho, a cor e a posição dele)
//  e troca o "quadrado liso" por uma textura animada, que se repete para
//  cobrir o tamanho todo. NÃO muda a área, o tempo nem o dano do ataque:
//  o código do ataque continua mexendo no mesmo SpriteRenderer.
// =====================================================================
public static class TexturaEfeito
{
    static AnimSprite Pegar(string nome)
    {
        Dictionary<string, AnimSprite> d = BibliotecaSprites.Carregar("efeitos");
        AnimSprite a;
        if (d == null || string.IsNullOrEmpty(nome) || !d.TryGetValue(nome, out a) || a.Quadros == 0) return null;
        return a;
    }

    public static bool Existe(string nome)
    {
        return Pegar(nome) != null;
    }

    // Repete a textura para cobrir o tamanho do retângulo (ladrilho).
    // esticarLargura = a textura ocupa a largura toda (esticada) e só repete para cima.
    public static bool Ladrilho(SpriteRenderer sr, string nome, bool esticarLargura = false, float fps = 0f, bool tempoReal = false)
    {
        AnimSprite a = Pegar(nome);
        if (sr == null || a == null) return false;
        Vector2 tamanho = sr.size;
        sr.sprite = a.quadros[0];
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        if (esticarLargura)
        {
            float larguraTextura = a.dados.largura / BibliotecaSprites.PIXELS_POR_UNIDADE;
            sr.size = new Vector2(larguraTextura, tamanho.y);
            Vector3 e = sr.transform.localScale;
            sr.transform.localScale = new Vector3(e.x * tamanho.x / Mathf.Max(0.01f, larguraTextura), e.y, e.z);
        }
        else sr.size = tamanho;
        Animar(sr, a, fps, tempoReal);
        return true;
    }

    // Um desenho só, no tamanho natural (ex.: faísca), animado.
    public static bool Simples(SpriteRenderer sr, string nome, float fps = 0f, bool tempoReal = false)
    {
        AnimSprite a = Pegar(nome);
        if (sr == null || a == null) return false;
        sr.sprite = a.quadros[0];
        sr.drawMode = SpriteDrawMode.Simple;
        Animar(sr, a, fps, tempoReal);
        return true;
    }

    // Um desenho esticado para ficar com um tamanho (ex.: clarão do tamanho da área).
    public static bool Esticado(SpriteRenderer sr, string nome, Vector2 tamanho)
    {
        AnimSprite a = Pegar(nome);
        if (sr == null || a == null) return false;
        sr.sprite = a.quadros[0];
        sr.drawMode = SpriteDrawMode.Simple;
        float w = a.dados.largura / BibliotecaSprites.PIXELS_POR_UNIDADE;
        float h = a.dados.altura / BibliotecaSprites.PIXELS_POR_UNIDADE;
        Vector3 e = sr.transform.localScale;
        sr.transform.localScale = new Vector3(e.x * tamanho.x / Mathf.Max(0.01f, w), e.y * tamanho.y / Mathf.Max(0.01f, h), e.z);
        Animar(sr, a, 0f, false);
        return true;
    }

    static void Animar(SpriteRenderer sr, AnimSprite a, float fps, bool tempoReal)
    {
        if (a.Quadros <= 1) return;
        LadrilhoAnimado la = sr.GetComponent<LadrilhoAnimado>();
        if (la == null) la = sr.gameObject.AddComponent<LadrilhoAnimado>();
        la.Montar(sr, a.quadros, fps > 0f ? fps : a.fps, tempoReal);
    }
}

// Troca os quadros da textura (o tamanho e a cor continuam os do retângulo)
public class LadrilhoAnimado : MonoBehaviour
{
    SpriteRenderer sr;
    Sprite[] quadros;
    float fps = 10f, t;
    int atual = -1;
    bool tempoReal;

    public void Montar(SpriteRenderer alvo, Sprite[] q, float quadrosPorSegundo, bool usarTempoReal)
    {
        sr = alvo;
        quadros = q;
        fps = Mathf.Max(0.1f, quadrosPorSegundo);
        tempoReal = usarTempoReal;
        t = Random.value * 10f;   // cada um começa num quadro diferente (não fica tudo igual)
        atual = -1;
        Atualizar();
    }

    void Update()
    {
        t += tempoReal ? Time.unscaledDeltaTime : Time.deltaTime;
        Atualizar();
    }

    void Atualizar()
    {
        if (sr == null || quadros == null || quadros.Length == 0) return;
        int q = Mathf.FloorToInt(t * fps) % quadros.Length;
        if (q < 0) q += quadros.Length;
        if (q == atual) return;
        atual = q;
        sr.sprite = quadros[q];
    }
}
