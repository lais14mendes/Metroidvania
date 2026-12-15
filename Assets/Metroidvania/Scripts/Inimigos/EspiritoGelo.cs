using UnityEngine;

// =====================================================================
//  ESPÍRITO DE GELO (Montanhas da Nevasca)
//  Um fantasminha de neve com um núcleo de cristal, tomado pela PRAGA.
//  Flutua; quando te vê, fica a uma distância segura, brilha AMARELO e
//  atira um ESTILHAÇO DE GELO. O estilhaço com a ponta amarela dá
//  PARRY: ele volta e acerta o espírito! Atordoado, ele cai.
// =====================================================================
public class EspiritoGelo : InimigoBase
{
    [Header("Espírito de Gelo")]
    public float distanciaPercepcao = 10f;
    [Tooltip("Distância que ele tenta manter de você")]
    public float distanciaPreferida = 5.5f;
    public float alturaPreferida = 2.2f;
    public float velocidadeVoo = 3f;
    public float aceleracaoVoo = 10f;
    public float intervaloTiros = 2.2f;
    public float velocidadeEstilhaco = 8f;
    [Tooltip("Quanto ele passeia em volta do ponto inicial quando não vê ninguém")]
    public float raioPasseio = 1.4f;

    Vector2 posInicial;
    float fase, espera = 1.2f;
    Vector2 mira = Vector2.left;

    protected override string ChaveSprite { get { return "espirito"; } }

    protected override void Awake()
    {
        base.Awake();
        voador = true;
        golpeCorpoACorpo = false;      // o "golpe" é o tiro
        posInicial = transform.position;
        fase = Random.value * 6.28f;
        if (rb != null) rb.gravityScale = 0f;
    }

    protected override void FixedUpdate()
    {
        if (rb != null) rb.gravityScale = Atordoado ? 2.5f : 0f;    // atordoado: cai
        base.FixedUpdate();
    }

    protected override void Comportamento(float dt)
    {
        espera -= dt;
        fase += dt;
        Vector2 pos = CentroCorpo;
        Vector2 alvo;
        Jogador j = Jogador.Instancia;
        bool vendo = j != null && j.Vivo && Vector2.Distance(j.Centro, pos) < distanciaPercepcao
                     && Physics2D.Linecast(pos, j.Centro, mascaraChao).collider == null;
        if (vendo)
        {
            Vector2 d = j.Centro - pos;
            OlharPara(d.x);
            if (d.magnitude > 0.01f) mira = d.normalized;
            if (espera <= 0f)
            {
                ComecarGolpe();         // brilha amarelo -> atira
                return;
            }
            float lado = pos.x < j.Centro.x ? -1f : 1f;
            alvo = j.Centro + new Vector2(lado * distanciaPreferida, alturaPreferida + Mathf.Sin(fase * 1.6f) * 0.4f);
        }
        else
        {
            alvo = posInicial + new Vector2(Mathf.Sin(fase * 0.7f) * raioPasseio, Mathf.Sin(fase * 1.5f) * 0.35f);
        }
        if (rb == null) return;
        Vector2 desejada = (alvo - pos) * 1.8f;
        if (desejada.magnitude > velocidadeVoo) desejada = desejada.normalized * velocidadeVoo;
        rb.DefinirVelocidade(Vector2.MoveTowards(rb.Velocidade(), desejada, aceleracaoVoo * dt));
    }

    // Saiu o tiro (depois do aviso amarelo): um estilhaço de gelo mirado em você
    protected override void AoAtivarGolpe()
    {
        Jogador j = Jogador.Instancia;
        Vector2 dir = mira;
        if (j != null)
        {
            Vector2 d = j.Centro - CentroCorpo;
            if (d.magnitude > 0.01f) dir = d.normalized;
        }
        Vector2 origem = CentroCorpo + dir * 0.6f;
        Projetil p = Projetil.Disparar(origem, dir * velocidadeEstilhaco, this, true, 1);
        if (p != null && arte != null) p.UsarArte(Projetil.Arte.Gelo);
        espera = intervaloTiros;
        if (rb != null) rb.DefinirVelocidade(-dir * 2f);     // coice
        GerenciadorEfeitos.Particulas(origem, new Color(0.8f, 0.95f, 1f), 5, 3f, 0.1f, 0f, 0.3f, dir, 60f);
    }

    protected override void AoTerminarGolpe()
    {
        espera = intervaloTiros;
    }

    protected override void AoSerAparado()
    {
        espera = intervaloTiros;
    }

    protected override bool AmassarArte { get { return false; } }
}
