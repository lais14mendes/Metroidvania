using UnityEngine;

// =====================================================================
//  ESTILHAÇO DE GELO (a esfera glacial explodindo)
//  Um caco de gelo que voa reto e some. VERMELHO: não dá parry —
//  pule, saia de perto ou passe com o DASH.
// =====================================================================
public class EstilhacoGelo : MonoBehaviour
{
    static readonly Color Vermelho = new Color(1f, 0.18f, 0.15f);
    static readonly Color CorGelo = new Color(0.62f, 0.86f, 1f);

    Vector2 velocidade;
    float vida = 0.95f;
    int dano = 1;
    int mascaraChao;
    AnimadorSprite arte;

    public static EstilhacoGelo Criar(Vector2 posicao, Vector2 velocidade, int dano)
    {
        GameObject go = new GameObject("Estilhaco de Gelo");
        go.transform.position = new Vector3(posicao.x, posicao.y, 0f);
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocidade.y, velocidade.x) * Mathf.Rad2Deg);
        EstilhacoGelo e = go.AddComponent<EstilhacoGelo>();
        e.velocidade = velocidade;
        e.dano = dano;
        e.mascaraChao = Util2D.MascaraDaCamada("Chao", 1);
        e.arte = AnimadorSprite.Criar(go.transform, "espectro_fx", 32, GerenciadorEfeitos.MaterialPadrao);
        if (e.arte != null)
        {
            e.arte.Tocar("cristal", true);
            e.arte.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
            e.arte.Contorno(new Color(Vermelho.r, Vermelho.g, Vermelho.b, 0.7f));
        }
        else Util2D.CriarRetangulo("Visual", go.transform, new Vector2(0.36f, 0.14f), CorGelo, 32, Vector3.zero);
        return e;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        vida -= dt;
        Vector2 pos = (Vector2)transform.position + velocidade * dt;
        transform.position = new Vector3(pos.x, pos.y, 0f);
        if (arte != null)
        {
            float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 30f);
            arte.Contorno(new Color(Vermelho.r, Vermelho.g, Vermelho.b, 0.45f + 0.4f * pulso));
            if (vida < 0.25f) arte.Cor = new Color(1f, 1f, 1f, Mathf.Clamp01(vida / 0.25f));
        }
        if (vida <= 0f || Physics2D.OverlapCircle(pos, 0.08f, mascaraChao) != null)
        {
            GerenciadorEfeitos.Particulas(pos, CorGelo, 4, 3f, 0.08f, 6f, 0.3f);
            Destroy(gameObject);
            return;
        }
        Jogador j = Jogador.Instancia;
        if (j == null || !j.Vivo || j.Invencivel) return;
        Bounds b = j.Limites;
        if (!b.Contains(new Vector3(pos.x, pos.y, b.center.z)))
        {
            float cx = Mathf.Clamp(pos.x, b.min.x, b.max.x), cy = Mathf.Clamp(pos.y, b.min.y, b.max.y);
            if ((pos.x - cx) * (pos.x - cx) + (pos.y - cy) * (pos.y - cy) > 0.18f * 0.18f) return;
        }
        InfoDano info = new InfoDano();
        info.dano = dano;
        info.origem = pos - velocidade.normalized * 0.5f;
        info.empurrao = 7f;
        info.vermelho = true;
        j.ReceberDano(info);
        Destroy(gameObject);
    }
}
