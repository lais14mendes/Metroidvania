using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  CORTE MÁGICO — a magia da heroína (e a igualzinha da Friren)
//  Uma meia-lua de energia azul que voa reto para a frente:
//   - atravessa os inimigos (cada um leva o dano uma vez só)
//   - quebra o GELO MÁGICO (e se desfaz no gelo)
//   - bate na parede/chão e se desfaz
//  A Friren lança o mesmo corte com o cajado (doJogador = false): ele
//  não machuca ninguém, quem decide o que acontece é a cena (o choque).
//  Sem a pixel art (Resources/Sprites/magia), vira uma barra azul.
// =====================================================================
public class CorteMagico : MonoBehaviour
{
    public static readonly Color Azul = new Color(0.45f, 0.75f, 1f);
    static readonly Color AzulClaro = new Color(0.75f, 0.92f, 1f);
    static readonly List<CorteMagico> ativos = new List<CorteMagico>();

    public int direcao = 1;
    public float velocidade = 16f;
    public float alcance = 14f;
    public int dano = 2;
    public bool doJogador = true;
    [Tooltip("Área que acerta (largura x altura)")]
    public Vector2 tamanho = new Vector2(0.9f, 1.5f);

    float percorrido, timerRastro, sumindo = -1f;
    bool acabou;
    AnimadorSprite arte;
    SpriteRenderer visualSimples;
    int mascaraChao, mascaraAlvos;
    readonly HashSet<IDanificavel> atingidos = new HashSet<IDanificavel>();

    public static IList<CorteMagico> Ativos { get { return ativos; } }
    public bool Acabou { get { return acabou; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Zerar()
    {
        ativos.Clear();
    }

    // Ex.: CorteMagico.Lancar(pontaDaEspada, 1, 16f, 14f, 2, true);
    public static CorteMagico Lancar(Vector2 origem, int direcao, float velocidade, float alcance, int dano, bool doJogador)
    {
        GameObject go = new GameObject(doJogador ? "Corte Magico" : "Corte Magico (Friren)");
        go.transform.position = new Vector3(origem.x, origem.y, 0f);
        CorteMagico c = go.AddComponent<CorteMagico>();
        c.direcao = direcao >= 0 ? 1 : -1;
        c.velocidade = velocidade;
        c.alcance = alcance;
        c.dano = dano;
        c.doJogador = doJogador;
        c.Montar();
        return c;
    }

    void Montar()
    {
        mascaraChao = Util2D.MascaraDaCamada("Chao", 1);
        mascaraAlvos = LayerMask.GetMask("Inimigo", "Default");
        if (mascaraAlvos == 0) mascaraAlvos = ~0;
        arte = AnimadorSprite.Criar(transform, "magia", 32, GerenciadorEfeitos.MaterialPadrao);
        if (arte != null && arte.Tocar("corte"))
        {
            arte.Virado = direcao < 0;
        }
        else
        {
            if (arte != null) Destroy(arte.gameObject);
            arte = null;
            visualSimples = Util2D.CriarRetangulo("Visual", transform, new Vector2(0.32f, 1.4f), Azul, 32, Vector3.zero);
        }
        // o clarão de quando ele sai da espada (ou do cajado)
        EfeitoSprite.Criar("magia", "nascer", transform.position, Quaternion.identity, direcao < 0, 33, 0f, 0.08f);
        ativos.Add(this);
    }

    void OnDestroy()
    {
        ativos.Remove(this);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;          // pausa / hitstop: congela junto
        if (sumindo >= 0f)
        {
            Sumir(dt);
            return;
        }
        if (acabou) return;

        // anda em passinhos (rápido demais poderia atravessar uma parede fina)
        float falta = velocidade * dt;
        while (falta > 0f && !acabou)
        {
            float passo = Mathf.Min(0.25f, falta);
            falta -= passo;
            Vector2 p = (Vector2)transform.position + new Vector2(direcao * passo, 0f);
            transform.position = new Vector3(p.x, p.y, 0f);
            percorrido += passo;
            if (doJogador && AcertarGelo(p)) return;
            if (doJogador) AcertarInimigos(p);
            if (BateuNaParede(p))
            {
                Desfazer(true);
                return;
            }
            if (percorrido >= alcance)
            {
                Desfazer(false);
                return;
            }
        }

        // rastro: cópias do desenho ficando para trás + faíscas
        timerRastro -= dt;
        if (timerRastro <= 0f)
        {
            timerRastro = 0.03f;
            Vector2 pos = transform.position;
            if (arte != null && arte.SpriteAtual != null)
                GerenciadorEfeitos.FantasmaSprite(arte.SpriteAtual, transform.position, Quaternion.identity, Vector3.one, arte.Virado,
                                                  new Color(0.45f, 0.75f, 1f, 0.4f), 0.14f, 31);
            GerenciadorEfeitos.Particulas(pos + new Vector2(-direcao * 0.25f, Random.Range(-0.65f, 0.65f)),
                                          Random.value < 0.35f ? Color.white : Azul, 1, 1.6f, 0.09f, 0f, 0.3f, new Vector2(-direcao, 0f), 50f);
        }
    }

    // ------------------------------------------------------------------
    bool AcertarGelo(Vector2 p)
    {
        Collider2D[] cs = Physics2D.OverlapBoxAll(p, tamanho, 0f, mascaraChao);
        if (cs == null) return false;
        for (int i = 0; i < cs.Length; i++)
        {
            BlocoDeGelo g = cs[i] != null ? cs[i].GetComponent<BlocoDeGelo>() : null;
            if (g == null || g.Quebrado) continue;
            g.Quebrar(direcao);
            Desfazer(true);
            return true;
        }
        return false;
    }

    void AcertarInimigos(Vector2 p)
    {
        Collider2D[] cs = Physics2D.OverlapBoxAll(p, tamanho, 0f, mascaraAlvos);
        if (cs == null) return;
        for (int i = 0; i < cs.Length; i++)
        {
            if (cs[i] == null) continue;
            IDanificavel alvo = cs[i].GetComponentInParent<IDanificavel>();
            if (alvo == null || alvo is Jogador || atingidos.Contains(alvo)) continue;
            InimigoBase inimigo = alvo as InimigoBase;
            if (inimigo != null && inimigo.Morto) continue;
            atingidos.Add(alvo);
            InfoDano info = new InfoDano();
            info.dano = dano;
            info.origem = p - new Vector2(direcao, 0f);
            info.empurrao = 7f;
            info.magia = true;
            alvo.ReceberDano(info);
            Vector2 ponto = cs[i].ClosestPoint(p);
            EfeitoSprite.Criar("magia", "impacto", ponto, Quaternion.identity, direcao < 0, 34, 0f, 0.1f);
            GerenciadorEfeitos.Particulas(ponto, AzulClaro, 8, 6f, 0.12f, 4f, 0.3f, new Vector2(direcao, 0f), 120f);
            GerenciadorEfeitos.Hitstop(0.04f);
            CameraSeguir.Tremer(0.12f, 0.1f);
        }
    }

    bool BateuNaParede(Vector2 p)
    {
        // só o miolo do corte (as pontas da meia-lua podem raspar no chão sem acabar com ele)
        Collider2D[] cs = Physics2D.OverlapBoxAll(p, new Vector2(0.3f, 0.5f), 0f, mascaraChao);
        if (cs == null) return false;
        for (int i = 0; i < cs.Length; i++)
            if (cs[i] != null && !cs[i].isTrigger) return true;
        return false;
    }

    // Acaba: bateu = estoura (faíscas e o efeito de impacto) | senão só some no ar
    public void Desfazer(bool bateu)
    {
        if (acabou) return;
        acabou = true;
        Vector2 p = transform.position;
        if (bateu)
        {
            EfeitoSprite.Criar("magia", "impacto", p, Quaternion.identity, direcao < 0, 34, 0f, 0.1f);
            GerenciadorEfeitos.Particulas(p, AzulClaro, 10, 6f, 0.12f, 6f, 0.35f);
            GerenciadorAudio.Tocar(Som.Acerto, 0.5f, 0.1f);
            Destroy(gameObject);
            return;
        }
        sumindo = 0f;
    }

    // Some no ar: fica transparente e fininho, soltando faíscas
    void Sumir(float dt)
    {
        sumindo += dt;
        float k = 1f - sumindo / 0.18f;
        if (k <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        transform.position += new Vector3(direcao * velocidade * 0.4f * dt, 0f, 0f);
        transform.localScale = new Vector3(k, 1f, 1f);
        if (arte != null) arte.Cor = new Color(1f, 1f, 1f, k);
        if (visualSimples != null) visualSimples.color = new Color(Azul.r, Azul.g, Azul.b, k);
        if (Random.value < 0.5f)
            GerenciadorEfeitos.Particulas((Vector2)transform.position + new Vector2(0f, Random.Range(-0.6f, 0.6f)), Azul, 1, 1f, 0.08f, -1f, 0.3f);
    }
}
