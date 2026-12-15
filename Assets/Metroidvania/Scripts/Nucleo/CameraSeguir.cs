using UnityEngine;

// Câmera que segue o jogador com suavidade, olha um pouco para a frente
// e treme nos golpes fortes (screen shake).
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Camera))]
public class CameraSeguir : MonoBehaviour
{
    public static CameraSeguir Instancia { get; private set; }

    public Transform alvo;
    public Vector2 deslocamento = new Vector2(0f, 1.6f);
    public float suavizacaoX = 0.12f;
    public float suavizacaoY = 0.22f;
    [Tooltip("Quanto a câmera olha para a frente do jogador")]
    public float olharAFrente = 1.8f;
    public float velocidadeOlhar = 4f;

    [Header("Limites da fase (a câmera não mostra fora disso)")]
    public bool usarLimites = true;
    public Vector2 limiteMinimo = new Vector2(-1f, -4f);
    public Vector2 limiteMaximo = new Vector2(126f, 16f);

    Camera cam;
    Jogador jogadorAlvo;
    Vector3 posicaoBase;
    float velX, velY, frente;
    float tremorForca, tremorDuracao, tremorRestante;

    // enquadramento especial (arena do chefe): mostra a arena inteira
    float tamanhoNormal, tamanhoAlvo, velTamanho;
    Vector2 limiteMinimoNormal, limiteMaximoNormal;

    void Awake()
    {
        Instancia = this;
        cam = GetComponent<Camera>();
        tamanhoNormal = cam.orthographicSize;
        tamanhoAlvo = tamanhoNormal;
        limiteMinimoNormal = limiteMinimo;
        limiteMaximoNormal = limiteMaximo;
    }

    // Mostra uma área inteira na tela (afasta a câmera até caber). Usado na arena do chefe.
    public void Enquadrar(Vector2 minimo, Vector2 maximo)
    {
        limiteMinimo = minimo;
        limiteMaximo = maximo;
        float aspecto = Mathf.Max(0.5f, cam.aspect);
        tamanhoAlvo = Mathf.Max((maximo.y - minimo.y) * 0.5f, (maximo.x - minimo.x) * 0.5f / aspecto);
    }

    // Segue o jogador só dentro de uma área, com o zoom pedido (tamanho = metade da altura que aparece).
    // Usado na arena do Espectro: a câmera de sempre, mas sem sair da arena.
    public void LimitarArea(Vector2 minimo, Vector2 maximo, float tamanho)
    {
        limiteMinimo = minimo;
        limiteMaximo = maximo;
        tamanhoAlvo = tamanho > 0f ? tamanho : tamanhoNormal;
    }

    public float TamanhoNormal { get { return tamanhoNormal; } }

    // ---------- CÂMERA DE CENA (cutscene): ela mesma vai, devagar e suave, até um ponto ----------
    bool cenaLivre;
    Vector2 cenaDe, cenaAte;
    float cenaTamDe, cenaTamAte, cenaT, cenaDuracao;

    // Vai sozinha até 'centro' (o meio da tela) com o zoom 'tamanho' (metade da altura que aparece),
    // levando 'duracao' segundos (começa e termina devagar). Fica lá até outro IrPara ou SoltarCena().
    public void IrPara(Vector2 centro, float tamanho, float duracao)
    {
        cenaDe = new Vector2(posicaoBase.x, posicaoBase.y);
        cenaTamDe = cam != null ? cam.orthographicSize : tamanhoNormal;
        cenaAte = centro;
        cenaTamAte = tamanho > 0f ? tamanho : tamanhoNormal;
        cenaT = 0f;
        cenaDuracao = Mathf.Max(0.01f, duracao);
        cenaLivre = true;
    }

    public bool EmCenaLivre { get { return cenaLivre; } }
    public bool ChegouNaCena { get { return !cenaLivre || cenaT >= cenaDuracao; } }
    public Vector2 CentroAtual { get { return new Vector2(posicaoBase.x, posicaoBase.y); } }
    public float TamanhoAtual { get { return cam != null ? cam.orthographicSize : tamanhoNormal; } }

    // Volta a seguir a heroína (com os limites e o zoom que estiverem valendo). Para não dar pulo,
    // antes leve a câmera (IrPara) até PosicaoSeguindo(...) com esses limites e esse zoom.
    public void SoltarCena()
    {
        if (!cenaLivre) return;
        cenaLivre = false;
        velX = velY = 0f;
        velTamanho = 0f;
    }

    // Onde a câmera de sempre ficaria (seguindo a heroína) com estes limites e este zoom
    public Vector2 PosicaoSeguindo(Vector2 minimo, Vector2 maximo, float tamanho)
    {
        if (alvo == null || cam == null) return CentroAtual;
        Vector3 p = new Vector3(alvo.position.x + deslocamento.x + DirecaoDoAlvo() * olharAFrente, alvo.position.y + deslocamento.y, -10f);
        float meiaAltura = tamanho > 0f ? tamanho : tamanhoNormal, meiaLargura = meiaAltura * cam.aspect;
        float minX = minimo.x + meiaLargura, maxX = maximo.x - meiaLargura;
        float minY = minimo.y + meiaAltura, maxY = maximo.y - meiaAltura;
        p.x = minX > maxX ? (minimo.x + maximo.x) * 0.5f : Mathf.Clamp(p.x, minX, maxX);
        p.y = minY > maxY ? (minimo.y + maximo.y) * 0.5f : Mathf.Clamp(p.y, minY, maxY);
        return new Vector2(p.x, p.y);
    }

    // Troca os limites "normais" da câmera (ex.: o pátio de treino fica numa outra parte do mapa)
    public void DefinirLimites(Vector2 minimo, Vector2 maximo)
    {
        limiteMinimoNormal = minimo;
        limiteMaximoNormal = maximo;
        limiteMinimo = minimo;
        limiteMaximo = maximo;
    }

    // Volta ao normal (seguindo o jogador, com os limites da fase)
    public void Restaurar(bool instantaneo)
    {
        cenaLivre = false;
        limiteMinimo = limiteMinimoNormal;
        limiteMaximo = limiteMaximoNormal;
        tamanhoAlvo = tamanhoNormal;
        if (instantaneo)
        {
            cam.orthographicSize = tamanhoNormal;
            velTamanho = 0f;
        }
    }

    void Start()
    {
        Encaixar();
    }

    // Coloca a câmera direto no jogador (sem suavizar). Usado ao renascer.
    public void Encaixar()
    {
        cenaLivre = false;
        if (alvo == null) return;
        jogadorAlvo = alvo.GetComponent<Jogador>();
        frente = DirecaoDoAlvo() * olharAFrente;
        posicaoBase = Limitar(PosicaoDesejada());
        velX = 0f;
        velY = 0f;
        transform.position = posicaoBase;
    }

    float DirecaoDoAlvo()
    {
        return jogadorAlvo != null ? jogadorAlvo.Direcao : 1f;
    }

    Vector3 PosicaoDesejada()
    {
        return new Vector3(alvo.position.x + deslocamento.x + frente, alvo.position.y + deslocamento.y, -10f);
    }

    void LateUpdate()
    {
        if (alvo == null) return;
        if (jogadorAlvo == null) jogadorAlvo = alvo.GetComponent<Jogador>();
        if (cenaLivre)
        {
            // a câmera de cena: vai sozinha até o ponto pedido (sem seguir ninguém, sem limites)
            cenaT += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cenaT / cenaDuracao));
            Vector2 c = Vector2.Lerp(cenaDe, cenaAte, k);
            posicaoBase = new Vector3(c.x, c.y, -10f);
            cam.orthographicSize = Mathf.Lerp(cenaTamDe, cenaTamAte, k);
            tamanhoAlvo = cam.orthographicSize;
            transform.position = posicaoBase + Tremor();
            return;
        }
        if (Mathf.Abs(cam.orthographicSize - tamanhoAlvo) > 0.001f)
            cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, tamanhoAlvo, ref velTamanho, 0.45f, Mathf.Infinity, Time.unscaledDeltaTime);

        frente = Mathf.MoveTowards(frente, DirecaoDoAlvo() * olharAFrente, velocidadeOlhar * Time.deltaTime);
        Vector3 desejada = PosicaoDesejada();
        posicaoBase.x = Mathf.SmoothDamp(posicaoBase.x, desejada.x, ref velX, suavizacaoX);
        posicaoBase.y = Mathf.SmoothDamp(posicaoBase.y, desejada.y, ref velY, suavizacaoY);
        posicaoBase.z = -10f;
        posicaoBase = Limitar(posicaoBase);

        transform.position = posicaoBase + Tremor();
    }

    Vector3 Tremor()
    {
        if (tremorRestante <= 0f) return Vector3.zero;
        // usa o tempo real para tremer até durante o hitstop
        tremorRestante -= Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(tremorRestante / tremorDuracao);
        Vector2 r = Random.insideUnitCircle * tremorForca * k;
        return new Vector3(r.x, r.y, 0f);
    }

    Vector3 Limitar(Vector3 p)
    {
        if (!usarLimites || cam == null) return p;
        float meiaAltura = cam.orthographicSize;
        float meiaLargura = meiaAltura * cam.aspect;

        float minX = limiteMinimo.x + meiaLargura, maxX = limiteMaximo.x - meiaLargura;
        float minY = limiteMinimo.y + meiaAltura, maxY = limiteMaximo.y - meiaAltura;
        p.x = minX > maxX ? (limiteMinimo.x + limiteMaximo.x) * 0.5f : Mathf.Clamp(p.x, minX, maxX);
        p.y = minY > maxY ? (limiteMinimo.y + limiteMaximo.y) * 0.5f : Mathf.Clamp(p.y, minY, maxY);
        return p;
    }

    // Faz a tela tremer. Ex.: Tremer(0.2f, 0.15f)
    public static void Tremer(float forca, float duracao)
    {
        CameraSeguir i = Instancia;
        if (i == null) return;
        float atual = i.tremorRestante > 0f ? i.tremorForca * (i.tremorRestante / i.tremorDuracao) : 0f;
        if (forca < atual) return; // já está tremendo mais forte
        i.tremorForca = forca;
        i.tremorDuracao = Mathf.Max(0.01f, duracao);
        i.tremorRestante = i.tremorDuracao;
    }
}
