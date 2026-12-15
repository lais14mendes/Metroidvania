using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  VAPOR DA FONTE TERMAL
//  Fumacinhas brancas saem da água quente, sobem balançando, crescem e
//  somem. Usa o desenho "vapor5" (Resources/Cenario); sem ele, solta
//  partículas simples. Fica na frente das personagens, bem transparente.
// =====================================================================
public class VaporTermal : MonoBehaviour
{
    [Tooltip("Largura (em blocos) da água de onde o vapor sai, centrada neste objeto")]
    public float largura = 3.6f;
    public float porSegundo = 6f;
    [Tooltip("Ordem de desenho (as personagens ficam em 18-20, a água em 24)")]
    public int ordem = 26;
    [Range(0f, 1f)] public float alfa = 0.42f;

    class Fumaca
    {
        public SpriteRenderer sr;
        public float t, vida, escala0, escala1, fase, alfa;
        public Vector2 v;
    }

    readonly List<Fumaca> fumacas = new List<Fumaca>();
    Sprite[] quadros;
    Material material;
    float acumulado;
    System.Random sorteio = new System.Random(77);

    void Start()
    {
        ArteCenario.Imagem im = ArteCenario.Pegar("vapor5");
        if (im != null) quadros = im.quadros;
        material = GerenciadorEfeitos.MaterialPadrao;
        // já começa com vapor no ar (sem esperar ele "nascer")
        for (int i = 0; i < Mathf.RoundToInt(porSegundo * 2.5f); i++)
        {
            Fumaca f = Soltar();
            if (f != null) Avancar(f, Aleatorio(0f, f.vida * 0.9f));
        }
    }

    float Aleatorio(float a, float b)
    {
        return a + (float)sorteio.NextDouble() * (b - a);
    }

    Fumaca Soltar()
    {
        Vector2 p = (Vector2)transform.position + new Vector2(Aleatorio(-largura * 0.5f, largura * 0.5f), Aleatorio(-0.05f, 0.1f));
        if (quadros == null || quadros.Length == 0)
        {
            GerenciadorEfeitos.Particulas(p, new Color(1f, 1f, 1f, 0.5f), 1, 0.4f, 0.12f, -1.5f, 1.2f, Vector2.up, 30f);
            return null;
        }
        Fumaca f = null;
        foreach (Fumaca x in fumacas) if (!x.sr.enabled) { f = x; break; }
        if (f == null)
        {
            GameObject go = new GameObject("Vapor");
            go.transform.SetParent(transform, false);
            f = new Fumaca();
            f.sr = go.AddComponent<SpriteRenderer>();
            if (material != null) f.sr.sharedMaterial = material;
            f.sr.sortingOrder = ordem;
            fumacas.Add(f);
        }
        f.sr.enabled = true;
        f.sr.sprite = quadros[sorteio.Next(quadros.Length)];
        f.sr.flipX = sorteio.Next(2) == 0;
        f.sr.transform.position = p;
        f.t = 0f;
        f.vida = Aleatorio(2.2f, 3.6f);
        f.v = new Vector2(Aleatorio(-0.08f, 0.08f), Aleatorio(0.45f, 0.75f));
        f.escala0 = Aleatorio(0.55f, 0.85f);
        f.escala1 = f.escala0 * Aleatorio(1.8f, 2.6f);
        f.fase = Aleatorio(0f, 6.28f);
        f.alfa = alfa * Aleatorio(0.6f, 1f);
        Avancar(f, 0f);
        return f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        acumulado += dt * porSegundo;
        while (acumulado >= 1f)
        {
            acumulado -= 1f;
            Soltar();
        }
        foreach (Fumaca f in fumacas) if (f.sr.enabled) Avancar(f, dt);
    }

    void Avancar(Fumaca f, float dt)
    {
        f.t += dt;
        float k = Mathf.Clamp01(f.t / f.vida);
        if (k >= 1f)
        {
            f.sr.enabled = false;
            return;
        }
        Vector3 p = f.sr.transform.position;
        p += new Vector3(f.v.x + Mathf.Sin(f.t * 1.7f + f.fase) * 0.12f, f.v.y * (1f - 0.4f * k), 0f) * dt;
        f.sr.transform.position = p;
        float s = Mathf.Lerp(f.escala0, f.escala1, Mathf.Sqrt(k));
        f.sr.transform.localScale = new Vector3(s, s, 1f);
        float a = f.alfa * Mathf.Clamp01(k / 0.15f) * (1f - k) * (1f - k);
        f.sr.color = new Color(1f, 1f, 1f, a);
    }
}
