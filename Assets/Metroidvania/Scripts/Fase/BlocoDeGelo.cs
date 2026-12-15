using UnityEngine;

// =====================================================================
//  GELO MÁGICO (Montanhas da Nevasca)
//  Um bloco de gelo azulado, duro feito pedra: a espada só faz "tim".
//  Só o CORTE MÁGICO (F) quebra. Fica quebrado (não volta).
//  O construtor da fase cria o bloco (colisão na camada "Chao") com um
//  filho "Visual" (o retângulo, trocado pela textura de gelo se existir).
// =====================================================================
[RequireComponent(typeof(BoxCollider2D))]
public class BlocoDeGelo : MonoBehaviour
{
    [Tooltip("O desenho do bloco (o construtor já preenche)")]
    public SpriteRenderer visual;
    [Tooltip("Uma relíquia ou item preso dentro do gelo (dá para ver ele congelado lá dentro; é solto quando o gelo quebra)")]
    public GameObject preso;

    static readonly Color CorGelo = new Color(0.62f, 0.86f, 1f);
    static float proximoAviso;

    BoxCollider2D col;
    SpriteRenderer itemCongelado;
    bool quebrado, temArte;
    float t, brilho;

    public bool Quebrado { get { return quebrado; } }

    void Awake()
    {
        col = GetComponent<BoxCollider2D>();
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
    }

    void Start()
    {
        // a textura de gelo (Resources/Cenario/geloMagico6), se existir
        temArte = visual != null && ArteCenario.Aplicar(visual, "geloMagico6", SpriteDrawMode.Tiled);
        if (preso != null)
        {
            CriarItemCongelado();
            preso.SetActive(false);
        }
        t = Random.value * 10f;
    }

    // O item preso aparece "congelado" lá dentro (um desenho apagado e azulado), para dar vontade de quebrar
    void CriarItemCongelado()
    {
        Coletavel c = preso.GetComponent<Coletavel>();
        if (c == null || visual == null) return;
        string nome = c.tipo == Coletavel.Tipo.Reliquia ? "reliquia" : c.tipo == Coletavel.Tipo.Coracao ? "coracao" : c.tipo == Coletavel.Tipo.Gema ? "gema" : null;
        ArteCenario.Imagem im = nome != null ? ArteCenario.Pegar(nome) : null;
        Vector3 pos = c.visual != null ? c.visual.position : preso.transform.position;
        GameObject go = new GameObject("Item congelado");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(pos.x, pos.y, transform.position.z);
        go.layer = gameObject.layer;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        if (visual.sharedMaterial != null) sr.sharedMaterial = visual.sharedMaterial;
        sr.sortingLayerID = visual.sortingLayerID;
        sr.sortingOrder = visual.sortingOrder + 1;
        if (im != null)
        {
            sr.sprite = im.Primeiro;
            if (c.tipo == Coletavel.Tipo.Gema) go.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
        }
        else
        {
            sr.sprite = GerenciadorEfeitos.SpritePadrao;      // sem a arte: um quadradinho
            go.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
        }
        itemCongelado = sr;
        AtualizarItemCongelado();
    }

    void AtualizarItemCongelado()
    {
        if (itemCongelado != null) itemCongelado.color = new Color(0.6f, 0.8f, 1f, 0.42f + 0.12f * Mathf.Sin(t * 2.2f + 1f));
    }

    void Update()
    {
        if (quebrado || visual == null) return;
        t += Time.deltaTime;
        brilho = Mathf.MoveTowards(brilho, 0f, Time.deltaTime * 3f);
        // brilho mágico pulsando devagar (e um clarão quando leva espadada)
        float k = 0.92f + 0.08f * Mathf.Sin(t * 2.2f) + brilho * 0.3f;
        Color b = temArte ? Color.white : CorGelo;
        visual.color = new Color(b.r * Mathf.Min(1f, k), b.g * Mathf.Min(1f, k), Mathf.Min(1f, b.b * (k + 0.05f)), 1f);
        AtualizarItemCongelado();
        if (Random.value < Time.deltaTime * 1.5f)
        {
            Bounds bb = col.bounds;
            Vector2 p = new Vector2(Random.Range(bb.min.x, bb.max.x), Random.Range(bb.min.y, bb.max.y));
            GerenciadorEfeitos.Particulas(p, new Color(0.85f, 0.97f, 1f, 0.9f), 1, 0.4f, 0.07f, -0.5f, 0.6f);
        }
    }

    // A espada bateu: "tim!" e a dica
    public void BaterComEspada(Vector2 ponto)
    {
        if (quebrado) return;
        brilho = 1f;
        GerenciadorAudio.Tocar(Som.Defesa, 0.6f, 0.12f);
        GerenciadorEfeitos.Particulas(ponto, Color.white, 6, 5f, 0.08f, 6f, 0.25f);
        GerenciadorEfeitos.Particulas(ponto, CorGelo, 4, 3f, 0.1f, 8f, 0.35f);
        if (Time.time < proximoAviso) return;
        proximoAviso = Time.time + 2.5f;
        Jogador j = Jogador.Instancia;
        string dica = j != null && j.PodeMagia
            ? "GELO MÁGICO: só a MAGIA quebra (" + Controles.Nome(Acao.Magia) + ")"
            : "GELO MÁGICO: a espada não quebra...";
        HUD.Texto(ponto + Vector2.up * 1.2f, dica, new Color(0.7f, 0.9f, 1f), 0.85f, 1.6f);
    }

    // O corte mágico acertou: estilhaça
    public void Quebrar(int direcao)
    {
        if (quebrado) return;
        quebrado = true;
        Bounds b = col.bounds;
        col.enabled = false;
        if (visual != null) visual.enabled = false;
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true)) sr.enabled = false;
        if (preso != null)
        {
            preso.SetActive(true);
            preso.transform.SetParent(transform.parent, true);
        }

        // cacos de gelo voando para o lado do golpe
        int n = Mathf.Clamp(Mathf.RoundToInt(b.size.x * b.size.y * 6f), 10, 40);
        for (int i = 0; i < n; i++)
        {
            Vector2 p = new Vector2(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y));
            GerenciadorEfeitos.Particulas(p, i % 3 == 0 ? Color.white : CorGelo, 1, 7f, Random.Range(0.1f, 0.22f), 16f, 0.7f,
                                          new Vector2(direcao, 0.6f), 110f);
        }
        EfeitoSprite.Criar("magia", "impacto", b.center, Quaternion.identity, direcao < 0, 34, 0f, 0.1f);
        GerenciadorAudio.Tocar(Som.GeloQuebra, 1f, 0.05f);
        GerenciadorEfeitos.Hitstop(0.06f);
        CameraSeguir.Tremer(0.25f, 0.2f);
        Destroy(gameObject, 2f);
    }
}
