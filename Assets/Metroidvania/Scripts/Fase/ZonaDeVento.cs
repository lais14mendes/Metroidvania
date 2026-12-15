using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  ZONA DE VENTO (Montanhas da Nevasca)
//  Dentro da área, o vento empurra a heroína para o lado (o Jogador
//  soma o vento na velocidade: contra ele anda devagar, parada ela é
//  arrastada, e os pulos ficam tortos). De tempos em tempos vem uma
//  RAJADA mais forte: a neve acelera e o vento assobia um pouco antes.
//  Nas bordas da área o vento vai enfraquecendo (sem tranco).
// =====================================================================
public class ZonaDeVento : MonoBehaviour
{
    static readonly List<ZonaDeVento> zonas = new List<ZonaDeVento>();

    [Tooltip("Velocidade do vento (blocos por segundo). Negativo = sopra para a ESQUERDA")]
    public float forca = -3f;
    [Tooltip("Quanto a rajada soma no pico (mesmo sentido do vento). 0 = vento constante")]
    public float rajada = 3f;
    [Tooltip("Segundos de uma rajada até a outra")]
    public float periodo = 4f;
    [Tooltip("Atraso da primeira rajada (para as zonas não soprarem todas juntas)")]
    public float atraso = 0f;
    [Tooltip("Tamanho da área (o centro é a posição do objeto)")]
    public Vector2 tamanho = new Vector2(20f, 12f);
    [Tooltip("Nas bordas, o vento enfraquece nesta distância")]
    public float bordaSuave = 1.5f;

    float relogio;
    bool tocouRajada;

    // O vento agora (com a rajada), sem contar a borda
    public float ForcaAgora { get { return forca + Mathf.Sign(forca == 0f ? 1f : forca) * rajada * Rajada(); } }
    public Bounds Area { get { return new Bounds(transform.position, new Vector3(tamanho.x, tamanho.y, 10f)); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Zerar()
    {
        zonas.Clear();
    }

    void OnEnable()
    {
        if (!zonas.Contains(this)) zonas.Add(this);
        relogio = -atraso;
    }

    void OnDisable()
    {
        zonas.Remove(this);
    }

    void Update()
    {
        relogio += Time.deltaTime;
        // o assobio da rajada (só se a heroína estiver dentro)
        float u = Fase();
        if (u < 0.05f && !tocouRajada && rajada > 0.1f)
        {
            tocouRajada = true;
            Jogador j = Jogador.Instancia;
            if (j != null && Peso(j.Centro) > 0.3f) GerenciadorAudio.Tocar(Som.Vento, 0.75f, 0.08f);
        }
        else if (u > 0.5f) tocouRajada = false;
    }

    // 0 a 1 dentro do ciclo de uma rajada
    float Fase()
    {
        if (periodo <= 0.01f || relogio < 0f) return 0.99f;
        return (relogio % periodo) / periodo;
    }

    // Força da rajada (0 a 1): sobe e desce suave no começo de cada ciclo
    float Rajada()
    {
        if (rajada <= 0f || relogio < 0f) return 0f;
        float u = Fase();
        const float duracao = 0.4f;
        if (u > duracao) return 0f;
        float s = Mathf.Sin(Mathf.PI * u / duracao);
        return s * s;
    }

    // 0 (fora) a 1 (bem dentro): o vento enfraquece perto das bordas
    float Peso(Vector2 p)
    {
        Bounds b = Area;
        float dx = Mathf.Min(p.x - b.min.x, b.max.x - p.x);
        float dy = Mathf.Min(p.y - b.min.y, b.max.y - p.y);
        float d = Mathf.Min(dx, dy);
        if (d <= 0f) return 0f;
        return bordaSuave <= 0.01f ? 1f : Mathf.Clamp01(d / bordaSuave);
    }

    // Vento (blocos/s) num ponto do mundo: soma todas as zonas
    public static float ForcaEm(Vector2 p)
    {
        float total = 0f;
        for (int i = 0; i < zonas.Count; i++)
        {
            ZonaDeVento z = zonas[i];
            if (z == null) continue;
            float w = z.Peso(p);
            if (w > 0f) total += z.ForcaAgora * w;
        }
        return total;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.6f, 0.85f, 1f, 0.35f);
        Gizmos.DrawWireCube(transform.position, new Vector3(tamanho.x, tamanho.y, 0f));
    }
#endif
}
