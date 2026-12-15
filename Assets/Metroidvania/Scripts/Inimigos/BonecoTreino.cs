using UnityEngine;

// =====================================================================
//  BONECO DE TREINO
//  Fica parado e ataca de tempos em tempos (com o aviso amarelo), para
//  você treinar golpes e PARRY. O golpe dele nunca mata.
//  Se for destruído, RENASCE — até você terminar o treino.
// =====================================================================
public class BonecoTreino : InimigoBase
{
    [Header("Boneco de treino")]
    public float distanciaAtaque = 3.2f;
    public float intervaloAtaque = 1.4f;
    public float tempoParaRenascer = 1.5f;

    float esperaAtaque = 1.2f;
    float esperaRenascer;
    float balanco, faseBalanco;
    RotuloMundo rotulo;

    protected override string ChaveSprite { get { return "boneco"; } }
    protected override bool AmassarArte { get { return false; } }

    protected override void Awake()
    {
        base.Awake();
        rotulo = GetComponent<RotuloMundo>();
        if (arte != null)
        {
            // a estaca já está no desenho
            Transform estaca = transform.Find("Estaca");
            if (estaca != null)
            {
                SpriteRenderer sr = estaca.GetComponent<SpriteRenderer>();
                if (sr != null) sr.enabled = false;
            }
        }
    }

    protected override void Comportamento(float dt)
    {
        esperaAtaque -= dt;
        Jogador j = Jogador.Instancia;
        if (j == null || !j.Vivo) return;

        Vector2 d = j.Centro - CentroCorpo;
        if (Mathf.Abs(d.x) < distanciaAtaque && Mathf.Abs(d.y) < 2f)
        {
            OlharPara(d.x);
            if (esperaAtaque <= 0f) ComecarGolpe();
        }
    }

    protected override void AoTerminarGolpe()
    {
        esperaAtaque = intervaloAtaque;
    }

    protected override void AoSerAparado()
    {
        esperaAtaque = intervaloAtaque;
    }

    protected override void AoReceberDano(InfoDano info)
    {
        GerenciadorTutorial.RegistrarAcertoNoBoneco();
        balanco = 22f * Mathf.Sign(CentroCorpo.x - info.origem.x);
    }

    protected override void Update()
    {
        base.Update();
        float dt = Time.deltaTime;

        if (morto)
        {
            if (esperaRenascer > 0f)
            {
                esperaRenascer -= dt;
                if (esperaRenascer <= 0f && !GerenciadorTutorial.TreinoConcluido) Renascer();
            }
            return;
        }

        // balança quando apanha
        faseBalanco += dt * 18f;
        balanco = Mathf.MoveTowards(balanco, 0f, 45f * dt);
        if (pivo != null)
        {
            pivo.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sin(faseBalanco) * balanco);
            // volta ao tamanho normal depois de "amassar" no golpe ou de "brotar" ao renascer
            // (antes ele ficava achatado/esticado para sempre: era o bug)
            pivo.localScale = Vector3.Lerp(pivo.localScale, Vector3.one, 1f - Mathf.Exp(-14f * dt));
        }
    }

    protected override void Morrer()
    {
        Vector2 centro = CentroCorpo;
        morto = true;
        estadoGolpe = EstadoGolpe.Nenhum;
        timerAtordoado = 0f;
        GerenciadorEfeitos.Particulas(centro, corBase, 22, 8f, 0.2f, 14f, 0.6f);
        GerenciadorAudio.Tocar(Som.MorteInimigo);
        CameraSeguir.Tremer(0.18f, 0.15f);
        CriarEfeitoMorte();
        MostrarCorpo(false);

        if (!GerenciadorTutorial.TreinoConcluido)
        {
            esperaRenascer = tempoParaRenascer;
            HUD.Texto(centro + Vector2.up, "Ele vai voltar...", new Color(0.85f, 0.85f, 0.9f), 0.8f, 1.2f);
        }
    }

    void Renascer()
    {
        morto = false;
        vida = vidaMaxima;
        esperaAtaque = 1.2f;
        timerFlash = 0f;
        timerAtingido = 0f;
        timerAtordoado = 0f;
        estadoGolpe = EstadoGolpe.Nenhum;
        balanco = 0f;
        faseBalanco = 0f;
        MostrarCorpo(true);
        if (pivo != null)
        {
            pivo.localRotation = Quaternion.identity;
            pivo.localScale = new Vector3(0.3f, 1.4f, 1f);
        }
        GerenciadorEfeitos.Particulas(transform.position, new Color(1f, 0.95f, 0.7f), 18, 5f, 0.16f, -1f, 0.5f);
        GerenciadorAudio.Tocar(Som.Surgir);
    }

    // Esconde/mostra o boneco (a estaca no chão continua aparecendo).
    void MostrarCorpo(bool visivel)
    {
        if (col != null) col.enabled = visivel;
        if (rotulo != null) rotulo.enabled = visivel;
        if (arte != null)
        {
            // com pixel art: só o desenho some/volta (ligar todas as camadas mostraria
            // o contorno/brilho antigos e o retângulo colorido por cima)
            arte.Mostrar(visivel);
            EsconderVisualAntigo();
            return;
        }
        Transform raizVisual = pivo != null ? pivo : (corpo != null ? corpo.transform : null);
        if (raizVisual == null) return;
        SpriteRenderer[] partes = raizVisual.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < partes.Length; i++) partes[i].enabled = visivel;
    }
}
