using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  ONDA DE CHOQUE (a explosão de ar congelante)
//  Um anel de cacos de gelo que se abre muito rápido a partir do centro
//  e some (só visual: quem empurra a heroína é a cena).
// =====================================================================
public class OndaDeChoque : MonoBehaviour
{
    readonly List<Transform> cacos = new List<Transform>();
    readonly List<AnimadorSprite> artes = new List<AnimadorSprite>();
    Vector2 centro;
    float raio, duracao, t;

    public static OndaDeChoque Criar(Vector2 centro, float raioFinal, float duracao, int quantos, int ordem)
    {
        GameObject go = new GameObject("Onda de Choque");
        go.transform.position = new Vector3(centro.x, centro.y, 0f);
        OndaDeChoque o = go.AddComponent<OndaDeChoque>();
        o.centro = centro;
        o.raio = raioFinal;
        o.duracao = Mathf.Max(0.1f, duracao);
        for (int k = 0; k < quantos; k++)
        {
            GameObject c = new GameObject("Caco");
            c.transform.SetParent(go.transform, false);
            float a = (k + 0.5f) * 360f / quantos;
            c.transform.rotation = Quaternion.Euler(0f, 0f, a);
            AnimadorSprite s = AnimadorSprite.Criar(c.transform, "espectro_fx", ordem, GerenciadorEfeitos.MaterialPadrao);
            if (s != null)
            {
                s.Tocar("cristal", true);
                s.transform.localScale = new Vector3(1.3f, 0.8f, 1f);
                s.Contorno(new Color(1f, 1f, 1f, 0.6f));
                o.artes.Add(s);
            }
            o.cacos.Add(c.transform);
        }
        o.Atualizar();
        return o;
    }

    void Update()
    {
        t += Time.deltaTime;
        Atualizar();
        if (t >= duracao) Destroy(gameObject);
    }

    void Atualizar()
    {
        float k = Mathf.Clamp01(t / duracao);
        float r = raio * (1f - Mathf.Pow(1f - k, 2.6f));
        for (int i = 0; i < cacos.Count; i++)
        {
            float a = (i + 0.5f) * Mathf.PI * 2f / cacos.Count;
            float ri = r * (1f + 0.06f * Mathf.Sin(i * 2.3f));
            cacos[i].position = new Vector3(centro.x + Mathf.Cos(a) * ri, centro.y + Mathf.Sin(a) * ri * 0.78f, 0f);
        }
        float alfa = k < 0.45f ? 1f : Mathf.Clamp01(1f - (k - 0.45f) / 0.55f);
        foreach (AnimadorSprite s in artes) if (s != null) s.Cor = new Color(1f, 1f, 1f, alfa);
    }
}
