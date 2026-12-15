using UnityEngine;

// Faz objetos (ex.: inimigos) APARECEREM quando o jogador passa de um ponto.
// Usado logo depois do treino: "Inimigos!"
public class AtivarAoPassar : MonoBehaviour
{
    [Tooltip("Quando o jogador passar deste X, os objetos aparecem")]
    public float xGatilho = 53f;
    public GameObject[] objetos = new GameObject[0];
    public string mensagem = "";

    bool feito;

    void Start()
    {
        foreach (GameObject o in objetos)
            if (o != null) o.SetActive(false);
    }

    void Update()
    {
        if (feito) return;
        Jogador j = Jogador.Instancia;
        if (j == null || j.transform.position.x < xGatilho) return;

        feito = true;
        foreach (GameObject o in objetos)
        {
            if (o == null) continue;
            o.SetActive(true);
            GerenciadorEfeitos.Particulas(o.transform.position, new Color(0.9f, 0.3f, 0.35f), 18, 6f, 0.18f, 8f, 0.6f);
            HUD.Texto((Vector2)o.transform.position + Vector2.up * 1.2f, "!", new Color(1f, 0.4f, 0.4f), 1.6f, 0.9f);
        }
        GerenciadorAudio.Tocar(Som.Surgir, 1f, 0f);
        CameraSeguir.Tremer(0.2f, 0.25f);
        if (!string.IsNullOrEmpty(mensagem)) HUD.MostrarMensagem(mensagem, null, 2f, new Color(1f, 0.55f, 0.5f));
    }
}
