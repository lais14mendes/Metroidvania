using UnityEngine;

// =====================================================================
//  NPC QUE ENSINA
//  Chegue perto para ler o que ele diz. Aperte E para a próxima fala.
//  Quando a lição dele estiver feita, mostra [OK] e muda a fala.
//  As falas podem ser editadas no Inspector (campo "Falas").
// =====================================================================
public class NPCMestre : MonoBehaviour
{
    public string nome = "Mestre";
    [TextArea(2, 5)] public string[] falas = new string[0];
    [TextArea(2, 5)] public string falaConcluida = "Muito bem!";
    public GerenciadorTutorial.Licao licao = GerenciadorTutorial.Licao.Nenhuma;
    [Tooltip("Distância para começar a conversa")]
    public float raio = 2.6f;

    [Header("Visual (o construtor da fase já preenche)")]
    public SpriteRenderer corpo;
    public Transform pivo;

    int indice;
    bool estavaPerto;
    int direcao = -1;
    float fase;
    RotuloMundo rotulo;
    SpriteRenderer olho;
    AnimadorSprite arte;

    void Awake()
    {
        rotulo = GetComponent<RotuloMundo>();
        if (rotulo == null) rotulo = gameObject.AddComponent<RotuloMundo>();
        if (corpo == null) corpo = GetComponentInChildren<SpriteRenderer>();
        if (pivo == null && corpo != null && corpo.transform.parent != transform) pivo = corpo.transform.parent;
        if (corpo != null)
            olho = Util2D.CriarRetangulo("Olho", corpo.transform, new Vector2(0.16f, 0.16f), new Color(0.08f, 0.08f, 0.12f), corpo.sortingOrder + 1, Vector3.zero);
        fase = Random.value * 10f;

        // Pixel art: cada mestre tem o seu desenho (escolhido pelo nome)
        string chave = ChaveDoNome(nome);
        if (corpo != null && chave != null)
        {
            arte = AnimadorSprite.Criar(pivo != null ? pivo : transform, chave, corpo.sortingOrder, corpo.sharedMaterial);
            if (arte != null)
            {
                if (pivo == null) arte.transform.localPosition = new Vector3(0f, -corpo.size.y * 0.5f, 0f);
                corpo.enabled = false;
                if (olho != null) olho.enabled = false;
            }
        }
    }

    static string ChaveDoNome(string n)
    {
        if (string.IsNullOrEmpty(n)) return null;
        string s = n.ToLowerInvariant();
        if (s.Contains("salto") || s.Contains("pulo")) return "npc_salto";
        if (s.Contains("espada")) return "npc_espada";
        if (s.Contains("parry")) return "npc_parry";
        if (s.Contains("escalada")) return "npc_escalada";
        if (s.Contains("vento") || s.Contains("dash")) return "npc_vento";
        if (s.Contains("guardi")) return "npc_guardia";
        return null;
    }

    void Update()
    {
        bool temLicao = licao != GerenciadorTutorial.Licao.Nenhuma;
        bool feita = temLicao && GerenciadorTutorial.LicaoFeita(licao);
        rotulo.texto = nome + (temLicao ? (feita ? "  [OK]" : "  [ ! ]") : "");
        rotulo.cor = feita ? new Color(0.6f, 1f, 0.65f) : new Color(1f, 0.93f, 0.55f);

        Jogador j = Jogador.Instancia;
        float distancia = j != null ? Vector2.Distance(j.Centro, transform.position) : 999f;
        bool perto = j != null && j.Vivo && distancia < raio;

        if (perto)
        {
            direcao = j.transform.position.x > transform.position.x ? 1 : -1;
            if (!estavaPerto) indice = 0;
            if (!feita && falas.Length > 0 && Controles.InteragirPressionado && !GerenciadorJogo.Pausado)
                indice = (indice + 1) % falas.Length;

            string texto = feita ? falaConcluida : (falas.Length > 0 ? falas[Mathf.Clamp(indice, 0, falas.Length - 1)] : "");
            string rodape = (!feita && falas.Length > 1) ? "E: próxima fala  (" + (indice + 1) + "/" + falas.Length + ")" : "";
            HUD.Dialogo(nome, texto, rodape, distancia);
        }
        estavaPerto = perto;

        if (arte != null)
        {
            // o desenho já respira sozinho; perto de você, ele fala
            arte.TocarOu(perto ? "falar" : "parado", "parado");
            arte.Virado = direcao < 0;
            return;
        }

        // animação de "respirar"
        fase += Time.deltaTime;
        if (pivo != null) pivo.localScale = new Vector3(1f + Mathf.Sin(fase * 2.4f) * 0.02f, 1f - Mathf.Sin(fase * 2.4f) * 0.03f, 1f);
        if (olho != null && corpo != null)
            olho.transform.localPosition = new Vector3(direcao * corpo.size.x * 0.22f, corpo.size.y * 0.22f, 0f);
    }
}
