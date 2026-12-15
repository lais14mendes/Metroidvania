using UnityEngine;

// Inimigo mais simples (o SLIME): anda pulando de um lado para o outro e
// machuca quem encostar. Vira quando encontra parede, beirada ou o fim da patrulha.
public class Rastejante : InimigoBase
{
    [Header("Rastejante")]
    public float velocidade = 2.2f;
    [Tooltip("Distância máxima que ele anda a partir de onde começou")]
    public float alcancePatrulha = 5f;

    float xInicial;
    float esperaVirar;

    // Desenho: um slime verde. Ele é MAIOR que o quadrado antigo:
    static readonly Vector2 TamanhoSlime = new Vector2(1.3f, 1.0f);

    protected override string ChaveSprite { get { return "slime"; } }

    protected override void Awake()
    {
        AumentarParaSlime();
        base.Awake();
        xInicial = transform.position.x;
    }

    // Fases construídas antes do slime: a caixa de colisão cresce para o tamanho dele
    // (para cima e para os lados; os pés continuam no mesmo lugar do chão).
    void AumentarParaSlime()
    {
        if (BibliotecaSprites.Carregar("slime") == null) return;   // sem a arte, fica como era
        BoxCollider2D bc = GetComponent<BoxCollider2D>();
        if (bc == null) return;
        Vector2 antes = bc.size;
        if (antes.x >= TamanhoSlime.x - 0.01f && antes.y >= TamanhoSlime.y - 0.01f) return;
        float baseY = bc.offset.y - antes.y * 0.5f;
        bc.size = new Vector2(Mathf.Max(antes.x, TamanhoSlime.x), Mathf.Max(antes.y, TamanhoSlime.y));
        bc.offset = new Vector2(bc.offset.x, baseY + bc.size.y * 0.5f);
    }

    protected override void Comportamento(float dt)
    {
        esperaVirar -= dt;
        if (!noChao) return;

        if (esperaVirar <= 0f)
        {
            bool longeDemais = (direcao > 0 && transform.position.x > xInicial + alcancePatrulha)
                            || (direcao < 0 && transform.position.x < xInicial - alcancePatrulha);
            if (longeDemais || ParedeAFrente() || !ChaoAFrente())
            {
                Virar();
                esperaVirar = 0.3f;
            }
        }
        Mover(velocidade);
    }
}
