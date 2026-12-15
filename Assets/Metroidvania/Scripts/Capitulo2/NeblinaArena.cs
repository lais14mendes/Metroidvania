using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  NEBLINA DA ARENA (a aparição do Espectro Glacial)
//  Nuvens de neblina (a arte "neblina", 3 desenhos) que SOBEM do chão e
//  cobrem a arena; depois se DISSIPAM rápido, abrindo para os lados.
// =====================================================================
public class NeblinaArena : MonoBehaviour
{
    class Nuvem
    {
        public AnimadorSprite arte;
        public SpriteRenderer reserva;
        public Vector2 base_, deriva;
        public float fase, escala;
    }

    readonly List<Nuvem> nuvens = new List<Nuvem>();
    float densidade, alvo, rapidez = 1f, afastar;
    bool dissipando;

    public float Densidade { get { return densidade; } }

    public static NeblinaArena Criar(Vector2 minimo, Vector2 maximo, int quantas, int ordem)
    {
        GameObject go = new GameObject("Neblina da Arena");
        NeblinaArena n = go.AddComponent<NeblinaArena>();
        for (int i = 0; i < quantas; i++)
        {
            Nuvem c = new Nuvem();
            float u = quantas > 1 ? i / (float)(quantas - 1) : 0.5f;
            c.base_ = new Vector2(Mathf.Lerp(minimo.x, maximo.x, u) + Random.Range(-1f, 1f),
                                  minimo.y + Random.Range(0.3f, 0.6f) + (i % 3 == 1 ? Random.Range(1.4f, 2.6f) : 0f));
            c.deriva = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(0.05f, 0.18f));
            c.fase = Random.Range(0f, 6.28f);
            c.escala = Random.Range(1.5f, 2.2f);
            GameObject g = new GameObject("Nuvem");
            g.transform.SetParent(go.transform, false);
            g.transform.position = c.base_;
            c.arte = AnimadorSprite.Criar(g.transform, "espectro_fx", ordem + (i % 2), GerenciadorEfeitos.MaterialPadrao);
            if (c.arte != null) c.arte.Fixar("neblina", i % 3);
            else c.reserva = Util2D.CriarRetangulo("Nuvem", g.transform, new Vector2(4f, 1.8f), new Color(0.6f, 0.68f, 0.85f, 0f), ordem, Vector3.zero);
            n.nuvens.Add(c);
        }
        n.Aplicar(0f);
        return n;
    }

    // A neblina sobe (em "duracao" segundos)
    public void Subir(float duracao)
    {
        alvo = 1f;
        dissipando = false;
        rapidez = 1f / Mathf.Max(0.05f, duracao);
    }

    // A neblina vai embora (rápido, abrindo para os lados)
    public void Dissipar(float duracao)
    {
        alvo = 0f;
        dissipando = true;
        rapidez = 1f / Mathf.Max(0.05f, duracao);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        densidade = Mathf.MoveTowards(densidade, alvo, rapidez * dt);
        if (dissipando) afastar += dt * 4f;
        Aplicar(Time.time);
        if (dissipando && densidade <= 0f) Destroy(gameObject);
    }

    void Aplicar(float tempo)
    {
        float meio = 0f;
        for (int i = 0; i < nuvens.Count; i++) meio += nuvens[i].base_.x;
        meio /= Mathf.Max(1, nuvens.Count);
        for (int i = 0; i < nuvens.Count; i++)
        {
            Nuvem c = nuvens[i];
            // sobe do chão enquanto engrossa; balança devagar; na hora de sumir abre para os lados
            float subida = (1f - densidade) * -1.2f;
            Vector2 p = c.base_ + new Vector2(Mathf.Sin(tempo * 0.4f + c.fase) * 0.6f, subida + Mathf.Sin(tempo * 0.7f + c.fase) * 0.15f)
                        + c.deriva * tempo * 0.2f;
            if (dissipando) p.x += Mathf.Sign(c.base_.x - meio + 0.01f) * afastar;
            Transform t = c.arte != null ? c.arte.transform.parent : (c.reserva != null ? c.reserva.transform.parent : null);
            if (t == null) continue;
            t.position = new Vector3(p.x, p.y, 0f);
            float esc = c.escala * (0.75f + 0.25f * densidade) * (dissipando ? 1f + afastar * 0.15f : 1f);
            t.localScale = new Vector3(esc, esc * 0.9f, 1f);
            float a = densidade * (0.72f + 0.18f * Mathf.Sin(tempo * 0.9f + c.fase));
            if (c.arte != null) c.arte.Cor = new Color(1f, 1f, 1f, a);
            if (c.reserva != null) c.reserva.color = new Color(0.6f, 0.68f, 0.85f, a * 0.8f);
        }
    }

    public void Apagar()
    {
        Destroy(gameObject);
    }
}
