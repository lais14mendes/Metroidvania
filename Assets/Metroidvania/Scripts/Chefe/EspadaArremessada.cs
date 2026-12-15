using UnityEngine;

// =====================================================================
//  ESPADA DO TROVÃO (arremessada pelo chefe)
//  Vem girando e brilhando em AMARELO: dá PARRY! Com o parry ela é
//  rebatida para longe. Depois ela crava no chão... e o chefe se
//  TELEPORTA até ela para soltar uma explosão VERMELHA (dash!).
// =====================================================================
public class EspadaArremessada : MonoBehaviour, IAparavel
{
    public bool Cravada { get; private set; }
    public Vector2 PontoNoChao { get; private set; }

    Vector2 vel;
    float gravidade, tempo, giro;
    bool aparada, acertou;
    int dano;
    Transform visual;
    SpriteRenderer lamina, brilho;
    AnimadorSprite arte, arteBrilho;   // pixel art (as cores continuam vindo de "lamina" e "brilho")
    float xMin = -9999f, xMax = 9999f, yChao = -9999f, yTeto = 9999f;

    public static EspadaArremessada Lancar(Vector2 origem, Vector2 alvo, float velocidade, int dano, ArenaChefe arena)
    {
        GameObject go = new GameObject("Espada do Trovao (arremessada)");
        go.transform.position = new Vector3(origem.x, origem.y, 0f);
        EspadaArremessada e = go.AddComponent<EspadaArremessada>();
        Vector2 dir = alvo - origem;
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
        e.vel = dir.normalized * velocidade;
        e.dano = dano;
        if (arena != null)
        {
            e.xMin = arena.arenaMinimo.x + 0.4f;
            e.xMax = arena.arenaMaximo.x - 0.4f;
            e.yChao = arena.arenaMinimo.y;
            e.yTeto = arena.arenaMaximo.y - 0.4f;
        }
        GameObject v = new GameObject("Visual");
        v.transform.SetParent(go.transform, false);
        e.visual = v.transform;
        e.brilho = Util2D.CriarRetangulo("Brilho", e.visual, new Vector2(2.3f, 0.55f), new Color(1f, 0.85f, 0.2f, 0.45f), 29, Vector3.zero);
        e.lamina = Util2D.CriarRetangulo("Lamina", e.visual, new Vector2(1.9f, 0.18f), new Color(1f, 0.93f, 0.55f), 31, new Vector3(0.15f, 0f, 0f));
        Util2D.CriarRetangulo("Guarda", e.visual, new Vector2(0.14f, 0.55f), new Color(0.3f, 0.27f, 0.42f), 32, new Vector3(-0.8f, 0f, 0f));
        Util2D.CriarRetangulo("Cabo", e.visual, new Vector2(0.35f, 0.11f), new Color(0.25f, 0.2f, 0.3f), 32, new Vector3(-1.02f, 0f, 0f));

        // pixel art da espada (se existir): os retângulos ficam invisíveis, mas continuam guardando as cores
        e.arteBrilho = AnimadorSprite.Criar(e.visual, "efeitos", 29, GerenciadorEfeitos.MaterialPadrao);
        e.arte = AnimadorSprite.Criar(e.visual, "efeitos", 31, GerenciadorEfeitos.MaterialPadrao);
        if (e.arte != null && e.arte.Tocar("espada"))
        {
            if (e.arteBrilho != null) e.arteBrilho.Tocar("espadaBrilho");
            SpriteRenderer[] pecas = e.visual.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < pecas.Length; i++)
            {
                bool daArte = pecas[i].transform.IsChildOf(e.arte.transform) || (e.arteBrilho != null && pecas[i].transform.IsChildOf(e.arteBrilho.transform));
                if (!daArte) pecas[i].sprite = null;
            }
            e.SincronizarArte();
        }
        else
        {
            if (e.arte != null) Destroy(e.arte.gameObject);
            if (e.arteBrilho != null) Destroy(e.arteBrilho.gameObject);
            e.arte = e.arteBrilho = null;
        }
        return e;
    }

    // a espada desenhada usa as mesmas cores que os retângulos usariam
    void SincronizarArte()
    {
        if (arte == null) return;
        if (lamina != null) arte.Cor = lamina.color;
        if (arteBrilho != null && brilho != null) arteBrilho.Cor = brilho.color;
    }

    void LateUpdate()
    {
        SincronizarArte();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return; // pausa / hitstop
        tempo += dt;

        if (Cravada)
        {
            // cravada no chão: soltando faíscas
            if (Random.value < dt * 14f)
                GerenciadorEfeitos.Particulas((Vector2)transform.position + Vector2.up * Random.Range(-0.5f, 0.8f), new Color(0.65f, 0.95f, 1f), 1, 2f, 0.08f, 0f, 0.3f);
            if (brilho != null) brilho.color = new Color(0.6f, 0.95f, 1f, 0.25f + 0.2f * Mathf.Sin(tempo * 25f));
            return;
        }

        vel.y -= gravidade * dt;
        Vector2 pos = (Vector2)transform.position + vel * dt;

        // paredes e teto da arena: bate e cai
        if (pos.x < xMin || pos.x > xMax)
        {
            pos.x = Mathf.Clamp(pos.x, xMin, xMax);
            vel = new Vector2(0f, Mathf.Min(vel.y, -4f));
            gravidade = 40f;
            GerenciadorAudio.Tocar(Som.Defesa, 0.7f, 0.05f);
            GerenciadorEfeitos.Particulas(pos, Color.white, 6, 4f, 0.1f, 6f, 0.25f);
        }
        if (pos.y > yTeto)
        {
            pos.y = yTeto;
            vel.y = -Mathf.Abs(vel.y) * 0.5f;
            gravidade = 40f;
        }
        transform.position = new Vector3(pos.x, pos.y, 0f);
        giro += (aparada ? 700f : 1100f) * dt * (vel.x >= 0f ? -1f : 1f);
        visual.localRotation = Quaternion.Euler(0f, 0f, giro);
        if (Random.value < dt * 25f && !aparada)
            GerenciadorEfeitos.Particulas(pos, new Color(1f, 0.9f, 0.4f), 1, 1f, 0.1f, 0f, 0.2f);

        // acerta o jogador (AMARELO: dá parry)
        Jogador j = Jogador.Instancia;
        if (!aparada && !acertou && j != null && j.Vivo && Toca(j, pos, 0.6f))
        {
            InfoDano info = new InfoDano();
            info.dano = dano;
            info.origem = pos - vel.normalized * 0.5f;
            info.empurrao = 8f;
            info.podeAparar = true;
            info.atacante = this;
            if (j.Aparando) j.ReceberDano(info);         // vira PARRY: o jogador chama SerAparado()
            else if (!j.Invencivel)
            {
                j.ReceberDano(info);                     // (um parry atrasado ainda rebate)
                acertou = true;
            }
        }

        // chegou no chão: crava
        if (pos.y <= yChao + 0.3f || tempo > 3f) Cravar();
    }

    static bool Toca(Jogador j, Vector2 pos, float raio)
    {
        Bounds b = j.Limites;
        float cx = Mathf.Clamp(pos.x, b.min.x, b.max.x);
        float cy = Mathf.Clamp(pos.y, b.min.y, b.max.y);
        float dx = pos.x - cx, dy = pos.y - cy;
        return dx * dx + dy * dy <= raio * raio;
    }

    // PARRY: a espada é rebatida para longe e para de machucar
    public void SerAparado(Vector2 posicaoDeQuemAparou)
    {
        if (aparada || Cravada) return;
        aparada = true;
        acertou = true;
        float lado = Mathf.Sign(transform.position.x - posicaoDeQuemAparou.x);
        if (Mathf.Abs(transform.position.x - posicaoDeQuemAparou.x) < 0.05f) lado = -Mathf.Sign(vel.x);
        vel = new Vector2(lado * 7f, 11f);
        gravidade = 32f;
        if (brilho != null) brilho.color = new Color(1f, 1f, 1f, 0.3f);
        if (lamina != null) lamina.color = new Color(0.9f, 0.95f, 1f);
    }

    void Cravar()
    {
        Cravada = true;
        Vector2 p = transform.position;
        float chao = yChao > -9000f ? yChao : p.y - 0.3f;
        PontoNoChao = new Vector2(Mathf.Clamp(p.x, xMin + 0.3f, xMax - 0.3f), chao);
        transform.position = new Vector3(PontoNoChao.x, chao + 0.75f, 0f);
        visual.localRotation = Quaternion.Euler(0f, 0f, -90f); // ponta para baixo, enterrada no chão
        if (lamina != null) lamina.color = new Color(0.88f, 0.97f, 1f);
        GerenciadorAudio.Tocar(Som.Pouso, 0.9f, 0f);
        GerenciadorAudio.Tocar(Som.Defesa, 0.6f, 0.05f);
        GerenciadorEfeitos.Particulas(PontoNoChao + Vector2.up * 0.1f, new Color(0.85f, 0.85f, 0.9f), 12, 5f, 0.12f, 8f, 0.4f);
        CameraSeguir.Tremer(0.15f, 0.12f);
    }

    // O chefe pegou a espada de volta
    public void Recolher()
    {
        GerenciadorEfeitos.Particulas(transform.position, new Color(0.65f, 0.95f, 1f), 10, 5f, 0.12f, 0f, 0.35f);
        Destroy(gameObject);
    }
}
