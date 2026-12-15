using UnityEngine;

// Guarda: patrulha; quando vê o jogador, corre atrás e ataca.
// Antes de atacar ele brilha em AMARELO: é a hora do PARRY!
public class Guarda : InimigoBase
{
    [Header("Guarda")]
    public float velocidadePatrulha = 1.4f;
    public float velocidadePerseguir = 3.4f;
    public float distanciaVisao = 7f;
    public float distanciaAtaque = 2.1f;
    public float alcancePatrulha = 3f;
    public float pausaEntreAtaques = 0.4f;

    float xInicial;
    float esperaVirar, esperaAtaque;

    protected override string ChaveSprite { get { return "guarda"; } }

    protected override void Awake()
    {
        base.Awake();
        xInicial = transform.position.x;
    }

    protected override void Comportamento(float dt)
    {
        esperaVirar -= dt;
        esperaAtaque -= dt;

        Jogador j = Jogador.Instancia;
        if (j != null && j.Vivo && noChao)
        {
            Vector2 d = j.Centro - CentroCorpo;
            if (Mathf.Abs(d.x) < distanciaVisao && Mathf.Abs(d.y) < 2.5f)
            {
                OlharPara(d.x);
                if (Mathf.Abs(d.x) < distanciaAtaque)
                {
                    Frear(dt, 40f);
                    if (esperaAtaque <= 0f) ComecarGolpe();
                }
                else if (ChaoAFrente() && !ParedeAFrente())
                {
                    Mover(velocidadePerseguir);
                }
                else
                {
                    Frear(dt, 40f);
                }
                return;
            }
        }

        // Patrulha
        if (!noChao) return;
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
    }

    protected override void AoTerminarGolpe()
    {
        esperaAtaque = pausaEntreAtaques;
    }
}
