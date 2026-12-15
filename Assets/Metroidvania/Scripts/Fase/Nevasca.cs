using UnityEngine;

// =====================================================================
//  NEVASCA: flocos de neve caindo na frente da câmera (3 camadas: longe,
//  no meio e perto). O vento das ZonaDeVento empurra a neve: nas
//  rajadas os flocos viram riscos voando de lado. Fica preso na câmera
//  (os flocos que saem da tela voltam do outro lado). Dentro dos
//  "abrigos" (túneis e a caverna) não neva.
// =====================================================================
public class Nevasca : MonoBehaviour
{
    [Tooltip("Quantos flocos (no total)")]
    public int quantidade = 170;
    [Tooltip("Vento que sempre sopra (blocos/s; negativo = para a esquerda)")]
    public float ventoBase = -1.2f;
    [Tooltip("Quanto o vento das zonas aparece na neve (a neve exagera um pouco, para dar para ver as rajadas)")]
    public float exagero = 1.6f;
    public Color cor = new Color(0.94f, 0.97f, 1f);
    [Range(0f, 1f)] public float intensidade = 1f;
    [Tooltip("Lugares cobertos (túneis, cavernas): ali dentro não neva (x, y = canto de baixo/esquerda)")]
    public Rect[] abrigos;

    class Floco
    {
        public Transform t;
        public SpriteRenderer sr;
        public Vector2 pos;           // relativa ao centro da câmera
        public float queda, tamanho, fase, camada;
    }

    Floco[] flocos;
    Camera cam;
    Vector3 camAntes;
    float ventoSuave;

    void Start()
    {
        cam = Camera.main;
        if (cam == null) return;
        camAntes = cam.transform.position;
        flocos = new Floco[Mathf.Max(0, quantidade)];
        Sprite sp = GerenciadorEfeitos.SpritePadrao;
        Material mat = GerenciadorEfeitos.MaterialPadrao;
        for (int i = 0; i < flocos.Length; i++)
        {
            Floco f = new Floco();
            GameObject go = new GameObject("Floco");
            go.transform.SetParent(transform, false);
            f.t = go.transform;
            f.sr = go.AddComponent<SpriteRenderer>();
            f.sr.sprite = sp;
            if (mat != null) f.sr.sharedMaterial = mat;
            float r = Random.value;
            f.camada = r < 0.45f ? 0f : (r < 0.85f ? 1f : 2f);          // 0 = longe | 1 = meio | 2 = perto
            f.sr.sortingOrder = f.camada < 0.5f ? -12 : (f.camada < 1.5f ? 28 : 46);
            f.tamanho = f.camada < 0.5f ? Random.Range(0.05f, 0.08f) : (f.camada < 1.5f ? Random.Range(0.08f, 0.12f) : Random.Range(0.13f, 0.2f));
            f.queda = f.camada < 0.5f ? Random.Range(0.8f, 1.4f) : (f.camada < 1.5f ? Random.Range(1.5f, 2.4f) : Random.Range(2.6f, 3.6f));
            f.fase = Random.value * 10f;
            f.pos = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f));   // espalha na primeira atualização
            flocos[i] = f;
        }
        Espalhar();
    }

    bool Abrigado(Vector2 p)
    {
        if (abrigos == null) return false;
        for (int i = 0; i < abrigos.Length; i++)
            if (abrigos[i].Contains(p)) return true;
        return false;
    }

    void Espalhar()
    {
        float meiaA = cam.orthographicSize + 1f, meiaL = meiaA * cam.aspect + 1f;
        foreach (Floco f in flocos) f.pos = new Vector2(f.pos.x * meiaL, f.pos.y * meiaA);
    }

    void LateUpdate()
    {
        if (cam == null || flocos == null) return;
        float dt = Time.deltaTime;
        Vector3 c = cam.transform.position;
        Vector3 andou = c - camAntes;
        camAntes = c;
        // a câmera pulou (renasceu longe): espalha de novo
        if (andou.sqrMagnitude > 25f) { foreach (Floco f in flocos) f.pos = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)); Espalhar(); }

        float alvoVento = ventoBase + ZonaDeVento.ForcaEm(new Vector2(c.x, c.y)) * exagero;
        ventoSuave = Mathf.Lerp(ventoSuave, alvoVento, 1f - Mathf.Exp(-3f * dt));
        float meiaA = cam.orthographicSize + 1f, meiaL = meiaA * cam.aspect + 1f;
        float risco = Mathf.Clamp01((Mathf.Abs(ventoSuave) - 3f) / 6f);    // vento forte: os flocos esticam

        for (int i = 0; i < flocos.Length; i++)
        {
            Floco f = flocos[i];
            f.fase += dt;
            float k = 0.45f + 0.3f * f.camada;                       // longe = mexe menos (parallax)
            float balanco = Mathf.Sin(f.fase * (1.3f + f.camada * 0.4f)) * 0.5f;
            f.pos.x += (ventoSuave * k + balanco) * dt - andou.x * (1f - k) * 0.6f;
            f.pos.y += -f.queda * dt - andou.y * (1f - k) * 0.6f;
            if (f.pos.x < -meiaL) f.pos.x += 2f * meiaL;
            else if (f.pos.x > meiaL) f.pos.x -= 2f * meiaL;
            if (f.pos.y < -meiaA)
            {
                f.pos.y += 2f * meiaA;
                f.pos.x = Random.Range(-meiaL, meiaL);
            }
            else if (f.pos.y > meiaA) f.pos.y -= 2f * meiaA;
            Vector2 mundo = new Vector2(c.x + f.pos.x, c.y + f.pos.y);
            bool ligado = i < flocos.Length * intensidade && !Abrigado(mundo);
            f.sr.enabled = ligado;
            if (!ligado) continue;
            f.t.position = new Vector3(mundo.x, mundo.y, 0f);
            float esticar = 1f + risco * (2f + 3f * f.camada);
            f.t.localScale = new Vector3(f.tamanho * esticar, f.tamanho, 1f);
            float a = f.camada < 0.5f ? 0.45f : (f.camada < 1.5f ? 0.75f : 0.9f);
            f.sr.color = new Color(cor.r, cor.g, cor.b, a * (1f - risco * 0.25f));
        }
    }
}
