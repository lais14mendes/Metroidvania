using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// =====================================================================
//  DECORADOR DA FASE — troca os retângulos lisos do cenário por pixel art
//  assim que a fase carrega (antes do primeiro quadro):
//   - blocos (chão, paredes, plataformas): texturas com grama/musgo/
//     ferrugem/mármore, bordas e profundidade
//   - fundo: céu em degradê com estrelas, lua, nuvens, montanhas,
//     floresta/ruínas/fortaleza/castelo, névoa, árvores e colunas
//   - objetos: espinhos, placas, fogueiras, porta de saída, barreiras,
//     portão e enfeites do salão do trono (os itens são feitos pelo
//     próprio Coletavel, para valer também para os que surgem no jogo)
//  Capítulo 2 (tema 5, a casa da fonte termal): madeira, tatame, shoji,
//  lanternas, bambu, a água quente e o jardim (enfeites com nome "Casa - ...").
//  Capítulo 2 (tema 6, as Montanhas da Nevasca): neve, gelo, rocha, a praga,
//  pinheiros nevados, o portão do reino (enfeites com nome "Neve - ...").
//  NÃO muda o mapa: posições, tamanhos e colisões continuam os mesmos.
//  Não precisa reconstruir as cenas. Sem as imagens (Resources/Cenario),
//  fica tudo como era antes.
// =====================================================================
public static class DecoradorDeFase
{
    public static bool Ligado = true;

    static int tema;
    static Material material;
    static Color corCeu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AoCarregarCena;
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    static void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        if (!Ligado) return;
        try
        {
            Decorar(cena);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Metroidvania: não deu para aplicar a arte do cenário (" + e.Message + "). O jogo segue com o visual simples.");
        }
    }

    // ------------------------------------------------------------------
    public static void Decorar(Scene cena)
    {
        if (!ArteCenario.Existe("lua")) return;            // imagens não estão no projeto
        GameObject[] raizes = cena.GetRootGameObjects();
        if (raizes.Length == 0) return;
        if (raizes[0].GetComponent<CenaDecorada>() != null) return;
        Camera cam = Camera.main;
        corCeu = cam != null ? cam.backgroundColor : Color.black;
        tema = DescobrirTema(cena, cam);
        // a fase pode dizer o tema (o capítulo 2 usa o tema 5, que não vem do nome da cena)
        foreach (GameObject r in raizes)
        {
            GerenciadorJogo g = r.GetComponentInChildren<GerenciadorJogo>(true);
            if (g != null && g.temaDoCenario > 0) { tema = g.temaDoCenario; break; }
        }
        if (tema == 0) return;
        raizes[0].AddComponent<CenaDecorada>();

        material = null;
        foreach (GameObject r in raizes)
        {
            foreach (SpriteRenderer sr in r.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.sharedMaterial != null) { material = sr.sharedMaterial; break; }
            if (material != null) break;
        }

        List<ArenaChefe> arenas = new List<ArenaChefe>();
        foreach (GameObject r in raizes) arenas.AddRange(r.GetComponentsInChildren<ArenaChefe>(true));
        HashSet<GameObject> dinamicos = new HashSet<GameObject>();
        foreach (ArenaChefe a in arenas)
        {
            if (a.trono != null) dinamicos.Add(a.trono);
            if (a.portao != null) dinamicos.Add(a.portao);
        }

        Passo("blocos", () => DecorarBlocos(raizes, dinamicos));
        Passo("objetos", () => DecorarObjetos(raizes, arenas));
        Passo("fundo", () => DecorarFundo(raizes));

        // a arena do chefe guarda as cores do fundo (fica vermelho na luta): atualiza
        foreach (ArenaChefe a in arenas) a.CapturarFundo();
    }

    static void Passo(string nome, System.Action acao)
    {
        try { acao(); }
        catch (System.Exception e)
        {
            Debug.LogWarning("Metroidvania: arte do cenário (" + nome + "): " + e.Message);
        }
    }

    static int DescobrirTema(Scene cena, Camera cam)
    {
        string n = cena.name;
        for (int i = n.Length - 1; i >= 0; i--)
        {
            if (!char.IsDigit(n[i])) continue;
            int d = n[i] - '0';
            if (d >= 1 && d <= 4) return d;
            break;
        }
        if (cam == null) return 0;
        // pela cor do céu das fases
        Color[] ceus = { new Color(0.07f, 0.08f, 0.14f), new Color(0.05f, 0.08f, 0.11f), new Color(0.08f, 0.045f, 0.06f), new Color(0.06f, 0.06f, 0.1f) };
        int melhor = 0;
        float dmin = 0.05f;
        for (int i = 0; i < ceus.Length; i++)
        {
            float dd = Distancia(cam.backgroundColor, ceus[i]);
            if (dd < dmin) { dmin = dd; melhor = i + 1; }
        }
        return melhor;
    }

    static float Distancia(Color a, Color b)
    {
        float r = a.r - b.r, g = a.g - b.g, bb = a.b - b.b;
        return Mathf.Sqrt(r * r + g * g + bb * bb);
    }

    static string MaterialDaCor(Color c, bool topo)
    {
        string melhor = null;
        float dmin = 9f;
        foreach (CatalogoCenario.CorMaterial cm in CatalogoCenario.Cores)
        {
            if (cm.tema != tema || cm.topo != topo) continue;
            float d = Distancia(c, cm.cor);
            if (d < dmin) { dmin = d; melhor = cm.nome; }
        }
        return melhor;
    }

    // ==================================================================
    //  BLOCOS
    // ==================================================================
    class Item
    {
        public AssadorDeBlocos.Bloco bloco;
        public SpriteRenderer sr;
        public SpriteRenderer topo;
    }

    static bool EhBloco(BoxCollider2D bc, out SpriteRenderer sr)
    {
        sr = null;
        if (bc == null || bc.isTrigger) return false;
        GameObject go = bc.gameObject;
        sr = go.GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return false;
        if (go.GetComponent<Rigidbody2D>() != null || go.GetComponent<MonoBehaviour>() != null) return false;
        if (sr.color.a < 0.05f || Distancia(sr.color, corCeu) < 0.03f) return false;   // invisível de propósito
        Vector3 e = go.transform.lossyScale;
        if (Mathf.Abs(e.x - 1f) > 0.001f || Mathf.Abs(e.y - 1f) > 0.001f) return false;
        return true;
    }

    static SpriteRenderer TopoDo(Transform t)
    {
        for (int i = 0; i < t.childCount; i++)
        {
            Transform f = t.GetChild(i);
            if (f.name != "Topo" && f.name != "Grama") continue;
            SpriteRenderer sr = f.GetComponent<SpriteRenderer>();
            if (sr != null && sr.color.a > 0.05f) return sr;
        }
        return null;
    }

    static void DecorarBlocos(GameObject[] raizes, HashSet<GameObject> dinamicos)
    {
        List<Item> itens = new List<Item>();
        List<AssadorDeBlocos.Bloco> estaticos = new List<AssadorDeBlocos.Bloco>();
        foreach (GameObject r in raizes)
            foreach (BoxCollider2D bc in r.GetComponentsInChildren<BoxCollider2D>(true))
            {
                SpriteRenderer sr;
                if (!EhBloco(bc, out sr)) continue;
                string mat = MaterialDaCor(sr.color, false);
                if (mat == null) continue;
                SpriteRenderer topo = TopoDo(bc.transform);
                string nomeTopo = topo != null ? MaterialDaCor(topo.color, true) : null;
                Vector2 c = (Vector2)bc.transform.position + bc.offset;
                Vector2 s = bc.size;
                bool estatico = !dinamicos.Contains(bc.gameObject);
                AssadorDeBlocos.Bloco b = AssadorDeBlocos.Novo(c.x - s.x * 0.5f, c.y - s.y * 0.5f, c.x + s.x * 0.5f, c.y + s.y * 0.5f,
                                                               mat, nomeTopo, estatico);
                Item it = new Item();
                it.bloco = b; it.sr = sr; it.topo = topo;
                itens.Add(it);
                if (estatico) estaticos.Add(b);
            }
        if (estaticos.Count == 0) return;
        AssadorDeBlocos.Mundo mundo = AssadorDeBlocos.Preparar(estaticos);
        foreach (Item it in itens)
        {
            int w, h, ox, oy;
            Color32[] px = AssadorDeBlocos.Assar(it.bloco, mundo, out w, out h, out ox, out oy);
            if (px == null) continue;
            AssadorDeBlocos.CriarSprites(px, w, h, ox, oy, it.sr.transform, it.sr.sharedMaterial != null ? it.sr.sharedMaterial : material,
                                         it.sr.sortingOrder, it.sr.sortingLayerID, "Arte do bloco");
            it.sr.enabled = false;
            if (it.topo != null) it.topo.enabled = false;
        }
        // plataformas que quebram (todas as bordas à mostra)
        foreach (GameObject r in raizes)
            foreach (PlataformaQuebradica p in r.GetComponentsInChildren<PlataformaQuebradica>(true))
                Passo("plataforma", () => DecorarQuebradica(p, mundo));
    }

    static void DecorarQuebradica(PlataformaQuebradica p, AssadorDeBlocos.Mundo mundo)
    {
        Transform visual = p.visual != null ? p.visual : (p.transform.childCount > 0 ? p.transform.GetChild(0) : null);
        BoxCollider2D bc = p.GetComponent<BoxCollider2D>();
        if (visual == null || bc == null) return;
        SpriteRenderer vsr = visual.GetComponent<SpriteRenderer>();
        if (vsr == null) return;
        string mat = MaterialDaCor(vsr.color, false);
        if (mat == null) return;
        Vector2 c = (Vector2)p.transform.position + bc.offset;
        Vector2 s = bc.size;
        AssadorDeBlocos.Bloco b = AssadorDeBlocos.Novo(c.x - s.x * 0.5f, c.y - s.y * 0.5f, c.x + s.x * 0.5f, c.y + s.y * 0.5f, mat, null, false);
        int w, h, ox, oy;
        Color32[] px = AssadorDeBlocos.Assar(b, mundo, out w, out h, out ox, out oy);
        if (px == null) return;
        p.corDetritos = vsr.color;                // as pedrinhas que caem continuam da cor da pedra
        vsr.sprite = AssadorDeBlocos.SpriteUnico(px, w, h, "Plataforma que quebra");
        vsr.drawMode = SpriteDrawMode.Simple;
        vsr.color = Color.white;
        foreach (SpriteRenderer f in visual.GetComponentsInChildren<SpriteRenderer>(true))
            if (f != vsr) f.color = new Color(0f, 0f, 0f, 0f);   // rachaduras antigas (a textura já é rachada)
    }

    // ==================================================================
    //  OBJETOS
    // ==================================================================
    static SpriteRenderer NovoSprite(string nome, Transform pai, Vector3 posicao, int ordem, int camada)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.position = posicao;
        go.layer = pai.gameObject.layer;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        if (material != null) sr.sharedMaterial = material;
        sr.sortingLayerID = camada;
        sr.sortingOrder = ordem;
        return sr;
    }

    static SpriteRenderer Filho(Transform t, string nome)
    {
        Transform f = t.Find(nome);
        return f != null ? f.GetComponent<SpriteRenderer>() : null;
    }

    static void DecorarObjetos(GameObject[] raizes, List<ArenaChefe> arenas)
    {
        foreach (GameObject r in raizes)
        {
            foreach (Espinhos e in r.GetComponentsInChildren<Espinhos>(true)) Passo("espinhos", () => DecorarEspinhos(e));
            foreach (Fogueira f in r.GetComponentsInChildren<Fogueira>(true)) Passo("fogueira", () => DecorarFogueira(f));
            foreach (PortaSaida p in r.GetComponentsInChildren<PortaSaida>(true)) Passo("porta", () => DecorarPorta(p));
            foreach (BarreiraEnergia b in r.GetComponentsInChildren<BarreiraEnergia>(true)) Passo("barreira", () => DecorarBarreira(b));
            foreach (SpriteRenderer sr in r.GetComponentsInChildren<SpriteRenderer>(true))
            {
                SpriteRenderer s = sr;
                if (s.name == "Tabua") Passo("placa", () => DecorarPlaca(s));
                else Passo("enfeite", () => DecorarEnfeite(s));
            }
        }
        foreach (ArenaChefe a in arenas)
            if (a.portao != null) Passo("portao", () => DecorarPortao(a.portao));
    }

    static void DecorarEspinhos(Espinhos e)
    {
        ArteCenario.Imagem im = ArteCenario.Pegar(tema == 6 && ArteCenario.Existe("espinhosGelo6") ? "espinhosGelo6" : "espinhos");
        BoxCollider2D bc = e.GetComponent<BoxCollider2D>();
        if (im == null || bc == null) return;
        List<SpriteRenderer> pontas = new List<SpriteRenderer>();
        foreach (SpriteRenderer sr in e.GetComponentsInChildren<SpriteRenderer>(true)) pontas.Add(sr);
        if (pontas.Count == 0) return;
        Vector2 centro = (Vector2)e.transform.position + bc.offset;
        Vector2 ponta = pontas[0].transform.position;
        bool parede = bc.size.y > bc.size.x + 0.01f;
        float altura = im.Altura / ArteCenario.PPU;
        SpriteRenderer arte = NovoSprite("Arte - Espinhos", e.transform, Vector3.zero, pontas[0].sortingOrder, pontas[0].sortingLayerID);
        arte.sprite = im.Primeiro;
        arte.drawMode = SpriteDrawMode.Tiled;
        arte.tileMode = SpriteTileMode.Continuous;
        if (!parede)
        {
            arte.transform.position = new Vector3(centro.x, ponta.y, e.transform.position.z);
            arte.size = new Vector2(bc.size.x, altura);
            if (centro.y < ponta.y) arte.transform.rotation = Quaternion.Euler(0f, 0f, 180f);   // pontas para baixo (teto)
        }
        else
        {
            int lado = centro.x >= ponta.x ? 1 : -1;
            arte.transform.position = new Vector3(ponta.x, centro.y, e.transform.position.z);
            arte.transform.rotation = Quaternion.Euler(0f, 0f, lado > 0 ? -90f : 90f);
            arte.size = new Vector2(bc.size.y, altura);
        }
        foreach (SpriteRenderer sr in pontas) sr.enabled = false;
    }

    static void DecorarPlaca(SpriteRenderer tabua)
    {
        Transform placa = tabua.transform.parent;
        if (placa == null) return;
        SpriteRenderer poste = Filho(placa, "Poste");
        ArteCenario.Imagem im = ArteCenario.Pegar("placa");
        if (poste == null || im == null) return;
        SpriteRenderer arte = NovoSprite("Arte - Placa", placa, placa.position, tabua.sortingOrder, tabua.sortingLayerID);
        arte.sprite = im.Primeiro;
        poste.enabled = false;
        tabua.enabled = false;
    }

    static void DecorarFogueira(Fogueira f)
    {
        SpriteRenderer lenha = Filho(f.transform, "Lenha");
        ArteCenario.Imagem imL = ArteCenario.Pegar("lenha");
        ArteCenario.Imagem imC = ArteCenario.Pegar("chama");
        if (lenha != null && imL != null)
        {
            SpriteRenderer arte = NovoSprite("Arte - Lenha", f.transform, f.transform.position, lenha.sortingOrder, lenha.sortingLayerID);
            arte.sprite = imL.Primeiro;
            lenha.enabled = false;
        }
        if (f.chama != null && imC != null)
        {
            f.chama.sprite = imC.Primeiro;
            f.chama.drawMode = SpriteDrawMode.Simple;
            f.chama.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            ArteCenario.Animar(f.chama, imC);
            f.chamaColorida = true;
        }
    }

    static void DecorarPorta(PortaSaida p)
    {
        SpriteRenderer moldura = Filho(p.transform, "Moldura");
        SpriteRenderer dentro = Filho(p.transform, "Dentro");
        if (moldura != null && ArteCenario.Aplicar(moldura, "portaMoldura", SpriteDrawMode.Simple)) moldura.color = Color.white;
        if (dentro != null && ArteCenario.Aplicar(dentro, "portaPortal", SpriteDrawMode.Simple)) dentro.color = Color.white;
    }

    static void DecorarBarreira(BarreiraEnergia b)
    {
        if (b.brilho != null) ArteCenario.Aplicar(b.brilho, "barreiraCampo", SpriteDrawMode.Tiled);
        ArteCenario.Imagem im = ArteCenario.Pegar("barreiraNucleo");
        SpriteRenderer n = b.nucleo;
        if (n == null || im == null) return;
        Vector2 tam = n.size;
        bool deitada = tam.x > tam.y;
        float larg = im.Largura / ArteCenario.PPU;
        n.sprite = im.Primeiro;
        n.drawMode = SpriteDrawMode.Tiled;
        n.tileMode = SpriteTileMode.Continuous;
        if (deitada)
        {
            n.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            n.size = new Vector2(larg, tam.x);
            n.transform.localScale = new Vector3(tam.y / larg, 1f, 1f);
        }
        else
        {
            n.size = new Vector2(larg, tam.y);
            n.transform.localScale = new Vector3(tam.x / larg, 1f, 1f);
        }
        ArteCenario.Animar(n, im);
    }

    static void DecorarPortao(GameObject portao)
    {
        if (portao.transform.childCount == 0) return;
        Transform visual = portao.transform.GetChild(0);
        SpriteRenderer sr = visual.GetComponent<SpriteRenderer>();
        if (sr == null || !ArteCenario.Aplicar(sr, "portao", SpriteDrawMode.Sliced)) return;
        sr.color = Color.white;
        foreach (SpriteRenderer g in visual.GetComponentsInChildren<SpriteRenderer>(true))
            if (g != sr) g.enabled = false;
    }

    // Enfeites do salão do trono (pelo nome que o construtor da fase 4 dá)
    static void DecorarEnfeite(SpriteRenderer sr)
    {
        if (sr.name.StartsWith("Casa - "))
        {
            DecorarEnfeiteCasa(sr);
            return;
        }
        if (sr.name.StartsWith("Neve - "))
        {
            DecorarEnfeiteNeve(sr);
            return;
        }
        switch (sr.name)
        {
            case "Fundo da Arena": Trocar(sr, "arenaFundo", SpriteDrawMode.Sliced); break;
            case "Janela": Trocar(sr, "janela", SpriteDrawMode.Sliced); break;
            case "Estandarte": Trocar(sr, "estandarte", SpriteDrawMode.Sliced); break;
            case "Coluna quebrada": Trocar(sr, "colunaQuebrada", SpriteDrawMode.Tiled); break;
            case "Encosto do Trono": Trocar(sr, "encostoTrono", SpriteDrawMode.Sliced); break;
            case "Joia do Trono": Trocar(sr, "joiaTrono", SpriteDrawMode.Sliced); break;
            case "Raio do Estandarte":
                if (ArteCenario.Existe("estandarte")) sr.enabled = false;   // o raio já vem desenhado no estandarte
                break;
        }
    }

    static void Trocar(SpriteRenderer sr, string nome, SpriteDrawMode modo)
    {
        if (ArteCenario.Aplicar(sr, nome, modo)) sr.color = Color.white;
    }

    // Capítulo 2: os enfeites da casa (o construtor dá o nome "Casa - ..." e o retângulo de cada um)
    static void DecorarEnfeiteCasa(SpriteRenderer sr)
    {
        switch (sr.name.Substring(7))
        {
            // parede do fundo, porta e pergaminhos: no meio do retângulo
            case "Parede Shoji": Encostar(sr, "shoji5", 0); break;
            case "Faixa de Cima": Encostar(sr, "ranma5", 0); break;
            case "Vao da Porta": Encostar(sr, "portaVao5", 0); break;
            case "Porta de Correr": Encostar(sr, "portaFolha5", 0); break;
            case "Pergaminho": Encostar(sr, "kakejiku5", 0); break;
            case "Pedra do Caminho": Encostar(sr, "pedraPasso5", 0); break;
            // compridos (repetem)
            case "Viga": Trocar(sr, "viga5", SpriteDrawMode.Tiled); break;
            case "Pilar": Trocar(sr, "pilar5", SpriteDrawMode.Tiled); break;
            case "Agua Termal": Trocar(sr, "agua5", SpriteDrawMode.Tiled); break;
            case "Cerca de Bambu": LadrilharNaBase(sr, "cercaBambu5"); break;
            // em pé no chão (a base do retângulo)
            case "Lamparina": Encostar(sr, "andon5", -1); break;
            case "Bonsai": Encostar(sr, "bonsai5", -1); break;
            case "Mesinha de Cha": Encostar(sr, "mesaCha5", -1); break;
            case "Lanterna de Pedra": Encostar(sr, "lanternaPedra5", -1); break;
            case "Bambus": Encostar(sr, "bambus5", -1); break;
            case "Pedra Grande": Encostar(sr, "pedraGrande5", -1); break;
            case "Pedra Media": Encostar(sr, "pedraMedia5", -1); break;
            case "Bordo": Encostar(sr, "bordo5", -1); break;
            // pendurados (o topo do retângulo)
            case "Lanterna de Papel": Encostar(sr, "chochin5", 1); break;
            case "Cortina": Encostar(sr, "noren5", 1); break;
            // o pátio de treino
            case "Makiwara": Encostar(sr, "makiwara5", -1); break;
            case "Suporte de Espadas": Encostar(sr, "suporteEspada5", -1); break;
        }
    }

    // Capítulo 2: as Montanhas da Nevasca (o construtor dá o nome "Neve - ..." e o retângulo de cada um)
    static void DecorarEnfeiteNeve(SpriteRenderer sr)
    {
        switch (sr.name.Substring(7))
        {
            case "Portao do Reino": Encostar(sr, "portaoReino6", -1); break;
            case "Muralha": LadrilharNaBase(sr, "muralha6"); break;
            case "Pinheiro": Encostar(sr, "pinheiroNeve6", -1); break;
            case "Arvore Seca": Encostar(sr, "arvoreSeca6", -1); break;
            case "Praga": Encostar(sr, "praga6", -1); break;
            case "Rocha": Encostar(sr, "rochaNeve6", -1); break;
            case "Pilar": Encostar(sr, "pilarRuina6", -1); break;
            case "Arco da Arena": Encostar(sr, "arcoArena6", -1); break;
            case "Lanterna de Pedra": Encostar(sr, "lanternaPedra5", -1); break;
            // a parede do fundo das cavernas e túneis (repete); na praga, puxada para o roxo
            case "Fundo da Caverna": Trocar(sr, "fundoCaverna6", SpriteDrawMode.Tiled); break;
            case "Fundo da Praga":
                if (ArteCenario.Aplicar(sr, "fundoCaverna6", SpriteDrawMode.Tiled)) sr.color = new Color(1f, 0.6f, 0.92f);
                break;
        }
    }

    // Troca pelo desenho do tamanho dele e encosta: -1 = na base do retângulo, 0 = no meio, 1 = no topo
    static void Encostar(SpriteRenderer sr, string nome, int ancora)
    {
        Vector2 tam = sr.drawMode != SpriteDrawMode.Simple ? sr.size : (Vector2)sr.bounds.size;
        if (!ArteCenario.Aplicar(sr, nome, SpriteDrawMode.Simple)) return;
        sr.color = Color.white;
        if (ancora != 0) sr.transform.position += new Vector3(0f, ancora * tam.y * 0.5f, 0f);
    }

    // Repete na horizontal, com o desenho apoiado na base do retângulo (cerca)
    static void LadrilharNaBase(SpriteRenderer sr, string nome)
    {
        Vector2 tam = sr.size;
        if (!ArteCenario.Aplicar(sr, nome, SpriteDrawMode.Tiled)) return;
        sr.color = Color.white;
        sr.transform.position -= new Vector3(0f, tam.y * 0.5f, 0f);
    }

    // ==================================================================
    //  ITENS (chamado pelo Coletavel.Start — vale também para os que surgem)
    // ==================================================================
    public static void DecorarColetavel(Coletavel c)
    {
        if (!Ligado || c == null || c.visual == null) return;
        if (c.visual.Find("Arte") != null) return;
        string nome;
        float referencia;
        switch (c.tipo)
        {
            case Coletavel.Tipo.Gema: nome = "gema"; referencia = 0.4f; break;
            case Coletavel.Tipo.Reliquia: nome = "reliquia"; referencia = 0.62f; break;
            case Coletavel.Tipo.Coracao: nome = "coracao"; referencia = 0.5f; break;
            default: nome = c.habilidade == Habilidade.Escalada ? "luvas" : "botas"; referencia = 0.7f; break;
        }
        ArteCenario.Imagem im = ArteCenario.Pegar(nome);
        SpriteRenderer orig = c.visual.GetComponent<SpriteRenderer>();
        if (im == null || orig == null) return;
        float escala = orig.drawMode != SpriteDrawMode.Simple ? Mathf.Clamp(orig.size.x / referencia, 0.5f, 2f) : 1f;
        GameObject go = new GameObject("Arte");
        go.transform.SetParent(c.visual, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = c.tipo == Coletavel.Tipo.Gema ? Quaternion.Euler(0f, 0f, -45f) : Quaternion.identity;
        go.transform.localScale = new Vector3(escala, escala, 1f);
        go.layer = c.visual.gameObject.layer;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = im.Primeiro;
        if (orig.sharedMaterial != null) sr.sharedMaterial = orig.sharedMaterial;
        sr.sortingLayerID = orig.sortingLayerID;
        sr.sortingOrder = orig.sortingOrder;
        ArteCenario.Animar(sr, im);
        foreach (SpriteRenderer s in c.visual.GetComponentsInChildren<SpriteRenderer>(true))
            if (s != sr) s.enabled = false;
    }

    // ==================================================================
    //  FUNDO (parallax)
    // ==================================================================
    static void DecorarFundo(GameObject[] raizes)
    {
        Transform fundo = null;
        foreach (GameObject r in raizes) if (r.name == "Fundo") { fundo = r.transform; break; }
        if (fundo == null) return;

        // até onde a câmera anda (as faixas cobrem tudo isso, com sobra)
        float xIni = -20f, xFim = 160f;
        CameraSeguir cs = null;
        foreach (GameObject r in raizes)
        {
            cs = r.GetComponentInChildren<CameraSeguir>(true);
            if (cs != null) break;
        }
        if (cs != null)
        {
            xIni = cs.limiteMinimo.x - 12f;
            xFim = cs.limiteMaximo.x + 12f;
        }

        Sprite liso = null;
        Transform camadaLua = fundo.Find("Fundo - Lua");
        Transform longe = fundo.Find("Fundo - Montanhas longe");
        Transform perto = fundo.Find("Fundo - Montanhas perto");
        Transform ruinas = fundo.Find("Fundo - Ruinas");
        foreach (Transform t in new Transform[] { longe, perto, ruinas })
        {
            if (t == null) continue;
            SpriteRenderer s = t.GetComponentInChildren<SpriteRenderer>(true);
            if (s != null) { liso = s.sprite; break; }
        }

        // lua
        if (camadaLua != null)
        {
            SpriteRenderer lua = Filho(camadaLua, "Lua");
            if (lua != null) ArteCenario.Aplicar(lua, "lua", SpriteDrawMode.Simple);
        }

        // nuvens (camada nova, entre a lua e as montanhas)
        ArteCenario.Imagem nuv = ArteCenario.Pegar("nuvens" + tema);
        if (nuv != null)
        {
            GameObject cam = new GameObject("Fundo - Nuvens");
            cam.transform.SetParent(fundo, false);
            cam.transform.position = Vector3.zero;
            cam.AddComponent<Parallax>().fator = CatalogoCenario.FATOR_NUVENS;
            Faixa(cam.transform, nuv, xIni, xFim, CatalogoCenario.Y_NUVENS, -35, null);
        }

        if (longe != null && Esconder(longe))
            Faixa(longe, ArteCenario.Pegar("longe" + tema), xIni, xFim, CatalogoCenario.Y_LONGE, -30, liso);
        if (perto != null && Esconder(perto))
        {
            Faixa(perto, ArteCenario.Pegar("perto" + tema), xIni, xFim, CatalogoCenario.Y_PERTO, -20, liso);
            Faixa(perto, ArteCenario.Pegar("nevoa" + tema), xIni, xFim, CatalogoCenario.Y_NEVOA, -15, null);
        }
        if (ruinas != null) DecorarColunas(ruinas);

        // céu (preso na câmera): degradê + estrelas piscando
        ArteCenario.Imagem ceu = ArteCenario.Pegar("ceu" + tema);
        ArteCenario.Imagem est = ArteCenario.Pegar("estrelas" + tema);
        if (ceu != null || est != null)
        {
            GameObject go = new GameObject("Fundo - Ceu");
            go.transform.SetParent(fundo, false);
            CeuDecorado cd = go.AddComponent<CeuDecorado>();
            if (ceu != null)
            {
                cd.ceu = NovoSprite("Degrade", go.transform, Vector3.zero, -100, 0);
                cd.ceu.sprite = ceu.Primeiro;
                cd.ceu.drawMode = SpriteDrawMode.Tiled;
                cd.ceu.tileMode = SpriteTileMode.Continuous;
            }
            if (est != null)
            {
                cd.estrelas = NovoSprite("Estrelas", go.transform, Vector3.zero, -99, 0);
                cd.estrelas.sprite = est.Primeiro;
                cd.estrelas.drawMode = SpriteDrawMode.Tiled;
                cd.estrelas.tileMode = SpriteTileMode.Continuous;
                ArteCenario.Animar(cd.estrelas, est);
            }
            cd.Atualizar();
        }
    }

    // Esconde os retângulos antigos de uma camada (se a arte nova existir)
    static bool Esconder(Transform camada)
    {
        if (!ArteCenario.Existe("longe" + tema)) return false;
        foreach (SpriteRenderer s in camada.GetComponentsInChildren<SpriteRenderer>(true)) s.enabled = false;
        return true;
    }

    // Faixa que repete na horizontal (base em y), com a cor de baixo continuando para baixo
    static void Faixa(Transform camada, ArteCenario.Imagem im, float xIni, float xFim, float yBase, int ordem, Sprite liso)
    {
        if (im == null) return;
        float alt = im.Altura / ArteCenario.PPU;
        float meio = (xIni + xFim) * 0.5f, larg = xFim - xIni;
        Vector3 origem = camada.position;
        SpriteRenderer sr = NovoSprite(im.peca.nome, camada, origem + new Vector3(meio, yBase + alt * 0.5f, 0f), ordem, 0);
        sr.sprite = im.Primeiro;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = new Vector2(larg, alt);
        if (liso != null)
        {
            // preenchimento embaixo (cor da última linha da faixa)
            Color32 c = im.Pixels[im.Largura / 2];
            SpriteRenderer f = NovoSprite(im.peca.nome + " (base)", camada, origem + new Vector3(meio, yBase - 20f, 0f), ordem, 0);
            f.sprite = liso;
            f.drawMode = SpriteDrawMode.Sliced;
            f.size = new Vector2(larg, 40f);
            f.color = c;
        }
    }

    static void DecorarColunas(Transform camada)
    {
        List<SpriteRenderer> velhas = new List<SpriteRenderer>(camada.GetComponentsInChildren<SpriteRenderer>(true));
        // fase 1: árvores | montanhas da nevasca: pinheiros nevados | as outras: colunas
        bool comArvores = tema == 1 || tema == 6;
        string nomeArvore = tema == 6 ? "arvoreNeve" : "arvore";
        ArteCenario.Imagem[] arvores = { ArteCenario.Pegar(nomeArvore + "1"), ArteCenario.Pegar(nomeArvore + "2"), ArteCenario.Pegar(nomeArvore + "3") };
        ArteCenario.Imagem coluna = ArteCenario.Pegar("coluna" + tema);
        if (comArvores ? arvores[0] == null : coluna == null) return;
        foreach (SpriteRenderer v in velhas)
        {
            if (v.name != "Silhueta") continue;
            float h = v.drawMode != SpriteDrawMode.Simple ? v.size.y : 8f;
            Vector3 p = v.transform.position;
            Vector3 pe = new Vector3(p.x, p.y - h * 0.5f, p.z);
            SpriteRenderer sr = NovoSprite(comArvores ? "Arvore" : "Coluna", camada, pe, v.sortingOrder, v.sortingLayerID);
            if (comArvores)
            {
                ArteCenario.Imagem melhor = arvores[0];
                foreach (ArteCenario.Imagem a in arvores)
                    if (a != null && Mathf.Abs(a.Altura / ArteCenario.PPU - h) < Mathf.Abs(melhor.Altura / ArteCenario.PPU - h)) melhor = a;
                sr.sprite = melhor.Primeiro;
            }
            else
            {
                sr.sprite = coluna.Primeiro;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(coluna.Largura / ArteCenario.PPU, h);
            }
            v.enabled = false;
        }
    }
}
