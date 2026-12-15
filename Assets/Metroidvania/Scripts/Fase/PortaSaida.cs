using UnityEngine;

// Porta no fim da fase: entrou, a fase acaba (mostra o resultado e vai para a próxima).
// Na arena do chefe ela pode QUEBRAR quando o jogador chega perto (começa a cena final).
public class PortaSaida : MonoBehaviour
{
    public float largura = 1.2f;
    public float altura = 3f;
    [Tooltip("Ligado pela arena do chefe: em vez de terminar a fase, a porta quebra quando o jogador chega perto")]
    public bool quebraAoChegarPerto = false;
    public float distanciaQuebra = 2.6f;
    public System.Action aoQuebrar;
    bool usada;

    void Update()
    {
        if (usada) return;
        Jogador j = Jogador.Instancia;
        if (j == null || !j.Vivo) return;
        Vector2 c = j.Centro;
        Vector2 p = transform.position; // a origem da porta fica no chão, no meio
        if (quebraAoChegarPerto)
        {
            if (Mathf.Abs(c.x - p.x) < distanciaQuebra && c.y > p.y - 0.5f && c.y < p.y + altura && j.NoChao && !GerenciadorJogo.Pausado)
            {
                usada = true;
                if (aoQuebrar != null) aoQuebrar();
            }
            return;
        }
        if (Mathf.Abs(c.x - p.x) < largura * 0.5f && c.y > p.y - 0.2f && c.y < p.y + altura)
        {
            usada = true;
            if (GerenciadorJogo.Instancia != null) GerenciadorJogo.Instancia.ConcluirFase();
        }
    }
}
