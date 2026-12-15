using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  O CHÃO DA ARENA CONGELANDO
//  Um bloco de gelo para cada metro de chão. Quando o Espectro chega,
//  o gelo nasce das paredes e corre até o meio da arena (a arte
//  "chaoCongelar" e depois "chaoGelo"). Na vitória ele derrete.
// =====================================================================
public class ChaoCongelando : MonoBehaviour
{
    class Bloco
    {
        public AnimadorSprite arte;
        public SpriteRenderer reserva;
        public float x, quando = -1f;
        public bool pronto;
    }

    readonly List<Bloco> blocos = new List<Bloco>();
    float tempo, derreter = -1f;
    bool congelando;

    public static ChaoCongelando Criar(float x0, float x1, float chao, int ordem)
    {
        GameObject go = new GameObject("Chao Congelando");
        ChaoCongelando c = go.AddComponent<ChaoCongelando>();
        int n = Mathf.Max(1, Mathf.RoundToInt(x1 - x0));
        for (int i = 0; i < n; i++)
        {
            Bloco b = new Bloco();
            b.x = x0 + 0.5f + i;
            GameObject g = new GameObject("Gelo");
            g.transform.SetParent(go.transform, false);
            g.transform.position = new Vector3(b.x, chao, 0f);
            b.arte = AnimadorSprite.Criar(g.transform, "espectro_fx", ordem, GerenciadorEfeitos.MaterialPadrao);
            if (b.arte == null)
                b.reserva = Util2D.CriarRetangulo("Gelo", g.transform, new Vector2(1.02f, 0.12f), new Color(0.6f, 0.85f, 1f, 0.85f), ordem, new Vector3(0f, 0.04f, 0f));
            Mostrar(b, false);
            c.blocos.Add(b);
        }
        return c;
    }

    static void Mostrar(Bloco b, bool v)
    {
        if (b.arte != null) b.arte.Mostrar(v);
        if (b.reserva != null) b.reserva.enabled = v;
    }

    // O gelo corre das duas paredes até o meio, em "duracao" segundos
    public void Congelar(float duracao)
    {
        if (blocos.Count == 0) return;
        float x0 = blocos[0].x, x1 = blocos[blocos.Count - 1].x;
        float meia = Mathf.Max(0.5f, (x1 - x0) * 0.5f);
        for (int i = 0; i < blocos.Count; i++)
        {
            Bloco b = blocos[i];
            if (b.quando >= 0f) continue;
            float distParede = Mathf.Min(b.x - x0, x1 - b.x);
            b.quando = tempo + duracao * Mathf.Clamp01(distParede / meia) + Random.Range(0f, 0.08f);
        }
        congelando = true;
        derreter = -1f;
    }

    // Congela tudo de uma vez (sem animação)
    public void CongelarJa()
    {
        for (int i = 0; i < blocos.Count; i++)
        {
            Bloco b = blocos[i];
            b.quando = tempo;
            b.pronto = true;
            Mostrar(b, true);
            if (b.arte != null)
            {
                b.arte.Tocar("chaoGelo", true);
                b.arte.Cor = Color.white;
            }
        }
        congelando = false;
        derreter = -1f;
    }

    public void Derreter(float duracao)
    {
        derreter = Mathf.Max(0.1f, duracao);
        congelando = false;
    }

    public void Zerar()
    {
        for (int i = 0; i < blocos.Count; i++)
        {
            blocos[i].quando = -1f;
            blocos[i].pronto = false;
            Mostrar(blocos[i], false);
            if (blocos[i].arte != null) blocos[i].arte.Cor = Color.white;
        }
        congelando = false;
        derreter = -1f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        tempo += dt;
        if (congelando)
        {
            bool falta = false;
            for (int i = 0; i < blocos.Count; i++)
            {
                Bloco b = blocos[i];
                if (b.pronto || b.quando < 0f) continue;
                if (tempo < b.quando)
                {
                    falta = true;
                    continue;
                }
                b.pronto = true;
                Mostrar(b, true);
                if (b.arte != null) b.arte.Tocar("chaoCongelar", true);
                if (Random.value < 0.35f)
                    GerenciadorEfeitos.Particulas(new Vector2(b.x, b.arte != null ? b.arte.transform.position.y + 0.1f : 0f),
                                                  new Color(0.8f, 0.95f, 1f), 2, 1.5f, 0.07f, 4f, 0.4f, Vector2.up, 90f);
            }
            for (int i = 0; i < blocos.Count; i++)
            {
                Bloco b = blocos[i];
                if (b.pronto && b.arte != null && b.arte.Atual == "chaoCongelar" && b.arte.Terminou) b.arte.Tocar("chaoGelo", true);
            }
            if (!falta)
            {
                bool animando = false;
                for (int i = 0; i < blocos.Count; i++)
                    if (blocos[i].arte != null && blocos[i].arte.Atual == "chaoCongelar") animando = true;
                if (!animando) congelando = false;
            }
        }
        if (derreter > 0f)
        {
            for (int i = 0; i < blocos.Count; i++)
            {
                Bloco b = blocos[i];
                if (b.arte != null)
                {
                    Color c = b.arte.Cor;
                    c.a = Mathf.MoveTowards(c.a, 0f, dt / derreter);
                    b.arte.Cor = c;
                    if (c.a <= 0f) Mostrar(b, false);
                }
                else if (b.reserva != null)
                {
                    Color c = b.reserva.color;
                    c.a = Mathf.MoveTowards(c.a, 0f, dt / derreter);
                    b.reserva.color = c;
                }
            }
        }
    }
}
