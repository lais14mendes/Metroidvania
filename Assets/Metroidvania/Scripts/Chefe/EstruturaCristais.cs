using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  A ESTRUTURA DE CRISTAL (a transformação do Espectro Glacial)
//  Depois da falsa vitória, pedaços de gelo sobem do chão onde ele caiu:
//   1. os 4 primeiros, DEVAGAR, um de cada vez (faísca, som de gelo e
//      uma tremidinha);
//   2. depois cada vez mais rápido: sobem e se encaixam uns em cima dos
//      outros, a estrutura crescendo;
//   3. muito rápido, quase descontrolado: uma estrutura enorme, luz azul,
//      rachaduras acesas, cristais flutuando, energia vindo para o meio e
//      a tela tremendo cada vez mais;
//   4. tudo PARA. Silêncio. Só os cristais brilham...
//  ...e a arena chama Explodir(): a explosão de ar congelante.
//  Os cristais gigantes dos lados ficam em pé (ele aparece no meio deles).
// =====================================================================
public class EstruturaCristais : MonoBehaviour
{
    static readonly Color CorGelo = new Color(0.62f, 0.86f, 1f);

    class Peca
    {
        public Vector2 pos;       // a base do cristal (no mundo)
        public int tipo;          // 1..6 (os desenhos "fragmentoN")
        public bool virado, fica;
        public int etapa, ordem;
        public AnimadorSprite arte;
        public Transform tr;
        public Vector2 vel;
        public float giro, rot, tempoVoo;
    }

    readonly List<Peca> pecas = new List<Peca>();
    readonly List<Transform> flutuando = new List<Transform>();
    Vector2 baseCentro;
    AnimadorSprite luz;
    float luzAlfa, luzAlfaAlvo, luzEscala = 3f, luzEscalaAlvo = 3f, giroFlutuantes, timerEnergia;
    bool explodiu, energia, congelado, acesa;

    public int Etapa { get; private set; }
    public bool Pronta { get; private set; }
    public Vector2 Centro { get { return baseCentro + new Vector2(0f, 2.9f); } }

    public static EstruturaCristais Criar(Vector2 baseNoChao, float minX, float maxX)
    {
        GameObject go = new GameObject("Estrutura de Cristal (a transformação)");
        go.transform.position = new Vector3(baseNoChao.x, baseNoChao.y, 0f);
        EstruturaCristais e = go.AddComponent<EstruturaCristais>();
        e.baseCentro = baseNoChao;
        e.Planejar(minX, maxX);
        e.luz = AnimadorSprite.Criar(go.transform, "espectro3_fx", 8, GerenciadorEfeitos.MaterialPadrao);
        if (e.luz != null)
        {
            e.luz.Tocar("luz", true);
            e.luz.transform.position = new Vector3(e.Centro.x, e.Centro.y, 0f);
            e.luz.Cor = new Color(1f, 1f, 1f, 0f);
        }
        return e;
    }

    // ------------------------------------------------------------------ o desenho da estrutura
    void Planejar(float minX, float maxX)
    {
        System.Random r = new System.Random(77);
        System.Func<float, float, float> rnd = (a, b) => a + (float)r.NextDouble() * (b - a);
        // 1) os quatro primeiros: separados, no chão
        Add(-1.15f, 0f, 2, false, 1, 14);
        Add(0.85f, 0f, 3, true, 1, 14);
        Add(-0.15f, 0f, 2, true, 1, 15);
        Add(1.75f, 0f, 1, false, 1, 14);
        // 2) mais pedaços no chão e os primeiros se encaixando por cima
        float[,] e2 =
        {
            { -2.2f, 0f, 3 }, { -1.6f, 0f, 2 }, { 1.35f, 0f, 2 }, { 2.4f, 0f, 3 }, { -0.65f, 0f, 3 }, { 0.3f, 0f, 2 },
            { -0.8f, 0.9f, 3 }, { 0.45f, 1.0f, 4 }, { -1.5f, 0.7f, 2 }, { 1.8f, 0.6f, 3 }, { -0.3f, 1.6f, 3 }, { 1.0f, 1.4f, 2 },
            { 0.05f, 2.15f, 4 }, { -1.05f, 1.9f, 2 },
        };
        for (int k = 0; k < e2.GetLength(0); k++) Add(e2[k, 0], e2[k, 1], (int)e2[k, 2], k % 2 == 1, 2, 15 + (e2[k, 1] > 0.5f ? 1 : 0));
        // 3) a formação gigantesca: os cristais grandes dos lados (FICAM depois da explosão), o monte e a torre
        Add(-3.1f, 0f, 5, false, 3, 9, true);
        Add(3.0f, 0f, 4, true, 3, 9, true);
        Add(-2.35f, 0f, 4, true, 3, 9, true);
        Add(2.45f, 0f, 5, false, 3, 9, true);
        for (int k = 0; k < 14; k++)
        {
            float y = rnd(0.4f, 3.0f);
            float lim = Mathf.Max(0.4f, 2.5f - y * 0.55f);
            Add(rnd(-lim, lim), y, r.Next(2, 5), r.Next(2) == 0, 3, 17);
        }
        for (int k = 0; k < 10; k++)
        {
            float y = 2.2f + k * 0.42f;
            float lim = 0.6f * (1f - k / 12f);
            Add(rnd(-lim, lim), y, k % 3 == 0 ? 5 : (k % 3 == 1 ? 4 : 3), k % 2 == 0, 3, 18);
        }
        for (int k = 0; k < 6; k++)
        {
            float lado = k % 2 == 0 ? -1f : 1f;
            Add(lado * rnd(1.8f, 3.6f), 0f, k % 3 == 0 ? 6 : 1, r.Next(2) == 0, 3, 16);
        }
        // não sai da arena
        foreach (Peca p in pecas) p.pos.x = Mathf.Clamp(p.pos.x, minX + 0.5f, maxX - 0.5f);
    }

    void Add(float dx, float dy, int tipo, bool virado, int etapa, int ordem, bool fica = false)
    {
        Peca p = new Peca();
        p.pos = baseCentro + new Vector2(dx, dy);
        p.tipo = Mathf.Clamp(tipo, 1, 6);
        p.virado = virado;
        p.etapa = etapa;
        p.ordem = ordem;
        p.fica = fica;
        pecas.Add(p);
    }

    List<Peca> DaEtapa(int e)
    {
        List<Peca> l = new List<Peca>();
        foreach (Peca p in pecas) if (p.etapa == e) l.Add(p);
        return l;
    }

    // um cristal sobe (devagar: velocidade baixa)
    void Surgir(Peca p, float velocidade)
    {
        GameObject go = new GameObject("Cristal " + p.tipo);
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(p.pos.x, p.pos.y, 0f);
        p.tr = go.transform;
        p.arte = AnimadorSprite.Criar(go.transform, "espectro3_fx", p.ordem, GerenciadorEfeitos.MaterialPadrao);
        if (p.arte != null)
        {
            p.arte.velocidade = velocidade;
            p.arte.Tocar("fragmento" + p.tipo + "Subir", true);
            p.arte.Virado = p.virado;
        }
        else Util2D.CriarRetangulo("Visual", go.transform, new Vector2(0.4f + 0.12f * p.tipo, 0.6f + 0.35f * p.tipo), CorGelo, p.ordem,
                                   new Vector3(0f, 0.3f + 0.17f * p.tipo, 0f));
        GerenciadorEfeitos.Particulas(p.pos + Vector2.up * 0.15f, CorGelo, 6 + p.tipo, 3f + p.tipo * 0.4f, 0.1f, 6f, 0.45f, Vector2.up, 100f);
        GerenciadorEfeitos.Particulas(p.pos + Vector2.up * 0.15f, Color.white, 3, 2.5f, 0.07f, 4f, 0.35f, Vector2.up, 70f);
    }

    // ------------------------------------------------------------------ o crescimento (a arena espera esta rotina)
    public IEnumerator Crescer()
    {
        // ETAPA 1: os quatro primeiros, devagar, um de cada vez
        Etapa = 1;
        float[] espera1 = { 1.35f, 1.15f, 1.0f, 0.85f };
        List<Peca> l = DaEtapa(1);
        for (int k = 0; k < l.Count; k++)
        {
            Surgir(l[k], 0.42f);
            GerenciadorAudio.Tocar(Som.CristalSobe, 0.75f, 0.06f);
            GerenciadorAudio.Tocar(Som.Rachar, 0.3f, 0.1f);
            CameraSeguir.Tremer(0.07f, 0.35f);
            yield return Esperar(espera1[Mathf.Min(k, espera1.Length - 1)]);
        }
        // ETAPA 2: cada vez mais rápido, se encaixando uns em cima dos outros
        Etapa = 2;
        luzAlfaAlvo = 0.18f;
        l = DaEtapa(2);
        for (int k = 0; k < l.Count; k++)
        {
            float u = k / (float)Mathf.Max(1, l.Count - 1);
            Surgir(l[k], Mathf.Lerp(0.75f, 1.4f, u));
            GerenciadorAudio.Tocar(Som.CristalSobe, Mathf.Lerp(0.6f, 0.45f, u), 0.12f);
            if (k % 2 == 1) GerenciadorAudio.Tocar(Som.CristalChoque, 0.35f, 0.15f);
            CameraSeguir.Tremer(0.09f + 0.1f * u, 0.3f);
            luzAlfaAlvo = Mathf.Lerp(0.18f, 0.4f, u);
            yield return Esperar(Mathf.Lerp(0.62f, 0.18f, u));
        }
        // ETAPA 3: a formação gigantesca, quase descontrolada
        Etapa = 3;
        energia = true;
        CriarFlutuantes(7);
        GerenciadorAudio.Tocar(Som.Carregar, 0.85f, 0f);
        GerenciadorAudio.Tocar(Som.VozSombria, 0.45f, 0f);
        l = DaEtapa(3);
        for (int k = 0; k < l.Count; k++)
        {
            float u = k / (float)Mathf.Max(1, l.Count - 1);
            Surgir(l[k], Mathf.Lerp(1.6f, 2.8f, u));
            if (k % 2 == 0) GerenciadorAudio.Tocar(Som.CristalChoque, Mathf.Lerp(0.35f, 0.5f, u), 0.25f);
            if (k % 5 == 0) GerenciadorAudio.Tocar(Som.CristalSobe, 0.5f, 0.2f);
            if (k % 9 == 4) GerenciadorAudio.Tocar(Som.Carregar, 0.6f, 0.1f);
            CameraSeguir.Tremer(0.16f + 0.4f * u, 0.3f);
            luzAlfaAlvo = Mathf.Lerp(0.45f, 0.9f, u);
            luzEscalaAlvo = Mathf.Lerp(3.5f, 5.5f, u);
            if (u > 0.4f) AcenderRachaduras(u);
            yield return Esperar(Mathf.Lerp(0.15f, 0.035f, u));
        }
        AcenderRachaduras(1f);
        yield return Esperar(0.35f);
        // ETAPA 4: pausa dramática: tudo para, silêncio... só os cristais brilham
        Etapa = 4;
        energia = false;
        congelado = true;
        GerenciadorAudio.PararMusica(0.12f);
        Pronta = true;
        yield return Esperar(1.8f);
    }

    // as rachaduras acesas (a energia congelante acumulando): cada vez mais cristais acendem
    void AcenderRachaduras(float u)
    {
        foreach (Peca p in pecas)
        {
            if (p.arte == null || p.arte.Atual.EndsWith("Brilho")) continue;
            if (p.arte.Atual.EndsWith("Subir") && !p.arte.Terminou) continue;
            if (((p.pos.x * 7.3f + p.pos.y * 3.1f) % 1f + 1f) % 1f > u) continue;
            p.arte.velocidade = 1f;
            p.arte.Tocar("fragmento" + p.tipo + "Brilho", true);
        }
    }

    void CriarFlutuantes(int n)
    {
        for (int k = 0; k < n; k++)
        {
            GameObject go = new GameObject("Cristal flutuando");
            go.transform.SetParent(transform, false);
            AnimadorSprite a = AnimadorSprite.Criar(go.transform, "espectro_fx", 19, GerenciadorEfeitos.MaterialPadrao);
            if (a != null) a.Tocar("cristal", true);
            flutuando.Add(go.transform);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        // as peças que já subiram ficam paradas (inteiras)
        foreach (Peca p in pecas)
            if (p.arte != null && p.arte.Atual.EndsWith("Subir") && p.arte.Terminou)
            {
                p.arte.velocidade = 1f;
                p.arte.Tocar("fragmento" + p.tipo, true);
            }
        // a luz azul
        float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * (congelado ? 2.2f : 7f));
        luzAlfa = Mathf.MoveTowards(luzAlfa, luzAlfaAlvo, dt * 0.8f);
        luzEscala = Mathf.MoveTowards(luzEscala, luzEscalaAlvo, dt * 2f);
        if (luz != null)
        {
            luz.Cor = new Color(1f, 1f, 1f, Mathf.Clamp01(luzAlfa * (0.8f + 0.2f * pulso)));
            luz.transform.localScale = Vector3.one * luzEscala;
        }
        // os cristais flutuando em volta (param na pausa)
        if (!congelado) giroFlutuantes += dt * 1.6f;
        for (int k = 0; k < flutuando.Count; k++)
        {
            if (flutuando[k] == null) continue;
            float a = giroFlutuantes + k * Mathf.PI * 2f / Mathf.Max(1, flutuando.Count);
            Vector2 c = Centro + new Vector2(Mathf.Cos(a) * 3.4f, Mathf.Sin(a) * 2.3f + Mathf.Sin(a * 2f + k) * 0.3f);
            flutuando[k].position = new Vector3(c.x, c.y, 0f);
            flutuando[k].rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
        }
        // a energia congelante indo para o meio
        if (energia)
        {
            timerEnergia -= dt;
            if (timerEnergia <= 0f)
            {
                timerEnergia = 0.03f;
                Vector2 de = Centro + Random.insideUnitCircle.normalized * Random.Range(3.5f, 5.5f);
                GerenciadorEfeitos.Particulas(de, Random.value < 0.5f ? CorGelo : Color.white, 1, 7f, 0.1f, 0f, 0.5f, (Centro - de).normalized, 6f);
            }
        }
        // depois da explosão: os pedaços voando, girando e sumindo
        if (explodiu)
        {
            foreach (Peca p in pecas)
            {
                if (p.fica || p.tr == null) continue;
                p.tempoVoo += dt;
                p.vel.y -= 16f * dt;
                p.tr.position += (Vector3)(p.vel * dt);
                p.rot += p.giro * dt;
                p.tr.rotation = Quaternion.Euler(0f, 0f, p.rot);
                if (p.arte != null && p.tempoVoo > 0.55f) p.arte.Cor = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - (p.tempoVoo - 0.55f) / 0.6f));
                if (p.tempoVoo > 1.2f)
                {
                    Destroy(p.tr.gameObject);
                    p.tr = null;
                }
            }
        }
    }

    // ------------------------------------------------------------------ A EXPLOSÃO DE AR CONGELANTE
    public void Explodir()
    {
        if (explodiu) return;
        explodiu = true;
        energia = false;
        congelado = false;
        Vector2 c = Centro;
        EfeitoSprite e = EfeitoSprite.Criar("espectro3_fx", "explosaoGelo", c, Quaternion.identity, false, 40, 0f, 0.2f);
        if (e != null) e.transform.localScale = Vector3.one * 2.4f;
        OndaDeChoque.Criar(c, 11f, 0.75f, 44, 41);
        OndaDeChoque.Criar(c + new Vector2(0f, -1.2f), 8f, 0.95f, 30, 39);
        for (int k = 0; k < 8; k++)
            GerenciadorEfeitos.Particulas(c + Random.insideUnitCircle * 1.5f, k % 2 == 0 ? CorGelo : Color.white, 14, 13f, 0.16f, 5f, 0.9f);
        // os pedaços voam para longe (os gigantes dos lados ficam)
        foreach (Peca p in pecas)
        {
            if (p.tr == null) continue;
            if (p.fica)
            {
                if (p.arte != null) p.arte.Tocar("fragmento" + p.tipo + "Brilho", true);
                continue;
            }
            Vector2 d = p.pos + Vector2.up * 0.6f - c;
            if (d.sqrMagnitude < 0.01f) d = Vector2.up;
            p.vel = d.normalized * Random.Range(8f, 15f) + Vector2.up * Random.Range(2f, 6f);
            p.giro = Random.Range(-600f, 600f);
        }
        foreach (Transform f in flutuando) if (f != null) Destroy(f.gameObject);
        flutuando.Clear();
        luzAlfa = 1f;
        luzAlfaAlvo = 0.35f;
        luzEscalaAlvo = 4f;
    }

    // os cristais gigantes que ficaram acendem (iluminam ele na revelação)
    public void Acender(float forca)
    {
        acesa = true;
        luzAlfaAlvo = Mathf.Clamp01(forca);
        foreach (Peca p in pecas)
            if (p.fica && p.arte != null && !p.arte.Atual.EndsWith("Brilho")) p.arte.Tocar("fragmento" + p.tipo + "Brilho", true);
    }

    public bool Acesa { get { return acesa; } }

    // o rugido dele quebra os cristais que sobraram
    public void Quebrar()
    {
        foreach (Peca p in pecas)
        {
            if (p.tr == null) continue;
            Vector2 meio = (Vector2)p.tr.position + Vector2.up * (0.4f + 0.25f * p.tipo);
            EfeitoSprite.Criar("espectro_fx", "estilhacos", meio, Quaternion.identity, false, 30, 0f, 0.15f);
            GerenciadorEfeitos.Particulas(meio, CorGelo, 12, 7f, 0.13f, 10f, 0.6f);
            Destroy(p.tr.gameObject);
            p.tr = null;
        }
        GerenciadorAudio.Tocar(Som.Estilhacar, 0.9f, 0.05f);
        luzAlfaAlvo = 0f;
        Destroy(gameObject, 1.5f);
    }

    // some na hora (a luta reiniciou)
    public void Sumir()
    {
        Destroy(gameObject);
    }

    static IEnumerator Esperar(float s)
    {
        float t = 0f;
        while (t < s)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }
}
