using UnityEngine;

// =====================================================================
//  LOBO DA NEVASCA (Montanhas da Nevasca)
//  Um lobo branco tomado pela PRAGA (manchas roxas e olhos acesos).
//  Patrulha devagar; quando te vê, uiva e vem CORRENDO. Perto, ele se
//  agacha brilhando AMARELO e dá um BOTE (salto): é a hora do PARRY!
//  Atordoado, leva o dobro de dano. Dica: o corte mágico atravessa.
// =====================================================================
public class LoboNevasca : InimigoBase
{
    [Header("Lobo")]
    public float velocidadePatrulha = 1.6f;
    public float velocidadeCorrer = 6f;
    public float distanciaVisao = 8.5f;
    [Tooltip("Distância em que ele se prepara para o bote")]
    public float distanciaBote = 3.6f;
    public float alcancePatrulha = 3f;
    [Tooltip("Força do bote: X = para a frente | Y = para cima")]
    public Vector2 forcaBote = new Vector2(9.5f, 6.5f);
    public float pausaEntreBotes = 0.7f;

    float xInicial, esperaVirar, esperaBote, esperaUivo;
    bool viu;

    protected override string ChaveSprite { get { return "lobo"; } }

    protected override void Awake()
    {
        base.Awake();
        xInicial = transform.position.x;
        esperaUivo = Random.Range(0f, 2f);
    }

    protected override void Comportamento(float dt)
    {
        esperaVirar -= dt;
        esperaBote -= dt;
        esperaUivo -= dt;

        Jogador j = Jogador.Instancia;
        if (j != null && j.Vivo && noChao)
        {
            Vector2 d = j.Centro - CentroCorpo;
            if (Mathf.Abs(d.x) < distanciaVisao && Mathf.Abs(d.y) < 3f)
            {
                OlharPara(d.x);
                if (!viu)
                {
                    viu = true;
                    if (esperaUivo <= 0f)
                    {
                        GerenciadorAudio.Tocar(Som.Uivo, 0.7f, 0.08f);
                        esperaUivo = 6f;
                    }
                }
                if (Mathf.Abs(d.x) < distanciaBote && esperaBote <= 0f)
                {
                    Frear(dt, 40f);
                    ComecarGolpe();           // agacha brilhando amarelo -> bote
                }
                else if (Mathf.Abs(d.x) > 1.2f && ChaoAFrente() && !ParedeAFrente())
                {
                    Mover(velocidadeCorrer);
                }
                else
                {
                    Frear(dt, 40f);
                }
                return;
            }
        }
        viu = false;

        // patrulha
        if (!noChao) return;
        if (esperaVirar <= 0f)
        {
            bool longeDemais = (direcao > 0 && transform.position.x > xInicial + alcancePatrulha)
                            || (direcao < 0 && transform.position.x < xInicial - alcancePatrulha);
            if (longeDemais || ParedeAFrente() || !ChaoAFrente())
            {
                Virar();
                esperaVirar = 0.5f;
            }
        }
        Mover(velocidadePatrulha);
    }

    // O BOTE: um salto na direção da heroína
    protected override void AoAtivarGolpe()
    {
        if (rb == null || rb.bodyType != RigidbodyType2D.Dynamic) return;
        Jogador j = Jogador.Instancia;
        if (j != null) OlharPara(j.Centro.x - CentroCorpo.x);
        rb.DefinirVelocidade(new Vector2(direcao * forcaBote.x, forcaBote.y));
        GerenciadorEfeitos.Particulas(new Vector2(CentroCorpo.x, col != null ? col.bounds.min.y : transform.position.y),
                                      new Color(0.92f, 0.96f, 1f, 0.9f), 6, 3f, 0.12f, 6f, 0.35f, Vector2.up, 120f);
    }

    protected override void AoTerminarGolpe()
    {
        esperaBote = pausaEntreBotes;
    }

    protected override void AoSerAparado()
    {
        esperaBote = pausaEntreBotes + 0.4f;
    }

    protected override string AnimacaoAtual()
    {
        string nome = base.AnimacaoAtual();
        if (nome == "andar" && rb != null && Mathf.Abs(rb.Velocidade().x) > velocidadePatrulha + 1.2f && arte.Tem("correr")) return "correr";
        if (nome == "atacar" && !noChao) return "atacar";
        if (nome == "recuperar" && !noChao) return "atacar";       // ainda no ar: continua a pose do salto
        return nome;
    }
}
