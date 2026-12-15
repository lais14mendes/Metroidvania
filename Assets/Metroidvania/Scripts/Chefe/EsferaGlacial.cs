using UnityEngine;

// =====================================================================
//  A ESFERA DE ENERGIA GLACIAL (a verdadeira forma do Espectro, fase 3)
//  Ele concentra a energia na garra e cria a esfera; quando solta, ela
//  vem devagar, seguindo um pouco a heroína.
//  Brilha AMARELO: o PARRY devolve a esfera nele (3 de dano).
//  Não aparou? Ela explode em ESTILHAÇOS (vermelhos) para todo lado.
// =====================================================================
public class EsferaGlacial : MonoBehaviour, IAparavel
{
    static readonly Color Amarelo = new Color(1f, 0.85f, 0.2f);
    static readonly Color CorGelo = new Color(0.62f, 0.86f, 1f);
    static readonly Color CorRefletida = new Color(0.75f, 1f, 1f);

    enum Estado { Formando, Voando, Acertou, Refletida, Fim }
    Estado estado = Estado.Formando;
    ChefeEspectro dono;
    AnimadorSprite arte;
    SpriteRenderer reserva;
    Vector2 velocidade;
    float vida = 3.4f, esperaAcerto, rapidez = 6f, timerRastro;
    int dano = 1, danoRefletido = 3, danoEstilhaco = 1, estilhacos = 8;
    int mascaraChao;
    const float Raio = 0.4f;

    public bool Terminou { get { return estado == Estado.Fim; } }

    public static EsferaGlacial Criar(ChefeEspectro dono, Vector2 posicao)
    {
        GameObject go = new GameObject("Esfera Glacial");
        go.transform.position = new Vector3(posicao.x, posicao.y, 0f);
        EsferaGlacial e = go.AddComponent<EsferaGlacial>();
        e.dono = dono;
        if (dono != null)
        {
            e.dano = dono.danoAmarelo;
            e.danoRefletido = dono.danoLancaRefletida;
            e.danoEstilhaco = dono.danoAmarelo;
        }
        e.mascaraChao = Util2D.MascaraDaCamada("Chao", 1);
        e.arte = AnimadorSprite.Criar(go.transform, "espectro3_fx", 33, GerenciadorEfeitos.MaterialPadrao);
        if (e.arte != null) e.arte.Tocar("esferaSurgir", true);
        else e.reserva = Util2D.CriarRetangulo("Visual", go.transform, new Vector2(0.6f, 0.6f), CorGelo, 33, Vector3.zero);
        GerenciadorAudio.Tocar(Som.EsferaGlacial, 0.75f, 0.05f);
        return e;
    }

    // enquanto ele concentra: a esfera fica na garra
    public void Segurar(Vector2 posicao)
    {
        if (estado == Estado.Formando) transform.position = new Vector3(posicao.x, posicao.y, 0f);
    }

    public void Lancar(Vector2 alvo, float velocidadeDoVoo, int quantosEstilhacos = 8)
    {
        if (estado != Estado.Formando) return;
        rapidez = velocidadeDoVoo;
        estilhacos = quantosEstilhacos;
        Vector2 d = alvo - (Vector2)transform.position;
        if (d.sqrMagnitude < 0.01f) d = Vector2.right;
        velocidade = d.normalized * rapidez;
        estado = Estado.Voando;
        if (arte != null) arte.Tocar("esfera", true);
        GerenciadorAudio.Tocar(Som.Magia, 0.6f, 0.05f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;      // pausa / hitstop
        float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 26f);
        Vector2 pos = transform.position;
        Jogador j = Jogador.Instancia;
        switch (estado)
        {
            case Estado.Formando:
                if (arte != null && arte.Atual == "esferaSurgir" && arte.Terminou) arte.Tocar("esfera", true);
                if (Random.value < dt * 18f)
                {
                    // a energia vindo para a garra
                    Vector2 de = pos + Random.insideUnitCircle.normalized * Random.Range(0.8f, 1.4f);
                    GerenciadorEfeitos.Particulas(de, CorGelo, 1, 2.5f, 0.08f, 0f, 0.3f, (pos - de).normalized, 8f);
                }
                return;

            case Estado.Acertou:
                // acertou: um instantinho para o parry atrasado
                esperaAcerto -= dt;
                if (esperaAcerto <= 0f) Explodir(true);
                return;

            case Estado.Fim:
                return;
        }

        vida -= dt;
        if (vida <= 0f)
        {
            Explodir(estado == Estado.Voando);
            return;
        }
        if (estado == Estado.Voando && j != null && j.Vivo)
        {
            // segue um pouco a heroína (vira devagar)
            Vector2 quer = (j.Centro - pos).normalized * rapidez;
            velocidade = VirarPara(velocidade, quer, 1.1f * dt);
        }
        else if (estado == Estado.Refletida && dono != null && !dono.Derrotado)
        {
            Vector2 quer = (dono.CentroCorpo - pos).normalized * velocidade.magnitude;
            velocidade = VirarPara(velocidade, quer, 8f * dt);
        }
        pos += velocidade * dt;
        transform.position = new Vector3(pos.x, pos.y, 0f);
        if (arte != null)
            arte.Contorno(estado == Estado.Refletida ? new Color(CorRefletida.r, CorRefletida.g, CorRefletida.b, 0.6f + 0.3f * pulso)
                                                     : new Color(Amarelo.r, Amarelo.g, Amarelo.b, 0.4f + 0.45f * pulso));
        timerRastro -= dt;
        if (timerRastro <= 0f)
        {
            timerRastro = 0.03f;
            GerenciadorEfeitos.Particulas(pos - velocidade.normalized * 0.3f, estado == Estado.Refletida ? CorRefletida : CorGelo, 1, 0.8f, 0.1f, 0f, 0.3f);
        }
        if (Physics2D.OverlapCircle(pos, 0.22f, mascaraChao) != null)
        {
            Explodir(estado == Estado.Voando);
            return;
        }

        if (estado == Estado.Voando)
        {
            if (j == null || !j.Vivo || !Toca(j.Limites, pos)) return;
            if (j.Aparando)
            {
                j.ReceberDano(Info(pos));     // vira PARRY -> o jogador chama SerAparado() aqui
                return;
            }
            if (j.Invencivel) return;         // dash: passa por dentro
            j.ReceberDano(Info(pos));
            estado = Estado.Acertou;
            esperaAcerto = 0.12f;
        }
        else if (estado == Estado.Refletida && dono != null && !dono.Derrotado)
        {
            Bounds b = dono.Limites;
            b.Expand(0.3f);
            if (b.Contains(new Vector3(pos.x, pos.y, b.center.z)))
            {
                InfoDano info = new InfoDano();
                info.dano = danoRefletido;
                info.origem = pos - velocidade.normalized;
                info.empurrao = 4f;
                dono.ReceberDano(info);
                Explodir(false);
            }
        }
    }

    InfoDano Info(Vector2 pos)
    {
        InfoDano info = new InfoDano();
        info.dano = dano;
        info.origem = pos - velocidade.normalized * 0.6f;
        info.empurrao = 8f;
        info.podeAparar = true;
        info.atacante = this;
        return info;
    }

    static bool Toca(Bounds b, Vector2 c)
    {
        float cx = Mathf.Clamp(c.x, b.min.x, b.max.x);
        float cy = Mathf.Clamp(c.y, b.min.y, b.max.y);
        float dx = c.x - cx, dy = c.y - cy;
        return dx * dx + dy * dy <= Raio * Raio;
    }

    // PARRY: volta nele, mais rápida
    public void SerAparado(Vector2 posicaoDeQuemAparou)
    {
        if (estado != Estado.Voando && estado != Estado.Acertou) return;
        estado = Estado.Refletida;
        vida = 3f;
        Vector2 pos = transform.position;
        Vector2 alvo = dono != null ? dono.CentroCorpo : pos + new Vector2(Mathf.Sign(pos.x - posicaoDeQuemAparou.x) * 5f, 0f);
        Vector2 dir = (alvo - pos).normalized;
        if (dir.sqrMagnitude < 0.01f) dir = new Vector2(Mathf.Sign(pos.x - posicaoDeQuemAparou.x), 0f);
        velocidade = dir * Mathf.Max(rapidez * 2.2f, 14f);
        if (arte != null) arte.Cor = new Color(0.8f, 1f, 1f);
        HUD.Texto(pos + Vector2.up * 0.7f, "REFLETIDA!", CorRefletida, 0.95f, 0.8f);
        GerenciadorEfeitos.Particulas(pos, Color.white, 12, 7f, 0.1f, 2f, 0.3f);
    }

    // explode: o anel de gelo e (se ela não aparou) os estilhaços vermelhos para todo lado
    public void Explodir(bool comEstilhacos)
    {
        if (estado == Estado.Fim) return;
        estado = Estado.Fim;
        Vector2 pos = transform.position;
        EfeitoSprite.Criar("espectro3_fx", "esferaExplodir", pos, Quaternion.identity, false, 34, 0f, 0.12f);
        GerenciadorEfeitos.Particulas(pos, CorGelo, 16, 7f, 0.12f, 4f, 0.5f);
        GerenciadorEfeitos.Particulas(pos, Color.white, 8, 5f, 0.09f, 3f, 0.35f);
        GerenciadorAudio.Tocar(Som.Estilhacar, 0.55f, 0.1f);
        CameraSeguir.Tremer(0.15f, 0.15f);
        if (comEstilhacos)
            for (int k = 0; k < estilhacos; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 2f / estilhacos;
                EstilhacoGelo.Criar(pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 8.5f, danoEstilhaco);
            }
        Destroy(gameObject);
    }

    // some sem explodir (a luta reiniciou)
    public void Sumir()
    {
        estado = Estado.Fim;
        Destroy(gameObject);
    }

    // gira a velocidade em direção a 'alvo' no máximo 'maxRad' radianos (mantém a rapidez)
    static Vector2 VirarPara(Vector2 atual, Vector2 alvo, float maxRad)
    {
        float m = atual.magnitude;
        if (m < 0.0001f) return alvo;
        if (alvo.sqrMagnitude < 0.000001f) return atual;
        float a = Mathf.Atan2(atual.y, atual.x);
        float d = Mathf.Atan2(alvo.y, alvo.x) - a;
        if (d > Mathf.PI) d -= 2f * Mathf.PI;
        else if (d < -Mathf.PI) d += 2f * Mathf.PI;
        a += Mathf.Clamp(d, -maxRad, maxRad);
        return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * m;
    }
}
