using UnityEngine;

// =====================================================================
//  SOM AMBIENTE (em loop)
//   FonteTermal: a água borbulhando na fonte termal. Fica mais alto
//                quanto mais perto a heroína está (só a distância na
//                horizontal conta).
//   Vento:       o vento uivando nas Montanhas da Nevasca. Toca em todo
//                lugar e fica mais forte (e mais agudo) quando o vento
//                bate na heroína (zonas de vento e rajadas).
//  Para junto com a pausa.
// =====================================================================
public class SomAmbiente : MonoBehaviour
{
    public enum Tipo { FonteTermal, Vento }
    public Tipo tipo = Tipo.FonteTermal;

    [Tooltip("Daqui para longe não se ouve nada (em blocos). Só na fonte termal")]
    public float alcance = 14f;
    [Tooltip("Daqui para perto o volume é o máximo. Só na fonte termal")]
    public float perto = 3f;
    [Range(0f, 1f)] public float volume = 0.55f;

    AudioSource fonte;
    bool pausado;
    float forcaSuave;

    void Start()
    {
        fonte = gameObject.AddComponent<AudioSource>();
        fonte.playOnAwake = false;
        fonte.loop = true;
        fonte.spatialBlend = 0f;
        fonte.clip = tipo == Tipo.Vento ? SonsProcedurais.AmbienteVento() : SonsProcedurais.AmbienteFonteTermal();
        fonte.volume = 0f;
        fonte.Play();
    }

    void Update()
    {
        if (fonte == null) return;
        if (GerenciadorJogo.Pausado && fonte.isPlaying) { fonte.Pause(); pausado = true; }
        else if (!GerenciadorJogo.Pausado && pausado) { fonte.UnPause(); pausado = false; }
        Jogador j = Jogador.Instancia;
        float geral = GerenciadorAudio.Instancia != null ? GerenciadorAudio.Instancia.volumeEfeitos : 0.8f;
        if (tipo == Tipo.Vento)
        {
            float forca = j != null ? Mathf.Clamp01(Mathf.Abs(j.Vento) / 6f) : 0f;
            forcaSuave = Mathf.Lerp(forcaSuave, forca, 1f - Mathf.Exp(-2.5f * Time.deltaTime));
            fonte.volume = volume * (0.45f + 0.55f * forcaSuave) * geral;
            fonte.pitch = 0.92f + 0.22f * forcaSuave;
            return;
        }
        float d = j != null ? Mathf.Abs(j.transform.position.x - transform.position.x) : alcance;
        float k = 1f - Mathf.Clamp01((d - perto) / Mathf.Max(0.01f, alcance - perto));
        fonte.volume = volume * k * k * geral;
    }
}
