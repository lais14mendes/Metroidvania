using System.Collections;
using UnityEngine;

// =====================================================================
//  CENA FINAL (depois de derrotar o Fulgor)
//   1) a porta treme e QUEBRA            2) abre um PORTAL gigante
//   3) o chefe final ("???") aparece nele: só os OLHOS e a BOCA
//   4) ele fala com o corpo do Fulgor e depois OLHA para a heroína
//   5) com o poder dele, a heroína começa a FLUTUAR sozinha
//   6) uma GARRA surge do nada e vem ABERTA na direção dela, FECHANDO
//      conforme chega perto (a tela treme e escurece)
//   7) quase pegando, a garra RACHA com uma luz e explode (a luz volta)
//   8) a MAGA aparece, ergue o cajado e a luz quebra o poder dele
//   9) a heroína cai -> fica com 1 coração (tela vermelha + tum-tum)
//  10) maga x chefe -> ele fecha os olhos e some; o portal fecha
//  11) maga x heroína -> ela desmaia -> "Você finalmente chegou."
//  12) tela preta -> CONTINUA... -> créditos (FIM DO CAPÍTULO 1)
//  MÚSICA: silêncio (só o zumbido do portal) até a garra aparecer ->
//  SUSPENSE de terror enquanto ela chega (some quando a garra explode) ->
//  AÇÃO quando a Maga aparece -> CALMA quando o chefe some.
//  As falas ficam no ArenaChefe (dá para mudar no Inspector).
//  Segure E (Interagir) para pular a cena. Não precisa reconstruir a fase.
// =====================================================================
public class CenaFinal : MonoBehaviour
{
    public static CenaFinal Instancia { get; private set; }

    const float TEMPO_PULAR = 1.2f;            // segurar E por esse tempo pula a cena
    const float ESCALA_PORTAL = 0.8f;          // o portal e o rosto são grandes: 0.8 cabe certinho na arena
    const float OLHOS_VILAO = 0.47f;           // altura dos olhos acima do meio do rosto (escala 1)
    const int QUADROS_FECHANDO = 7;            // a garra chega até o quadro 6 de "fechando" (quase fechada)
    static readonly Vector2 CRISTAL_MAGA = new Vector2(0.5f, 1.58f); // cristal do cajado erguido (a partir dos pés)

    static readonly Color CorNomeVilao = new Color(1f, 0.84f, 0.3f);
    static readonly Color CorNomeMaga = new Color(0.55f, 0.95f, 1f);
    static readonly Color CorNomeHeroina = new Color(1f, 0.62f, 0.38f);
    static readonly Color Fumaca = new Color(0.1f, 0.1f, 0.13f);      // o poder dele é sombra
    static readonly Color Ciano = new Color(0.62f, 0.95f, 1f);
    static readonly Color Amarelo = new Color(1f, 0.82f, 0.25f);
    static readonly Color Clarao = new Color(1f, 0.88f, 0.55f, 0.4f);   // clarão quente (portal, poder)

    ArenaChefe arena;
    PortaSaida porta;
    Jogador j;
    Material mat;
    float chao, xHeroina;

    Transform portalT, vilaoT, garraT, magaT;
    AnimadorSprite portalNucleo, portalBorda, vilao, garra, maga;
    bool vilaoOlhando;         // true = o chefe está olhando para alguém (para baixo e para o lado)
    bool auraAtiva;            // true = o poder dele segurando a heroína no ar
    AudioSource zumbido;
    float volumeZumbido;
    bool zumbidoPausado;

    float segurar;
    bool finalizando;

    // ------------------------------------------------------------------
    public static void Comecar(ArenaChefe arena, PortaSaida porta)
    {
        if (Instancia != null || arena == null) return;
        GameObject go = new GameObject("Cena Final");
        CenaFinal c = go.AddComponent<CenaFinal>();
        c.arena = arena;
        c.porta = porta;
        Instancia = c;
    }

    void Start()
    {
        StartCoroutine(Roteiro());
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    void Update()
    {
        // segure E para pular a cena
        if (!finalizando)
        {
            bool seg = Controles.InteragirSegurado && !GerenciadorJogo.Pausado;
            segurar = seg ? segurar + Time.unscaledDeltaTime : Mathf.MoveTowards(segurar, 0f, Time.unscaledDeltaTime * 3f);
            HUD.CenaPular = segurar / TEMPO_PULAR;
            if (segurar >= TEMPO_PULAR) Pular();
        }
        // o zumbido do portal para na pausa
        if (zumbido != null)
        {
            if (GerenciadorJogo.Pausado && zumbido.isPlaying) { zumbido.Pause(); zumbidoPausado = true; }
            else if (!GerenciadorJogo.Pausado && zumbidoPausado) { zumbido.UnPause(); zumbidoPausado = false; }
            float vol = GerenciadorAudio.Instancia != null ? GerenciadorAudio.Instancia.volumeEfeitos : 0.8f;
            zumbido.volume = volumeZumbido * vol;
        }
    }

    void Pular()
    {
        if (finalizando) return;
        StopAllCoroutines();
        auraAtiva = false;
        if (j != null) j.ContornoDeCena(Color.clear);
        GerenciadorAudio.MusicaDeCena(TrilhaCena.Calma, 1.0f);
        StartCoroutine(Final(0.5f));
    }

    // =================================================================
    //  O ROTEIRO
    // =================================================================
    IEnumerator Roteiro()
    {
        j = Jogador.Instancia;
        mat = GerenciadorEfeitos.MaterialPadrao;
        chao = arena.arenaMinimo.y;
        HUD.CenaAtiva = true;
        HUD.CenaPular = 0f;
        if (HUD.Instancia != null) HUD.Instancia.mostrarControles = false;
        if (j != null)
        {
            j.EntrarEmCena("parado");
            j.OlharEmCena(porta != null && porta.transform.position.x < j.transform.position.x ? -1 : 1);
            xHeroina = j.transform.position.x;
        }
        GerenciadorAudio.PararMusica(1.5f);
        GerenciadorAudio.PrepararMusicasDeCena();       // gera as 3 músicas da cena agora (sem travar depois)
        StartCoroutine(Animar(k => HUD.CenaFaixas = k, 0.7f));

        // ---------- 1) a porta treme e quebra ----------
        if (porta != null) yield return StartCoroutine(QuebrarPorta());
        if (j != null)
        {
            j.AnimacaoDeCena("dano", true);
            Vector3 de = j.transform.position;
            Vector3 para = de + new Vector3(porta != null && porta.transform.position.x > de.x ? -0.8f : 0.8f, 0f, 0f);
            yield return StartCoroutine(Animar(k => j.PosicionarEmCena(Vector3.Lerp(de, para, Mathf.SmoothStep(0f, 1f, k))), 0.35f));
            xHeroina = j.transform.position.x;
            j.AnimacaoDeCena("parado");
        }
        yield return Esperar(0.5f);
        Vector2 centroPortal = new Vector2((arena.arenaMinimo.x + arena.arenaMaximo.x) * 0.5f - 0.5f, chao + 7.2f);
        if (j != null) j.OlharEmCena(centroPortal.x < xHeroina ? -1 : 1);
        if (CameraSeguir.Instancia != null)
            CameraSeguir.Instancia.Enquadrar(new Vector2(arena.arenaMinimo.x - 1.4f, chao - 4.2f), new Vector2(arena.arenaMaximo.x + 1.4f, chao + 13.2f));
        yield return Esperar(0.5f);

        // ---------- 2) o portal abre ----------
        CriarPortal(centroPortal);
        GerenciadorAudio.Tocar(Som.Teleporte, 1f, 0f);
        GerenciadorAudio.Tocar(Som.Rugido, 0.5f, 0f);
        HUD.Flash(Clarao, 0.3f);
        StartCoroutine(Animar(k => HUD.CenaEscuro = 0.25f * k, 1.5f));
        StartCoroutine(Animar(k => volumeZumbido = 0.55f * k, 1.5f));
        float t = 0f;
        while (t < 1.6f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 1.6f);
            float s = k < 0.75f ? Mathf.SmoothStep(0f, 1.08f, k / 0.75f) : Mathf.Lerp(1.08f, 1f, (k - 0.75f) / 0.25f);
            if (portalT != null) portalT.localScale = Vector3.one * ESCALA_PORTAL * s;
            CameraSeguir.Tremer(0.12f, 0.15f);
            if (Random.value < Time.deltaTime * 14f) Sugar(centroPortal, 4.6f);
            yield return null;
        }

        // ---------- 3) o chefe final aparece no portal: só os olhos e a boca ----------
        yield return Esperar(0.4f);
        CriarVilao(centroPortal);
        GerenciadorAudio.Tocar(Som.VozSombria, 0.9f, 0f);
        GerenciadorAudio.Tocar(Som.Rugido, 0.4f, 0f);
        yield return StartCoroutine(Animar(k => { if (vilao != null) vilao.Cor = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, k)); }, 0.6f));
        yield return Esperar(0.3f);
        VilaoOlhar(null);
        if (j != null) j.AnimacaoDeCena("olharCima");
        yield return Esperar(0.7f);

        // ---------- 4) ele fala com o corpo do Fulgor... e depois olha para a heroína ----------
        if (arena.chefe != null) VilaoOlhar(arena.chefe.PosicaoDoCorpo);
        Coroutine poder = StartCoroutine(PoderSaindoDoCorpo());
        yield return StartCoroutine(Falar(arena.nomeVilao, arena.vilao1, CorNomeVilao, Som.VozSombria, vilao));
        StopCoroutine(poder);
        if (j != null) VilaoOlhar(j.Centro);
        yield return Esperar(0.6f);
        yield return StartCoroutine(Falar(arena.nomeVilao, arena.vilao2, CorNomeVilao, Som.VozSombria, vilao));

        // ---------- 5) com o poder dele, a heroína começa a flutuar sozinha ----------
        if (vilao != null) vilao.Tocar("poder");
        GerenciadorAudio.Tocar(Som.Magia, 0.6f, 0f);
        GerenciadorAudio.Tocar(Som.VozSombria, 0.5f, 0.1f);
        HUD.Flash(Clarao, 0.25f);
        yield return Esperar(0.5f);
        Vector3 noAr = Vector3.zero;
        if (j != null)
        {
            GerenciadorAudio.Tocar(Som.Dano, 0.5f, 0f);
            GerenciadorEfeitos.Particulas(j.Centro, Fumaca, 18, 4f, 0.16f, -2f, 0.6f);
            GerenciadorEfeitos.Particulas(j.Centro, Amarelo, 10, 4f, 0.08f, 0f, 0.4f);
            CameraSeguir.Tremer(0.2f, 0.2f);
            j.AnimacaoDeCena("flutuar");
            j.FisicaDeCena(false);
            StartCoroutine(AuraDoPoder());
            Vector3 de = j.transform.position;
            noAr = de + Vector3.up * 2.8f;
            t = 0f;
            while (t < 3.4f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 3.4f));
                j.PosicionarEmCena(Vector3.Lerp(de, noAr, k) + Balanco(t));
                CameraSeguir.Tremer(0.04f, 0.1f);
                yield return null;
            }
        }
        yield return Esperar(0.4f);

        // ---------- 6) a garra surge do nada e vem ABERTA, fechando conforme chega perto ----------
        Vector2 alvo = j != null ? j.Centro : centroPortal;
        float lado = centroPortal.x < xHeroina ? -1f : 1f;           // de que lado a garra vem (o lado do portal)
        Vector2 inicioGarra = alvo + new Vector2(lado * 7.0f, 0.1f);
        Vector2 fimGarra = alvo + new Vector2(lado * 1.45f, 0.1f);      // a mão termina encostando nela (quase pegando)
        CriarGarra(inicioGarra, lado);
        GerenciadorAudio.MusicaDeCena(TrilhaCena.Suspense, 0.1f);      // música de SUSPENSE (terror) começa com um susto
        StartCoroutine(Animar(k => volumeZumbido = Mathf.Lerp(0.55f, 0.3f, k), 1.0f));   // o zumbido do portal abaixa para a música aparecer
        GerenciadorEfeitos.Particulas(inicioGarra + new Vector2(lado * 1.5f, 0f), new Color(0.05f, 0.05f, 0.07f), 34, 5f, 0.26f, -1f, 0.9f);
        GerenciadorAudio.Tocar(Som.Rugido, 0.6f, 0f);
        float tempoNoAr = 3.4f;
        yield return StartCoroutine(Animar(k =>
        {
            if (garra != null) garra.Cor = new Color(1f, 1f, 1f, k);
            tempoNoAr += Time.deltaTime;
            if (j != null) j.PosicionarEmCena(noAr + Balanco(tempoNoAr));
        }, 0.5f));
        t = 0f;
        float proximoRonco = 0f;
        const float APROXIMAR = 5.4f;
        while (t < APROXIMAR)
        {
            t += Time.deltaTime;
            tempoNoAr += Time.deltaTime;
            float k = Mathf.Clamp01(t / APROXIMAR);
            float perto = Mathf.SmoothStep(0f, 1f, k);           // 0 = longe | 1 = quase pegando
            if (garraT != null) garraT.position = Vector2.Lerp(inicioGarra, fimGarra, perto);
            // a mão vem bem aberta e, quando chega perto, vai fechando em volta dela (como quem vai agarrar)
            float fechar = Mathf.Clamp01((perto - 0.55f) / 0.45f);
            if (garra != null && fechar > 0f) garra.Fixar("fechando", Mathf.Min(QUADROS_FECHANDO - 1, Mathf.FloorToInt(fechar * QUADROS_FECHANDO)));
            if (j != null) j.PosicionarEmCena(noAr + Balanco(tempoNoAr));
            HUD.CenaEscuro = Mathf.Lerp(0.25f, 0.85f, k);
            CameraSeguir.Tremer(0.03f + 0.26f * k, 0.2f);
            proximoRonco -= Time.deltaTime;
            if (proximoRonco <= 0f)
            {
                proximoRonco = Mathf.Lerp(1.3f, 0.6f, k);
                GerenciadorAudio.Tocar(Som.Rugido, 0.2f + 0.4f * k, 0.1f);
            }
            yield return null;
        }

        // ---------- 7) quase pegando: a garra racha com uma luz e explode ----------
        if (garra != null) garra.Tocar("rachando", true);
        GerenciadorAudio.Tocar(Som.Rachar, 1f, 0f);
        t = 0f;
        bool segundoEstalo = false;
        while (t < 1.4f)
        {
            t += Time.deltaTime;
            tempoNoAr += Time.deltaTime;
            if (garraT != null)
            {
                garraT.position = (Vector3)fimGarra + (Vector3)(Random.insideUnitCircle * 0.05f);
                if (Random.value < Time.deltaTime * 25f)
                    GerenciadorEfeitos.Particulas((Vector2)garraT.position + Random.insideUnitCircle * 0.8f, Ciano, 2, 3f, 0.1f, 0f, 0.4f);
            }
            if (j != null) j.PosicionarEmCena(noAr + Balanco(tempoNoAr));
            if (!segundoEstalo && t > 0.7f) { segundoEstalo = true; GerenciadorAudio.Tocar(Som.Rachar, 1f, 0.1f); }
            CameraSeguir.Tremer(0.3f, 0.15f);
            yield return null;
        }
        Vector2 pGarra = garraT != null ? (Vector2)garraT.position : fimGarra;
        if (garraT != null) Destroy(garraT.gameObject);
        GerenciadorEfeitos.Particulas(pGarra, new Color(0.05f, 0.05f, 0.07f), 40, 10f, 0.24f, 6f, 1.0f);
        GerenciadorEfeitos.Particulas(pGarra, Ciano, 30, 9f, 0.18f, 2f, 0.8f);
        GerenciadorEfeitos.Particulas(pGarra, Color.white, 18, 7f, 0.14f, 0f, 0.5f);
        EfeitoSprite imp = EfeitoSprite.Criar("efeitos", "impacto", pGarra, Quaternion.identity, false, 25, 0f, 0.2f);
        if (imp != null) imp.Cor(Ciano);
        GerenciadorAudio.Tocar(Som.Quebrar, 1f, 0f);
        GerenciadorAudio.Tocar(Som.Trovao, 0.6f, 0f);
        GerenciadorAudio.Tocar(Som.Magia, 0.8f, 0f);
        GerenciadorAudio.PararMusica(0.8f);                             // a explosão corta o suspense
        HUD.Flash(new Color(0.85f, 1f, 1f, 0.9f), 0.5f);
        CameraSeguir.Tremer(0.6f, 0.45f);
        if (vilaoT != null) StartCoroutine(Tremer(vilaoT, 0.1f, 0.4f));
        float escuroAntes = HUD.CenaEscuro;
        yield return StartCoroutine(Animar(k =>
        {
            HUD.CenaEscuro = Mathf.Lerp(escuroAntes, 0f, k);
            tempoNoAr += Time.deltaTime;
            if (j != null) j.PosicionarEmCena(noAr + Balanco(tempoNoAr));
        }, 0.6f));
        yield return Esperar(0.5f);

        // ---------- 8) a maga aparece e a luz dela quebra o poder do chefe ----------
        float xMaga = xHeroina + lado * 5.6f;
        GerenciadorAudio.MusicaDeCena(TrilhaCena.Acao, 0.3f);           // a Maga chega: música de AÇÃO
        yield return StartCoroutine(MagaAparece(new Vector2(xMaga, chao), -lado));
        VilaoOlhar(new Vector2(xMaga, chao + 1f));                  // o chefe olha para ela
        yield return Esperar(0.5f);
        if (maga != null) maga.Tocar("erguer", true);
        GerenciadorAudio.Tocar(Som.Magia, 0.7f, 0f);
        yield return Esperar(0.45f);
        Vector2 cristal = new Vector2(xMaga + CRISTAL_MAGA.x * (-lado), chao + CRISTAL_MAGA.y);
        Vector2 peito = j != null ? j.Centro + Vector2.up * 0.15f : centroPortal;
        yield return StartCoroutine(Feixe(cristal, peito));
        // a sombra que segurava a heroína se desfaz
        auraAtiva = false;
        if (j != null) j.ContornoDeCena(Color.clear);
        GerenciadorEfeitos.Particulas(peito, Fumaca, 26, 6f, 0.18f, -1f, 0.7f);
        GerenciadorEfeitos.Particulas(peito, Amarelo, 12, 6f, 0.08f, 0f, 0.4f);
        GerenciadorEfeitos.Particulas(peito, Ciano, 20, 7f, 0.16f, 0f, 0.6f);
        GerenciadorAudio.Tocar(Som.Parry, 0.6f, 0f);
        GerenciadorAudio.Tocar(Som.Quebrar, 0.5f, 0.1f);
        GerenciadorAudio.Tocar(Som.VozSombria, 0.8f, 0.05f);
        StartCoroutine(Tremer(vilaoT, 0.12f, 0.5f));

        // ---------- 9) a heroína cai ----------
        if (j != null)
        {
            j.AnimacaoDeCena("cair");
            float vy = 0f;
            float alturaPes = j.AlturaDosPes;
            while (j.transform.position.y - alturaPes > chao + 0.01f)
            {
                vy -= 30f * Time.deltaTime;
                float y = Mathf.Max(chao + alturaPes, j.transform.position.y + vy * Time.deltaTime);
                j.PosicionarEmCena(new Vector2(j.transform.position.x, y));
                yield return null;
            }
            j.PosicionarEmCena(new Vector2(j.transform.position.x, chao + alturaPes));
            GerenciadorAudio.Tocar(Som.Pouso, 1f, 0f);
            GerenciadorAudio.Tocar(Som.Dano, 0.8f, 0f);
            GerenciadorEfeitos.Particulas(new Vector2(j.transform.position.x, chao + 0.1f), new Color(0.78f, 0.74f, 0.84f), 14, 4f, 0.14f, 6f, 0.5f);
            CameraSeguir.Tremer(0.3f, 0.25f);
            j.VidaDeCena(1);                 // os corações explodem: sobra 1 (tela vermelha + tum-tum)
            j.OlharEmCena(lado < 0 ? -1 : 1);
            j.AnimacaoDeCena("ajoelhada");
        }
        if (maga != null) maga.Tocar("parado");
        yield return Esperar(0.9f);

        // ---------- 10) maga x chefe ----------
        if (magaT != null && maga != null) maga.Virado = lado < 0;     // olha para o portal
        yield return StartCoroutine(Falar(arena.nomeMaga, arena.maga1, CorNomeMaga, Som.Magia, null));
        yield return StartCoroutine(Falar(arena.nomeVilao, arena.vilao3, CorNomeVilao, Som.VozSombria, vilao));

        // ---------- 11) ele fecha os olhos e some; o portal fecha ----------
        if (vilao != null) vilao.Tocar("fechar", true);
        GerenciadorAudio.MusicaDeCena(TrilhaCena.Calma, 2.5f);          // ele vai embora: música CALMA
        GerenciadorAudio.Tocar(Som.Teleporte, 0.9f, 0f);
        GerenciadorAudio.Tocar(Som.VozSombria, 0.5f, 0.1f);
        yield return StartCoroutine(Animar(k =>
        {
            if (vilaoT != null) vilaoT.localScale = Vector3.one * ESCALA_PORTAL * Mathf.Lerp(1f, 0.85f, k);
            if (vilao != null) vilao.Cor = new Color(1f, 1f, 1f, 1f - k * k);
        }, 1.2f));
        if (vilaoT != null) Destroy(vilaoT.gameObject);
        float zumbido0 = volumeZumbido;
        yield return StartCoroutine(Animar(k =>
        {
            if (portalT != null) portalT.localScale = Vector3.one * ESCALA_PORTAL * (1f - k * k);
            volumeZumbido = zumbido0 * (1f - k);
            HUD.CenaEscuro = 0.25f * (1f - k);
            if (Random.value < 0.3f) Sugar(centroPortal, 3.5f * (1f - k) + 0.5f);
        }, 1.0f));
        GerenciadorEfeitos.Particulas(centroPortal, Fumaca, 30, 8f, 0.18f, 0f, 0.6f);
        GerenciadorEfeitos.Particulas(centroPortal, Color.white, 12, 5f, 0.12f, 0f, 0.4f);
        GerenciadorAudio.Tocar(Som.Trovao, 0.5f, 0f);
        HUD.Flash(Clarao, 0.3f);
        CameraSeguir.Tremer(0.3f, 0.25f);
        if (portalT != null) Destroy(portalT.gameObject);
        if (zumbido != null) zumbido.Stop();
        yield return Esperar(0.8f);

        // ---------- 12) maga x heroína (a tela vai ficando vermelha) ----------
        if (CameraSeguir.Instancia != null)
        {
            float x0 = Mathf.Min(xMaga, xHeroina) - 3f, x1 = Mathf.Max(xMaga, xHeroina) + 3f;
            CameraSeguir.Instancia.Enquadrar(new Vector2(x0, chao - 2.6f), new Vector2(x1, chao + 4.2f));
        }
        if (maga != null) maga.Virado = lado > 0;      // agora olha para a heroína
        StartCoroutine(Animar(k => HUD.CenaVermelho = 0.15f * k, 2f));
        yield return StartCoroutine(Falar(arena.nomeMaga, arena.maga2, CorNomeMaga, null, null));
        StartCoroutine(Animar(k => HUD.CenaVermelho = Mathf.Lerp(0.15f, 0.3f, k), 2f));
        HUD.RitmoCoracao = 1.25f;
        yield return StartCoroutine(Falar(arena.nomeHeroina, arena.heroina1, CorNomeHeroina, null, null));
        StartCoroutine(Animar(k => HUD.CenaVermelho = Mathf.Lerp(0.3f, 0.45f, k), 2f));
        StartCoroutine(Desmaio(1.8f));
        yield return StartCoroutine(Falar(arena.nomeMaga, arena.maga3, CorNomeMaga, null, null));

        // ---------- 13) a maga chega perto ----------
        if (magaT != null && maga != null && j != null)
        {
            float alvoX = xHeroina + lado * 2.15f;     // fica perto da cabeça dela (ela caiu para o lado da maga)
            maga.Virado = alvoX < magaT.position.x;
            maga.Tocar("andar");
            while (Mathf.Abs(magaT.position.x - alvoX) > 0.02f)
            {
                magaT.position = Vector3.MoveTowards(magaT.position, new Vector3(alvoX, chao, 0f), 1.6f * Time.deltaTime);
                yield return null;
            }
            maga.Tocar("parado");
            maga.Virado = lado > 0;
        }
        StartCoroutine(Animar(k => { HUD.CenaVermelho = Mathf.Lerp(0.45f, 0.6f, k); HUD.CenaEscuro = 0.45f * k; }, 1.2f));
        yield return Esperar(0.8f);
        yield return StartCoroutine(Falar(arena.nomeMaga, arena.magaFinal, CorNomeMaga, null, null, 20f));

        // ---------- 14) fim ----------
        yield return StartCoroutine(Final(2.0f));
    }

    // Tela preta -> "CONTINUA..." -> créditos
    IEnumerator Final(float tempoPreto)
    {
        finalizando = true;
        HUD.CenaPular = -1f;
        HUD.RitmoCoracao = 2.2f;
        float preto0 = HUD.CenaPreto;
        yield return StartCoroutine(Animar(k => HUD.CenaPreto = Mathf.Lerp(preto0, 1f, k), tempoPreto));
        HUD.CoracaoMudo = true;
        volumeZumbido = 0f;
        if (zumbido != null) zumbido.Stop();
        yield return Esperar(0.7f);
        HUD.CenaTitulo = arena != null ? arena.textoContinua : "CONTINUA...";
        yield return StartCoroutine(Animar(k => HUD.CenaTituloAlfa = k, 1.5f));
        float t = 0f;
        while (t < 4f && !(t > 0.8f && Avancar()))
        {
            t += Time.deltaTime;
            yield return null;
        }
        yield return StartCoroutine(Animar(k => HUD.CenaTituloAlfa = 1f - k, 0.8f));
        HUD.CenaFaixas = 0f;
        GerenciadorJogo g = GerenciadorJogo.Instancia;
        if (g != null)
        {
            if (arena != null && !string.IsNullOrEmpty(arena.tituloFimCapitulo)) g.tituloFinal = arena.tituloFimCapitulo;
            g.TerminarJogo();
        }
        else Salvamento.IrParaMenu();
    }

    // =================================================================
    //  PEDAÇOS DA CENA
    // =================================================================
    IEnumerator QuebrarPorta()
    {
        SpriteRenderer[] partes = porta.GetComponentsInChildren<SpriteRenderer>();
        Vector3[] origem = new Vector3[partes.Length];
        for (int i = 0; i < partes.Length; i++) origem[i] = partes[i].transform.localPosition;
        Vector2 centro = (Vector2)porta.transform.position + Vector2.up * 1.5f;
        float t = 0f, proximo = 0f;
        while (t < 1.0f)
        {
            t += Time.deltaTime;
            proximo -= Time.deltaTime;
            float forca = 0.03f + 0.1f * t;
            for (int i = 0; i < partes.Length; i++)
                if (partes[i] != null) partes[i].transform.localPosition = origem[i] + (Vector3)(Random.insideUnitCircle * forca);
            if (proximo <= 0f)
            {
                proximo = 0.22f;
                GerenciadorAudio.Tocar(Som.Pouso, 0.7f, 0.2f);
                GerenciadorEfeitos.Particulas(centro + Random.insideUnitCircle * 0.8f, new Color(0.5f, 0.42f, 0.7f), 4, 3f, 0.12f, 10f, 0.4f);
            }
            CameraSeguir.Tremer(0.08f + 0.15f * t, 0.15f);
            yield return null;
        }
        for (int i = 0; i < partes.Length; i++) if (partes[i] != null) partes[i].enabled = false;
        RotuloMundo rotulo = porta.GetComponent<RotuloMundo>();
        if (rotulo != null) rotulo.enabled = false;
        GerenciadorEfeitos.Particulas(centro, new Color(0.55f, 0.45f, 0.8f), 36, 10f, 0.24f, 14f, 1.0f);
        GerenciadorEfeitos.Particulas(centro, new Color(0.95f, 0.78f, 0.35f), 16, 8f, 0.16f, 14f, 0.8f);
        GerenciadorEfeitos.Particulas(centro, new Color(0.15f, 0.05f, 0.25f), 26, 6f, 0.3f, -2f, 1.1f);
        GerenciadorAudio.Tocar(Som.Quebrar, 1f, 0f);
        GerenciadorAudio.Tocar(Som.Trovao, 0.7f, 0f);
        HUD.Flash(Clarao, 0.3f);
        CameraSeguir.Tremer(0.5f, 0.4f);
    }

    void CriarPortal(Vector2 centro)
    {
        GameObject go = new GameObject("Portal");
        go.transform.position = centro;
        go.transform.localScale = Vector3.zero;
        portalT = go.transform;
        portalNucleo = AnimadorSprite.Criar(portalT, "portal", 3, mat);
        if (portalNucleo != null) portalNucleo.Tocar("nucleo");
        portalBorda = AnimadorSprite.Criar(portalT, "portal", 15, mat);
        if (portalBorda != null) portalBorda.Tocar("borda");
        if (portalNucleo == null)
            Util2D.CriarRetangulo("Portal (sem arte)", portalT, new Vector2(8.5f, 8.5f), new Color(0.15f, 0.03f, 0.25f, 0.95f), 3, Vector3.zero);
        zumbido = gameObject.AddComponent<AudioSource>();
        zumbido.playOnAwake = false;
        zumbido.loop = true;
        zumbido.spatialBlend = 0f;
        zumbido.clip = SonsProcedurais.Gerar(Som.Portal);
        zumbido.volume = 0f;
        zumbido.Play();
    }

    // O chefe é só um ROSTO (olhos e boca) no escuro do portal: na frente do núcleo, atrás da borda
    void CriarVilao(Vector2 centroPortal)
    {
        GameObject go = new GameObject("Chefe Final");
        go.transform.position = new Vector3(centroPortal.x, centroPortal.y + 0.2f, 0f);
        go.transform.localScale = Vector3.one * ESCALA_PORTAL;
        vilaoT = go.transform;
        vilao = AnimadorSprite.Criar(vilaoT, "soberano", 8, mat);
        if (vilao != null)
        {
            vilao.Tocar("abrir");          // os olhos se abrindo
            vilao.Cor = new Color(1f, 1f, 1f, 0f);
        }
        else
        {
            // sem a arte: dois olhos amarelos simples
            Util2D.CriarRetangulo("Olho", vilaoT, new Vector2(0.9f, 0.25f), Amarelo, 8, new Vector3(-0.9f, OLHOS_VILAO, 0f));
            Util2D.CriarRetangulo("Olho", vilaoT, new Vector2(0.9f, 0.25f), Amarelo, 8, new Vector3(0.9f, OLHOS_VILAO, 0f));
        }
    }

    // Para onde o chefe olha: um ponto (olha para baixo, para aquele lado) ou null (para a frente)
    void VilaoOlhar(Vector2? alvo)
    {
        vilaoOlhando = alvo.HasValue;
        if (vilao == null) return;
        if (alvo.HasValue && vilaoT != null) vilao.Virado = alvo.Value.x < vilaoT.position.x;   // desenhado olhando para a direita
        vilao.Tocar(vilaoOlhando ? "olhar" : "parado");
    }

    Vector2 OlhosDoVilao()
    {
        if (vilaoT == null) return portalT != null ? (Vector2)portalT.position : Vector2.zero;
        return (Vector2)vilaoT.position + Vector2.up * (OLHOS_VILAO * vilaoT.localScale.y);
    }

    // Balanço de quem está flutuando (bem de leve)
    static Vector3 Balanco(float t)
    {
        return new Vector3(Mathf.Sin(t * 2.3f) * 0.07f, Mathf.Sin(t * 3.1f) * 0.05f, 0f);
    }

    // O poder dele em volta da heroína: contorno amarelo pulsando, fumaça preta subindo,
    // faíscas e um fio de luz amarela saindo dos olhos dele até ela
    IEnumerator AuraDoPoder()
    {
        auraAtiva = true;
        float proximo = 0f;
        while (auraAtiva && j != null)
        {
            j.ContornoDeCena(new Color(1f, 0.78f, 0.22f, 0.5f + 0.25f * Mathf.Sin(Time.time * 9f)));
            proximo -= Time.deltaTime;
            if (proximo <= 0f)
            {
                proximo = 0.05f;
                Vector2 c = j.Centro;
                Vector2 r = new Vector2(Random.Range(-0.45f, 0.45f), Random.Range(-0.75f, 0.6f));
                GerenciadorEfeitos.Particulas(c + r, Fumaca, 1, 1.2f, 0.16f, -2.5f, 0.7f, Vector2.up, 30f);
                if (Random.value < 0.5f)
                    GerenciadorEfeitos.Particulas(c + r * 1.2f, Amarelo, 1, 1.6f, 0.07f, 0f, 0.45f);
                if (vilaoT != null && Random.value < 0.35f)
                {
                    Vector2 o = OlhosDoVilao() + Random.insideUnitCircle * 0.3f;
                    Vector2 d = c - o;
                    GerenciadorEfeitos.Particulas(o, Amarelo, 1, d.magnitude * 1.1f, 0.08f, 0f, 0.9f, d.normalized, 6f);
                }
            }
            yield return null;
        }
        if (j != null) j.ContornoDeCena(Color.clear);
    }

    void CriarGarra(Vector2 pos, float lado)
    {
        GameObject go = new GameObject("Garra");
        go.transform.position = pos;
        garraT = go.transform;
        garra = AnimadorSprite.Criar(garraT, "garra", 23, mat);
        if (garra != null)
        {
            garra.Tocar("aberta");          // bem aberta (os dedos mexendo)
            garra.Virado = lado > 0;       // a garra é desenhada apontando para a direita
            garra.Cor = new Color(1f, 1f, 1f, 0f);
        }
    }

    IEnumerator MagaAparece(Vector2 pes, float olhar)
    {
        // coluna de luz descendo
        SpriteRenderer coluna = Util2D.CriarRetangulo("Coluna de Luz", null, new Vector2(18f, 0.8125f), new Color(0.7f, 0.95f, 1f, 0.9f), 24,
                                                       new Vector3(pes.x, pes.y + 9f, 0f));
        if (TexturaEfeito.Ladrilho(coluna, "feixe", false, 14f)) coluna.color = Color.white;
        coluna.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        coluna.transform.localScale = new Vector3(1f, 1.4f, 1f);
        GerenciadorAudio.Tocar(Som.Magia, 1f, 0f);
        GerenciadorAudio.Tocar(Som.Surgir, 0.8f, 0f);
        HUD.Flash(new Color(0.8f, 1f, 1f, 0.5f), 0.3f);
        GerenciadorEfeitos.Particulas(pes + Vector2.up * 0.2f, Ciano, 26, 6f, 0.16f, -4f, 0.9f, Vector2.up, 120f);

        GameObject go = new GameObject("Maga");
        go.transform.position = new Vector3(pes.x, pes.y, 0f);
        magaT = go.transform;
        maga = AnimadorSprite.Criar(magaT, "maga", 18, mat);
        if (maga != null)
        {
            maga.Tocar("parado");
            maga.Virado = olhar < 0;
            maga.Cor = new Color(1f, 1f, 1f, 0f);
        }
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.8f);
            Color c = coluna.color;
            c.a = 1f - k;
            coluna.color = c;
            coluna.transform.localScale = new Vector3(1f, Mathf.Lerp(1.4f, 0.3f, k), 1f);
            if (maga != null) maga.Cor = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 1.6f));
            yield return null;
        }
        Destroy(coluna.gameObject);
    }

    // Feixe de luz do cajado até a heroína (quebra o poder que a segura no ar)
    IEnumerator Feixe(Vector2 de, Vector2 para)
    {
        SpriteRenderer f = Util2D.CriarRetangulo("Feixe de Luz", null, new Vector2(0.1f, 0.8125f), new Color(0.8f, 1f, 1f), 24, de);
        if (TexturaEfeito.Ladrilho(f, "feixe", false, 14f)) f.color = Color.white;
        Vector2 d = para - de;
        f.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        f.transform.localScale = new Vector3(1f, 0.8f, 1f);
        GerenciadorAudio.Tocar(Som.Magia, 1f, 0f);
        HUD.Flash(new Color(0.8f, 1f, 1f, 0.45f), 0.25f);
        float t = 0f;
        while (t < 0.14f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.14f);
            Vector2 b = Vector2.Lerp(de, para, k);
            f.transform.position = (de + b) * 0.5f;
            f.size = new Vector2(Mathf.Max(0.05f, (b - de).magnitude), 0.8125f);
            yield return null;
        }
        GerenciadorEfeitos.Particulas(para, Color.white, 12, 6f, 0.12f, 0f, 0.4f);
        yield return Esperar(0.35f);
        StartCoroutine(SumirFeixe(f));
    }

    IEnumerator SumirFeixe(SpriteRenderer f)
    {
        float t = 0f;
        while (t < 0.4f && f != null)
        {
            t += Time.deltaTime;
            Color c = f.color;
            c.a = 1f - t / 0.4f;
            f.color = c;
            f.transform.localScale = new Vector3(1f, 0.8f * (1f - t / 0.4f * 0.7f), 1f);
            yield return null;
        }
        if (f != null) Destroy(f.gameObject);
    }

    // Faíscas azuis (o poder do trovão) saindo do corpo do Fulgor e indo para o portal
    IEnumerator PoderSaindoDoCorpo()
    {
        Chefe fulgor = arena.chefe;
        if (fulgor == null || portalT == null) yield break;
        Vector2 corpo = fulgor.PosicaoDoCorpo + Vector2.up * 0.4f;
        Vector2 dir = ((Vector2)portalT.position - corpo).normalized;
        float dist = Vector2.Distance(portalT.position, corpo);
        while (true)
        {
            GerenciadorEfeitos.Particulas(corpo + Random.insideUnitCircle * 0.6f, new Color(0.55f, 0.9f, 1f), 2, dist * 0.9f, 0.12f, 0f, 1.0f, dir, 14f);
            yield return Esperar(0.12f);
        }
    }

    // Partículas sendo puxadas para dentro do portal
    void Sugar(Vector2 centro, float raio)
    {
        float a = Random.Range(0f, Mathf.PI * 2f);
        Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        GerenciadorEfeitos.Particulas(centro + d * raio, Random.value < 0.5f ? Fumaca : Amarelo, 2, raio * 1.4f, 0.14f, 0f, 0.6f, -d, 12f);
    }

    IEnumerator Desmaio(float atraso)
    {
        yield return Esperar(atraso);
        if (j == null) yield break;
        j.AnimacaoDeCena("desmaiar", true);
        GerenciadorAudio.Tocar(Som.Pouso, 0.6f, 0f);
        HUD.RitmoCoracao = 1.8f;
        float v0 = HUD.CenaVermelho;
        StartCoroutine(Animar(k => { HUD.CenaVermelho = Mathf.Max(HUD.CenaVermelho, Mathf.Lerp(v0, 0.55f, k)); HUD.CenaEscuro = 0.3f * k; }, 1.5f));
    }

    IEnumerator Tremer(Transform alvo, float forca, float duracao)
    {
        if (alvo == null) yield break;
        Vector3 origem = alvo.position;
        float t = 0f;
        while (t < duracao && alvo != null)
        {
            t += Time.deltaTime;
            alvo.position = origem + (Vector3)(Random.insideUnitCircle * forca * (1f - t / duracao));
            yield return null;
        }
        if (alvo != null) alvo.position = origem;
    }

    // =================================================================
    //  FALAS (letra por letra; E avança)
    // =================================================================
    IEnumerator Falar(string nome, string texto, Color corNome, Som? voz, AnimadorSprite falando, float letrasPorSegundo = 38f)
    {
        if (string.IsNullOrEmpty(texto)) yield break;
        // o chefe fala olhando para quem ele estava olhando
        bool olhando = falando != null && falando == vilao && vilaoOlhando;
        string animFalar = olhando ? "olharFalar" : "falar";
        string animParado = olhando ? "olhar" : "parado";
        if (voz.HasValue) GerenciadorAudio.Tocar(voz.Value, voz.Value == Som.Magia ? 0.35f : 0.7f, 0.04f);
        if (falando != null) falando.Tocar(animFalar);
        yield return null;      // não usa o mesmo aperto da fala anterior
        float t = 0f;
        while (true)
        {
            if (!GerenciadorJogo.Pausado) t += Time.deltaTime;
            int letras = Mathf.Min(texto.Length, Mathf.FloorToInt(t * letrasPorSegundo));
            bool completo = letras >= texto.Length;
            if (completo && falando != null) falando.Tocar(animParado);
            // o resto do texto fica invisível (assim as palavras não "pulam" de linha enquanto aparecem)
            string mostrar = completo ? texto : texto.Substring(0, letras) + "<color=#00000000>" + texto.Substring(letras) + "</color>";
            HUD.DialogoCena(nome, mostrar, completo ? "E: continuar" : "", corNome);
            if (Avancar())
            {
                if (!completo) t = texto.Length / letrasPorSegundo + 1f;
                else break;
            }
            yield return null;
        }
        if (falando != null) falando.Tocar(animParado);
        yield return null;
    }

    static bool Avancar()
    {
        return !GerenciadorJogo.Pausado && (Controles.InteragirPressionado || Controles.PuloPressionado);
    }

    // =================================================================
    //  AJUDANTES DE TEMPO
    // =================================================================
    static IEnumerator Esperar(float segundos)
    {
        float t = 0f;
        while (t < segundos)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }

    // Chama "passo(k)" com k indo de 0 a 1 durante "duracao" segundos
    static IEnumerator Animar(System.Action<float> passo, float duracao)
    {
        float t = 0f;
        while (t < duracao)
        {
            t += Time.deltaTime;
            passo(Mathf.Clamp01(t / duracao));
            yield return null;
        }
        passo(1f);
    }
}
