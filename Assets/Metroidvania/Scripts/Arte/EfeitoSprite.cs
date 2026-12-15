using UnityEngine;

// =====================================================================
//  EFEITO DE UMA VEZ SÓ
//  Toca uma animação num lugar do mundo e some sozinho (ex.: inimigo
//  caindo derrotado depois que o objeto dele já foi destruído).
// =====================================================================
public class EfeitoSprite : MonoBehaviour
{
    AnimadorSprite anim;
    float segurar, sumir, t, vidaMaxima = 5f;
    bool terminou;
    Color cor = Color.white;

    // segurar = quanto tempo fica parado no último quadro | sumir = quanto tempo leva para desaparecer
    public static EfeitoSprite Criar(string personagem, string animacao, Vector3 posicao, Quaternion rotacao, bool virado,
                                     int ordem, float segurar = 0.6f, float sumir = 0.4f)
    {
        GameObject go = new GameObject("Efeito (" + personagem + " - " + animacao + ")");
        go.transform.position = posicao;
        go.transform.rotation = rotacao;
        AnimadorSprite a = AnimadorSprite.Criar(go.transform, personagem, ordem, GerenciadorEfeitos.MaterialPadrao);
        if (a == null || !a.Tocar(animacao, true))
        {
            Destroy(go);
            return null;
        }
        a.Virado = virado;
        EfeitoSprite e = go.AddComponent<EfeitoSprite>();
        e.anim = a;
        e.segurar = segurar;
        e.sumir = Mathf.Max(0.01f, sumir);
        return e;
    }

    public EfeitoSprite Cor(Color c)
    {
        cor = c;
        if (anim != null) anim.Cor = c;
        return this;
    }

    void Update()
    {
        if (anim == null)
        {
            Destroy(gameObject);
            return;
        }
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        if (!terminou)
        {
            vidaMaxima -= dt;
            if (anim.Terminou || vidaMaxima <= 0f) terminou = true;   // (segurança: nunca fica para sempre)
            return;
        }
        t += dt;
        if (t < segurar) return;
        float k = 1f - (t - segurar) / sumir;
        if (k <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        // pisca enquanto some (como nos jogos antigos)
        Color c = cor;
        c.a = cor.a * k * (Mathf.FloorToInt(t * 20f) % 2 == 0 ? 1f : 0.55f);
        anim.Cor = c;
    }
}
