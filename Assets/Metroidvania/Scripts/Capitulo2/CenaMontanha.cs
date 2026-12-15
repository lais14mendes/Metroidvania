using System.Collections;
using UnityEngine;

// =====================================================================
//  CAPÍTULO 2 — AS MONTANHAS DA NEVASCA (o roteiro da fase)
//   - Começo: a Friren fica no PORTÃO DO REINO (ela não pode sair dele)
//     e se despede, com o controle já na sua mão (a fala não trava nada).
//     Se você voltar até ela, ela fala de novo.
//   - Fim: a ARENA do 1º comandante, o Espectro Glacial (quem cuida
//     dela é a ArenaEspectro, no objeto "Arena do Espectro").
//  As falas ficam aqui (dá para mudar no Inspector, no objeto
//  "Montanha - Roteiro"). Quem monta a fase é o ConstrutorMontanha.
// =====================================================================
public class CenaMontanha : MonoBehaviour
{
    static readonly Color CorNomeMaga = new Color(0.55f, 0.95f, 1f);

    [Header("A Friren no portão")]
    [Tooltip("Onde a Friren fica (os pés), no vão do portão")]
    public Vector2 posicaoFriren = new Vector2(0f, 0f);
    public string nomeFriren = "Friren";
    [TextArea(1, 3)] public string despedida = "Boa sorte. Tenho certeza de que você vai conseguir.";
    [Tooltip("Por quantos segundos a despedida fica na tela (no começo)")]
    public float tempoDespedida = 5f;
    [Tooltip("Voltando até aqui perto dela, ela fala de novo")]
    public float distanciaFala = 4f;

    Jogador j;
    Transform frirenT;
    AnimadorSprite friren;
    RotuloMundo rotulo;
    float tempoFala = -1f, segurarFala;

    void Start()
    {
        j = Jogador.Instancia;
        CriarFriren();
        StartCoroutine(Despedida());
    }

    void CriarFriren()
    {
        GameObject go = new GameObject("Friren (no portão)");
        go.transform.position = new Vector3(posicaoFriren.x, posicaoFriren.y, 0f);
        frirenT = go.transform;
        friren = AnimadorSprite.Criar(frirenT, "maga", 18, GerenciadorEfeitos.MaterialPadrao);
        if (friren == null)
            Util2D.CriarRetangulo("Friren (sem arte)", frirenT, new Vector2(0.7f, 1.4f), new Color(0.2f, 0.35f, 0.65f), 18, new Vector3(0f, 0.7f, 0f));
        rotulo = go.AddComponent<RotuloMundo>();
        rotulo.texto = nomeFriren;
        rotulo.deslocamento = new Vector2(0f, 1.75f);
        rotulo.cor = CorNomeMaga;
        rotulo.tamanho = 0.85f;
    }

    // A despedida: com o controle na mão (só mostra a fala, letra por letra)
    IEnumerator Despedida()
    {
        yield return new WaitForSeconds(1.4f);       // deixa aparecer o nome da fase primeiro
        tempoFala = 0f;
        if (friren != null) friren.TocarOu("acenar", "parado", true);
        float t = 0f;
        while (t < tempoDespedida)
        {
            t += Time.deltaTime;
            yield return null;
        }
        tempoFala = -1f;
        if (friren != null) friren.TocarOu("parado", "parado");
    }

    void Update()
    {
        if (j == null) j = Jogador.Instancia;
        if (j == null) return;
        // a Friren olha para a heroína
        if (friren != null && frirenT != null) friren.Virado = j.transform.position.x < frirenT.position.x;

        // a fala (no começo, ou quando você volta até ela)
        bool perto = frirenT != null && Mathf.Abs(j.transform.position.x - frirenT.position.x) < distanciaFala;
        if (tempoFala >= 0f || perto)
        {
            if (tempoFala < 0f && perto)
            {
                segurarFala += Time.deltaTime;
                if (friren != null && friren.Atual == "parado") friren.TocarOu("falar", "parado");
            }
            float t = tempoFala >= 0f ? (tempoFala += Time.deltaTime) : segurarFala;
            int letras = Mathf.Min(despedida.Length, Mathf.FloorToInt(t * 30f));
            string mostrar = letras >= despedida.Length ? despedida
                           : despedida.Substring(0, letras) + "<color=#00000000>" + despedida.Substring(letras) + "</color>";
            if (!GerenciadorJogo.Pausado) HUD.DialogoCena(nomeFriren, mostrar, "", CorNomeMaga);
        }
        else
        {
            segurarFala = 0f;
            if (friren != null && friren.Atual == "falar") friren.TocarOu("parado", "parado");
        }
    }
}
