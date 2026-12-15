using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  "GAME FEEL": efeitos que deixam o combate gostoso.
//  - Hitstop: o jogo congela por um instante quando um golpe acerta.
//  - Partículas: quadradinhos que voam (faíscas, poeira, sangue...).
// =====================================================================
[DefaultExecutionOrder(-300)]
public class GerenciadorEfeitos : MonoBehaviour
{
    public static GerenciadorEfeitos Instancia { get; private set; }

    [Tooltip("Sprite quadrado usado nas partículas e nos efeitos")]
    public Sprite sprite;
    [Tooltip("Material dos sprites (sem iluminação)")]
    public Material material;
    public int maximoParticulas = 400;

    static Sprite spriteReserva;

    // Sprite usado por quem cria visuais pelo código.
    public static Sprite SpritePadrao
    {
        get
        {
            if (Instancia != null && Instancia.sprite != null) return Instancia.sprite;
            if (spriteReserva == null)
            {
                Texture2D tex = Texture2D.whiteTexture;
                spriteReserva = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                                              tex.width, 0, SpriteMeshType.FullRect);
            }
            return spriteReserva;
        }
    }

    public static Material MaterialPadrao
    {
        get { return Instancia != null ? Instancia.material : null; }
    }

    class Particula
    {
        public Transform t;
        public SpriteRenderer sr;
        public Vector2 vel;
        public float vida, duracao, gravidade, tamanho;
        public Color cor;
        public bool ativa;
        public bool fantasma;   // "rastro" do dash: fica parado e só some
        public Vector2 escala;
    }

    readonly List<Particula> particulas = new List<Particula>();
    float fimHitstop;
    bool emHitstop;

    void Awake()
    {
        Instancia = this;
        Time.timeScale = 1f;
    }

    void OnDestroy()
    {
        if (Instancia == this)
        {
            Instancia = null;
            Time.timeScale = 1f;
        }
    }

    void Update()
    {
        // Fim do hitstop (usa o tempo "real", porque o tempo do jogo está parado)
        if (emHitstop && Time.unscaledTime >= fimHitstop)
        {
            emHitstop = false;
            if (!GerenciadorJogo.Pausado) Time.timeScale = 1f;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return; // durante o hitstop as partículas também congelam

        for (int i = 0; i < particulas.Count; i++)
        {
            Particula p = particulas[i];
            if (!p.ativa) continue;
            p.vida -= dt;
            if (p.vida <= 0f)
            {
                p.ativa = false;
                p.t.gameObject.SetActive(false);
                continue;
            }
            if (p.fantasma)
            {
                Color cf = p.cor;
                cf.a *= p.vida / p.duracao;
                p.sr.color = cf;
                continue;
            }
            p.vel.y -= p.gravidade * dt;
            p.vel *= 1f - Mathf.Clamp01(2.5f * dt);
            p.t.position += new Vector3(p.vel.x * dt, p.vel.y * dt, 0f);
            float k = p.vida / p.duracao;
            p.t.localScale = Vector3.one * (p.tamanho * (0.3f + 0.7f * k));
            Color c = p.cor;
            c.a *= Mathf.Clamp01(k * 1.5f);
            p.sr.color = c;
        }
    }

    // Congela o jogo por "duracao" segundos (ex.: 0.05 = 50 milissegundos).
    public static void Hitstop(float duracao)
    {
        GerenciadorEfeitos i = Instancia;
        if (i == null || duracao <= 0f || GerenciadorJogo.Pausado) return;
        i.fimHitstop = Mathf.Max(i.fimHitstop, Time.unscaledTime + duracao);
        i.emHitstop = true;
        Time.timeScale = 0f;
    }

    // Solta partículas. "direcao" vazia = para todos os lados.
    public static void Particulas(Vector2 posicao, Color cor, int quantidade, float forca = 5f, float tamanho = 0.16f,
                                  float gravidade = 12f, float duracao = 0.45f,
                                  Vector2 direcao = default(Vector2), float abertura = 360f)
    {
        GerenciadorEfeitos i = Instancia;
        if (i == null) return;
        for (int n = 0; n < quantidade; n++)
        {
            Particula p = i.PegarParticula();
            if (p == null) return;
            float angulo;
            if (direcao == Vector2.zero) angulo = Random.Range(0f, 360f);
            else angulo = Mathf.Atan2(direcao.y, direcao.x) * Mathf.Rad2Deg + Random.Range(-abertura * 0.5f, abertura * 0.5f);
            float rad = angulo * Mathf.Deg2Rad;
            p.vel = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * forca * Random.Range(0.5f, 1.2f);
            p.duracao = duracao * Random.Range(0.7f, 1.2f);
            p.vida = p.duracao;
            p.gravidade = gravidade;
            p.tamanho = tamanho * Random.Range(0.7f, 1.3f);
            p.cor = cor;
            p.ativa = true;
            p.fantasma = false;
            p.sr.sprite = SpritePadrao;
            p.sr.flipX = false;
            p.sr.sortingOrder = 40;
            p.t.position = new Vector3(posicao.x, posicao.y, 0f);
            p.t.localScale = Vector3.one * p.tamanho;
            p.t.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
            p.sr.color = cor;
            p.t.gameObject.SetActive(true);
        }
    }

    // "Fantasma": uma cópia transparente do corpo que fica para trás e some (rastro do dash).
    public static void Fantasma(Vector2 posicao, Vector2 tamanho, Color cor, float duracao = 0.25f)
    {
        GerenciadorEfeitos i = Instancia;
        if (i == null) return;
        Particula p = i.PegarParticula();
        if (p == null) return;
        p.fantasma = true;
        p.sr.sprite = SpritePadrao;
        p.sr.flipX = false;
        p.escala = tamanho;
        p.vel = Vector2.zero;
        p.gravidade = 0f;
        p.duracao = duracao;
        p.vida = duracao;
        p.cor = cor;
        p.ativa = true;
        p.sr.sortingOrder = 19; // logo atrás do jogador
        p.t.position = new Vector3(posicao.x, posicao.y, 0f);
        p.t.rotation = Quaternion.identity;
        p.t.localScale = new Vector3(tamanho.x, tamanho.y, 1f);
        p.sr.color = cor;
        p.t.gameObject.SetActive(true);
    }

    // "Fantasma" com o desenho do personagem (silhueta) no lugar do retângulo
    public static void FantasmaSprite(Sprite sprite, Vector3 posicao, Quaternion rotacao, Vector3 escala, bool virado,
                                      Color cor, float duracao = 0.25f, int ordem = 19)
    {
        GerenciadorEfeitos i = Instancia;
        if (i == null || sprite == null) return;
        Particula p = i.PegarParticula();
        if (p == null) return;
        p.fantasma = true;
        p.sr.sprite = sprite;
        p.sr.flipX = virado;
        p.vel = Vector2.zero;
        p.gravidade = 0f;
        p.duracao = duracao;
        p.vida = duracao;
        p.cor = cor;
        p.ativa = true;
        p.sr.sortingOrder = ordem;
        p.t.position = posicao;
        p.t.rotation = rotacao;
        p.t.localScale = escala;
        p.sr.color = cor;
        p.t.gameObject.SetActive(true);
    }

    Particula PegarParticula()
    {
        for (int i = 0; i < particulas.Count; i++)
            if (!particulas[i].ativa) return particulas[i];
        if (particulas.Count >= maximoParticulas) return null;

        GameObject go = new GameObject("Particula");
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpritePadrao;
        if (material != null) sr.sharedMaterial = material;
        sr.sortingOrder = 40;
        Particula p = new Particula();
        p.t = go.transform;
        p.sr = sr;
        particulas.Add(p);
        return p;
    }
}
