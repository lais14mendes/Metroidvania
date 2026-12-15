using UnityEngine;

// =====================================================================
//  BARREIRA DE ENERGIA
//  Encostou: leva dano e é empurrado para trás.
//  Só passa quem está INVENCÍVEL PELO DASH (a invencibilidade de quando
//  você leva dano NÃO serve: a barreira empurra do mesmo jeito).
// =====================================================================
[RequireComponent(typeof(BoxCollider2D))]
public class BarreiraEnergia : MonoBehaviour
{
    [Tooltip("Dano ao encostar (0 = só empurra, sem machucar)")]
    public int dano = 1;
    [Tooltip("O construtor da fase já preenche: partes que piscam")]
    public SpriteRenderer nucleo;
    public SpriteRenderer brilho;

    Collider2D col;
    float t;
    bool estavaDentro;

    void Awake()
    {
        col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    void Update()
    {
        t += Time.deltaTime;
        float pulso = (Mathf.Sin(t * 22f) + 1f) * 0.5f;
        if (nucleo != null) nucleo.color = Color.Lerp(new Color(0.55f, 0.95f, 1f, 0.75f), new Color(1f, 1f, 1f, 0.95f), pulso * 0.6f);
        if (brilho != null) brilho.color = new Color(0.4f, 0.85f, 1f, 0.18f + 0.12f * pulso);

        // faíscas subindo pela barreira
        if (col != null && Random.value < Time.deltaTime * 12f)
        {
            Bounds b = col.bounds;
            Vector2 p = new Vector2(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y));
            GerenciadorEfeitos.Particulas(p, new Color(0.6f, 0.95f, 1f), 1, 1.5f, 0.1f, -2f, 0.4f, Vector2.up, 40f);
        }
    }

    void FixedUpdate()
    {
        Jogador j = Jogador.Instancia;
        if (j == null || !j.Vivo || col == null) return;
        bool dentro = Util2D.Sobrepoe(col.bounds, j.Limites, -0.05f);
        if (dentro)
        {
            if (j.InvencivelPorDash)
            {
                // atravessando com o dash: só efeito
                if (!estavaDentro)
                {
                    GerenciadorAudio.Tocar(Som.Barreira, 0.5f, 0.1f);
                    GerenciadorEfeitos.Particulas(j.Centro, new Color(0.6f, 0.95f, 1f), 12, 6f, 0.12f, 0f, 0.35f);
                }
            }
            else
            {
                j.TocarBarreira(col.bounds, dano);
            }
        }
        estavaDentro = dentro;
    }
}
