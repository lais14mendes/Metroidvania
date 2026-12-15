using UnityEngine;

// =====================================================================
//  CÉU: degradê + estrelas presos na câmera (bem longe = não tem parallax).
//  Fica por cima da cor de fundo da câmera (com transparência), então o
//  céu vermelho da luta contra o chefe continua aparecendo.
// =====================================================================
[DefaultExecutionOrder(1001)]
public class CeuDecorado : MonoBehaviour
{
    public SpriteRenderer ceu;
    public SpriteRenderer estrelas;

    Camera cam;

    void LateUpdate()
    {
        Atualizar();
    }

    public void Atualizar()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        Vector3 p = cam.transform.position;
        transform.position = new Vector3(p.x, p.y, transform.position.z);
        float h = cam.orthographicSize * 2f + 1f;
        float w = h * Mathf.Max(0.5f, cam.aspect) + 1f;
        if (estrelas != null) estrelas.size = new Vector2(w, h);
        if (ceu != null && ceu.sprite != null)
        {
            float alt = ceu.sprite.rect.height / CatalogoCenario.PPU;
            ceu.size = new Vector2(w, alt);
            float k = h > alt ? h / alt : 1f;
            ceu.transform.localScale = new Vector3(1f, k, 1f);
        }
    }
}
