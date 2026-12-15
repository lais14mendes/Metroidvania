using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  ANIMADOR DE SPRITES (pixel art)
//  Toca as animações de um personagem, quadro a quadro.
//  Camadas (cada uma é um SpriteRenderer filho):
//    Contorno (atrás)  -> brilho de AVISO: amarelo = parry, vermelho = dash
//    Desenho           -> o desenho (é aqui que fica o ANIMATOR da Unity)
//    Flash (na frente) -> pisca branco quando leva um golpe
//    Lamina + Flash    -> só o chefe: a espada pode mudar de cor sozinha
//
//  ANIMATOR DA UNITY: cada personagem tem um Animator Controller
//  (Resources/Animacoes/<personagem>.controller) com um estado por animação,
//  e cada estado toca um Animation Clip com os quadros da tira de sprites.
//  Quem cria os clips e o controlador é o menu Metroidvania > Animações da
//  Unity (roda sozinho no editor). Aqui o jogo só pede o estado com
//  Animator.Play("correr") e as outras camadas acompanham o quadro que o
//  Animator está mostrando. Se um personagem não tiver controlador (ou se
//  faltar uma animação nele), este script anima sozinho, do mesmo jeito.
//
//  Uso:  anim = AnimadorSprite.Criar(pivo, "heroina", 20, material);
//        anim.Tocar("correr");   anim.Virado = true;   anim.Contorno(Color.yellow);
// =====================================================================
public class AnimadorSprite : MonoBehaviour
{
    [Tooltip("Velocidade da animação (1 = normal)")]
    public float velocidade = 1f;
    [Tooltip("false = quem vira para os lados é o objeto pai (escala -1)")]
    public bool virarSozinho = true;

    string personagem;
    Dictionary<string, AnimSprite> anims;
    AnimSprite atual, atualLamina;
    float tempo;
    int quadro = -1;
    bool fixo, visivel = true, virado;
    int ordemBase;

    SpriteRenderer contorno, arte, flash, lamina, flashLamina;
    Color cor = Color.white, corContorno = Color.clear, corFlash = Color.clear;
    Color corLamina = Color.white, corFlashLamina = Color.clear;

    // ---- Animator da Unity ----
    Animator animador;
    bool temControlador;     // existe Animator Controller para este personagem
    int estado;              // estado (hash) que o Animator está tocando | 0 = este script anima sozinho
    bool conferido;          // já perguntou ao Animator se ele tem a animação atual
    int quadroDoPedido = -1; // em que quadro do jogo pedimos o último Play (o Animator só troca no próximo passo dele)
    static readonly Dictionary<string, RuntimeAnimatorController> controladores = new Dictionary<string, RuntimeAnimatorController>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Zerar()
    {
        controladores.Clear();
    }

    // ------------------------------------------------------------------
    public static AnimadorSprite Criar(Transform pai, string personagem, int ordem, Material material)
    {
        Dictionary<string, AnimSprite> anims = BibliotecaSprites.Carregar(personagem);
        if (anims == null || pai == null) return null;
        GameObject go = new GameObject("Arte (" + personagem + ")");
        go.layer = pai.gameObject.layer;
        go.transform.SetParent(pai, false);
        AnimadorSprite a = go.AddComponent<AnimadorSprite>();
        a.Montar(personagem, anims, ordem, material);
        return a;
    }

    void Montar(string chave, Dictionary<string, AnimSprite> dic, int ordem, Material material)
    {
        personagem = chave;
        anims = dic;
        ordemBase = ordem;
        contorno = NovaCamada("Contorno", ordem - 1, material);
        arte = NovaCamada("Desenho", ordem, material);
        flash = NovaCamada("Flash", ordem + 1, material);
        lamina = NovaCamada("Lamina", ordem + 2, material);
        flashLamina = NovaCamada("Flash da Lamina", ordem + 3, material);
        LigarAnimator(chave);
        if (!Tocar("parado"))
        {
            foreach (KeyValuePair<string, AnimSprite> par in anims)
            {
                Tocar(par.Key);
                break;
            }
        }
        AtualizarVisibilidade();
    }

    SpriteRenderer NovaCamada(string nome, int ordem, Material material)
    {
        GameObject go = new GameObject(nome);
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        if (material != null) sr.sharedMaterial = material;
        sr.sortingOrder = ordem;
        return sr;
    }

    // Coloca (ou troca) o Animator da Unity no desenho, se existir um controlador para o personagem
    void LigarAnimator(string chave)
    {
        RuntimeAnimatorController c = Controlador(chave);
        estado = 0;
        conferido = false;
        temControlador = c != null;
        if (c == null)
        {
            if (animador != null) animador.enabled = false;
            return;
        }
        if (animador == null)
        {
            animador = arte.gameObject.AddComponent<Animator>();
            animador.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // anima mesmo fora da câmera (o jogo conta com isso)
            animador.keepAnimatorStateOnDisable = true;
            animador.applyRootMotion = false;
        }
        animador.runtimeAnimatorController = c;
        animador.enabled = true;
    }

    static RuntimeAnimatorController Controlador(string chave)
    {
        RuntimeAnimatorController c;
        if (!controladores.TryGetValue(chave, out c))
        {
            c = Resources.Load<RuntimeAnimatorController>("Animacoes/" + chave);
            controladores[chave] = c;
        }
        return c;
    }

    // ------------------------------------------------------------------
    public string Personagem { get { return personagem; } }
    public string Atual { get { return atual != null ? atual.nome : ""; } }
    public int Quadro { get { return Mathf.Max(0, quadro); } }
    public int Ordem { get { return ordemBase; } }
    public bool Terminou { get { return atual != null && !atual.loop && tempo * Mathf.Max(0.01f, atual.fps) >= atual.Quadros; } }
    public bool Visivel { get { return visivel; } }
    public Sprite SpriteAtual { get { return arte != null ? arte.sprite : null; } }
    // true = a animação atual está sendo tocada pelo Animator da Unity
    public bool UsaAnimator { get { return animador != null && animador.enabled && estado != 0; } }

    public Sprite SilhuetaAtual
    {
        get
        {
            if (atual == null) return null;
            Sprite[] s = atual.Silhuetas;
            if (s == null || s.Length == 0) return SpriteAtual;
            return s[Mathf.Clamp(quadro, 0, s.Length - 1)];
        }
    }

    public bool Tem(string nome)
    {
        return anims != null && !string.IsNullOrEmpty(nome) && anims.ContainsKey(nome);
    }

    public float Duracao(string nome)
    {
        AnimSprite a;
        return anims != null && anims.TryGetValue(nome, out a) ? a.Duracao : 0f;
    }

    // Toca uma animação. Se já estiver tocando ela, continua (a não ser que reiniciar = true).
    public bool Tocar(string nome, bool reiniciar = false)
    {
        AnimSprite a;
        if (anims == null || string.IsNullOrEmpty(nome) || !anims.TryGetValue(nome, out a)) return false;
        if (a == atual && !reiniciar && !fixo) return true;
        atual = a;
        AnimSprite l;
        atualLamina = anims.TryGetValue(nome + "_lamina", out l) ? l : null;
        tempo = 0f;
        fixo = false;
        quadro = -1;
        TocarNoAnimator(0f);
        Aplicar(0);
        return true;
    }

    // Toca a primeira que existir (ex.: "recuperar", senão "atacar", senão "parado")
    public bool TocarOu(string nome, string reserva, bool reiniciar = false)
    {
        return Tocar(nome, reiniciar) || Tocar(reserva, reiniciar);
    }

    public bool TocarOu(string nome, string reserva, string reserva2, bool reiniciar = false)
    {
        return Tocar(nome, reiniciar) || Tocar(reserva, reiniciar) || Tocar(reserva2, reiniciar);
    }

    // Mostra sempre o mesmo quadro (sem animar)
    public void Fixar(string nome, int q)
    {
        if (!Tocar(nome)) return;
        fixo = true;
        q = Mathf.Clamp(q, 0, Mathf.Max(0, atual.Quadros - 1));
        if (UsaAnimator)
        {
            animador.speed = 0f;
            if (animador.isActiveAndEnabled)
            {
                animador.Play(estado, 0, (q + 0.5f) / Mathf.Max(1, atual.Quadros));   // o meio do quadro q
                quadroDoPedido = Time.frameCount;
            }
        }
        Aplicar(q);
    }

    // Troca o "dono" das artes (ex.: chefe na fase 2) mantendo a animação atual
    public bool TrocarPersonagem(string novo)
    {
        if (novo == personagem) return true;
        Dictionary<string, AnimSprite> dic = BibliotecaSprites.Carregar(novo);
        if (dic == null) return false;
        string nome = Atual;
        float t = tempo;
        personagem = novo;
        anims = dic;
        atual = null;
        LigarAnimator(novo);
        if (!Tocar(nome)) Tocar("parado");
        tempo = t;
        if (atual != null) TocarNoAnimator(t / Mathf.Max(0.0001f, atual.Duracao));
        Aplicar(QuadroDoTempo());
        return true;
    }

    // Pede ao Animator da Unity o estado da animação atual, a partir do ponto "normalizado" (0 = começo, 1 = fim)
    void TocarNoAnimator(float normalizado)
    {
        estado = 0;
        conferido = false;
        if (animador == null || !temControlador || atual == null) return;
        if (!animador.gameObject.activeInHierarchy) return;   // desligado agora: confere quando ligar (no LateUpdate)
        conferido = true;
        animador.enabled = true;
        int h = Animator.StringToHash(atual.nome);
        if (!animador.HasState(0, h))
        {
            animador.enabled = false;      // controlador sem essa animação: o Animator para e este script anima sozinho
            return;
        }
        estado = h;
        animador.speed = fixo ? 0f : velocidade;
        animador.Play(h, 0, normalizado);
        quadroDoPedido = Time.frameCount;
    }

    // ------------------------------------------------------------------
    public bool Virado
    {
        get { return virado; }
        set
        {
            if (virado == value) return;
            virado = value;
            if (!virarSozinho) return;
            contorno.flipX = value;
            arte.flipX = value;
            flash.flipX = value;
            lamina.flipX = value;
            flashLamina.flipX = value;
        }
    }

    // Cor do desenho (multiplica). O alfa deixa transparente.
    public Color Cor
    {
        get { return cor; }
        set { cor = value; arte.color = value; AtualizarVisibilidade(); }
    }

    public void Contorno(Color c)
    {
        corContorno = c;
        AtualizarVisibilidade();
    }

    public void Flash(Color c)
    {
        corFlash = c;
        AtualizarVisibilidade();
    }

    public void CorLamina(Color c)
    {
        corLamina = c;
        AtualizarVisibilidade();
    }

    public void FlashLamina(Color c)
    {
        corFlashLamina = c;
        AtualizarVisibilidade();
    }

    public void Mostrar(bool v)
    {
        visivel = v;
        AtualizarVisibilidade();
    }

    // ------------------------------------------------------------------
    int QuadroDoTempo()
    {
        if (atual == null || atual.Quadros == 0) return 0;
        int q = Mathf.FloorToInt(tempo * atual.fps);
        if (atual.loop) q %= atual.Quadros;
        else q = Mathf.Min(q, atual.Quadros - 1);
        return Mathf.Max(0, q);
    }

    void LateUpdate()
    {
        if (atual == null) return;
        // o objeto acabou de ligar: agora dá para conversar com o Animator
        if (!conferido && animador != null && temControlador && animador.gameObject.activeInHierarchy)
            TocarNoAnimator(fixo ? (quadro + 0.5f) / Mathf.Max(1, atual.Quadros) : tempo / Mathf.Max(0.0001f, atual.Duracao));

        if (fixo)
        {
            if (UsaAnimator) ConferirDesenho(quadro);
            return;
        }
        if (UsaAnimator && Time.frameCount != quadroDoPedido)
        {
            animador.speed = velocidade;
            AnimatorStateInfo st = animador.GetCurrentAnimatorStateInfo(0);
            if (st.shortNameHash == estado)
            {
                tempo = st.normalizedTime * atual.Duracao;        // o relógio é o do Animator da Unity
            }
            else
            {
                // o Animator voltou para outro estado (ex.: o objeto foi desligado e ligado): pede de novo
                tempo += Time.deltaTime * velocidade;
                animador.Play(estado, 0, tempo / Mathf.Max(0.0001f, atual.Duracao));
                quadroDoPedido = Time.frameCount;
            }
        }
        else
        {
            tempo += Time.deltaTime * velocidade;
        }
        int q = QuadroDoTempo();
        if (q != quadro) Aplicar(q);
        else if (UsaAnimator) ConferirDesenho(q);
    }

    // O desenho que o Animator colocou é o quadro q? (se o controlador estiver desatualizado, este script corrige)
    void ConferirDesenho(int q)
    {
        if (atual == null || atual.Quadros == 0) return;
        Sprite certo = atual.quadros[Mathf.Clamp(q, 0, atual.Quadros - 1)];
        Sprite s = arte.sprite;
        if (s == certo) return;
        if (s == null || s.texture != certo.texture || s.rect != certo.rect
            || Mathf.Abs(s.pixelsPerUnit - certo.pixelsPerUnit) > 0.01f || (s.pivot - certo.pivot).sqrMagnitude > 0.01f)
            arte.sprite = certo;
    }

    void Aplicar(int q)
    {
        if (atual == null || atual.Quadros == 0) return;
        q = Mathf.Clamp(q, 0, atual.Quadros - 1);
        quadro = q;
        if (UsaAnimator) ConferirDesenho(q);      // o Animator da Unity desenha; aqui só confere
        else arte.sprite = atual.quadros[q];
        if (corContorno.a > 0.01f)
        {
            Sprite[] c = atual.Contornos;
            contorno.sprite = c != null ? c[Mathf.Min(q, c.Length - 1)] : null;
        }
        if (corFlash.a > 0.01f)
        {
            Sprite[] s = atual.Silhuetas;
            flash.sprite = s != null ? s[Mathf.Min(q, s.Length - 1)] : null;
        }
        if (atualLamina != null)
        {
            int ql = Mathf.Min(q, atualLamina.Quadros - 1);
            lamina.sprite = atualLamina.quadros[ql];
            if (corFlashLamina.a > 0.01f)
            {
                Sprite[] s = atualLamina.Silhuetas;
                flashLamina.sprite = s != null ? s[Mathf.Min(ql, s.Length - 1)] : null;
            }
        }
        AtualizarVisibilidade();
    }

    void AtualizarVisibilidade()
    {
        if (arte == null) return;
        float a = cor.a;
        arte.enabled = visivel;
        bool temContorno = visivel && corContorno.a > 0.01f && atual != null && atual.Contornos != null;
        if (temContorno && quadro >= 0) contorno.sprite = atual.Contornos[Mathf.Min(quadro, atual.Contornos.Length - 1)];
        contorno.enabled = temContorno;
        if (temContorno) contorno.color = new Color(corContorno.r, corContorno.g, corContorno.b, corContorno.a * a);

        bool temFlash = visivel && corFlash.a > 0.01f && atual != null && atual.Silhuetas != null;
        if (temFlash && quadro >= 0) flash.sprite = atual.Silhuetas[Mathf.Min(quadro, atual.Silhuetas.Length - 1)];
        flash.enabled = temFlash;
        if (temFlash) flash.color = new Color(corFlash.r, corFlash.g, corFlash.b, corFlash.a * a);

        bool temLamina = visivel && atualLamina != null;
        lamina.enabled = temLamina;
        if (temLamina) lamina.color = new Color(corLamina.r, corLamina.g, corLamina.b, corLamina.a * a);
        bool temFlashLamina = temLamina && corFlashLamina.a > 0.01f && atualLamina.Silhuetas != null;
        if (temFlashLamina && quadro >= 0)
            flashLamina.sprite = atualLamina.Silhuetas[Mathf.Min(quadro, atualLamina.Silhuetas.Length - 1)];
        flashLamina.enabled = temFlashLamina;
        if (temFlashLamina) flashLamina.color = new Color(corFlashLamina.r, corFlashLamina.g, corFlashLamina.b, corFlashLamina.a * a);
    }
}
