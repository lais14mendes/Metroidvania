using UnityEngine;

// =====================================================================
//  PROJÉTIL (tiro dos inimigos)
//  AMARELO = dá para dar PARRY: o tiro volta (fica azul), vai direto em
//  quem atirou e machuca inimigos.
//  Durante a invencibilidade do DASH, o tiro passa direto por você.
// =====================================================================
public class Projetil : MonoBehaviour, IAparavel
{
    public Vector2 velocidade;
    public int dano = 1;
    public bool podeAparar = true;
    public float raio = 0.22f;
    [Tooltip("Dano que o tiro causa quando volta (depois do parry)")]
    public int danoRefletido = 2;

    static readonly Color CorTiro = new Color(1f, 0.82f, 0.2f);
    static readonly Color CorTiroSemParry = new Color(1f, 0.3f, 0.3f);
    static readonly Color CorRefletido = new Color(0.5f, 0.95f, 1f);

    MonoBehaviour dono;   // quem atirou (o tiro aparado volta nele)
    bool refletido, consumido;
    float esperaSumir, vida = 5f, timerRastro, angulo;
    SpriteRenderer visual;
    int mascaraChao, mascaraInimigos;

    // Pixel art do tiro: flecha (arqueiro), bola de energia (máquinas e chefe) ou estilhaço de gelo (espírito de gelo)
    public enum Arte { Nenhuma, Orbe, Flecha, Gelo }
    Arte tipoArte = Arte.Nenhuma;
    AnimadorSprite arte, brilhoArte, mioloArte;
    float tamanhoVisual = 0.38f;

    // Cria e lança um tiro. Ex.: Projetil.Disparar(origem, direcao * 7f, this, true, 1);
    public static Projetil Disparar(Vector2 origem, Vector2 velocidade, MonoBehaviour dono, bool podeAparar, int dano)
    {
        return Disparar(origem, velocidade, dono, podeAparar, dano, 0.22f, 0.38f, podeAparar ? CorTiro : CorTiroSemParry);
    }

    // Versão completa: tamanho e cor (o chefe usa para as bolas de trovão, que são maiores)
    public static Projetil Disparar(Vector2 origem, Vector2 velocidade, MonoBehaviour dono, bool podeAparar, int dano,
                                    float raio, float tamanhoVisual, Color cor)
    {
        GameObject go = new GameObject("Projetil");
        go.transform.position = new Vector3(origem.x, origem.y, 0f);
        Projetil p = go.AddComponent<Projetil>();
        p.velocidade = velocidade;
        p.dono = dono;
        p.podeAparar = podeAparar;
        p.dano = dano;
        p.raio = raio;
        p.visual = Util2D.CriarRetangulo("Visual", go.transform, new Vector2(tamanhoVisual, tamanhoVisual), cor, 30, Vector3.zero);
        p.tamanhoVisual = tamanhoVisual;
        GerenciadorAudio.Tocar(Som.Tiro, 0.7f, 0.08f);
        return p;
    }

    // Troca o quadrado colorido por um desenho. A COR continua valendo
    // (amarelo = dá parry | azul = rebatido), só que pintando o desenho.
    public void UsarArte(Arte tipo)
    {
        if (tipo == Arte.Nenhuma || visual == null) return;
        AnimadorSprite a = AnimadorSprite.Criar(transform, "efeitos", 31, GerenciadorEfeitos.MaterialPadrao);
        if (a == null) return;
        bool achou = tipo == Arte.Gelo ? a.TocarOu("estilhaco", "flecha") : a.Tocar(tipo == Arte.Flecha ? "flecha" : "orbe");
        if (!achou)
        {
            Destroy(a.gameObject);
            return;
        }
        arte = a;
        tipoArte = tipo;
        if (tipo == Arte.Flecha || tipo == Arte.Gelo)
        {
            // a ponta da flecha (ou do estilhaço) brilha na cor do tiro
            brilhoArte = AnimadorSprite.Criar(transform, "efeitos", 30, GerenciadorEfeitos.MaterialPadrao);
            if (brilhoArte != null)
            {
                brilhoArte.Tocar("orbe");
                brilhoArte.transform.localScale = Vector3.one * 0.6f;
            }
        }
        else
        {
            arte.transform.localScale = Vector3.one * Mathf.Max(0.4f, tamanhoVisual / 0.56f * 1.15f);
            // miolo branco (não pinta): a orbe fica "quente" no meio
            mioloArte = AnimadorSprite.Criar(transform, "efeitos", 32, GerenciadorEfeitos.MaterialPadrao);
            if (mioloArte != null)
            {
                if (mioloArte.Tocar("orbeMiolo")) mioloArte.transform.localScale = arte.transform.localScale;
                else
                {
                    Destroy(mioloArte.gameObject);
                    mioloArte = null;
                }
            }
        }
        visual.sprite = null;   // o quadrado continua guardando a cor e o "ligado/desligado", mas não aparece
        SincronizarArte();
    }

    void SincronizarArte()
    {
        if (arte == null || visual == null) return;
        bool v = visual.enabled;
        Color c = visual.color;
        arte.Mostrar(v);
        if (tipoArte == Arte.Flecha || tipoArte == Arte.Gelo)
        {
            float ang = Mathf.Atan2(velocidade.y, velocidade.x) * Mathf.Rad2Deg;
            arte.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            arte.Cor = Color.Lerp(Color.white, c, 0.25f);
            if (brilhoArte != null)
            {
                brilhoArte.Mostrar(v);
                Vector2 dir = velocidade.sqrMagnitude > 0.0001f ? velocidade.normalized : Vector2.right;
                brilhoArte.transform.localPosition = new Vector3(dir.x * 0.22f, dir.y * 0.22f, 0f);
                brilhoArte.Cor = new Color(c.r, c.g, c.b, 0.8f);
            }
        }
        else arte.Cor = c;
        if (mioloArte != null) mioloArte.Mostrar(v);
    }

    void Awake()
    {
        mascaraChao = Util2D.MascaraDaCamada("Chao", 1);
        mascaraInimigos = Util2D.MascaraDaCamada("Inimigo", ~0);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return; // pausa / hitstop: o tiro congela junto

        if (consumido)
        {
            // acertou o jogador: espera um tiquinho (um parry atrasado ainda pode rebater)
            esperaSumir -= dt;
            if (esperaSumir <= 0f) Destroy(gameObject);
            return;
        }

        vida -= dt;
        if (vida <= 0f)
        {
            Explodir();
            return;
        }

        Vector2 pos = (Vector2)transform.position + velocidade * dt;
        transform.position = new Vector3(pos.x, pos.y, 0f);
        angulo += 540f * dt;
        if (visual != null) visual.transform.localRotation = Quaternion.Euler(0f, 0f, angulo);
        SincronizarArte();

        timerRastro -= dt;
        if (timerRastro <= 0f && visual != null)
        {
            timerRastro = 0.04f;
            GerenciadorEfeitos.Particulas(pos, visual.color, 1, 0.5f, 0.12f, 0f, 0.25f);
        }

        // bateu na parede/chão
        if (Physics2D.OverlapCircle(pos, raio * 0.6f, mascaraChao) != null)
        {
            Explodir();
            return;
        }

        if (!refletido)
        {
            Jogador j = Jogador.Instancia;
            if (j == null || !j.Vivo || !TocaNoJogador(j, pos)) return;

            if (j.Aparando && podeAparar)
            {
                j.ReceberDano(Info(pos)); // vira PARRY -> o jogador chama SerAparado() aqui
                return;
            }
            if (j.Invencivel) return; // invencível (dash): passa direto

            j.ReceberDano(Info(pos));
            consumido = true;
            esperaSumir = 0.12f;
            if (visual != null) visual.enabled = false;
            SincronizarArte();
            GerenciadorEfeitos.Particulas(pos, visual != null ? visual.color : CorTiro, 6, 4f, 0.1f, 4f, 0.25f);
        }
        else
        {
            // refletido: machuca o primeiro inimigo que encostar
            Collider2D[] alvos = Physics2D.OverlapCircleAll(pos, raio + 0.1f, mascaraInimigos);
            for (int i = 0; i < alvos.Length; i++)
            {
                IDanificavel alvo = alvos[i].GetComponentInParent<IDanificavel>();
                if (alvo == null || alvo is Jogador) continue;
                InfoDano info = new InfoDano();
                info.dano = danoRefletido;
                info.origem = pos - velocidade.normalized;
                info.empurrao = 6f;
                alvo.ReceberDano(info);
                Explodir();
                return;
            }
        }
    }

    InfoDano Info(Vector2 pos)
    {
        InfoDano info = new InfoDano();
        info.dano = dano;
        info.origem = pos - velocidade.normalized * 0.5f;
        info.empurrao = 6f;
        info.podeAparar = podeAparar;
        info.atacante = this;
        return info;
    }

    // Círculo (tiro) encostando no retângulo (jogador)?
    bool TocaNoJogador(Jogador j, Vector2 pos)
    {
        Bounds b = j.Limites;
        float cx = Mathf.Clamp(pos.x, b.min.x, b.max.x);
        float cy = Mathf.Clamp(pos.y, b.min.y, b.max.y);
        float dx = pos.x - cx, dy = pos.y - cy;
        return dx * dx + dy * dy <= raio * raio;
    }

    // PARRY: o tiro volta, mais rápido, direto em quem atirou
    public void SerAparado(Vector2 posicaoDeQuemAparou)
    {
        refletido = true;
        consumido = false;
        vida = 3f;
        Vector2 pos = transform.position;
        Vector2 dir = dono != null ? (Vector2)dono.transform.position - pos : -velocidade;
        if (dir.magnitude < 0.01f) dir = new Vector2(Mathf.Sign(pos.x - posicaoDeQuemAparou.x), 0f);
        velocidade = dir.normalized * Mathf.Max(velocidade.magnitude * 1.6f, 11f);
        if (visual != null)
        {
            visual.enabled = true;
            visual.color = CorRefletido;
        }
        SincronizarArte();
        HUD.Texto(pos + Vector2.up * 0.5f, "REFLETIDO!", CorRefletido, 0.9f, 0.7f);
    }

    void Explodir()
    {
        Color c = visual != null ? visual.color : CorTiro;
        GerenciadorEfeitos.Particulas(transform.position, c, 7, 4f, 0.12f, 6f, 0.3f);
        Destroy(gameObject);
    }
}
