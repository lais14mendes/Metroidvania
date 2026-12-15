using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  PAREDE (ou ONDA) DE TROVÃO
//  Uma coluna de raios que anda pelo chão. VERMELHA: é alta demais para
//  pular por cima e não dá parry. Atravesse com o DASH (invencível)!
// =====================================================================
public class ParedeTrovao : MonoBehaviour
{
    float x, xFinal, yBase, altura, largura = 0.7f, velocidade, aviso, t, fade = 1f;
    int dano;
    bool sumindo;
    SpriteRenderer nucleo, brilho, linhaAviso;
    readonly List<SpriteRenderer> faiscas = new List<SpriteRenderer>();

    public static ParedeTrovao Criar(float xInicio, float xFinal, float yBase, float yTopo, float velocidade, float aviso, int dano)
    {
        GameObject go = new GameObject("Parede de Trovao");
        ParedeTrovao p = go.AddComponent<ParedeTrovao>();
        p.x = xInicio;
        p.xFinal = xFinal;
        p.yBase = yBase;
        p.altura = Mathf.Max(1f, yTopo - yBase);
        p.velocidade = Mathf.Abs(velocidade);
        p.aviso = Mathf.Max(0f, aviso);
        p.dano = dano;
        go.transform.position = new Vector3(xInicio, yBase + p.altura * 0.5f, 0f);

        Color v = Chefe.Vermelho;
        p.linhaAviso = Util2D.CriarRetangulo("Aviso", go.transform, new Vector2(0.12f, p.altura), new Color(v.r, v.g, v.b, 0.6f), 19, Vector3.zero);
        p.brilho = Util2D.CriarRetangulo("Brilho", go.transform, new Vector2(p.largura + 0.9f, p.altura), new Color(v.r, v.g, v.b, 0.35f), 19, Vector3.zero);
        p.nucleo = Util2D.CriarRetangulo("Nucleo", go.transform, new Vector2(p.largura * 0.45f, p.altura), new Color(1f, 0.9f, 0.88f, 0.95f), 20, Vector3.zero);
        int n = Mathf.Clamp(Mathf.RoundToInt(p.altura / 1.6f), 2, 10);
        for (int i = 0; i < n; i++)
        {
            float y = -p.altura * 0.5f + p.altura * (i + 0.5f) / n;
            p.faiscas.Add(Util2D.CriarRetangulo("Faisca", go.transform, new Vector2(0.9f, 0.1f), Color.white, 21, new Vector3(0f, y, 0f)));
        }

        // TEXTURA (pixel art): coluna de raio de verdade, brilho e faíscas desenhadas.
        // A área que machuca continua a mesma (largura 0.7).
        if (TexturaEfeito.Existe("raioSeg"))
        {
            p.linhaAviso.size = new Vector2(0.32f, p.altura);
            TexturaEfeito.Ladrilho(p.linhaAviso, "bordaRaio");
            TexturaEfeito.Ladrilho(p.brilho, "raioBrilho", true);
            TexturaEfeito.Ladrilho(p.nucleo, "raioSeg", false, 24f);
            p.nucleo.size = new Vector2(0.75f, p.altura);
            for (int i = 0; i < p.faiscas.Count; i++)
            {
                TexturaEfeito.Simples(p.faiscas[i], "faisca");
                p.faiscas[i].color = new Color(1f, 0.8f, 0.75f);
            }
        }
        p.MostrarCorpo(p.aviso <= 0f);
        return p;
    }

    void MostrarCorpo(bool v)
    {
        brilho.enabled = v;
        nucleo.enabled = v;
        for (int i = 0; i < faiscas.Count; i++) faiscas[i].enabled = v;
        linhaAviso.enabled = !v;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        t += dt;

        if (t < aviso)
        {
            // aviso: uma linha vermelha piscando no lugar de onde a parede vai sair
            linhaAviso.enabled = Mathf.Sin(t * 40f) > -0.3f;
            return;
        }
        if (!nucleo.enabled && !sumindo)
        {
            MostrarCorpo(true);
            GerenciadorAudio.Tocar(Som.Barreira, 0.8f, 0.05f);
        }

        if (sumindo)
        {
            fade -= dt / 0.2f;
            if (fade <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            Pintar(fade);
            return;
        }

        x = Mathf.MoveTowards(x, xFinal, velocidade * dt);
        transform.position = new Vector3(x, yBase + altura * 0.5f, 0f);

        // raios tremendo
        for (int i = 0; i < faiscas.Count; i++)
        {
            faiscas[i].enabled = Random.value < 0.7f;
            faiscas[i].transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-40f, 40f));
        }
        nucleo.transform.localPosition = new Vector3(Random.Range(-0.06f, 0.06f), 0f, 0f);
        if (Random.value < dt * 20f)
            GerenciadorEfeitos.Particulas(new Vector2(x, yBase + Random.Range(0f, altura)), new Color(1f, 0.5f, 0.45f), 1, 3f, 0.1f, 0f, 0.3f);

        // dano
        Jogador j = Jogador.Instancia;
        if (j != null && j.Vivo)
        {
            Bounds area = new Bounds(new Vector3(x, yBase + altura * 0.5f, 0f), new Vector3(largura, altura, 0f));
            if (Util2D.Sobrepoe(area, j.Limites, -0.05f))
            {
                InfoDano info = new InfoDano();
                info.dano = dano;
                info.origem = new Vector2(x - Mathf.Sign(xFinal - x) * 2f, j.Centro.y);
                info.empurrao = 10f;
                info.podeAparar = false;
                info.vermelho = true;
                j.ReceberDano(info); // no DASH (invencível) passa direto
            }
        }

        if (Mathf.Abs(x - xFinal) < 0.001f) sumindo = true;
    }

    void Pintar(float alfa)
    {
        Color c = brilho.color; c.a = 0.35f * alfa; brilho.color = c;
        c = nucleo.color; c.a = 0.95f * alfa; nucleo.color = c;
        for (int i = 0; i < faiscas.Count; i++)
        {
            c = faiscas[i].color; c.a = alfa; faiscas[i].color = c;
        }
    }
}
