using System.Collections.Generic;
using UnityEngine;

// Raio de enfeite: alguns pedaços tortos que piscam e somem
public class RaioEfeito : MonoBehaviour
{
    readonly List<SpriteRenderer> partes = new List<SpriteRenderer>();
    float vida = 0.3f, t;

    public void Montar(float altura)
    {
        // TEXTURA (pixel art): um raio desenhado em zigue-zague + brilho azul
        if (TexturaEfeito.Existe("raioSeg"))
        {
            SpriteRenderer miolo = Util2D.CriarRetangulo("Raio", transform, new Vector2(0.75f, altura), Color.white, 21, Vector3.zero);
            TexturaEfeito.Ladrilho(miolo, "raioSeg", false, 24f, true);
            miolo.size = new Vector2(0.75f, altura);
            partes.Add(miolo);
            SpriteRenderer brilhoT = Util2D.CriarRetangulo("Brilho", transform, new Vector2(1.6f, altura), new Color(0.6f, 0.9f, 1f, 0.35f), 20, Vector3.zero);
            TexturaEfeito.Ladrilho(brilhoT, "raioBrilho", true, 0f, true);
            partes.Add(brilhoT);   // o último da lista é o brilho (fica mais fraquinho)
            return;
        }
        int pedacos = Mathf.Clamp(Mathf.RoundToInt(altura / 1.5f), 3, 12);
        float h = altura / pedacos;
        float x = 0f;
        for (int i = 0; i < pedacos; i++)
        {
            float proximoX = i == pedacos - 1 ? 0f : Random.Range(-0.45f, 0.45f);
            float y = -altura * 0.5f + h * (i + 0.5f);
            SpriteRenderer sr = Util2D.CriarRetangulo("Pedaco", transform, new Vector2(0.18f, h + 0.1f), Color.white, 21, new Vector3((x + proximoX) * 0.5f, y, 0f));
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(proximoX - x, h) * -Mathf.Rad2Deg);
            partes.Add(sr);
            x = proximoX;
        }
        SpriteRenderer brilho = Util2D.CriarRetangulo("Brilho", transform, new Vector2(1.1f, altura), new Color(0.6f, 0.9f, 1f, 0.35f), 20, Vector3.zero);
        partes.Add(brilho);
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        float k = 1f - t / vida;
        if (k <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        for (int i = 0; i < partes.Count; i++)
        {
            Color c = partes[i].color;
            c.a = (i == partes.Count - 1 ? 0.35f : 1f) * k;
            partes[i].color = c;
            if (i < partes.Count - 1) partes[i].enabled = Random.value < 0.85f;
        }
    }
}
