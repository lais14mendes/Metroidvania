using UnityEngine;

// =====================================================================
//  MORCEGO (inimigo voador)
//  Passeia no ar; quando vê o jogador, voa para perto dele, brilha em
//  AMARELO e dá um MERGULHO em linha reta (dá para dar PARRY!).
//  Atordoado, ele cai. Dica: dá para quicar nele com o ataque para baixo.
// =====================================================================
public class Morcego : InimigoBase
{
    [Header("Morcego")]
    public float distanciaPercepcao = 8f;
    public float velocidadeVoo = 3.5f;
    public float aceleracaoVoo = 12f;
    [Tooltip("Distância em que ele começa o mergulho")]
    public float distanciaMergulho = 4.5f;
    public float velocidadeMergulho = 12f;
    public float pausaEntreMergulhos = 1.2f;
    [Tooltip("Quanto ele passeia em volta do ponto inicial quando não vê ninguém")]
    public float raioPasseio = 1.5f;

    Vector2 posInicial;
    float fase, esperaMergulho = 0.8f;
    Transform asaEsquerda, asaDireita;

    protected override string ChaveSprite { get { return "morcego"; } }

    protected override void Awake()
    {
        base.Awake();
        voador = true;
        posInicial = transform.position;
        fase = Random.value * 6.28f;
        if (rb != null) rb.gravityScale = 0f;
        if (corpo != null && arte == null)   // com a pixel art, as asas já estão no desenho
        {
            asaEsquerda = CriarAsa(-1f);
            asaDireita = CriarAsa(1f);
        }
    }

    // A asa gira presa no "ombro" (pivô na borda do corpo), parecendo bater.
    Transform CriarAsa(float lado)
    {
        GameObject pivoAsa = new GameObject("PivoAsa");
        pivoAsa.transform.SetParent(corpo.transform, false);
        pivoAsa.transform.localPosition = new Vector3(lado * corpo.size.x * 0.45f, 0.1f, 0f);
        Color corAsa = corBase * 0.75f;
        corAsa.a = 1f;
        Util2D.CriarRetangulo("Asa", pivoAsa.transform, new Vector2(0.55f, 0.2f), corAsa, corpo.sortingOrder - 1, new Vector3(lado * 0.27f, 0f, 0f));
        return pivoAsa.transform;
    }

    protected override void FixedUpdate()
    {
        if (rb != null) rb.gravityScale = Atordoado ? 2.5f : 0f; // atordoado: cai
        base.FixedUpdate();
    }

    protected override void Comportamento(float dt)
    {
        esperaMergulho -= dt;
        fase += dt;
        Vector2 pos = CentroCorpo;
        Vector2 alvo;
        Jogador j = Jogador.Instancia;
        float distancia = j != null ? Vector2.Distance(j.Centro, pos) : 999f;

        if (j != null && j.Vivo && distancia < distanciaPercepcao)
        {
            OlharPara(j.Centro.x - pos.x);
            if (distancia < distanciaMergulho && esperaMergulho <= 0f)
            {
                ComecarGolpe(); // aviso amarelo -> mergulho
                return;
            }
            // espera um pouco acima e ao lado do jogador
            float lado = pos.x < j.Centro.x ? -1f : 1f;
            alvo = j.Centro + new Vector2(lado * 2.5f, 2.2f);
        }
        else
        {
            alvo = posInicial + new Vector2(Mathf.Sin(fase * 0.8f) * raioPasseio, Mathf.Sin(fase * 1.7f) * 0.4f);
        }

        if (rb == null) return;
        Vector2 desejada = (alvo - pos) * 2f;
        if (desejada.magnitude > velocidadeVoo) desejada = desejada.normalized * velocidadeVoo;
        rb.DefinirVelocidade(Vector2.MoveTowards(rb.Velocidade(), desejada, aceleracaoVoo * dt));
    }

    // MERGULHO: vai em linha reta até onde o jogador está agora
    protected override void AoAtivarGolpe()
    {
        if (rb == null) return;
        Jogador j = Jogador.Instancia;
        Vector2 alvo = j != null ? j.Centro : CentroCorpo + new Vector2(direcao, -1f);
        Vector2 dir = alvo - CentroCorpo;
        if (dir.magnitude < 0.01f) dir = new Vector2(direcao, -1f);
        rb.DefinirVelocidade(dir.normalized * velocidadeMergulho);
    }

    protected override void AoTerminarGolpe()
    {
        esperaMergulho = pausaEntreMergulhos;
    }

    protected override void AoSerAparado()
    {
        esperaMergulho = pausaEntreMergulhos;
    }

    protected override void Update()
    {
        base.Update();
        if (morto) return;
        // bater de asas (mais rápido no mergulho, parado quando atordoado)
        float velocidadeAsa = estadoGolpe == EstadoGolpe.Ativo ? 40f : (Atordoado ? 0f : 18f);
        float angulo = Mathf.Sin(Time.time * velocidadeAsa + fase) * 30f;
        if (asaEsquerda != null) asaEsquerda.localRotation = Quaternion.Euler(0f, 0f, angulo);
        if (asaDireita != null) asaDireita.localRotation = Quaternion.Euler(0f, 0f, -angulo);
        if (arte != null) arte.velocidade = estadoGolpe == EstadoGolpe.Ativo ? 1.6f : (Atordoado ? 0.5f : 1f);
    }
}
