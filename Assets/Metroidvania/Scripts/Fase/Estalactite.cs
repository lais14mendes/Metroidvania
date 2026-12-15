using UnityEngine;

// =====================================================================
//  ESTALACTITE DE GELO (cavernas das Montanhas da Nevasca)
//  Fica pendurada no teto. Quando a heroína passa embaixo, ela TREME
//  um instante (o aviso) e CAI. Machuca quem estiver embaixo e se
//  quebra no chão. Depois de um tempo, uma nova se forma no teto.
//  A posição do objeto = o ponto do teto onde ela está presa.
// =====================================================================
public class Estalactite : MonoBehaviour
{
    [Tooltip("O desenho (o construtor já preenche)")]
    public SpriteRenderer visual;
    public Vector2 tamanho = new Vector2(0.5f, 1.2f);
    [Tooltip("Quão perto (na horizontal) a heroína precisa passar para ela cair")]
    public float alcanceX = 1.4f;
    public float alcanceY = 10f;
    [Tooltip("Tempo tremendo antes de cair (o aviso)")]
    public float tempoTremer = 0.45f;
    public float gravidade = 45f;
    public int dano = 1;
    [Tooltip("Segundos até uma nova se formar no teto")]
    public float voltaEm = 5f;

    enum Estado { Pendurada, Tremendo, Caindo, Quebrada, Crescendo }
    Estado estado;
    Vector3 inicio;
    float t, vy;
    int mascaraChao;
    static readonly Color CorGelo = new Color(0.78f, 0.92f, 1f);

    void Awake()
    {
        inicio = transform.position;
        mascaraChao = Util2D.MascaraDaCamada("Chao", 1);
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
    }

    void Start()
    {
        if (visual != null && ArteCenario.Aplicar(visual, "estalactite6", SpriteDrawMode.Simple))
        {
            visual.color = Color.white;
            visual.transform.localPosition = Vector3.zero;      // o desenho já tem o pivô na ponta de cima
        }
    }

    // Caixa que machuca (da base no teto até a ponta)
    Bounds Caixa()
    {
        Vector3 p = transform.position;
        return new Bounds(new Vector3(p.x, p.y - tamanho.y * 0.5f, 0f), new Vector3(tamanho.x, tamanho.y, 1f));
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        t += dt;
        Jogador j = Jogador.Instancia;
        switch (estado)
        {
            case Estado.Pendurada:
                if (j != null && j.Vivo && Mathf.Abs(j.Centro.x - inicio.x) < alcanceX && j.Centro.y < inicio.y && j.Centro.y > inicio.y - alcanceY
                    && Physics2D.Linecast(new Vector2(inicio.x, inicio.y - tamanho.y - 0.05f), j.Centro, mascaraChao).collider == null)
                {
                    estado = Estado.Tremendo;
                    t = 0f;
                    GerenciadorAudio.Tocar(Som.Rachar, 0.5f, 0.1f);
                    GerenciadorEfeitos.Particulas(new Vector2(inicio.x, inicio.y - 0.1f), CorGelo, 4, 1.2f, 0.08f, 8f, 0.4f, Vector2.down, 60f);
                }
                break;

            case Estado.Tremendo:
                transform.position = inicio + new Vector3(Mathf.Sin(t * 70f) * 0.06f, 0f, 0f);
                if (t >= tempoTremer)
                {
                    estado = Estado.Caindo;
                    transform.position = inicio;
                    vy = 0f;
                }
                break;

            case Estado.Caindo:
                vy -= gravidade * dt;
                transform.position += new Vector3(0f, vy * dt, 0f);
                Bounds b = Caixa();
                if (j != null && j.Vivo && Util2D.Sobrepoe(b, j.Limites, -0.05f))
                {
                    InfoDano info = new InfoDano();
                    info.dano = dano;
                    info.origem = new Vector2(b.center.x, b.max.y);
                    info.empurrao = 6f;
                    info.podeAparar = false;
                    j.ReceberDano(info);
                    Quebrar();
                    break;
                }
                // bateu no chão (a ponta)
                Vector2 ponta = new Vector2(b.center.x, b.min.y);
                if (Physics2D.OverlapBox(ponta, new Vector2(tamanho.x * 0.5f, 0.12f), 0f, mascaraChao) != null || transform.position.y < inicio.y - 40f)
                    Quebrar();
                break;

            case Estado.Quebrada:
                if (t >= voltaEm)
                {
                    estado = Estado.Crescendo;
                    t = 0f;
                    transform.position = inicio;
                    transform.localScale = new Vector3(1f, 0.05f, 1f);
                    if (visual != null) visual.enabled = true;
                }
                break;

            case Estado.Crescendo:
                float k = Mathf.Clamp01(t / 1.2f);
                transform.localScale = new Vector3(1f, Mathf.Max(0.05f, k), 1f);
                if (k >= 1f) estado = Estado.Pendurada;
                break;
        }
    }

    void Quebrar()
    {
        Bounds b = Caixa();
        Vector2 ponta = new Vector2(b.center.x, b.min.y + 0.1f);
        GerenciadorEfeitos.Particulas(ponta, CorGelo, 12, 6f, 0.12f, 18f, 0.5f, Vector2.up, 150f);
        GerenciadorEfeitos.Particulas(ponta, Color.white, 6, 4f, 0.08f, 14f, 0.35f, Vector2.up, 120f);
        GerenciadorAudio.Tocar(Som.GeloQuebra, 0.6f, 0.1f);
        CameraSeguir.Tremer(0.12f, 0.12f);
        if (visual != null) visual.enabled = false;
        estado = Estado.Quebrada;
        t = 0f;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.7f, 0.9f, 1f, 0.6f);
        Vector3 p = Application.isPlaying ? inicio : transform.position;
        Gizmos.DrawWireCube(new Vector3(p.x, p.y - tamanho.y * 0.5f, 0f), new Vector3(tamanho.x, tamanho.y, 0f));
    }
#endif
}
