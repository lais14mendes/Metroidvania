using UnityEngine;

// =====================================================================
//  PROJÉTEIS DE GELO DO ESPECTRO GLACIAL (o 1º comandante)
//   Lanca ..... a LANÇA DE GELO: nasce em cima da garra dele, mira em
//               você e voa reto. AMARELA = dá PARRY: o parry devolve a
//               lança direto nele (3 de dano).
//   Cristal ... os CRISTAIS FLUTUANTES (fase 2): giram em volta dele e
//               são atirados um por um. Também AMARELOS: o parry devolve.
//  As artes (recortadas da arte de conceito) apontam para a DIREITA:
//  aqui o objeto só gira para onde o tiro vai.
// =====================================================================
public class ProjetilGelo : MonoBehaviour, IAparavel
{
    public enum Tipo { Lanca, Cristal, Lanca3 }     // Lanca3 = a lança cristalina da verdadeira forma (fase 3, maior)

    static readonly Color Amarelo = new Color(1f, 0.85f, 0.2f);
    static readonly Color CorRefletida = new Color(0.5f, 0.95f, 1f);
    static readonly Color CorGelo = new Color(0.62f, 0.86f, 1f);

    public Tipo tipo;
    public bool forte;              // fase 2: maior e mais rápida
    public int dano = 1;
    public int danoRefletido = 3;

    enum Estado { Segurando, Voando, Acertou, Refletida, Fim }
    Estado estado = Estado.Segurando;
    ChefeEspectro dono;
    AnimadorSprite arte;
    SpriteRenderer reserva;         // sem a arte: um losango azul
    Vector2 velocidade;
    float angulo = 90f, anguloAlvo = 90f, esperaSumir, vida = 6f, timerRastro;
    bool pronta;
    int mascaraChao;

    // o que a arena precisa saber (a lança da entrada)
    public bool FoiRefletida { get; private set; }
    public bool AcertouJogador { get; private set; }
    public bool Terminou { get { return estado == Estado.Fim; } }
    public bool Voando { get { return estado == Estado.Voando || estado == Estado.Refletida; } }

    // tamanho da arte "pronta" (a lança na mão: o pivô é o meio dela)
    bool EhLanca { get { return tipo != Tipo.Cristal; } }
    float MeioComprimento { get { return tipo == Tipo.Lanca3 ? 1.0f : tipo == Tipo.Lanca ? (forte ? 0.7f : 0.6f) : 0.3f; } }
    float Raio { get { return tipo == Tipo.Lanca3 ? 0.32f : tipo == Tipo.Lanca ? 0.26f : 0.22f; } }
    string Arte(string lanca, string lanca3, string cristal)
    {
        return tipo == Tipo.Lanca3 ? lanca3 : tipo == Tipo.Lanca ? lanca : cristal;
    }

    public static ProjetilGelo Criar(ChefeEspectro dono, Tipo tipo, bool forte, Vector2 posicao, float angulo)
    {
        GameObject go = new GameObject(tipo == Tipo.Lanca3 ? "Lanca Cristalina" : tipo == Tipo.Lanca ? "Lanca de Gelo" : "Cristal de Gelo");
        go.transform.position = new Vector3(posicao.x, posicao.y, 0f);
        ProjetilGelo p = go.AddComponent<ProjetilGelo>();
        p.dono = dono;
        p.tipo = tipo;
        p.forte = forte;
        p.angulo = p.anguloAlvo = angulo;
        if (dono != null)
        {
            p.dano = dono.danoAmarelo;
            p.danoRefletido = tipo == Tipo.Lanca3 ? dono.danoLancaRefletida + 1 : tipo == Tipo.Lanca ? dono.danoLancaRefletida : dono.danoCristalRefletido;
        }
        p.mascaraChao = Util2D.MascaraDaCamada("Chao", 1);
        p.arte = AnimadorSprite.Criar(go.transform, tipo == Tipo.Lanca3 ? "espectro3_fx" : "espectro_fx", 31, GerenciadorEfeitos.MaterialPadrao);
        if (p.arte != null)
        {
            p.arte.Tocar(p.Arte("lancaSurgir", "lanca3Surgir", "cristalSurgir"), true);
            if (forte && tipo == Tipo.Lanca) p.arte.transform.localScale = Vector3.one * 1.15f;
        }
        else
        {
            Vector2 tam = tipo == Tipo.Lanca3 ? new Vector2(1.9f, 0.26f) : tipo == Tipo.Lanca ? new Vector2(1.2f, 0.18f) : new Vector2(0.6f, 0.24f);
            p.reserva = Util2D.CriarRetangulo("Visual", go.transform, tam, CorGelo, 31, Vector3.zero);
        }
        go.transform.rotation = Quaternion.Euler(0f, 0f, angulo);
        GerenciadorEfeitos.Particulas(posicao, CorGelo, 8, 2.5f, 0.1f, -1f, 0.4f);
        GerenciadorAudio.Tocar(p.EhLanca ? Som.Carregar : Som.Cristal, p.EhLanca ? 0.55f : 0.5f, 0.08f);
        return p;
    }

    // Enquanto ele segura: a lança fica no ponto (em cima da garra) e vai virando para o alvo
    public void Segurar(Vector2 posicao, float anguloMira)
    {
        if (estado != Estado.Segurando) return;
        transform.position = new Vector3(posicao.x, posicao.y, 0f);
        anguloAlvo = anguloMira;
    }

    // Solta: voa reto em direção ao alvo
    public void Lancar(Vector2 alvo, float rapidez)
    {
        if (estado != Estado.Segurando) return;
        Vector2 pos = transform.position;
        Vector2 dir = alvo - pos;
        if (dir.sqrMagnitude < 0.0001f) dir = new Vector2(Mathf.Cos(angulo * Mathf.Deg2Rad), Mathf.Sin(angulo * Mathf.Deg2Rad));
        dir.Normalize();
        velocidade = dir * rapidez;
        angulo = anguloAlvo = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        // a arte do voo tem o pivô na ponta: anda meia lança para a frente (a lança não "pula" para trás)
        pos += dir * MeioComprimento;
        transform.position = new Vector3(pos.x, pos.y, 0f);
        transform.rotation = Quaternion.Euler(0f, 0f, angulo);
        estado = Estado.Voando;
        vida = 5f;
        if (arte != null)
        {
            arte.Tocar(Arte(forte ? "lanca2" : "lanca", "lanca3", "cristal"), true);
            arte.transform.localScale = Vector3.one;
        }
        GerenciadorAudio.Tocar(EhLanca ? Som.Lanca : Som.Tiro, EhLanca ? 0.9f : 0.6f, 0.06f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;    // pausa / hitstop
        float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 28f);

        switch (estado)
        {
            case Estado.Segurando:
                angulo = Mathf.MoveTowardsAngle(angulo, anguloAlvo, 420f * dt);
                transform.rotation = Quaternion.Euler(0f, 0f, angulo);
                if (arte != null && !pronta && arte.Terminou)
                {
                    pronta = true;
                    arte.Tocar(Arte("lancaPronta", "lanca3Pronta", "cristal"), true);
                }
                if (arte != null) arte.Contorno(pronta ? new Color(Amarelo.r, Amarelo.g, Amarelo.b, 0.35f + 0.4f * pulso) : Color.clear);
                if (Random.value < dt * 10f)
                    GerenciadorEfeitos.Particulas((Vector2)transform.position + Random.insideUnitCircle * 0.4f, CorGelo, 1, 0.8f, 0.07f, -1f, 0.35f);
                return;

            case Estado.Acertou:
                // acertou: espera um tiquinho (um parry atrasado ainda pode rebater)
                esperaSumir -= dt;
                if (esperaSumir <= 0f)
                {
                    AcertouJogador = true;
                    Quebrar();
                }
                return;

            case Estado.Fim:
                return;
        }

        vida -= dt;
        if (vida <= 0f)
        {
            Quebrar();
            return;
        }

        // voando (ou voltando refletida, que vai atrás dele)
        if (estado == Estado.Refletida && dono != null && !dono.Derrotado)
        {
            Vector2 alvo = dono.CentroCorpo - (Vector2)transform.position;
            if (alvo.sqrMagnitude > 0.01f)
            {
                Vector2 dir = Vector2.Lerp(velocidade.normalized, alvo.normalized, Mathf.Clamp01(dt * 10f)).normalized;
                velocidade = dir * velocidade.magnitude;
            }
        }
        Vector2 pos = (Vector2)transform.position + velocidade * dt;
        transform.position = new Vector3(pos.x, pos.y, 0f);
        angulo = Mathf.Atan2(velocidade.y, velocidade.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angulo);
        if (arte != null)
            arte.Contorno(estado == Estado.Refletida ? new Color(CorRefletida.r, CorRefletida.g, CorRefletida.b, 0.6f + 0.3f * pulso)
                                                     : new Color(Amarelo.r, Amarelo.g, Amarelo.b, 0.45f + 0.45f * pulso));

        timerRastro -= dt;
        if (timerRastro <= 0f)
        {
            timerRastro = 0.035f;
            GerenciadorEfeitos.Particulas(pos - velocidade.normalized * 0.3f, estado == Estado.Refletida ? CorRefletida : CorGelo, 1, 0.6f, 0.09f, 0f, 0.25f);
        }

        // bateu na parede / no chão
        if (Physics2D.OverlapCircle(pos, 0.12f, mascaraChao) != null)
        {
            Quebrar();
            return;
        }

        if (estado == Estado.Voando)
        {
            Jogador j = Jogador.Instancia;
            if (j == null || !j.Vivo || !TocaNoJogador(j, pos)) return;
            if (j.Aparando)
            {
                j.ReceberDano(Info(pos));    // vira PARRY -> o jogador chama SerAparado() aqui
                return;
            }
            if (j.Invencivel) return;        // dash: passa direto
            j.ReceberDano(Info(pos));
            estado = Estado.Acertou;
            esperaSumir = 0.12f;
            if (arte != null) arte.Mostrar(false);
            if (reserva != null) reserva.enabled = false;
        }
        else
        {
            // refletida: acerta o Espectro
            if (dono == null || dono.Derrotado) return;
            Bounds b = dono.Limites;
            b.Expand(0.3f);
            if (b.Contains(new Vector3(pos.x, pos.y, b.center.z)))
            {
                InfoDano info = new InfoDano();
                info.dano = danoRefletido;
                info.origem = pos - velocidade.normalized;
                info.empurrao = 4f;
                dono.ReceberDano(info);
                Quebrar();
            }
        }
    }

    InfoDano Info(Vector2 pos)
    {
        InfoDano info = new InfoDano();
        info.dano = dano;
        info.origem = pos - velocidade.normalized * 0.6f;
        info.empurrao = 7f;
        info.podeAparar = true;
        info.atacante = this;
        return info;
    }

    // A ponta e um pedaço atrás dela (círculos) encostando no retângulo do jogador?
    bool TocaNoJogador(Jogador j, Vector2 ponta)
    {
        Bounds b = j.Limites;
        Vector2 tras = ponta - velocidade.normalized * (tipo == Tipo.Lanca3 ? 0.9f : tipo == Tipo.Lanca ? 0.55f : 0.2f);
        return Circulo(b, ponta, Raio) || Circulo(b, tras, Raio);
    }

    static bool Circulo(Bounds b, Vector2 c, float r)
    {
        float cx = Mathf.Clamp(c.x, b.min.x, b.max.x);
        float cy = Mathf.Clamp(c.y, b.min.y, b.max.y);
        float dx = c.x - cx, dy = c.y - cy;
        return dx * dx + dy * dy <= r * r;
    }

    // PARRY: volta direto nele, mais rápida
    public void SerAparado(Vector2 posicaoDeQuemAparou)
    {
        if (estado != Estado.Voando && estado != Estado.Acertou) return;
        estado = Estado.Refletida;
        FoiRefletida = true;
        if (dono != null) dono.LancaAparada(this);
        vida = 3f;
        if (arte != null) arte.Mostrar(true);
        if (reserva != null)
        {
            reserva.enabled = true;
            reserva.color = CorRefletida;
        }
        Vector2 pos = transform.position;
        Vector2 alvo = dono != null ? dono.CentroCorpo : pos + new Vector2(Mathf.Sign(pos.x - posicaoDeQuemAparou.x) * 5f, 0f);
        Vector2 dir = (alvo - pos).normalized;
        if (dir.sqrMagnitude < 0.01f) dir = new Vector2(Mathf.Sign(pos.x - posicaoDeQuemAparou.x), 0f);
        velocidade = dir * Mathf.Max(velocidade.magnitude * 1.5f, 15f);
        if (arte != null) arte.Cor = new Color(0.8f, 1f, 1f);
        HUD.Texto(pos + Vector2.up * 0.6f, EhLanca ? "A LANÇA VOLTOU!" : "REFLETIDO!", CorRefletida, 0.95f, 0.8f);
        GerenciadorEfeitos.Particulas(pos, Color.white, 10, 7f, 0.1f, 2f, 0.3f);
    }

    public void Quebrar()
    {
        if (estado == Estado.Fim) return;
        estado = Estado.Fim;
        Vector2 pos = transform.position;
        string efeito = Arte(forte ? "lancaQuebrar2" : "lancaQuebrar", "lanca3Quebrar", "cristalQuebrar");
        EfeitoSprite.Criar(tipo == Tipo.Lanca3 ? "espectro3_fx" : "espectro_fx", efeito, transform.position, transform.rotation, false, 32, 0f, 0.15f);
        GerenciadorEfeitos.Particulas(pos, CorGelo, EhLanca ? 12 : 7, 5f, 0.11f, 9f, 0.45f);
        GerenciadorEfeitos.Particulas(pos, Color.white, 5, 4f, 0.08f, 5f, 0.3f);
        GerenciadorAudio.Tocar(Som.GeloQuebra, EhLanca ? 0.7f : 0.45f, 0.1f);
        Destroy(gameObject);
    }

    // Some sem quebrar (a luta reiniciou)
    public void Sumir()
    {
        estado = Estado.Fim;
        Destroy(gameObject);
    }
}
