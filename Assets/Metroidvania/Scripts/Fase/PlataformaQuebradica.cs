using UnityEngine;

// =====================================================================
//  PLATAFORMA QUE QUEBRA
//  Pisou: ela treme por um instante e cai. Depois de um tempo, volta.
// =====================================================================
[RequireComponent(typeof(BoxCollider2D))]
public class PlataformaQuebradica : MonoBehaviour
{
    public float tempoAteCair = 0.55f;
    public float tempoParaVoltar = 2.5f;
    [Tooltip("A parte visual (fica num objeto filho, para tremer sem mexer na colisão)")]
    public Transform visual;
    [Tooltip("Cor das pedrinhas quando cai (alfa 0 = usa a cor do desenho)")]
    public Color corDetritos = new Color(0f, 0f, 0f, 0f);

    enum Estado { Firme, Tremendo, Caida }
    Estado estado = Estado.Firme;
    BoxCollider2D col;
    SpriteRenderer[] partes;
    Bounds area;
    Vector3 posVisual;
    float timer;

    void Awake()
    {
        col = GetComponent<BoxCollider2D>();
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        partes = GetComponentsInChildren<SpriteRenderer>(true);
        if (visual != null) posVisual = visual.localPosition;
        // área calculada pela posição (vale mesmo com a colisão desligada)
        area = new Bounds(transform.position + new Vector3(col.offset.x, col.offset.y, 0f), new Vector3(col.size.x, col.size.y, 0f));
    }

    void Update()
    {
        float dt = Time.deltaTime;
        switch (estado)
        {
            case Estado.Firme:
                if (JogadorEmCima())
                {
                    estado = Estado.Tremendo;
                    timer = tempoAteCair;
                    GerenciadorAudio.Tocar(Som.Quebrar, 0.35f, 0.1f);
                }
                break;

            case Estado.Tremendo:
                timer -= dt;
                if (visual != null)
                    visual.localPosition = posVisual + new Vector3(Random.Range(-0.05f, 0.05f), Random.Range(-0.03f, 0.03f), 0f);
                if (timer <= 0f) Cair();
                break;

            case Estado.Caida:
                timer -= dt;
                if (timer <= 0f && !JogadorDentro()) Voltar();
                break;
        }
    }

    bool JogadorEmCima()
    {
        Jogador j = Jogador.Instancia;
        if (j == null || !j.Vivo || !j.NoChao) return false;
        Bounds p = j.Limites;
        return p.max.x > area.min.x + 0.05f && p.min.x < area.max.x - 0.05f && Mathf.Abs(p.min.y - area.max.y) < 0.15f;
    }

    bool JogadorDentro()
    {
        Jogador j = Jogador.Instancia;
        return j != null && Util2D.Sobrepoe(area, j.Limites, 0.05f);
    }

    void Cair()
    {
        estado = Estado.Caida;
        timer = tempoParaVoltar;
        col.enabled = false;
        Color cor = corDetritos.a > 0f ? corDetritos : (partes.Length > 0 ? partes[0].color : Color.gray);
        for (int i = 0; i < partes.Length; i++) partes[i].enabled = false;
        if (visual != null) visual.localPosition = posVisual;
        GerenciadorEfeitos.Particulas(area.center, cor, 16, 4f, 0.2f, 18f, 0.7f);
        GerenciadorAudio.Tocar(Som.Quebrar, 0.8f, 0.1f);
    }

    void Voltar()
    {
        estado = Estado.Firme;
        col.enabled = true;
        for (int i = 0; i < partes.Length; i++) partes[i].enabled = true;
        GerenciadorEfeitos.Particulas(area.center, new Color(1f, 1f, 1f, 0.6f), 8, 2f, 0.12f, 0f, 0.4f);
    }
}
