using UnityEngine;

// =====================================================================
//  ONDA DE GELO (a segunda lâmina da verdadeira forma, fase 3)
//  A meia-lua de gelo desce até o chão e corre pela arena.
//  VERMELHA: não dá parry — PULE por cima ou passe com o DASH.
// =====================================================================
public class OndaDeGelo : MonoBehaviour
{
    static readonly Color Vermelho = new Color(1f, 0.18f, 0.15f);
    static readonly Color CorGelo = new Color(0.62f, 0.86f, 1f);

    float velocidade, minX, maxX, chaoY, vida = 3f, timerRastro;
    int direcao = 1, dano = 2;
    bool acertou;
    AnimadorSprite arte;
    SpriteRenderer reserva;

    // altura e largura da parte que machuca (do chão para cima)
    const float Altura = 1.7f, Largura = 0.9f;

    public static OndaDeGelo Criar(Vector2 noChao, int direcao, float velocidade, int dano, float minX, float maxX)
    {
        GameObject go = new GameObject("Onda de Gelo");
        go.transform.position = new Vector3(noChao.x, noChao.y, 0f);
        OndaDeGelo o = go.AddComponent<OndaDeGelo>();
        o.direcao = direcao >= 0 ? 1 : -1;
        o.velocidade = velocidade;
        o.dano = dano;
        o.minX = minX;
        o.maxX = maxX;
        o.chaoY = noChao.y;
        o.arte = AnimadorSprite.Criar(go.transform, "espectro3_fx", 27, GerenciadorEfeitos.MaterialPadrao);
        if (o.arte != null)
        {
            o.arte.Fixar("laminaGlacial", 3);                 // a meia-lua inteira
            o.arte.Virado = o.direcao < 0;
            o.arte.transform.localScale = new Vector3(0.62f, 0.62f, 1f);
            o.arte.transform.localPosition = new Vector3(-1.1f * o.direcao, 1.25f, 0f);   // a borda clara da meia-lua fica em cima da área que machuca
        }
        else o.reserva = Util2D.CriarRetangulo("Visual", go.transform, new Vector2(Largura, Altura), CorGelo, 27, new Vector3(0f, Altura * 0.5f, 0f));
        GerenciadorAudio.Tocar(Som.Espada, 0.7f, 0.05f);
        GerenciadorAudio.Tocar(Som.Vento, 0.4f, 0.1f);
        return o;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        vida -= dt;
        float x = transform.position.x + direcao * velocidade * dt;
        transform.position = new Vector3(x, chaoY, 0f);
        float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 30f);
        if (arte != null) arte.Contorno(new Color(Vermelho.r, Vermelho.g, Vermelho.b, 0.3f + 0.35f * pulso));
        timerRastro -= dt;
        if (timerRastro <= 0f)
        {
            timerRastro = 0.04f;
            GerenciadorEfeitos.Particulas(new Vector2(x - direcao * 0.4f, chaoY + Random.Range(0.1f, 1.4f)), CorGelo, 1, 1.5f, 0.1f, 2f, 0.35f);
        }
        if (vida <= 0f || x < minX - 0.5f || x > maxX + 0.5f)
        {
            GerenciadorEfeitos.Particulas(new Vector2(x, chaoY + 0.8f), CorGelo, 10, 5f, 0.12f, 8f, 0.45f);
            Destroy(gameObject);
            return;
        }
        if (acertou) return;
        Jogador j = Jogador.Instancia;
        if (j == null || !j.Vivo) return;
        Bounds area = new Bounds(new Vector3(x, chaoY + Altura * 0.5f, 0f), new Vector3(Largura, Altura, 0.1f));
        if (!Util2D.Sobrepoe(area, j.Limites, -0.05f)) return;
        if (j.Invencivel) return;
        InfoDano info = new InfoDano();
        info.dano = dano;
        info.origem = new Vector2(x - direcao * 0.5f, chaoY + 0.4f);
        info.empurrao = 11f;
        info.vermelho = true;
        j.ReceberDano(info);
        acertou = true;
    }

    public void Sumir()
    {
        Destroy(gameObject);
    }
}
