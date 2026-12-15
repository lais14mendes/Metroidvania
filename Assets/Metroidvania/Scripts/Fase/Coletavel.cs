using UnityEngine;

// Itens para pegar: GEMA (pontos), RELÍQUIA (item raro, 3 por fase), CORAÇÃO (cura)
// e HABILIDADE (ex.: Luvas de Escalada, que liberam a escalada).
public class Coletavel : MonoBehaviour
{
    public enum Tipo { Gema, Reliquia, Coracao, Habilidade }

    public Tipo tipo = Tipo.Gema;
    [Tooltip("Só usado quando o tipo é Habilidade")]
    public Habilidade habilidade = Habilidade.Escalada;
    public int pontos = 10;
    public float raioColeta = 0.75f;
    [Tooltip("Parte visual (o construtor da fase já preenche)")]
    public Transform visual;

    bool solto;          // gema que saiu de um inimigo e voa até o jogador
    Vector2 vel;
    float tempo, fase;
    Vector3 posInicial;

    void Start()
    {
        posInicial = transform.position;
        fase = Random.value * 6.28f;
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        DecoradorDeFase.DecorarColetavel(this);   // pixel art do item (gema, relíquia, coração, luvas, botas)
    }

    // Usado pelos inimigos: solta uma gema que pula e depois voa até o jogador.
    public static void SoltarGema(Vector2 posicao, Vector2 velocidade)
    {
        GameObject go = new GameObject("Gema (solta)");
        go.transform.position = new Vector3(posicao.x, posicao.y, 0f);
        Coletavel c = go.AddComponent<Coletavel>();
        c.tipo = Tipo.Gema;
        c.pontos = 10;
        c.solto = true;
        c.vel = velocidade;
        c.visual = Util2D.CriarRetangulo("Visual", go.transform, new Vector2(0.32f, 0.32f), new Color(0.45f, 0.95f, 1f), 15, Vector3.zero).transform;
        c.visual.localRotation = Quaternion.Euler(0f, 0f, 45f);
    }

    // Cria um item durante o jogo (ex.: os corações e a relíquia que o chefe solta)
    public static Coletavel Criar(Tipo tipo, Vector2 posicao)
    {
        GameObject go = new GameObject(tipo.ToString() + " (surgiu)");
        go.transform.position = new Vector3(posicao.x, posicao.y, 0f);
        Coletavel c = go.AddComponent<Coletavel>();
        c.tipo = tipo;
        if (tipo == Tipo.Reliquia)
        {
            c.visual = Util2D.CriarRetangulo("Visual", go.transform, new Vector2(0.62f, 0.62f), new Color(1f, 0.82f, 0.25f), 15, Vector3.zero).transform;
            SpriteRenderer brilho = Util2D.CriarRetangulo("Brilho", c.visual, new Vector2(0.28f, 0.28f), Color.white, 16, Vector3.zero);
            brilho.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            c.pontos = 100;
            c.raioColeta = 0.95f;
        }
        else if (tipo == Tipo.Coracao)
        {
            c.visual = Util2D.CriarRetangulo("Visual", go.transform, new Vector2(0.5f, 0.5f), new Color(1f, 0.3f, 0.4f), 15, Vector3.zero).transform;
            Util2D.CriarRetangulo("Miolo", c.visual, new Vector2(0.22f, 0.22f), new Color(1f, 0.75f, 0.8f), 16, Vector3.zero);
            c.pontos = 20;
            c.raioColeta = 0.75f;
        }
        else
        {
            c.tipo = Tipo.Gema;
            c.visual = Util2D.CriarRetangulo("Visual", go.transform, new Vector2(0.4f, 0.4f), new Color(0.45f, 0.95f, 1f), 15, Vector3.zero).transform;
            c.visual.localRotation = Quaternion.Euler(0f, 0f, 45f);
            c.pontos = 10;
        }
        GerenciadorEfeitos.Particulas(posicao, Color.white, 12, 4f, 0.13f, 0f, 0.45f);
        return c;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        tempo += dt;
        Jogador j = Jogador.Instancia;

        if (solto)
        {
            if (tempo < 0.35f || j == null || !j.Vivo)
            {
                vel.y -= 22f * dt;
                vel *= 1f - Mathf.Clamp01(1.5f * dt);
            }
            else
            {
                Vector2 paraJogador = j.Centro - (Vector2)transform.position;
                vel = Vector2.MoveTowards(vel, paraJogador.normalized * 16f, 70f * dt);
            }
            transform.position += new Vector3(vel.x * dt, vel.y * dt, 0f);
            if (tempo > 10f) Destroy(gameObject);
        }
        else
        {
            transform.position = posInicial + Vector3.up * (Mathf.Sin(tempo * 3f + fase) * 0.12f);
        }

        if (visual != null)
        {
            if (tipo == Tipo.Gema)
            {
                visual.localRotation = Quaternion.Euler(0f, 0f, 45f + Mathf.Sin(tempo * 4f + fase) * 12f);
            }
            else
            {
                float s = 1f + Mathf.Sin(tempo * 5f + fase) * 0.08f;
                visual.localScale = new Vector3(s, s, 1f);
            }
        }

        bool podePegar = !solto || tempo > 0.35f;
        if (podePegar && j != null && j.Vivo && Vector2.Distance(j.Centro, transform.position) < raioColeta) Coletar(j);
    }

    void Coletar(Jogador j)
    {
        Vector2 p = transform.position;
        switch (tipo)
        {
            case Tipo.Gema:
                DadosJogo.Gemas++;
                DadosJogo.AdicionarPontos(pontos);
                GerenciadorAudio.Tocar(Som.Coleta, 0.9f, 0.08f);
                GerenciadorEfeitos.Particulas(p, new Color(0.5f, 0.95f, 1f), 8, 4f, 0.12f, 2f, 0.35f);
                HUD.Texto(p, "+" + pontos, new Color(0.6f, 0.97f, 1f), 0.8f);
                break;

            case Tipo.Reliquia:
                DadosJogo.ReliquiasFase++;
                DadosJogo.ReliquiasTotal++;
                DadosJogo.AdicionarPontos(pontos);
                GerenciadorAudio.Tocar(Som.Reliquia, 1f, 0f);
                GerenciadorEfeitos.Particulas(p, new Color(1f, 0.85f, 0.3f), 26, 7f, 0.2f, 3f, 0.8f);
                GerenciadorEfeitos.Hitstop(0.08f);
                CameraSeguir.Tremer(0.15f, 0.2f);
                HUD.MostrarMensagem("RELÍQUIA ENCONTRADA!",
                    DadosJogo.ReliquiasFase + " de " + DadosJogo.ReliquiasNaFase + "   (+" + pontos + " pontos)",
                    2.5f, new Color(1f, 0.85f, 0.3f));
                break;

            case Tipo.Coracao:
                if (j.Vida < j.vidaMaxima) j.Curar(1);
                else
                {
                    DadosJogo.AdicionarPontos(pontos);
                    HUD.Texto(p, "+" + pontos, Color.white, 0.9f);
                }
                GerenciadorEfeitos.Particulas(p, new Color(1f, 0.35f, 0.45f), 14, 5f, 0.16f, 2f, 0.5f);
                break;

            case Tipo.Habilidade:
                bool nova = !DadosJogo.TemHabilidade(habilidade);
                DadosJogo.LiberarHabilidade(habilidade);
                DadosJogo.AdicionarPontos(pontos);
                GerenciadorAudio.Tocar(Som.Reliquia, 1f, 0f);
                GerenciadorAudio.Tocar(Som.Sucesso, 0.8f, 0f);
                GerenciadorEfeitos.Particulas(p, new Color(0.6f, 1f, 0.9f), 34, 8f, 0.2f, 2f, 0.9f);
                GerenciadorEfeitos.Hitstop(0.18f);
                CameraSeguir.Tremer(0.2f, 0.25f);
                if (nova) HUD.MostrarMensagem(TituloDaHabilidade(habilidade), DicaDaHabilidade(habilidade), 6f, new Color(0.6f, 1f, 0.9f));
                break;
        }
        Destroy(gameObject);
    }

    static string TituloDaHabilidade(Habilidade h)
    {
        return h == Habilidade.Escalada ? "NOVA HABILIDADE: ESCALADA" : "NOVA HABILIDADE: DASH";
    }

    static string DicaDaHabilidade(Habilidade h)
    {
        if (h == Habilidade.Escalada) return "Pule na parede e segure a direção dela   |   W sobe   |   ESPAÇO pula da parede";
        return "L = DASH   |   fica INVENCÍVEL por 1 segundo   |   no ar: 1 dash até tocar o chão ou uma parede";
    }
}
