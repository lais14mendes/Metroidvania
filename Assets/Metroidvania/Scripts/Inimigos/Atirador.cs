using UnityEngine;

// =====================================================================
//  ATIRADOR
//  Brilha em AMARELO e atira. O tiro amarelo dá PARRY (volta nele!).
//  - mirarNoJogador = true: mira em você (atirador comum)
//  - mirarNoJogador = false: atira sempre na mesma direção (torre/sentinela na parede)
// =====================================================================
public class Atirador : InimigoBase
{
    [Header("Atirador")]
    public float alcance = 11f;
    public float intervaloTiros = 1.8f;
    public float velocidadeProjetil = 7f;
    [Tooltip("true = mira no jogador | false = atira sempre na direção fixa")]
    public bool mirarNoJogador = true;
    public Vector2 direcaoFixa = new Vector2(-1f, 0f);
    [Tooltip("true = só atira se enxergar o jogador (sem parede no meio)")]
    public bool precisaVer = true;
    [Tooltip("Espera antes do primeiro tiro (para as torres não atirarem todas juntas)")]
    public float atrasoInicial = 1f;

    [Header("Patrulha (opcional)")]
    public bool patrulhar = false;
    public float velocidadePatrulha = 1.2f;
    public float alcancePatrulha = 2f;

    float espera, xInicial, esperaVirar;
    Transform cano;
    Vector2 direcaoMira = Vector2.left;

    // arqueiro (mira em você) ou máquina presa na parede (atira sempre para o mesmo lado)
    protected override string ChaveSprite { get { return mirarNoJogador ? "arqueiro" : "sentinela"; } }
    protected override Transform PaiDaArte { get { return mirarNoJogador ? base.PaiDaArte : transform; } }
    protected override bool AmassarArte { get { return mirarNoJogador; } }

    protected override void Awake()
    {
        base.Awake();
        golpeCorpoACorpo = false; // o "golpe" dele é o tiro
        xInicial = transform.position.x;
        espera = atrasoInicial;
        if (!mirarNoJogador && Mathf.Abs(direcaoFixa.x) > 0.01f) direcao = direcaoFixa.x > 0f ? 1 : -1;
        direcaoMira = mirarNoJogador ? new Vector2(direcao, 0f) : direcaoFixa.normalized;
        if (arte != null && !mirarNoJogador)
        {
            // a máquina é desenhada com o cano para a direita: gira para a direção do tiro
            Vector2 d = direcaoFixa.sqrMagnitude > 0.0001f ? direcaoFixa.normalized : Vector2.left;
            if (Mathf.Abs(d.x) >= Mathf.Abs(d.y)) arte.transform.localRotation = Quaternion.identity;
            else arte.transform.localRotation = Quaternion.Euler(0f, 0f, d.y < 0f ? -90f : 90f);
        }
        if (corpo != null && arte == null)
        {
            GameObject pivoCano = new GameObject("PivoCano");
            pivoCano.transform.SetParent(transform, false);
            pivoCano.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            Util2D.CriarRetangulo("Cano", pivoCano.transform, new Vector2(0.55f, 0.22f), new Color(0.25f, 0.22f, 0.28f),
                                  corpo.sortingOrder + 1, new Vector3(0.45f, 0f, 0f));
            cano = pivoCano.transform;
        }
    }

    protected override void Comportamento(float dt)
    {
        espera -= dt;
        esperaVirar -= dt;
        Jogador j = Jogador.Instancia;
        Vector2 centro = CentroCorpo;
        bool vendo = j != null && j.Vivo && Vector2.Distance(j.Centro, centro) < alcance && (!precisaVer || EnxergaJogador(j));

        if (vendo)
        {
            if (mirarNoJogador)
            {
                Vector2 d = j.Centro - centro;
                OlharPara(d.x);
                if (d.magnitude > 0.01f) direcaoMira = d.normalized;
            }
            Frear(dt, 30f);
            if (espera <= 0f) ComecarGolpe(); // aviso amarelo -> tiro
            return;
        }

        if (patrulhar && noChao && rb != null)
        {
            if (esperaVirar <= 0f)
            {
                bool longeDemais = (direcao > 0 && transform.position.x > xInicial + alcancePatrulha)
                                || (direcao < 0 && transform.position.x < xInicial - alcancePatrulha);
                if (longeDemais || ParedeAFrente() || !ChaoAFrente())
                {
                    Virar();
                    esperaVirar = 0.4f;
                }
            }
            Mover(velocidadePatrulha);
            if (mirarNoJogador) direcaoMira = new Vector2(direcao, 0f);
        }
        else
        {
            Frear(dt, 30f);
        }
    }

    bool EnxergaJogador(Jogador j)
    {
        return Physics2D.Linecast(CentroCorpo, j.Centro, mascaraChao).collider == null;
    }

    // Saiu o tiro (depois do aviso amarelo)
    protected override void AoAtivarGolpe()
    {
        Vector2 dir = mirarNoJogador ? direcaoMira : direcaoFixa.normalized;
        Jogador j = Jogador.Instancia;
        if (mirarNoJogador && j != null)
        {
            Vector2 d = j.Centro - CentroCorpo;
            if (d.magnitude > 0.01f) dir = d.normalized;
        }
        Vector2 origem = CentroCorpo + new Vector2(0f, 0.15f) + dir * 0.75f;
        Projetil p = Projetil.Disparar(origem, dir * velocidadeProjetil, this, true, 1);
        if (p != null && arte != null) p.UsarArte(mirarNoJogador ? Projetil.Arte.Flecha : Projetil.Arte.Orbe);
        espera = intervaloTiros;
        if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic) rb.DefinirVelocidadeX(-dir.x * 2f); // coice
        if (pivo != null) pivo.localScale = new Vector3(1.15f, 0.9f, 1f);
    }

    protected override void AoTerminarGolpe()
    {
        espera = intervaloTiros;
    }

    // arqueiro: a animação de mirar/atirar muda se você estiver mais alto ou mais baixo
    protected override string AnimacaoAtual()
    {
        string nome = base.AnimacaoAtual();
        if (mirarNoJogador && (nome == "preparar" || nome == "atacar" || nome == "recuperar"))
        {
            if (nome == "recuperar") nome = "atacar";
            if (direcaoMira.y > 0.4f && arte.Tem(nome + "Cima")) return nome + "Cima";
            if (direcaoMira.y < -0.4f && arte.Tem(nome + "Baixo")) return nome + "Baixo";
        }
        return nome;
    }

    protected override void Update()
    {
        base.Update();
        if (morto || cano == null) return;
        float ang = Mathf.Atan2(direcaoMira.y, direcaoMira.x) * Mathf.Rad2Deg;
        cano.localRotation = Quaternion.Euler(0f, 0f, ang);
    }
}
