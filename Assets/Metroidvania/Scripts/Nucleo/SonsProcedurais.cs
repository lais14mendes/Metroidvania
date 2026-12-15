using UnityEngine;

// =====================================================================
//  SONS GERADOS POR CÓDIGO (estilo 8-bits)
//  Servem para o protótipo já ter feedback sonoro. Depois é só trocar por
//  arquivos .wav/.ogg no GerenciadorAudio (campo "Sons Personalizados").
// =====================================================================
public static class SonsProcedurais
{
    const int TAXA = 44100; // amostras por segundo

    enum Onda { Seno, Quadrada, Triangular, Serra }

    public static AudioClip Gerar(Som som)
    {
        switch (som)
        {
            case Som.Pulo:         return Varredura("Pulo", 0.13f, 240f, 560f, Onda.Quadrada, 0.22f, 0f);
            case Som.Pouso:        return Batida("Pouso", 0.09f, 120f, 45f, 0.35f, 0.3f);
            case Som.Ataque:       return Sopro("Ataque", 0.12f, 0.85f, 0.12f, 0.35f);
            case Som.Acerto:       return Batida("Acerto", 0.15f, 190f, 48f, 0.75f, 0.55f);
            case Som.Pogo:         return Varredura("Pogo", 0.12f, 330f, 880f, Onda.Triangular, 0.35f, 0.05f);
            case Som.Defesa:       return Sopro("Defesa", 0.08f, 0.95f, 0.5f, 0.22f);
            case Som.Parry:        return Metal("Parry", 0.55f, 0.5f);
            case Som.Dano:         return Varredura("Dano", 0.24f, 360f, 90f, Onda.Quadrada, 0.3f, 0.25f);
            case Som.Morte:        return Varredura("Morte", 0.8f, 420f, 55f, Onda.Serra, 0.3f, 0.15f);
            case Som.Coleta:       return Notas("Coleta", new float[] { 988f, 1319f }, 0.055f, Onda.Quadrada, 0.16f, 0.06f);
            case Som.Reliquia:     return Notas("Reliquia", new float[] { 1047f, 1319f, 1568f, 2093f }, 0.08f, Onda.Triangular, 0.32f, 0.25f);
            case Som.Cura:         return Notas("Cura", new float[] { 523f, 784f, 1047f }, 0.07f, Onda.Seno, 0.35f, 0.15f);
            case Som.MorteInimigo: return Explosao("MorteInimigo", 0.35f, 0.5f);
            case Som.Checkpoint:   return Notas("Checkpoint", new float[] { 392f, 494f, 587f, 784f }, 0.1f, Onda.Seno, 0.35f, 0.35f);
            case Som.Sucesso:      return Notas("Sucesso", new float[] { 784f, 1047f, 1568f }, 0.085f, Onda.Quadrada, 0.18f, 0.2f);
            case Som.Aviso:        return Notas("Aviso", new float[] { 1760f, 2349f }, 0.05f, Onda.Seno, 0.22f, 0.12f);
            case Som.GolpeInimigo: return Sopro("GolpeInimigo", 0.16f, 0.6f, 0.06f, 0.4f);
            case Som.Surgir:       return Varredura("Surgir", 0.3f, 180f, 720f, Onda.Triangular, 0.28f, 0.2f);
            case Som.Dash:         return Sopro("Dash", 0.22f, 0.3f, 0.95f, 0.42f);
            case Som.Tiro:         return Varredura("Tiro", 0.12f, 900f, 300f, Onda.Quadrada, 0.22f, 0.1f);
            case Som.Quebrar:      return Explosao("Quebrar", 0.25f, 0.4f);
            case Som.Barreira:     return Varredura("Barreira", 0.25f, 120f, 60f, Onda.Serra, 0.3f, 0.4f);
            case Som.Trovao:       return Trovao("Trovao", 1.3f, 0.75f);
            case Som.AvisoVermelho:return Notas("AvisoVermelho", new float[] { 880f, 622f, 880f, 622f }, 0.055f, Onda.Serra, 0.3f, 0.04f);
            case Som.Teleporte:    return Varredura("Teleporte", 0.28f, 1800f, 220f, Onda.Quadrada, 0.26f, 0.35f);
            case Som.Rugido:       return Varredura("Rugido", 0.9f, 170f, 55f, Onda.Serra, 0.42f, 0.45f);
            case Som.Espada:       return Sopro("Espada", 0.4f, 0.35f, 0.95f, 0.45f);
            case Som.Coracao:      return Coracao("Coracao", 0.7f);
            case Som.Portal:       return Portal("Portal", 2.4f, 0.55f);
            case Som.Rachar:       return Rachar("Rachar", 0.55f, 0.6f);
            case Som.Corda:        return Chicote("Corda", 0.32f, 0.6f);
            case Som.Magia:        return Magia("Magia", 0.9f, 0.4f);
            case Som.VozSombria:   return VozSombria("VozSombria", 0.75f, 0.6f);
            case Som.PortaCorrer:  return PortaCorrer("PortaCorrer", 0.75f, 0.45f);
            case Som.Agua:         return Agua("Agua", 0.7f, 0.4f);
            case Som.CorteMagico:  return CorteMagico("CorteMagico", 0.5f, 0.5f);
            case Som.ChoqueMagico: return ChoqueMagico("ChoqueMagico", 1.8f, 0.8f);
            case Som.GeloQuebra:   return GeloQuebra("GeloQuebra", 0.7f, 0.55f);
            case Som.Uivo:         return Uivo("Uivo", 1.5f, 0.4f);
            case Som.Vento:        return Rajada("Vento", 1.8f, 0.42f);
            case Som.Carregar:     return Carregar("Carregar", 1.3f, 0.4f);
            case Som.Lanca:        return LancaVoando("Lanca", 0.55f, 0.5f);
            case Som.Estaca:       return EstacaSaindo("Estaca", 0.6f, 0.6f);
            case Som.Estilhacar:   return Estilhacar("Estilhacar", 1.2f, 0.7f);
            case Som.Cristal:      return CristalTilintando("Cristal", 0.9f, 0.35f);
            case Som.Congelar:     return Congelando("Congelar", 1.3f, 0.45f);
            case Som.ExplosaoGelo: return ExplosaoGelo("ExplosaoGelo", 2.4f, 0.95f);
            case Som.CristalSobe:  return CristalSobe("CristalSobe", 0.85f, 0.5f);
            case Som.CristalChoque:return CristalChoque("CristalChoque", 0.4f, 0.42f);
            case Som.EsferaGlacial:return EsferaGlacial("EsferaGlacial", 1.1f, 0.38f);
        }
        return null;
    }

    // ------------------------------------------------------------------
    //  A VERDADEIRA FORMA DO ESPECTRO (fase 3)
    // ------------------------------------------------------------------
    // A explosão de ar congelante: um estrondo grave, o ar rasgando e uma chuva de cacos de gelo (com eco: a arena é fechada)
    static AudioClip ExplosaoGelo(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 7272u;
        float lp = 0f, lp2 = 0f, ant = 0f, fg = 0f;
        const int CACOS = 70;
        float[] quando = new float[CACOS], freq = new float[CACOS], forca = new float[CACOS];
        for (int c = 0; c < CACOS; c++)
        {
            float a = (Ruido(ref semente) + 1f) * 0.5f;
            quando[c] = 0.05f + a * a * duracao * 0.75f;
            freq[c] = 1800f + (Ruido(ref semente) + 1f) * 2800f;
            forca[c] = (0.12f + (Ruido(ref semente) + 1f) * 0.15f) * (1f - a * 0.7f);
        }
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            fg += Mathf.Lerp(75f, 24f, Mathf.Clamp01(t / 0.6f)) / TAXA;
            float boom = Mathf.Sin(2f * Mathf.PI * fg) * Mathf.Exp(-t * 2.6f);
            float r = Ruido(ref semente);
            lp += (r - lp) * 0.12f;
            lp2 += (lp - lp2) * 0.12f;
            float ar = lp2 * 3.2f * Mathf.Exp(-t * 2.2f) * Mathf.Clamp01(t / 0.02f);
            float estalo = (r - ant) * Mathf.Exp(-t * 18f) * 0.8f;
            ant = r;
            float s = boom + ar + estalo;
            for (int c = 0; c < CACOS; c++)
            {
                float u = t - quando[c];
                if (u < 0f || u > 0.2f) continue;
                s += Mathf.Sin(2f * Mathf.PI * freq[c] * u) * Mathf.Exp(-u * 32f) * forca[c];
            }
            d[i] = s;
        }
        int atraso = Mathf.RoundToInt(0.11f * TAXA);
        for (int i = atraso; i < n; i++) d[i] += d[i - atraso] * 0.35f;
        return Criar(nome, d, volume);
    }

    // Um cristal subindo do chão: o gelo rangendo (um chiado que vai ficando agudo) e um "tim" de cristal no fim
    static AudioClip CristalSobe(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 8181u;
        float lp = 0f, ant = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float u = t / duracao;
            float r = Ruido(ref semente);
            lp += (r - lp) * Mathf.Lerp(0.04f, 0.35f, u);
            float rangido = (lp - ant * 0.5f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u / 0.8f)) * 0.9f;
            ant = lp;
            float s = rangido * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * (18f + 30f * u) * t));
            float tt = t - duracao * 0.62f;
            if (tt > 0f)
                s += (Mathf.Sin(2f * Mathf.PI * 2093f * tt) * 0.4f + Mathf.Sin(2f * Mathf.PI * 2093f * 2.76f * tt) * 0.15f) * Mathf.Exp(-tt * 9f);
            d[i] = s;
        }
        return Criar(nome, d, volume);
    }

    // Cristais se chocando: dois "tlins" de vidro meio desafinados
    static AudioClip CristalChoque(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 9191u;
        float[] fs = { 1760f, 2637f };
        float[] t0 = { 0f, 0.045f };
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float s = Ruido(ref semente) * Mathf.Exp(-t * 120f) * 0.4f;
            for (int k = 0; k < 2; k++)
            {
                float u = t - t0[k];
                if (u < 0f) continue;
                s += (Mathf.Sin(2f * Mathf.PI * fs[k] * u) * 0.45f + Mathf.Sin(2f * Mathf.PI * fs[k] * 2.71f * u) * 0.2f) * Mathf.Exp(-u * 14f);
            }
            d[i] = s;
        }
        return Criar(nome, d, volume);
    }

    // A esfera de energia glacial carregando: um zumbido que sobe e brilha (com um tremido)
    static AudioClip EsferaGlacial(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        float f1 = 0f, f2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float u = t / duracao;
            f1 += Mathf.Lerp(180f, 420f, u) / TAXA;
            f2 += Mathf.Lerp(1200f, 2400f, u) / TAXA;
            float env = Mathf.Clamp01(t / 0.08f) * (1f - Mathf.Clamp01((u - 0.85f) / 0.15f));
            float trem = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 11f * t);
            d[i] = (Mathf.Sin(2f * Mathf.PI * f1) * 0.5f + Mathf.Sin(2f * Mathf.PI * f2) * 0.18f * trem) * env;
        }
        return Criar(nome, d, volume);
    }

    // ------------------------------------------------------------------
    //  CAPÍTULO 2 (a casa da fonte termal)
    // ------------------------------------------------------------------
    // Porta de correr de madeira: "shhhhh" deslizando no trilho e um "toc" quando para
    static AudioClip PortaCorrer(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 3131u;
        float f1 = 0f, f2 = 0f;
        const float fim = 0.55f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float r = Ruido(ref semente);
            f1 += (r - f1) * 0.08f;            // chiado grave da madeira
            f2 += (f1 - f2) * 0.2f;
            float desliza = t < fim ? Mathf.Sin(Mathf.PI * t / fim) : 0f;
            float trilho = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 31f * t);   // as tábuas passando no trilho
            float s = f2 * 6f * desliza * trilho;
            float u = t - fim;
            if (u >= 0f) s += (Mathf.Sin(2f * Mathf.PI * 190f * u) * 0.8f + Ruido(ref semente) * 0.3f) * Mathf.Exp(-u * 38f);
            d[i] = s;
        }
        return Criar(nome, d, volume);
    }

    // Pés entrando na água quente: "splash" curtinho e umas bolhas
    static AudioClip Agua(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 5150u;
        float anterior = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float r = Ruido(ref semente);
            float agudo = r - anterior * 0.6f;
            anterior = r;
            float s = agudo * Mathf.Exp(-t * 14f) * 0.7f;
            s += Bolhas(t, 0.08f, 0.5f, 520f, 0.5f) + Bolhas(t, 0.18f, 0.6f, 760f, 0.35f) + Bolhas(t, 0.3f, 0.7f, 430f, 0.3f);
            d[i] = s;
        }
        return Criar(nome, d, volume);
    }

    // Uma bolha: um "plop" que sobe de tom
    static float Bolhas(float t, float t0, float dur, float f0, float amplitude)
    {
        float u = t - t0;
        if (u < 0f || u > dur) return 0f;
        float f = f0 * (1f + u * 9f);
        return Mathf.Sin(2f * Mathf.PI * f * u) * Mathf.Exp(-u * 30f) * amplitude;
    }

    // Som AMBIENTE da fonte termal (para tocar em loop): água borbulhando bem de leve e umas gotinhas.
    // As bolhas que passam do fim continuam no começo (o loop não tem emenda).
    public static AudioClip AmbienteFonteTermal()
    {
        const float duracao = 6f;
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 8080u;
        // água correndo baixinho (ruído grave que vai e volta 3 vezes no loop).
        // Gera um pedaço a mais no fim e mistura esse pedaço com o começo: o loop não tem emenda.
        int borda = TAXA / 4;
        float[] agua = new float[n + borda];
        float g1 = 0f, g2 = 0f;
        for (int i = 0; i < agua.Length; i++)
        {
            float t = i / (float)TAXA;
            float r = Ruido(ref semente);
            g1 += (r - g1) * 0.05f;
            g2 += (g1 - g2) * 0.05f;
            agua[i] = g2 * 7f * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * t * 3f / duracao));
        }
        for (int i = 0; i < n; i++) d[i] = agua[i];
        for (int i = 0; i < borda; i++)
        {
            float k = i / (float)borda;
            d[i] = agua[i] * k + agua[n + i] * (1f - k);
        }
        // bolhas e gotas
        for (int k = 0; k < 46; k++)
        {
            float t0 = (Ruido(ref semente) * 0.5f + 0.5f) * duracao;
            bool gota = k % 9 == 0;
            float f0 = gota ? 1300f + Ruido(ref semente) * 300f : 360f + (Ruido(ref semente) * 0.5f + 0.5f) * 520f;
            float amp = gota ? 0.25f : 0.12f + (Ruido(ref semente) * 0.5f + 0.5f) * 0.18f;
            int i0 = Mathf.RoundToInt(t0 * TAXA), dur = Mathf.RoundToInt(0.09f * TAXA);
            for (int i = 0; i < dur; i++)
            {
                float u = i / (float)TAXA;
                float f = f0 * (1f + u * (gota ? 4f : 11f));
                d[(i0 + i) % n] += Mathf.Sin(2f * Mathf.PI * f * u) * Mathf.Exp(-u * (gota ? 45f : 34f)) * amp;
            }
        }
        float pico = 0.0001f;
        for (int i = 0; i < n; i++) pico = Mathf.Max(pico, Mathf.Abs(d[i]));
        for (int i = 0; i < n; i++) d[i] *= 0.5f / pico;
        AudioClip clip = AudioClip.Create("AmbienteFonteTermal", n, 1, TAXA, false);
        clip.SetData(d, 0);
        return clip;
    }

    // ------------------------------------------------------------------
    static float Amostra(Onda onda, float fase)
    {
        float f = fase - Mathf.Floor(fase);
        switch (onda)
        {
            case Onda.Quadrada:   return f < 0.5f ? 0.6f : -0.6f;
            case Onda.Triangular: return 4f * Mathf.Abs(f - 0.5f) - 1f;
            case Onda.Serra:      return (2f * f - 1f) * 0.7f;
            default:              return Mathf.Sin(f * 2f * Mathf.PI);
        }
    }

    // Ruído branco (gerador "xorshift": rápido e sempre igual)
    static float Ruido(ref uint s)
    {
        s ^= s << 13;
        s ^= s >> 17;
        s ^= s << 5;
        return (s / (float)uint.MaxValue) * 2f - 1f;
    }

    static float Envelope(float t, float duracao)
    {
        const float ataque = 0.005f;
        if (t < ataque) return t / ataque;
        float k = Mathf.Clamp01(1f - (t - ataque) / Mathf.Max(0.0001f, duracao - ataque));
        return k * k;
    }

    // Normaliza o volume, suaviza as pontas (evita "estalo") e cria o AudioClip.
    static AudioClip Criar(string nome, float[] dados, float volume)
    {
        float pico = 0.0001f;
        for (int i = 0; i < dados.Length; i++) pico = Mathf.Max(pico, Mathf.Abs(dados[i]));
        float k = volume / pico;
        for (int i = 0; i < dados.Length; i++) dados[i] *= k;

        int borda = Mathf.Min(64, dados.Length / 4);
        for (int i = 0; i < borda; i++)
        {
            float m = i / (float)borda;
            dados[i] *= m;
            dados[dados.Length - 1 - i] *= m;
        }

        AudioClip clip = AudioClip.Create(nome, dados.Length, 1, TAXA, false);
        clip.SetData(dados, 0);
        return clip;
    }

    // Tom que sobe ou desce (pulo, dano, pogo...)
    static AudioClip Varredura(string nome, float duracao, float f0, float f1, Onda onda, float volume, float ruido)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        float fase = 0f;
        uint semente = 12345u;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float freq = f0 * Mathf.Pow(f1 / f0, t / duracao);
            fase += freq / TAXA;
            float s = Amostra(onda, fase) * (1f - ruido) + Ruido(ref semente) * ruido;
            d[i] = s * Envelope(t, duracao);
        }
        return Criar(nome, d, volume);
    }

    // Ruído filtrado: o "vush" da espada
    static AudioClip Sopro(string nome, float duracao, float brilhoInicio, float brilhoFim, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 777u;
        float filtro = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float a = Mathf.Lerp(brilhoInicio, brilhoFim, t / duracao);
            a = a * a * 0.9f + 0.02f;
            filtro += (Ruido(ref semente) - filtro) * a;
            float env = t < 0.015f ? t / 0.015f : Mathf.Clamp01(1f - (t - 0.015f) / (duracao - 0.015f));
            d[i] = filtro * env;
        }
        return Criar(nome, d, volume);
    }

    // "Tum": tom grave que cai + estalinho (impacto do golpe, pouso)
    static AudioClip Batida(string nome, float duracao, float f0, float f1, float ruido, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        float fase = 0f;
        uint semente = 999u;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float freq = Mathf.Lerp(f0, f1, Mathf.Sqrt(t / duracao));
            fase += freq / TAXA;
            float corpo = Mathf.Sin(fase * 2f * Mathf.PI) * Mathf.Exp(-t * 18f);
            float estalo = Ruido(ref semente) * Mathf.Exp(-t * 90f) * ruido;
            d[i] = (corpo + estalo) * Mathf.Clamp01(1f - t / duracao);
        }
        return Criar(nome, d, volume);
    }

    // Som metálico do PARRY ("CLANG!")
    static AudioClip Metal(string nome, float duracao, float volume)
    {
        float[] freqs = { 1250f, 1871f, 2563f, 3318f, 4250f };
        float[] amps = { 1f, 0.7f, 0.5f, 0.35f, 0.22f };
        float[] quedas = { 7f, 9f, 12f, 16f, 22f };
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 4242u;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float s = 0f;
            for (int k = 0; k < freqs.Length; k++)
                s += Mathf.Sin(2f * Mathf.PI * freqs[k] * t) * amps[k] * Mathf.Exp(-t * quedas[k]);
            s += Ruido(ref semente) * Mathf.Exp(-t * 120f) * 1.2f;          // ataque
            s += Mathf.Sin(2f * Mathf.PI * 140f * t) * Mathf.Exp(-t * 30f) * 0.8f; // corpo
            d[i] = s * Mathf.Clamp01(1f - t / duracao);
        }
        return Criar(nome, d, volume);
    }

    // "CRACK... BRRRUM": trovão (estalo forte e um ronco grave que vai sumindo)
    static AudioClip Trovao(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 8080u;
        float grave = 0f, medio = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float r = Ruido(ref semente);
            medio += (r - medio) * 0.3f;
            grave += (r - grave) * 0.015f;
            float estalo = r * Mathf.Exp(-t * 30f);
            float meio = medio * Mathf.Exp(-t * 5f) * 0.9f;
            float ronco = grave * 7f * Mathf.Exp(-t * 2f) * (0.75f + 0.25f * Mathf.Sin(t * 21f));
            d[i] = (estalo + meio + ronco) * Mathf.Clamp01(1f - t / duracao);
        }
        return Criar(nome, d, volume);
    }

    // Zumbido grave do portal (feito para tocar em loop: as frequências fecham certinho no fim)
    static AudioClip Portal(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 4711u;
        float f1 = Mathf.Round(55f * duracao) / duracao, f2 = Mathf.Round(82.5f * duracao) / duracao, f3 = Mathf.Round(110.5f * duracao) / duracao;
        float trem = Mathf.Round(3f * duracao) / duracao;
        float ruido = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            ruido += (Ruido(ref semente) - ruido) * 0.02f;
            float s = Amostra(Onda.Serra, f1 * t) * 0.6f + Amostra(Onda.Serra, f2 * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * f3 * t) * 0.25f;
            s *= 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * trem * t);
            d[i] = s + ruido * 2.5f;
        }
        return Criar(nome, d, volume);
    }

    // Estalos de algo rachando (vidro / pedra) com um "pling" agudo
    static AudioClip Rachar(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 2024u;
        float[] estalos = { 0f, 0.07f, 0.12f, 0.2f, 0.26f, 0.35f, 0.41f };
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float s = 0f;
            for (int k = 0; k < estalos.Length; k++)
            {
                float u = t - estalos[k];
                if (u >= 0f) s += Ruido(ref semente) * Mathf.Exp(-u * 260f) * (1f - k * 0.08f);
            }
            s += Mathf.Sin(2f * Mathf.PI * 2830f * t) * Mathf.Exp(-t * 9f) * 0.25f;
            s += Mathf.Sin(2f * Mathf.PI * 4170f * t) * Mathf.Exp(-t * 12f) * 0.15f;
            d[i] = s;
        }
        return Criar(nome, d, volume);
    }

    // "Fiuuu-TÁ": a corda estalando (chicote)
    static AudioClip Chicote(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 77u;
        float filtro = 0f, fase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float k = t / duracao;
            filtro += (Ruido(ref semente) - filtro) * Mathf.Lerp(0.05f, 0.9f, Mathf.Clamp01(k * 3f));
            float estalo = t > 0.08f ? Ruido(ref semente) * Mathf.Exp(-(t - 0.08f) * 70f) * 1.6f : 0f;
            fase += Mathf.Lerp(160f, 60f, k) / TAXA;
            float corpo = Mathf.Sin(fase * 2f * Mathf.PI) * Mathf.Exp(-t * 14f) * 0.6f;
            d[i] = (filtro * (1f - k) + estalo + corpo);
        }
        return Criar(nome, d, volume);
    }

    // Brilho mágico: notas subindo + cintilar
    static AudioClip Magia(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 999u;
        float[] notas = { 1047f, 1319f, 1568f, 2093f, 2637f };
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float s = 0f;
            for (int k = 0; k < notas.Length; k++)
            {
                float u = t - k * 0.07f;
                if (u < 0f) continue;
                s += Mathf.Sin(2f * Mathf.PI * notas[k] * u) * Mathf.Exp(-u * 4.5f) * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 9f * u));
            }
            s += Ruido(ref semente) * 0.08f * Mathf.Exp(-t * 3f) * (Ruido(ref semente) > 0.9f ? 6f : 0.2f);
            d[i] = s * Mathf.Clamp01(1f - t / duracao);
        }
        return Criar(nome, d, volume);
    }

    // ------------------------------------------------------------------
    //  CAPÍTULO 2: a MAGIA e as Montanhas da Nevasca
    // ------------------------------------------------------------------
    // Corte mágico: um "vush" de ar que corta + um brilho de cristal vibrando
    static AudioClip CorteMagico(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 4141u;
        float f1 = 0f, f2 = 0f;
        float[] cristal = { 1568f, 2349f, 3136f };
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float k = t / duracao;
            // o ar cortando: ruído que começa agudo e vai ficando grave
            float a = Mathf.Lerp(0.85f, 0.08f, Mathf.Sqrt(k));
            f1 += (Ruido(ref semente) - f1) * a;
            f2 += (f1 - f2) * 0.5f;
            float vush = (f1 - f2 * 0.6f) * (t < 0.02f ? t / 0.02f : Mathf.Exp(-(t - 0.02f) * 7f));
            // o brilho mágico: notas de cristal com vibrato rápido
            float brilho = 0f;
            for (int c = 0; c < cristal.Length; c++)
            {
                float u = t - c * 0.025f;
                if (u < 0f) continue;
                float vib = 1f + 0.012f * Mathf.Sin(2f * Mathf.PI * 13f * u);
                brilho += Mathf.Sin(2f * Mathf.PI * cristal[c] * vib * u) * Mathf.Exp(-u * 9f) * (0.5f - c * 0.12f);
            }
            float grave = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 70f, Mathf.Clamp01(t * 6f)) * t) * Mathf.Exp(-t * 18f);
            d[i] = vush * 1.1f + brilho * 0.45f + grave * 0.5f;
        }
        return Criar(nome, d, volume);
    }

    // O choque das duas magias: estrondo grave, chiado de energia e um sino de cristal ecoando
    static AudioClip ChoqueMagico(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 9191u;
        float g1 = 0f, g2 = 0f, chiado = 0f;
        float[] sino = { 523f, 784f, 1175f, 1661f, 2489f };
        float[] quedas = { 2.2f, 2.8f, 3.6f, 4.8f, 6f };
        float fase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float r = Ruido(ref semente);
            g1 += (r - g1) * 0.06f;
            g2 += (g1 - g2) * 0.06f;
            chiado += (r - chiado) * 0.5f;
            fase += Mathf.Lerp(90f, 32f, Mathf.Clamp01(t / 0.7f)) / TAXA;
            float boom = (Mathf.Sin(2f * Mathf.PI * fase) * 1.2f + g2 * 9f) * Mathf.Exp(-t * 3.2f) * Mathf.Clamp01(t / 0.004f);
            float energia = chiado * Mathf.Exp(-t * 9f) * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 47f * t));
            float s = 0f;
            for (int k = 0; k < sino.Length; k++)
                s += Mathf.Sin(2f * Mathf.PI * sino[k] * t + Mathf.Sin(2f * Mathf.PI * 5f * t) * 0.3f) * Mathf.Exp(-t * quedas[k]) * (0.5f - k * 0.07f);
            d[i] = (boom + energia * 0.8f + s * 0.55f) * Mathf.Clamp01((duracao - t) / 0.2f);
        }
        return Criar(nome, d, volume);
    }

    // Gelo quebrando: um "crash" e vários cacos tilintando
    static AudioClip GeloQuebra(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 2727u;
        float ant = 0f;
        // os cacos: (quando, frequência, força)
        const int CACOS = 22;
        float[] quando = new float[CACOS], freq = new float[CACOS], forca = new float[CACOS];
        for (int c = 0; c < CACOS; c++)
        {
            float a = (Ruido(ref semente) + 1f) * 0.5f;
            quando[c] = a * a * duracao * 0.75f;
            freq[c] = 2200f + (Ruido(ref semente) + 1f) * 2400f;
            forca[c] = 0.25f + (Ruido(ref semente) + 1f) * 0.3f;
        }
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float r = Ruido(ref semente);
            float agudo = r - ant;          // ruído "fino" (o estalo do gelo)
            ant = r;
            float s = agudo * Mathf.Exp(-t * 22f) * 0.9f;
            s += Mathf.Sin(2f * Mathf.PI * 95f * t) * Mathf.Exp(-t * 25f) * 0.6f;
            for (int c = 0; c < CACOS; c++)
            {
                float u = t - quando[c];
                if (u < 0f || u > 0.15f) continue;
                s += Mathf.Sin(2f * Mathf.PI * freq[c] * u) * Mathf.Exp(-u * 45f) * forca[c];
            }
            d[i] = s;
        }
        return Criar(nome, d, volume);
    }

    // Uivo de lobo: o tom sobe, segura tremendo e cai (com um pouco de sopro)
    static AudioClip Uivo(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 1313u;
        float fase = 0f, sopro = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float k = t / duracao;
            float f = k < 0.25f ? Mathf.Lerp(290f, 540f, Mathf.SmoothStep(0f, 1f, k / 0.25f))
                                : (k < 0.7f ? 540f + 12f * Mathf.Sin(2f * Mathf.PI * 5.5f * t) : Mathf.Lerp(540f, 380f, (k - 0.7f) / 0.3f));
            fase += f / TAXA;
            sopro += (Ruido(ref semente) - sopro) * 0.3f;
            float voz = Mathf.Sin(2f * Mathf.PI * fase) + 0.35f * Mathf.Sin(4f * Mathf.PI * fase) + 0.15f * Mathf.Sin(6f * Mathf.PI * fase);
            float env = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((duracao - t) / 0.35f);
            d[i] = (voz * 0.8f + sopro * 0.25f) * env;
        }
        return Criar(nome, d, volume);
    }

    // Rajada de vento: um "vuuuuh" que cresce, assobia e passa
    static AudioClip Rajada(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 6060u;
        float lp = 0f, bp1 = 0f, bp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float k = t / duracao;
            float r = Ruido(ref semente);
            lp += (r - lp) * 0.04f;
            // assobio: filtro ressonante que sobe e desce
            float fc = Mathf.Lerp(420f, 900f, Mathf.Sin(Mathf.PI * k));
            float w = 2f * Mathf.PI * fc / TAXA;
            float q = 0.985f;
            float novo = r * 0.02f + 2f * q * Mathf.Cos(w) * bp1 - q * q * bp2;
            bp2 = bp1;
            bp1 = novo;
            float env = Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.7f));
            d[i] = (lp * 5f + bp1 * 0.9f) * env * env;
        }
        return Criar(nome, d, volume);
    }

    // Energia carregando na espada: um zumbido que sobe e treme cada vez mais
    static AudioClip Carregar(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        float f1 = 0f, f2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float k = t / duracao;
            f1 += Mathf.Lerp(110f, 240f, k * k) / TAXA;
            f2 += Mathf.Lerp(880f, 1760f, k) / TAXA;
            float trem = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(6f, 22f, k) * t);
            float s = Amostra(Onda.Serra, f1) * 0.5f + Mathf.Sin(2f * Mathf.PI * f2) * 0.25f * k;
            d[i] = s * trem * Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((duracao - t) / 0.06f);
        }
        return Criar(nome, d, volume);
    }

    // ------------------------------------------------------------------
    //  CAPÍTULO 2: o ESPECTRO GLACIAL
    // ------------------------------------------------------------------
    // A lança de gelo voando: um "vuuush" que passa rasgando o ar + um tilintar agudo que desce
    static AudioClip LancaVoando(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 4141u;
        float lp = 0f, hp = 0f, ant = 0f, fase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float k = t / duracao;
            float r = Ruido(ref semente);
            lp += (r - lp) * Mathf.Lerp(0.08f, 0.35f, Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.6f)));
            hp = lp - ant;
            ant = lp;
            fase += Mathf.Lerp(3400f, 1500f, k) / TAXA;
            float vento = (lp * 0.7f + hp * 1.6f) * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.5f));
            float brilho = Mathf.Sin(2f * Mathf.PI * fase) * Mathf.Exp(-t * 9f) * 0.35f;
            d[i] = vento + brilho;
        }
        return Criar(nome, d, volume);
    }

    // Estaca de gelo saindo do chão: "tum" grave + estalo + o gelo crescendo (tilintar subindo)
    static AudioClip EstacaSaindo(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 5151u;
        float ant = 0f, fg = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            fg += Mathf.Lerp(120f, 45f, Mathf.Clamp01(t / 0.12f)) / TAXA;
            float tum = Mathf.Sin(2f * Mathf.PI * fg) * Mathf.Exp(-t * 14f) * 0.9f;
            float r = Ruido(ref semente);
            float estalo = (r - ant) * Mathf.Exp(-t * 30f) * 0.8f;
            ant = r;
            float cresce = 0f;
            for (int h = 0; h < 4; h++)
            {
                float u = t - 0.03f - h * 0.045f;
                if (u < 0f) continue;
                float f = 1800f + h * 520f + u * 1600f;
                cresce += Mathf.Sin(2f * Mathf.PI * f * u) * Mathf.Exp(-u * 16f) * 0.22f;
            }
            d[i] = tum + estalo + cresce;
        }
        return Criar(nome, d, volume);
    }

    // Ele se despedaça: um estouro grave, o gelo explodindo e muitos cacos caindo
    static AudioClip Estilhacar(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 6161u;
        float ant = 0f, lp = 0f, fg = 0f;
        const int CACOS = 46;
        float[] quando = new float[CACOS], freq = new float[CACOS], forca = new float[CACOS];
        for (int c = 0; c < CACOS; c++)
        {
            float a = (Ruido(ref semente) + 1f) * 0.5f;
            quando[c] = 0.02f + a * a * duracao * 0.8f;
            freq[c] = 1500f + (Ruido(ref semente) + 1f) * 2600f;
            forca[c] = (0.2f + (Ruido(ref semente) + 1f) * 0.25f) * (1f - a * 0.6f);
        }
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            fg += Mathf.Lerp(90f, 32f, Mathf.Clamp01(t / 0.3f)) / TAXA;
            float boom = Mathf.Sin(2f * Mathf.PI * fg) * Mathf.Exp(-t * 6f) * 0.8f;
            float r = Ruido(ref semente);
            lp += (r - lp) * 0.25f;
            float crash = ((r - ant) * 0.7f + lp * 0.5f) * Mathf.Exp(-t * 9f);
            ant = r;
            float s = boom + crash;
            for (int c = 0; c < CACOS; c++)
            {
                float u = t - quando[c];
                if (u < 0f || u > 0.18f) continue;
                s += Mathf.Sin(2f * Mathf.PI * freq[c] * u) * Mathf.Exp(-u * 38f) * forca[c];
            }
            d[i] = s;
        }
        return Criar(nome, d, volume);
    }

    // Cristal aparecendo: um sino de cristal (dois tons que não "casam", como vidro) tremendo
    static AudioClip CristalTilintando(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float trem = 1f + 0.25f * Mathf.Sin(2f * Mathf.PI * 7f * t);
            float s = Mathf.Sin(2f * Mathf.PI * 1568f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 1568f * 2.76f * t) * 0.25f
                    + Mathf.Sin(2f * Mathf.PI * 2349f * t) * 0.3f * Mathf.Clamp01((t - 0.06f) * 30f);
            d[i] = s * Mathf.Exp(-t * 4.5f) * trem * Mathf.Clamp01(t * 200f);
        }
        return Criar(nome, d, volume);
    }

    // O chão congelando: estalinhos cada vez mais rápidos (o gelo se espalhando) e um chiado frio que sobe
    static AudioClip Congelando(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 7171u;
        float ant = 0f, proximo = 0f, fase = 0f;
        float[] estalos = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float k = t / duracao;
            if (t >= proximo)
            {
                // um estalo: um "tic" agudo curtinho
                int dur = Mathf.Min(n - i, Mathf.RoundToInt(0.012f * TAXA));
                float f = 2600f + (Ruido(ref semente) + 1f) * 1800f;
                float forca = 0.4f + (Ruido(ref semente) + 1f) * 0.3f;
                for (int j = 0; j < dur; j++)
                    estalos[i + j] += Mathf.Sin(2f * Mathf.PI * f * j / TAXA) * Mathf.Exp(-j / (float)dur * 5f) * forca;
                proximo = t + Mathf.Lerp(0.09f, 0.012f, Mathf.Sqrt(k)) * (0.6f + (Ruido(ref semente) + 1f) * 0.4f);
            }
            float r = Ruido(ref semente);
            float chiado = (r - ant) * 0.25f * k;
            ant = r;
            fase += Mathf.Lerp(600f, 1400f, k) / TAXA;
            float tom = Mathf.Sin(2f * Mathf.PI * fase) * 0.08f * k;
            d[i] = estalos[i] + chiado + tom;
        }
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            d[i] *= Mathf.Clamp01((duracao - t) / 0.2f);
        }
        return Criar(nome, d, volume);
    }

    // Som AMBIENTE das Montanhas da Nevasca (loop de 8 s): vento uivando baixinho, com o tom indo e voltando.
    // Gera um pedaço a mais e mistura com o começo (o loop não tem emenda).
    public static AudioClip AmbienteVento()
    {
        const float duracao = 8f;
        int n = Mathf.CeilToInt(duracao * TAXA);
        int borda = TAXA / 2;
        float[] v = new float[n + borda];
        uint semente = 7171u;
        float lp1 = 0f, lp2 = 0f, bp1 = 0f, bp2 = 0f;
        for (int i = 0; i < v.Length; i++)
        {
            float t = i / (float)TAXA;
            float r = Ruido(ref semente);
            lp1 += (r - lp1) * 0.03f;
            lp2 += (lp1 - lp2) * 0.03f;
            float fc = 330f + 120f * Mathf.Sin(2f * Mathf.PI * t * 2f / duracao) + 60f * Mathf.Sin(2f * Mathf.PI * t * 5f / duracao);
            float w = 2f * Mathf.PI * fc / TAXA;
            const float q = 0.992f;
            float novo = r * 0.012f + 2f * q * Mathf.Cos(w) * bp1 - q * q * bp2;
            bp2 = bp1;
            bp1 = novo;
            float onda = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * t * 3f / duracao);
            v[i] = (lp2 * 14f + bp1 * 0.6f) * onda;
        }
        float[] d = new float[n];
        for (int i = 0; i < n; i++) d[i] = v[i];
        for (int i = 0; i < borda; i++)
        {
            float k = i / (float)borda;
            d[i] = v[i] * k + v[n + i] * (1f - k);
        }
        float pico = 0.0001f;
        for (int i = 0; i < n; i++) pico = Mathf.Max(pico, Mathf.Abs(d[i]));
        for (int i = 0; i < n; i++) d[i] *= 0.6f / pico;
        AudioClip clip = AudioClip.Create("AmbienteVento", n, 1, TAXA, false);
        clip.SetData(d, 0);
        return clip;
    }

    // Voz sombria: um rosnado grave e rouco (quando o chefe final fala)
    static AudioClip VozSombria(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 666u;
        float fase = 0f, filtro = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float k = t / duracao;
            fase += Mathf.Lerp(78f, 58f, k) / TAXA;
            filtro += (Ruido(ref semente) - filtro) * 0.12f;
            float rouco = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 23f * t);
            float s = (Amostra(Onda.Serra, fase) + Amostra(Onda.Serra, fase * 1.5f) * 0.4f + filtro * 1.2f) * rouco;
            float env = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((duracao - t) / 0.3f);
            d[i] = s * env;
        }
        return Criar(nome, d, volume);
    }

    // "Tum-tum": coração batendo (quando sobra só 1 vida)
    static AudioClip Coracao(string nome, float volume)
    {
        const float duracao = 0.62f;
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 3131u;
        float filtro = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            filtro += (Ruido(ref semente) - filtro) * 0.08f;   // ruído grave (o "baque")
            float s = Batimento(t, 0f, 62f, 1f) + Batimento(t, 0.24f, 72f, 0.75f);
            s += filtro * (Mathf.Exp(-t * 60f) + (t > 0.24f ? 0.75f * Mathf.Exp(-(t - 0.24f) * 60f) : 0f)) * 0.5f;
            d[i] = s * Mathf.Clamp01((duracao - t) / 0.05f);
        }
        return Criar(nome, d, volume);
    }

    // Uma batida: tom grave que cai um pouco + harmônico (para ouvir em caixinha de som pequena)
    static float Batimento(float t, float t0, float freq, float amplitude)
    {
        float u = t - t0;
        if (u < 0f) return 0f;
        float fase = freq * (0.6f * u + 0.4f * (1f - Mathf.Exp(-20f * u)) / 20f);   // frequência cai de f para 0.6f
        float env = (1f - Mathf.Exp(-u * 400f)) * Mathf.Exp(-u * 14f);
        float som = Mathf.Sin(2f * Mathf.PI * fase) + 0.55f * Mathf.Sin(4f * Mathf.PI * fase);
        return amplitude * som * env;
    }

    // "Puf": inimigo derrotado
    static AudioClip Explosao(string nome, float duracao, float volume)
    {
        int n = Mathf.CeilToInt(duracao * TAXA);
        float[] d = new float[n];
        uint semente = 31337u;
        float filtro = 0f, fase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            float a = Mathf.Lerp(0.6f, 0.04f, t / duracao);
            filtro += (Ruido(ref semente) - filtro) * a;
            fase += Mathf.Lerp(110f, 40f, t / duracao) / TAXA;
            float grave = Mathf.Sin(fase * 2f * Mathf.PI) * Mathf.Exp(-t * 10f);
            float env = Mathf.Exp(-t * 7f) * Mathf.Clamp01(1f - t / duracao);
            d[i] = (filtro * 0.9f + grave * 0.8f) * env;
        }
        return Criar(nome, d, volume);
    }

    // Sequência de notas (coleta, relíquia, checkpoint...)
    static AudioClip Notas(string nome, float[] notas, float duracaoNota, Onda onda, float volume, float cauda)
    {
        float total = duracaoNota * notas.Length + cauda;
        int n = Mathf.CeilToInt(total * TAXA);
        float[] d = new float[n];
        float fase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)TAXA;
            int idx = Mathf.Min(notas.Length - 1, (int)(t / duracaoNota));
            float tNota = t - idx * duracaoNota;
            float dur = idx == notas.Length - 1 ? duracaoNota + cauda : duracaoNota;
            fase += notas[idx] / TAXA;
            float env = tNota < 0.004f ? tNota / 0.004f : Mathf.Exp(-(tNota - 0.004f) * (4f / dur));
            d[i] = Amostra(onda, fase) * env;
        }
        return Criar(nome, d, volume);
    }
}
