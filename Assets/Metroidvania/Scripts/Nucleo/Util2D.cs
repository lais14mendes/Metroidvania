using UnityEngine;

// Funções pequenas usadas por vários scripts.
public static class Util2D
{
    // ---- Compatibilidade entre versões ----
    // Na Unity 6 a velocidade se chama "linearVelocity"; nas versões antigas, "velocity".
    public static Vector2 Velocidade(this Rigidbody2D rb)
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    public static void DefinirVelocidade(this Rigidbody2D rb, Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    public static void DefinirVelocidadeX(this Rigidbody2D rb, float x)
    {
        Vector2 v = rb.Velocidade();
        v.x = x;
        rb.DefinirVelocidade(v);
    }

    public static void DefinirVelocidadeY(this Rigidbody2D rb, float y)
    {
        Vector2 v = rb.Velocidade();
        v.y = y;
        rb.DefinirVelocidade(v);
    }

    // Dois retângulos se encostam? (só X e Y). Margem negativa encolhe a área.
    public static bool Sobrepoe(Bounds a, Bounds b, float margem = 0f)
    {
        return a.min.x - margem < b.max.x && a.max.x + margem > b.min.x
            && a.min.y - margem < b.max.y && a.max.y + margem > b.min.y;
    }

    // Máscara de uma camada (layer). Se a camada não existir, usa a máscara padrão.
    public static int MascaraDaCamada(string nome, int padrao)
    {
        int m = LayerMask.GetMask(nome);
        return m != 0 ? m : padrao;
    }

    // Cria um retângulo colorido como filho de outro objeto (olhos, golpes, escudo...).
    public static SpriteRenderer CriarRetangulo(string nome, Transform pai, Vector2 tamanho, Color cor, int ordem, Vector3 posicaoLocal)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.localPosition = posicaoLocal;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GerenciadorEfeitos.SpritePadrao;
        Material mat = GerenciadorEfeitos.MaterialPadrao;
        if (mat != null) sr.sharedMaterial = mat;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = tamanho;
        sr.color = cor;
        sr.sortingOrder = ordem;
        return sr;
    }
}
