using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  EXPLOSÃO DE TROVÃO (área de dano do chefe)
//  1) AVISO: a área enche de baixo para cima e pisca (fuja ou prepare o dash)
//  2) GOLPE: raios caem na área inteira
//  VERMELHA = não dá parry: só a invencibilidade do DASH salva.
//  Alta demais para pular por cima.
// =====================================================================
public class ExplosaoTrovao : MonoBehaviour
{
    Bounds area;
    float aviso, ativo, t;
    int dano;
    bool vermelho, disparou;
    Color cor;
    SpriteRenderer fundo, enchendo, clarao, topoEnchendo;
    readonly List<SpriteRenderer> raios = new List<SpriteRenderer>();
    bool texturizado;   // pixel art em cima dos retângulos (a área e o tempo não mudam)
    AuraRaios raiosAviso; // raios estalando dentro da área durante o aviso

    // baseCentro = ponto no chão, no meio da área
    public static ExplosaoTrovao Criar(Vector2 baseCentro, Vector2 tamanho, float aviso, float ativo, int dano, bool vermelho)
    {
        Vector2 centro = baseCentro + Vector2.up * (tamanho.y * 0.5f);
        GameObject go = new GameObject("Explosao de Trovao");
        go.transform.position = new Vector3(centro.x, centro.y, 0f);
        ExplosaoTrovao e = go.AddComponent<ExplosaoTrovao>();
        e.area = new Bounds(centro, tamanho);
        e.aviso = Mathf.Max(0.05f, aviso);
        e.ativo = Mathf.Max(0.05f, ativo);
        e.dano = dano;
        e.vermelho = vermelho;
        e.cor = vermelho ? Chefe.Vermelho : Chefe.Amarelo;
        e.fundo = Util2D.CriarRetangulo("Aviso", go.transform, tamanho, new Color(e.cor.r, e.cor.g, e.cor.b, 0.12f), 17, Vector3.zero);
        e.enchendo = Util2D.CriarRetangulo("Enchendo", go.transform, new Vector2(tamanho.x, 0.05f),
                                           new Color(e.cor.r, e.cor.g, e.cor.b, 0.22f), 18, new Vector3(0f, -tamanho.y * 0.5f, 0f));
        // bordas da área (para dar para ver bem o tamanho)
        Color borda = new Color(e.cor.r, e.cor.g, e.cor.b, 0.75f);
        SpriteRenderer bordaE = Util2D.CriarRetangulo("Borda E", go.transform, new Vector2(0.1f, tamanho.y), borda, 19, new Vector3(-tamanho.x * 0.5f, 0f, 0f));
        SpriteRenderer bordaD = Util2D.CriarRetangulo("Borda D", go.transform, new Vector2(0.1f, tamanho.y), borda, 19, new Vector3(tamanho.x * 0.5f, 0f, 0f));
        SpriteRenderer bordaTopo = Util2D.CriarRetangulo("Borda Topo", go.transform, new Vector2(tamanho.x, 0.1f), borda, 19, new Vector3(0f, tamanho.y * 0.5f, 0f));

        // TEXTURA (pixel art): listras de "área de perigo" e bordas de raio
        if (TexturaEfeito.Existe("campo"))
        {
            e.texturizado = true;
            // no lugar das listras: a área fica com um tom leve e RAIOS de verdade estalando dentro
            // (cada vez mais raios até a explosão)
            e.raiosAviso = AuraRaios.Criar(go.transform, Vector3.zero, AuraRaios.Modo.Campo, tamanho, 0f, e.cor, 18, e.fundo.sharedMaterial);
            e.raiosAviso.arcos = Mathf.Clamp(Mathf.RoundToInt(tamanho.x * 1.4f), 4, 14);
            e.raiosAviso.intensidade = 0.2f;
            bordaE.size = new Vector2(0.32f, tamanho.y);
            bordaD.size = new Vector2(0.32f, tamanho.y);
            bordaTopo.size = new Vector2(tamanho.x, 0.32f);
            TexturaEfeito.Ladrilho(bordaE, "bordaRaio");
            TexturaEfeito.Ladrilho(bordaD, "bordaRaio");
            TexturaEfeito.Ladrilho(bordaTopo, "faixaRaio");
            e.topoEnchendo = Util2D.CriarRetangulo("Topo do Aviso", go.transform, new Vector2(tamanho.x, 0.32f),
                                                   new Color(e.cor.r, e.cor.g, e.cor.b, 0.9f), 19, new Vector3(0f, -tamanho.y * 0.5f, 0f));
            TexturaEfeito.Ladrilho(e.topoEnchendo, "faixaRaio", false, 20f);
        }
        return e;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return; // pausa / hitstop
        t += dt;

        if (t < aviso)
        {
            float k = t / aviso;
            float h = area.size.y * k;
            enchendo.size = new Vector2(area.size.x, Mathf.Max(0.05f, h));
            enchendo.transform.localPosition = new Vector3(0f, -area.size.y * 0.5f + h * 0.5f, 0f);
            float pisca = 0.5f + 0.5f * Mathf.Sin(t * (12f + 40f * k));
            fundo.color = new Color(cor.r, cor.g, cor.b, 0.08f + 0.14f * pisca);
            if (raiosAviso != null) raiosAviso.intensidade = 0.2f + 0.8f * k;
            if (topoEnchendo != null)
            {
                topoEnchendo.transform.localPosition = new Vector3(0f, -area.size.y * 0.5f + h, 0f);
                topoEnchendo.color = new Color(cor.r, cor.g, cor.b, 0.6f + 0.4f * pisca);
            }
            return;
        }

        if (!disparou) Disparar();

        if (t < aviso + ativo)
        {
            // raios piscando
            for (int i = 0; i < raios.Count; i++)
                raios[i].enabled = Random.value < 0.75f;
            Jogador j = Jogador.Instancia;
            if (j != null && j.Vivo && Util2D.Sobrepoe(area, j.Limites, -0.05f))
            {
                InfoDano info = new InfoDano();
                info.dano = dano;
                info.origem = new Vector2(area.center.x, area.min.y);
                info.empurrao = 10f;
                info.podeAparar = !vermelho;
                info.vermelho = vermelho;
                j.ReceberDano(info); // se estiver no DASH (invencível), não acontece nada
            }
            return;
        }

        // some aos poucos
        float fade = 1f - (t - aviso - ativo) / 0.25f;
        if (fade <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        if (clarao != null) clarao.color = new Color(1f, 0.85f, 0.85f, 0.5f * fade);
        for (int i = 0; i < raios.Count; i++)
        {
            raios[i].enabled = true;
            Color c = raios[i].color;
            c.a = fade;
            raios[i].color = c;
        }
    }

    void Disparar()
    {
        disparou = true;
        fundo.enabled = false;
        enchendo.enabled = false;
        if (raiosAviso != null) raiosAviso.intensidade = 0f;   // agora quem aparece são os raios do golpe
        if (topoEnchendo != null) topoEnchendo.enabled = false;
        clarao = Util2D.CriarRetangulo("Clarao", transform, area.size, new Color(1f, 0.85f, 0.85f, 0.5f), 18, Vector3.zero);
        if (texturizado)
        {
            TexturaEfeito.Esticado(clarao, "clarao", area.size);
            clarao.color = new Color(Mathf.Lerp(1f, cor.r, 0.4f), Mathf.Lerp(1f, cor.g, 0.4f), Mathf.Lerp(1f, cor.b, 0.4f), 0.5f);
        }
        int quantos = Mathf.Clamp(Mathf.RoundToInt(area.size.x * 0.9f), 3, 12);
        for (int i = 0; i < quantos; i++)
        {
            float x = Mathf.Lerp(-area.size.x * 0.5f + 0.3f, area.size.x * 0.5f - 0.3f, (i + Random.Range(0.2f, 0.8f)) / quantos);
            Color c = i % 2 == 0 ? Color.white : new Color(1f, 0.55f, 0.5f);
            SpriteRenderer raio = Util2D.CriarRetangulo("Raio", transform, new Vector2(Random.Range(0.12f, 0.24f), area.size.y), c, 20, new Vector3(x, 0f, 0f));
            raios.Add(raio);
            if (!texturizado) continue;
            // raio desenhado (zigue-zague) + brilho colorido em volta + faíscas no chão
            raio.color = Color.Lerp(Color.white, cor, 0.2f);
            TexturaEfeito.Ladrilho(raio, "raioSeg");
            raio.size = new Vector2(0.75f, area.size.y);
            SpriteRenderer brilhoRaio = Util2D.CriarRetangulo("Brilho do Raio", transform, new Vector2(1.4f, area.size.y),
                                                              new Color(cor.r, cor.g, cor.b, 0.85f), 19, new Vector3(x, 0f, 0f));
            TexturaEfeito.Ladrilho(brilhoRaio, "raioBrilho", true);
            raios.Add(brilhoRaio);
            if (i % 2 == 0)
            {
                EfeitoSprite imp = EfeitoSprite.Criar("efeitos", "impacto", new Vector3(area.center.x + x, area.min.y, 0f),
                                                      Quaternion.identity, Random.value < 0.5f, 21, 0f, 0.12f);
                if (imp != null) imp.Cor(Color.Lerp(Color.white, cor, 0.5f));
            }
        }
        GerenciadorAudio.Tocar(Som.Trovao, 0.9f, 0.08f);
        CameraSeguir.Tremer(0.4f, 0.3f);
        HUD.Flash(new Color(1f, 0.9f, 0.9f, 0.3f), 0.15f);
        GerenciadorEfeitos.Particulas(new Vector2(area.center.x, area.min.y + 0.2f), cor, 24, 9f, 0.18f, 6f, 0.5f, Vector2.up, 140f);
    }

    // Um raio só de enfeite (cai do céu e some). Usado no pouso do chefe, no teleporte etc.
    public static void RaioVisual(Vector2 pontoNoChao, float altura)
    {
        GameObject go = new GameObject("Raio (efeito)");
        go.transform.position = new Vector3(pontoNoChao.x, pontoNoChao.y + altura * 0.5f, 0f);
        go.AddComponent<RaioEfeito>().Montar(altura);
    }
}
