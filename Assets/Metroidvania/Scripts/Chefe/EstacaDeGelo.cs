using UnityEngine;

// =====================================================================
//  ESTACA DE GELO (o Espectro Glacial)
//  Primeiro uma rachadura acende no chão (com brilho VERMELHO: não dá
//  parry), depois as estacas saem do chão de uma vez, ficam um instante
//  e se quebram. Pule por cima ou passe com o DASH (invencível).
//  CriarGrande = os cristais enormes da verdadeira forma (fase 3).
// =====================================================================
public class EstacaDeGelo : MonoBehaviour
{
    static readonly Color Vermelho = new Color(1f, 0.18f, 0.15f);
    static readonly Color CorGelo = new Color(0.65f, 0.88f, 1f);

    enum Estado { Aviso, Subindo, DePe, Quebrando }
    Estado estado = Estado.Aviso;
    AnimadorSprite arte;
    SpriteRenderer reserva;
    float t, aviso, dePe, escala = 1f;
    int dano = 2;
    bool somTocado, grande;

    // tamanho da área que machuca (a estaca inteira, em pé)
    float Largura { get { return grande ? 1.35f : 1.0f; } }
    float Altura { get { return grande ? 2.9f : 2.05f; } }
    string Nome(string n) { return grande ? n.Replace("estaca", "estaca3") : n; }

    // os cristais enormes da fase 3 (o aviso é o mesmo; o cristal que sai é o grande)
    public static EstacaDeGelo CriarGrande(Vector2 noChao, float aviso, float dePe, int dano)
    {
        EstacaDeGelo e = Criar(noChao, aviso, dePe, dano, 1f);
        e.grande = true;
        if (e.arte != null) e.arte.transform.localScale = new Vector3(1.35f, 1f, 1f);   // o aviso (a rachadura) mais largo
        return e;
    }

    public static EstacaDeGelo Criar(Vector2 noChao, float aviso, float dePe, int dano, float escala = 1f)
    {
        GameObject go = new GameObject("Estaca de Gelo");
        go.transform.position = new Vector3(noChao.x, noChao.y, 0f);
        EstacaDeGelo e = go.AddComponent<EstacaDeGelo>();
        e.aviso = Mathf.Max(0.05f, aviso);
        e.dePe = Mathf.Max(0.05f, dePe);
        e.dano = dano;
        e.escala = escala;
        go.transform.localScale = new Vector3(escala, escala, 1f);
        e.arte = AnimadorSprite.Criar(go.transform, "espectro_fx", 24, GerenciadorEfeitos.MaterialPadrao);
        if (e.arte != null) e.arte.Tocar("estacaAviso", true);
        else e.reserva = Util2D.CriarRetangulo("Visual", go.transform, new Vector2(e.Largura, 0.12f), Vermelho, 24, new Vector3(0f, 0.06f, 0f));
        return e;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        t += dt;
        float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 30f);
        switch (estado)
        {
            case Estado.Aviso:
                if (arte != null)
                {
                    arte.Cor = Color.Lerp(new Color(1f, 0.6f, 0.55f), new Color(1f, 0.3f, 0.25f), pulso);
                    arte.Contorno(new Color(Vermelho.r, Vermelho.g, Vermelho.b, 0.25f + 0.25f * pulso));
                }
                if (reserva != null) reserva.color = Color.Lerp(Vermelho, Color.white, pulso * 0.4f);
                if (Random.value < dt * 14f)
                    GerenciadorEfeitos.Particulas((Vector2)transform.position + new Vector2(Random.Range(-0.45f, 0.45f) * escala, 0.05f),
                                                  Color.Lerp(CorGelo, Vermelho, 0.5f), 1, 2f, 0.08f, 6f, 0.3f, Vector2.up, 50f);
                if (t >= aviso)
                {
                    estado = Estado.Subindo;
                    t = 0f;
                    if (arte != null)
                    {
                        arte.Contorno(Color.clear);
                        arte.Cor = Color.white;
                        if (grande && arte.TrocarPersonagem("espectro3_fx")) arte.transform.localScale = Vector3.one;
                        arte.Tocar(Nome("estacaSubir"), true);
                    }
                    if (reserva != null)
                    {
                        reserva.color = CorGelo;
                        reserva.transform.localScale = new Vector3(1f, Altura / 0.12f, 1f);
                        reserva.transform.localPosition = new Vector3(0f, Altura * 0.5f, 0f);
                    }
                    if (!somTocado)
                    {
                        somTocado = true;
                        GerenciadorAudio.Tocar(Som.Estaca, 0.75f, 0.12f);
                    }
                    GerenciadorEfeitos.Particulas((Vector2)transform.position + Vector2.up * 0.2f, Color.white, 10, 6f, 0.1f, 10f, 0.4f, Vector2.up, 120f);
                    CameraSeguir.Tremer(0.12f, 0.1f);
                }
                break;
            case Estado.Subindo:
                Machucar(Mathf.Clamp01(t / 0.13f));
                if (arte == null || arte.Terminou)
                {
                    estado = Estado.DePe;
                    t = 0f;
                    if (arte != null) arte.Tocar(Nome("estaca"), true);
                }
                break;
            case Estado.DePe:
                Machucar(1f);
                if (t >= dePe)
                {
                    estado = Estado.Quebrando;
                    t = 0f;
                    if (arte != null) arte.Tocar(Nome("estacaQuebrar"), true);
                    else if (reserva != null) reserva.enabled = false;
                    GerenciadorAudio.Tocar(Som.GeloQuebra, 0.35f, 0.15f);
                }
                break;
            case Estado.Quebrando:
                if (arte == null || arte.Terminou || t > 1.2f) Destroy(gameObject);
                break;
        }
    }

    void Machucar(float altura)
    {
        Jogador j = Jogador.Instancia;
        if (j == null || !j.Vivo) return;
        float h = Altura * escala * Mathf.Max(0.3f, altura);
        Bounds area = new Bounds(transform.position + new Vector3(0f, h * 0.5f, 0f), new Vector3(Largura * escala, h, 0.1f));
        if (!Util2D.Sobrepoe(area, j.Limites, -0.06f)) return;
        InfoDano info = new InfoDano();
        info.dano = dano;
        info.origem = (Vector2)transform.position + new Vector2(0f, 0.3f);
        info.empurrao = 9f;
        info.podeAparar = false;
        info.vermelho = true;
        j.ReceberDano(info);
    }

    // a luta reiniciou: some na hora
    public void Sumir()
    {
        Destroy(gameObject);
    }
}
