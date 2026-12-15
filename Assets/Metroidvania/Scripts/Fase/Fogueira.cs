using UnityEngine;

// CHECKPOINT: encostar salva o ponto de renascimento e recupera toda a vida (e a energia mágica).
public class Fogueira : MonoBehaviour
{
    public float raio = 1.4f;
    [Tooltip("O construtor da fase já preenche")]
    public SpriteRenderer chama;
    public Transform pivoChama;
    [Tooltip("Ligado pela arte do cenário: a chama já tem as cores na textura (o script só clareia/escurece)")]
    public bool chamaColorida;

    bool ativa, perto;
    float t;

    void Update()
    {
        t += Time.deltaTime;
        Jogador j = Jogador.Instancia;
        Vector2 centro = (Vector2)transform.position + Vector2.up * 0.6f;
        bool agoraPerto = j != null && j.Vivo && Vector2.Distance(j.Centro, centro) < raio;
        if (agoraPerto && !perto) Descansar(j);
        perto = agoraPerto;

        if (pivoChama != null)
        {
            float altura = ativa ? 1f : 0.45f;
            pivoChama.localScale = new Vector3(1f + Mathf.Sin(t * 11f) * 0.08f, altura * (1f + Mathf.Sin(t * 17f) * 0.12f), 1f);
        }
        if (chama != null)
        {
            if (chamaColorida)
                chama.color = ativa
                    ? Color.Lerp(new Color(1f, 0.86f, 0.72f), Color.white, (Mathf.Sin(t * 9f) + 1f) * 0.5f)
                    : new Color(0.62f, 0.5f, 0.5f, 0.9f);
            else
                chama.color = ativa
                    ? Color.Lerp(new Color(1f, 0.5f, 0.12f), new Color(1f, 0.85f, 0.3f), (Mathf.Sin(t * 9f) + 1f) * 0.5f)
                    : new Color(0.55f, 0.4f, 0.35f);
        }
        if (ativa && Random.value < Time.deltaTime * 6f)
        {
            GerenciadorEfeitos.Particulas(centro + new Vector2(Random.Range(-0.2f, 0.2f), 0.2f), new Color(1f, 0.7f, 0.2f), 1,
                                          1.2f, 0.09f, -3f, 0.8f, Vector2.up, 40f);
        }
    }

    void Descansar(Jogador j)
    {
        GerenciadorJogo.DefinirCheckpoint(transform.position + Vector3.up * 0.8f);
        j.CurarTudo();
        j.RecarregarMagia();
        if (ativa) return;
        ativa = true;
        HUD.Texto((Vector2)transform.position + Vector2.up * 2.1f, "CHECKPOINT SALVO!", new Color(1f, 0.75f, 0.35f), 1.1f, 1.8f);
        HUD.Texto((Vector2)transform.position + Vector2.up * 1.5f, "vida restaurada", new Color(0.6f, 1f, 0.65f), 0.8f, 1.8f);
        GerenciadorAudio.Tocar(Som.Checkpoint, 1f, 0f);
        GerenciadorEfeitos.Particulas((Vector2)transform.position + Vector2.up * 0.6f, new Color(1f, 0.7f, 0.2f), 20, 5f, 0.15f, -2f, 0.7f);
    }
}
