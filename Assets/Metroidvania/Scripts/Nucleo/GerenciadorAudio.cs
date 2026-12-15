using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Todos os sons do jogo.
// (sons novos sempre no FINAL da lista, para não bagunçar os que já foram escolhidos no Inspector)
public enum Som
{
    Pulo, Pouso, Ataque, Acerto, Pogo, Defesa, Parry, Dano, Morte,
    Coleta, Reliquia, Cura, MorteInimigo, Checkpoint, Sucesso,
    Aviso, GolpeInimigo, Surgir,
    Dash, Tiro, Quebrar, Barreira,
    Trovao, AvisoVermelho, Teleporte, Rugido, Espada,
    Coracao,
    Portal, Rachar, Corda, Magia, VozSombria,    // cena final
    PortaCorrer, Agua,                           // capítulo 2: porta de correr (shoji) e os pés entrando na água
    CorteMagico, ChoqueMagico, GeloQuebra,       // capítulo 2: a magia (o corte, o choque das duas magias) e o gelo quebrando
    Uivo, Vento, Carregar,                       // capítulo 2: lobo, rajada de vento e a energia carregando na espada
    Lanca, Estaca, Estilhacar, Cristal, Congelar, // capítulo 2: o Espectro Glacial (lança, estacas, se despedaçar, cristais, congelando)
    ExplosaoGelo, CristalSobe, CristalChoque, EsferaGlacial // a verdadeira forma: a explosão de ar congelante, os cristais da transformação, a esfera
}

// Trilhas geradas por código (para quando você não tem um arquivo de música)
// Automatica = escolhe pela cena: Fase1, Fase2, Fase3 ou Fase4 | Nenhuma = sem música
// Casa = capítulo 2, a casa da fonte termal (koto e flauta) | Montanha = capítulo 2, as Montanhas da Nevasca
public enum TrilhaGerada { Automatica = 0, Chefe = 1, Treino = 2, Ruinas = 3, Fortaleza = 4, Nenhuma = 5, Casa = 6, Montanha = 7 }

// =====================================================================
//  ÁUDIO
//  Toca efeitos sonoros e a trilha. Se você não colocar arquivos de som,
//  ele usa sons gerados por código (estilo 8-bits) para o protótipo.
//  Para usar sons de verdade: selecione "Gerenciadores" na Hierarchy,
//  e no GerenciadorAudio adicione itens em "Sons Personalizados".
// =====================================================================
public class GerenciadorAudio : MonoBehaviour
{
    public static GerenciadorAudio Instancia { get; private set; }

    [System.Serializable]
    public class SomPersonalizado
    {
        public Som som;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Header("Volumes")]
    [Range(0f, 1f)] public float volumeEfeitos = 0.8f;
    [Range(0f, 1f)] public float volumeMusica = 0.45f;

    [Header("Trilha sonora (arraste um arquivo de música aqui)")]
    public AudioClip musica;
    [Tooltip("Sem arquivo de música? Use uma trilha gerada por código (8-bits). Automatica = a música da fase")]
    public TrilhaGerada trilhaGerada = TrilhaGerada.Automatica;

    [Header("Sons personalizados (opcional)")]
    [Tooltip("Escolha o som e arraste o arquivo. O que ficar vazio usa o som gerado por código.")]
    public SomPersonalizado[] sonsPersonalizados = new SomPersonalizado[0];

    readonly Dictionary<Som, AudioClip> clips = new Dictionary<Som, AudioClip>();
    readonly Dictionary<Som, float> volumes = new Dictionary<Som, float>();
    AudioSource[] fontes;
    int proximaFonte;
    AudioSource fonteMusica, fonteMusicaReserva;
    readonly AudioClip[] trilhas = new AudioClip[3];
    readonly Dictionary<TrilhaCena, AudioClip> trilhasCena = new Dictionary<TrilhaCena, AudioClip>();
    int estagioMusica;
    float tomAlvo = 1f;
    Coroutine trocaDeMusica;
    float abafar = 1f, abafarAlvo = 1f;     // 1 = volume normal da música | menos = mais baixinha (conversas)

    void Awake()
    {
        Instancia = this;

        foreach (Som s in System.Enum.GetValues(typeof(Som)))
        {
            clips[s] = SonsProcedurais.Gerar(s);
            volumes[s] = 1f;
        }
        if (sonsPersonalizados != null)
        {
            foreach (SomPersonalizado p in sonsPersonalizados)
            {
                if (p == null || p.clip == null) continue;
                clips[p.som] = p.clip;
                volumes[p.som] = p.volume;
            }
        }

        fontes = new AudioSource[10];
        for (int i = 0; i < fontes.Length; i++)
        {
            fontes[i] = gameObject.AddComponent<AudioSource>();
            fontes[i].playOnAwake = false;
            fontes[i].spatialBlend = 0f;
        }
        fonteMusica = CriarFonteMusica();
        fonteMusicaReserva = CriarFonteMusica();
    }

    AudioSource CriarFonteMusica()
    {
        AudioSource f = gameObject.AddComponent<AudioSource>();
        f.playOnAwake = false;
        f.loop = true;
        f.spatialBlend = 0f;
        return f;
    }

    void Start()
    {
        if (musica != null)
        {
            fonteMusica.clip = musica;
            fonteMusica.volume = volumeMusica;
            fonteMusica.Play();
        }
        else
        {
            if (trilhaGerada == TrilhaGerada.Automatica) trilhaGerada = TrilhaDaCena();
            if (trilhaGerada == TrilhaGerada.Nenhuma) return;
            fonteMusica.clip = Trilha(0);
            fonteMusica.volume = volumeMusica;
            fonteMusica.Play();
            if (trilhaGerada == TrilhaGerada.Chefe) StartCoroutine(PrepararTrilhas());
        }
    }

    // Cada fase com a sua música (pelo nome da cena)
    static TrilhaGerada TrilhaDaCena()
    {
        string cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (cena.Contains("4")) return TrilhaGerada.Chefe;
        if (cena.Contains("3")) return TrilhaGerada.Fortaleza;
        if (cena.Contains("2")) return TrilhaGerada.Ruinas;
        return TrilhaGerada.Treino;
    }

    // Gera as versões rápidas aos poucos (um quadro para cada), para não travar
    IEnumerator PrepararTrilhas()
    {
        yield return null;
        Trilha(1);
        yield return null;
        Trilha(2);
    }

    AudioClip Trilha(int estagio)
    {
        estagio = Mathf.Clamp(estagio, 0, trilhas.Length - 1);
        if (trilhas[estagio] == null) trilhas[estagio] = MusicaProcedural.Gerar(trilhaGerada, estagio);
        return trilhas[estagio];
    }

    void Update()
    {
        abafar = Mathf.MoveTowards(abafar, abafarAlvo, Time.unscaledDeltaTime * 0.6f);
        if (trocaDeMusica == null && fonteMusica != null && fonteMusica.isPlaying) fonteMusica.volume = volumeMusica * abafar;
        if (fonteMusica != null && musica != null)
            fonteMusica.pitch = Mathf.MoveTowards(fonteMusica.pitch, tomAlvo, Time.unscaledDeltaTime * 0.5f);
    }

    // Ritmo da música da luta contra o chefe:
    // 0 = normal | 1 = luta (mais rápida) | 2 = fase 2 (mais rápida ainda) | -1 = silêncio
    public static void MusicaDoChefe(int estagio)
    {
        GerenciadorAudio i = Instancia;
        if (i == null || estagio == i.estagioMusica) return;
        i.estagioMusica = estagio;

        if (i.musica != null)
        {
            // música própria: acelera tocando mais rápido
            i.tomAlvo = estagio <= 0 ? 1f : (estagio == 1 ? 1.15f : 1.3f);
            if (estagio < 0) i.TrocarPara(null, 1.2f);
            else if (!i.fonteMusica.isPlaying) i.TrocarPara(i.musica, 0.5f);
            return;
        }
        if (i.trilhaGerada != TrilhaGerada.Chefe) return;
        i.TrocarPara(estagio < 0 ? null : i.Trilha(estagio), estagio < 0 ? 1.2f : 0.45f);
    }

    // Deixa a música mais baixinha (1 = normal), devagar. Ex.: numa conversa calma
    public static void AbafarMusica(float volume)
    {
        GerenciadorAudio i = Instancia;
        if (i != null) i.abafarAlvo = Mathf.Clamp01(volume);
    }

    // Faz a música sumir devagar (usado na cena final)
    public static void PararMusica(float duracao)
    {
        GerenciadorAudio i = Instancia;
        if (i == null) return;
        i.estagioMusica = -1;
        i.TrocarPara(null, duracao);
    }

    // ---------------- músicas da cena final (suspense, ação, calma) ----------------
    // Gera as três aos poucos (uma por quadro) para não travar na hora de tocar
    public static void PrepararMusicasDeCena()
    {
        GerenciadorAudio i = Instancia;
        if (i != null) i.StartCoroutine(i.GerarMusicasDeCena());
    }

    // Gera só as músicas pedidas (aos poucos), para tocar sem engasgar depois
    public static void PrepararMusicas(params TrilhaCena[] quais)
    {
        GerenciadorAudio i = Instancia;
        if (i != null && quais != null) i.StartCoroutine(i.GerarMusicas(quais));
    }

    IEnumerator GerarMusicas(TrilhaCena[] quais)
    {
        foreach (TrilhaCena q in quais)
        {
            yield return null;
            ClipDaCena(q);
        }
    }

    // Volta a tocar a música normal da fase (depois de uma música de cena)
    public static void VoltarMusicaDaFase(float cruzamento)
    {
        GerenciadorAudio i = Instancia;
        if (i == null) return;
        AudioClip c = i.musica != null ? i.musica : (i.trilhaGerada == TrilhaGerada.Nenhuma ? null : i.Trilha(0));
        AudioSource ouvindo = i.trocaDeMusica == null ? i.fonteMusica : i.fonteMusicaReserva;
        if (c != null && ouvindo != null && ouvindo.clip == c && ouvindo.isPlaying) return;
        i.estagioMusica = 0;
        i.tomAlvo = 1f;
        i.TrocarPara(c, cruzamento);
    }

    IEnumerator GerarMusicasDeCena()
    {
        foreach (TrilhaCena q in System.Enum.GetValues(typeof(TrilhaCena)))
        {
            yield return null;
            ClipDaCena(q);
        }
    }

    AudioClip ClipDaCena(TrilhaCena q)
    {
        AudioClip c;
        if (!trilhasCena.TryGetValue(q, out c) || c == null)
        {
            c = MusicaProcedural.GerarCena(q);
            trilhasCena[q] = c;
        }
        return c;
    }

    // Troca para uma música da cena final: a que está tocando some enquanto a nova entra ("cruzamento" em segundos)
    public static void MusicaDeCena(TrilhaCena qual, float cruzamento)
    {
        GerenciadorAudio i = Instancia;
        if (i == null) return;
        AudioClip c = i.ClipDaCena(qual);
        // já está tocando (ou entrando) essa mesma música? então deixa como está
        AudioSource ouvindo = i.trocaDeMusica == null ? i.fonteMusica : i.fonteMusicaReserva;
        if (ouvindo != null && ouvindo.clip == c && ouvindo.isPlaying) return;
        i.estagioMusica = -1;
        i.tomAlvo = 1f;
        if (i.fonteMusica != null) i.fonteMusica.pitch = 1f;
        i.TrocarPara(c, cruzamento);
    }

    void TrocarPara(AudioClip novo, float duracao)
    {
        if (trocaDeMusica != null) StopCoroutine(trocaDeMusica);
        trocaDeMusica = StartCoroutine(Cruzar(novo, duracao));
    }

    // Uma música some enquanto a outra entra
    IEnumerator Cruzar(AudioClip novo, float duracao)
    {
        AudioSource sai = fonteMusica, entra = fonteMusicaReserva;
        float volumeSai = sai.volume;
        if (novo != null)
        {
            entra.Stop();
            entra.clip = novo;
            entra.pitch = musica != null ? sai.pitch : 1f;
            entra.volume = 0f;
            entra.Play();
        }
        float t = 0f;
        while (t < duracao)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duracao);
            sai.volume = volumeSai * (1f - k);
            if (novo != null) entra.volume = volumeMusica * k;
            yield return null;
        }
        sai.Stop();
        if (novo != null)
        {
            fonteMusica = entra;
            fonteMusicaReserva = sai;
        }
        trocaDeMusica = null;
    }

    // Toca um som. Ex.: GerenciadorAudio.Tocar(Som.Pulo);
    public static void Tocar(Som som, float volume = 1f, float variacaoDeTom = 0.06f)
    {
        GerenciadorAudio i = Instancia;
        if (i == null || i.fontes == null) return;
        AudioClip clip;
        if (!i.clips.TryGetValue(som, out clip) || clip == null) return;

        AudioSource fonte = i.fontes[i.proximaFonte];
        i.proximaFonte = (i.proximaFonte + 1) % i.fontes.Length;
        fonte.pitch = 1f + Random.Range(-variacaoDeTom, variacaoDeTom);
        fonte.PlayOneShot(clip, volume * i.volumeEfeitos * i.volumes[som]);
    }
}
