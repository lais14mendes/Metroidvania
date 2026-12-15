using UnityEngine;

// =====================================================================
//  TRILHA SONORA GERADA POR CÓDIGO (chiptune, estilo 8-bits)
//  Cada fase tem a sua música (todas originais, feitas para o jogo):
//    Fase 1 - "Primeiros Passos"     Dó maior, 120 bpm: animada, de aventura
//    Fase 2 - "Ruínas Verticais"     Mi menor, 104 bpm: misteriosa, com eco
//    Fase 3 - "Fortaleza"            Ré menor, 132 bpm: marcha tensa
//    Fase 4 - "Trono do Trovão"      Lá menor, a mesma música em 3 velocidades:
//             0 = calma (100 bpm) | 1 = luta (144 bpm) | 2 = fúria (168 bpm)
//  Cada música tem 16 compassos (A + B, sendo que no B a melodia descansa
//  4 compassos e depois volta) e fica em loop perfeito.
//
//  CENA FINAL (TrilhaCena):
//    Suspense - "A Garra"            Lá frígio, 90 bpm: terror. Começa com um
//             susto, coração batendo, o "dum-dum" de meio tom acelerando, uma
//             caixinha de música desafinada, vento e um tom que vai SUBINDO
//             até a hora em que a garra quase pega a heroína.
//    Acao     - "A Luz da Maga"       Ré menor, 150 bpm: heroica, para quando a Maga chega
//    Calma    - "Depois da Tempestade" Fá maior, 76 bpm: calma (com eco), sem bateria
//
//  CAPÍTULO 2 (TrilhaGerada.Casa):
//    "Fonte Termal"    Ré hirajoshi (Ré, Mi, Fá, Lá, Si bemol), 72 bpm: calma,
//             com um KOTO dedilhado (corda de verdade: síntese Karplus-Strong),
//             flauta de bambu com vibrato e sopro, bordão grave, um tambor
//             fundo de vez em quando e sininhos de vento (fūrin).
//    "Montanhas da Nevasca" (TrilhaGerada.Montanha)  Si menor, 116 bpm:
//             aventura no frio — baixo andando, arpejo rápido e brilhante
//             (como neve batendo) subindo de oitava, melodia com eco.
//
//  O 1º COMANDANTE, o Espectro Glacial (TrilhaCena):
//    Tensao        - "A Névoa"          Dó# frígio, 70 bpm: tensão. Zumbido grave
//             que escorrega meio tom, coração batendo, vento, uma caixinha
//             de cristal (trítono) e um tremido de gelo lá em cima que cresce.
//    Espectro      - "Espectro Glacial" Dó# menor, 148 bpm: terror e ação.
//             Baixo agitado, arpejo fino e rápido, melodia com eco (meio tons
//             e o acorde de Ré: frígio), acordes dissonantes (trítono) de 4
//             em 4 compassos e o tremido de gelo na segunda parte.
//    EspectroFuria - a mesma, na fase 2: 168 bpm, bateria de fúria, o arpejo
//             subindo de oitava e o tremido de gelo o tempo todo.
//    Porta         - "A Porta"          60 bpm: a falsa vitória. Zumbido bem grave
//             (Dó#) com o meio tom por cima, um coro de quintas vazias que
//             respira, um coração lento e sinos de gelo (trítono).
//    EspectroVerdadeiro - "A Verdadeira Forma" Dó# menor, 172 bpm: a fase 3.
//             O baixo sobe por meio tons (Lá, Si bemol, Si, Dó... Dó#) apertando
//             a tensão, coro por baixo, golpes dissonantes de 2 em 2 compassos,
//             bateria de fúria, arpejo subindo e o tremido de gelo.
// =====================================================================
public enum TrilhaCena { Suspense = 0, Acao = 1, Calma = 2, Tensao = 3, Espectro = 4, EspectroFuria = 5, Porta = 6, EspectroVerdadeiro = 7 }

public static class MusicaProcedural
{
    const int TAXA = 22050; // amostras por segundo (suficiente para 8-bits)

    enum Onda { Quadrada, Pulso, PulsoFino, Triangular }

    class Tema
    {
        public int bpm;
        public int[] baixo;          // nota grave de cada compasso (MIDI: 60 = Dó central)
        public int[][] acordes;      // notas do arpejo de cada compasso
        public int[,] melodia;       // { compasso, passo (0 a 15), duração em passos, nota }
        public bool baixoAgitado;    // colcheias pulando de oitava (senão: notas longas)
        public bool arpejoRapido;    // semicolcheias (senão: colcheias)
        public bool arpejoSobe;      // na segunda metade do compasso o arpejo sobe uma oitava
        public Onda ondaArpejo = Onda.Pulso;
        public Onda ondaMelodia = Onda.Quadrada;
        public float volumeArpejo = 0.045f;
        public float volumeMelodia = 0.1f;
        public bool eco;             // repete a melodia baixinho, um pouco atrasada
        public int bateria;          // 0 = só um "tum" | 1 = suave | 2 = normal | 3 = marcha | 4 = fúria
        public float volumeFinal = 0.85f;
    }

    public static AudioClip Gerar(TrilhaGerada trilha, int estagio)
    {
        if (trilha == TrilhaGerada.Casa)
        {
            float[] casa = FonteTermal();
            AudioClip c = AudioClip.Create("Trilha_Casa_FonteTermal", casa.Length, 1, TAXA, false);
            c.SetData(casa, 0);
            return c;
        }
        Tema t = Escolher(trilha, estagio);
        float[] d = Compor(t);
        AudioClip clip = AudioClip.Create("Trilha_" + trilha + "_" + t.bpm + "bpm", d.Length, 1, TAXA, false);
        clip.SetData(d, 0);
        return clip;
    }

    // (versão antiga, usada pela luta do chefe)
    public static AudioClip Gerar(int estagio)
    {
        return Gerar(TrilhaGerada.Chefe, estagio);
    }

    // Músicas da cena final
    public static AudioClip GerarCena(TrilhaCena qual)
    {
        float[] d;
        switch (qual)
        {
            case TrilhaCena.Suspense: d = Suspense(); break;
            case TrilhaCena.Acao: d = Compor(LuzDaMaga()); break;
            case TrilhaCena.Tensao: d = NevoaTensa(); break;
            case TrilhaCena.Espectro: d = EspectroGlacial(false); break;
            case TrilhaCena.EspectroFuria: d = EspectroGlacial(true); break;
            case TrilhaCena.Porta: d = APorta(); break;
            case TrilhaCena.EspectroVerdadeiro: d = VerdadeiraForma(); break;
            default: d = Compor(DepoisDaTempestade()); break;
        }
        AudioClip clip = AudioClip.Create("Trilha_Cena_" + qual, d.Length, 1, TAXA, false);
        clip.SetData(d, 0);
        return clip;
    }

    static Tema Escolher(TrilhaGerada trilha, int estagio)
    {
        switch (trilha)
        {
            case TrilhaGerada.Treino: return PrimeirosPassos();
            case TrilhaGerada.Ruinas: return RuinasVerticais();
            case TrilhaGerada.Fortaleza: return Fortaleza();
            case TrilhaGerada.Montanha: return MontanhasDaNevasca();
            default: return TronoDoTrovao(estagio);
        }
    }

    // ------------------------- FASE 1: animada -------------------------
    static Tema PrimeirosPassos()
    {
        Tema t = new Tema();
        t.bpm = 120;
        t.baixo = new[] { 48, 43, 45, 41, 48, 43, 41, 43 };                 // C G Am F C G F G
        t.acordes = new[]
        {
            new[] { 60, 64, 67, 72 }, new[] { 62, 67, 71, 74 }, new[] { 64, 69, 72, 76 }, new[] { 65, 69, 72, 77 },
            new[] { 60, 64, 67, 72 }, new[] { 62, 67, 71, 74 }, new[] { 65, 69, 72, 77 }, new[] { 62, 67, 71, 74 },
        };
        t.melodia = new int[,]
        {
            { 0, 0, 4, 76 }, { 0, 4, 2, 79 }, { 0, 6, 2, 76 }, { 0, 8, 4, 74 }, { 0, 12, 4, 72 },
            { 1, 0, 4, 74 }, { 1, 4, 2, 71 }, { 1, 6, 2, 67 }, { 1, 8, 6, 74 },
            { 2, 0, 4, 72 }, { 2, 4, 4, 76 }, { 2, 8, 6, 81 }, { 2, 14, 2, 79 },
            { 3, 0, 4, 77 }, { 3, 4, 2, 76 }, { 3, 6, 2, 74 }, { 3, 8, 8, 72 },
            { 4, 0, 2, 79 }, { 4, 2, 2, 79 }, { 4, 4, 4, 76 }, { 4, 8, 4, 79 }, { 4, 12, 4, 84 },
            { 5, 0, 4, 83 }, { 5, 4, 2, 81 }, { 5, 6, 2, 79 }, { 5, 8, 8, 74 },
            { 6, 0, 4, 81 }, { 6, 4, 2, 79 }, { 6, 6, 2, 77 }, { 6, 8, 4, 76 }, { 6, 12, 4, 74 },
            { 7, 0, 4, 74 }, { 7, 4, 2, 76 }, { 7, 6, 2, 77 }, { 7, 8, 8, 79 },
        };
        t.baixoAgitado = true;
        t.arpejoRapido = false;
        t.ondaArpejo = Onda.Pulso;
        t.volumeArpejo = 0.05f;
        t.ondaMelodia = Onda.Pulso;
        t.volumeMelodia = 0.1f;
        t.bateria = 2;
        t.volumeFinal = 0.75f;
        return t;
    }

    // ------------------------- FASE 2: misteriosa -------------------------
    static Tema RuinasVerticais()
    {
        Tema t = new Tema();
        t.bpm = 104;
        t.baixo = new[] { 40, 36, 38, 40, 40, 36, 45, 47 };                 // Em C D Em Em C Am B
        t.acordes = new[]
        {
            new[] { 64, 67, 71, 76 }, new[] { 60, 64, 67, 72 }, new[] { 62, 66, 69, 74 }, new[] { 64, 67, 71, 76 },
            new[] { 64, 67, 71, 76 }, new[] { 60, 64, 67, 72 }, new[] { 69, 72, 76, 81 }, new[] { 59, 63, 66, 71 },
        };
        t.melodia = new int[,]
        {
            { 0, 0, 6, 71 }, { 0, 6, 2, 76 }, { 0, 8, 8, 79 },
            { 1, 0, 6, 76 }, { 1, 6, 2, 74 }, { 1, 8, 8, 72 },
            { 2, 0, 4, 74 }, { 2, 4, 4, 78 }, { 2, 8, 8, 81 },
            { 3, 0, 6, 79 }, { 3, 6, 2, 78 }, { 3, 8, 8, 76 },
            { 4, 0, 6, 83 }, { 4, 6, 2, 81 }, { 4, 8, 4, 79 }, { 4, 12, 4, 78 },
            { 5, 0, 6, 76 }, { 5, 6, 2, 79 }, { 5, 8, 8, 76 },
            { 6, 0, 4, 72 }, { 6, 4, 4, 76 }, { 6, 8, 8, 81 },
            { 7, 0, 4, 78 }, { 7, 4, 4, 75 }, { 7, 8, 8, 71 },
        };
        t.baixoAgitado = false;
        t.arpejoRapido = false;
        t.ondaArpejo = Onda.Triangular;
        t.volumeArpejo = 0.1f;
        t.ondaMelodia = Onda.PulsoFino;
        t.volumeMelodia = 0.08f;
        t.eco = true;
        t.bateria = 1;
        t.volumeFinal = 0.65f;
        return t;
    }

    // ------------------------- FASE 3: marcha tensa -------------------------
    static Tema Fortaleza()
    {
        Tema t = new Tema();
        t.bpm = 132;
        t.baixo = new[] { 38, 38, 34, 36, 38, 43, 45, 45 };                 // Dm Dm Bb C Dm Gm A A
        t.acordes = new[]
        {
            new[] { 62, 65, 69, 74 }, new[] { 62, 65, 69, 74 }, new[] { 58, 62, 65, 70 }, new[] { 60, 64, 67, 72 },
            new[] { 62, 65, 69, 74 }, new[] { 67, 70, 74, 79 }, new[] { 57, 61, 64, 69 }, new[] { 57, 61, 64, 69 },
        };
        t.melodia = new int[,]
        {
            { 0, 0, 3, 74 }, { 0, 3, 1, 74 }, { 0, 4, 4, 77 }, { 0, 8, 4, 81 }, { 0, 12, 4, 77 },
            { 1, 0, 4, 76 }, { 1, 4, 2, 74 }, { 1, 6, 2, 73 }, { 1, 8, 8, 74 },
            { 2, 0, 4, 77 }, { 2, 4, 4, 74 }, { 2, 8, 4, 70 }, { 2, 12, 4, 74 },
            { 3, 0, 4, 76 }, { 3, 4, 4, 79 }, { 3, 8, 8, 72 },
            { 4, 0, 3, 81 }, { 4, 3, 1, 81 }, { 4, 4, 4, 82 }, { 4, 8, 4, 81 }, { 4, 12, 4, 77 },
            { 5, 0, 4, 79 }, { 5, 4, 2, 77 }, { 5, 6, 2, 79 }, { 5, 8, 8, 82 },
            { 6, 0, 4, 81 }, { 6, 4, 2, 79 }, { 6, 6, 2, 77 }, { 6, 8, 4, 76 }, { 6, 12, 4, 73 },
            { 7, 0, 4, 76 }, { 7, 4, 4, 69 }, { 7, 8, 4, 73 }, { 7, 12, 4, 76 },
        };
        t.baixoAgitado = true;
        t.arpejoRapido = true;
        t.ondaArpejo = Onda.Pulso;
        t.volumeArpejo = 0.04f;
        t.ondaMelodia = Onda.Quadrada;
        t.volumeMelodia = 0.095f;
        t.bateria = 3;
        t.volumeFinal = 0.8f;
        return t;
    }

    // ------------------------- CAPÍTULO 2: as Montanhas da Nevasca -------------------------
    static Tema MontanhasDaNevasca()
    {
        Tema t = new Tema();
        t.bpm = 116;
        t.baixo = new[] { 35, 31, 38, 33, 35, 31, 40, 30 };                 // Bm G D A Bm G Em F#
        t.acordes = new[]
        {
            new[] { 59, 62, 66, 71 }, new[] { 55, 59, 62, 67 }, new[] { 62, 66, 69, 74 }, new[] { 57, 61, 64, 69 },
            new[] { 59, 62, 66, 71 }, new[] { 55, 59, 62, 67 }, new[] { 64, 67, 71, 76 }, new[] { 54, 58, 61, 66 },
        };
        t.melodia = new int[,]
        {
            { 0, 0, 4, 78 }, { 0, 4, 2, 76 }, { 0, 6, 2, 74 }, { 0, 8, 8, 71 },
            { 1, 0, 4, 74 }, { 1, 4, 4, 79 }, { 1, 8, 6, 78 }, { 1, 14, 2, 76 },
            { 2, 0, 6, 78 }, { 2, 6, 2, 81 }, { 2, 8, 8, 78 },
            { 3, 0, 4, 76 }, { 3, 4, 4, 73 }, { 3, 8, 8, 76 },
            { 4, 0, 4, 83 }, { 4, 4, 2, 81 }, { 4, 6, 2, 78 }, { 4, 8, 8, 83 },
            { 5, 0, 4, 79 }, { 5, 4, 4, 81 }, { 5, 8, 8, 83 },
            { 6, 0, 4, 79 }, { 6, 4, 2, 78 }, { 6, 6, 2, 76 }, { 6, 8, 8, 79 },
            { 7, 0, 4, 78 }, { 7, 4, 4, 73 }, { 7, 8, 4, 70 }, { 7, 12, 4, 73 },
        };
        t.baixoAgitado = true;
        t.arpejoRapido = true;
        t.arpejoSobe = true;
        t.ondaArpejo = Onda.Triangular;
        t.volumeArpejo = 0.06f;
        t.ondaMelodia = Onda.PulsoFino;
        t.volumeMelodia = 0.085f;
        t.eco = true;
        t.bateria = 2;
        t.volumeFinal = 0.72f;
        return t;
    }

    // ------------------------- FASE 4: o chefe (3 velocidades) -------------------------
    static Tema TronoDoTrovao(int estagio)
    {
        int intensidade = Mathf.Clamp(estagio, 0, 2);
        Tema t = new Tema();
        t.bpm = intensidade == 0 ? 100 : (intensidade == 1 ? 144 : 168);
        t.baixo = new[] { 45, 41, 43, 40, 45, 41, 38, 40 };                 // Am F G E Am F Dm E
        t.acordes = new[]
        {
            new[] { 69, 72, 76, 81 }, new[] { 65, 69, 72, 77 }, new[] { 67, 71, 74, 79 }, new[] { 64, 68, 71, 76 },
            new[] { 69, 72, 76, 81 }, new[] { 65, 69, 72, 77 }, new[] { 62, 65, 69, 74 }, new[] { 64, 68, 71, 76 },
        };
        if (intensidade >= 1)
        {
            t.melodia = new int[,]
            {
                { 0, 0, 4, 69 }, { 0, 4, 2, 72 }, { 0, 6, 2, 76 }, { 0, 8, 6, 81 }, { 0, 14, 2, 79 },
                { 1, 0, 4, 77 }, { 1, 4, 2, 76 }, { 1, 6, 2, 72 }, { 1, 8, 4, 69 }, { 1, 12, 4, 72 },
                { 2, 0, 4, 74 }, { 2, 4, 2, 71 }, { 2, 6, 2, 67 }, { 2, 8, 4, 74 }, { 2, 12, 4, 79 },
                { 3, 0, 6, 80 }, { 3, 6, 2, 76 }, { 3, 8, 4, 71 }, { 3, 12, 4, 68 },
                { 4, 0, 2, 76 }, { 4, 2, 2, 81 }, { 4, 4, 4, 84 }, { 4, 8, 2, 83 }, { 4, 10, 2, 81 }, { 4, 12, 4, 76 },
                { 5, 0, 2, 77 }, { 5, 2, 2, 81 }, { 5, 4, 4, 84 }, { 5, 8, 4, 81 }, { 5, 12, 4, 77 },
                { 6, 0, 4, 74 }, { 6, 4, 4, 77 }, { 6, 8, 4, 81 }, { 6, 12, 4, 86 },
                { 7, 0, 4, 83 }, { 7, 4, 4, 80 }, { 7, 8, 6, 76 },
            };
        }
        t.baixoAgitado = intensidade >= 1;
        t.arpejoRapido = intensidade >= 1;
        t.arpejoSobe = intensidade >= 2;
        t.ondaArpejo = intensidade == 0 ? Onda.Triangular : Onda.Pulso;
        t.volumeArpejo = intensidade == 0 ? 0.09f : 0.045f;
        t.ondaMelodia = Onda.Quadrada;
        t.volumeMelodia = 0.1f;
        t.bateria = intensidade == 0 ? 0 : (intensidade == 1 ? 2 : 4);
        t.volumeFinal = intensidade == 0 ? 0.6f : 0.85f;
        return t;
    }

    // ------------------------- CENA FINAL: ação (a Maga chega) -------------------------
    static Tema LuzDaMaga()
    {
        Tema t = new Tema();
        t.bpm = 150;
        t.baixo = new[] { 38, 34, 36, 33, 38, 34, 31, 33 };                 // Dm Bb C A Dm Bb Gm A
        t.acordes = new[]
        {
            new[] { 62, 65, 69, 74 }, new[] { 58, 62, 65, 70 }, new[] { 60, 64, 67, 72 }, new[] { 57, 61, 64, 69 },
            new[] { 62, 65, 69, 74 }, new[] { 58, 62, 65, 70 }, new[] { 55, 58, 62, 67 }, new[] { 57, 61, 64, 69 },
        };
        t.melodia = new int[,]
        {
            { 0, 0, 4, 74 }, { 0, 4, 2, 69 }, { 0, 6, 2, 74 }, { 0, 8, 4, 77 }, { 0, 12, 2, 76 }, { 0, 14, 2, 74 },
            { 1, 0, 6, 77 }, { 1, 6, 2, 74 }, { 1, 8, 4, 70 }, { 1, 12, 4, 74 },
            { 2, 0, 4, 76 }, { 2, 4, 4, 79 }, { 2, 8, 2, 76 }, { 2, 10, 2, 72 }, { 2, 12, 4, 76 },
            { 3, 0, 6, 73 }, { 3, 6, 2, 76 }, { 3, 8, 8, 81 },
            { 4, 0, 2, 81 }, { 4, 2, 2, 81 }, { 4, 4, 4, 86 }, { 4, 8, 2, 84 }, { 4, 10, 2, 81 }, { 4, 12, 4, 77 },
            { 5, 0, 4, 79 }, { 5, 4, 2, 77 }, { 5, 6, 2, 74 }, { 5, 8, 8, 77 },
            { 6, 0, 4, 82 }, { 6, 4, 2, 81 }, { 6, 6, 2, 79 }, { 6, 8, 4, 74 }, { 6, 12, 4, 79 },
            { 7, 0, 6, 81 }, { 7, 6, 2, 79 }, { 7, 8, 2, 76 }, { 7, 10, 2, 73 }, { 7, 12, 4, 69 },
        };
        t.baixoAgitado = true;
        t.arpejoRapido = true;
        t.arpejoSobe = true;
        t.ondaArpejo = Onda.Pulso;
        t.volumeArpejo = 0.04f;
        t.ondaMelodia = Onda.Quadrada;
        t.volumeMelodia = 0.1f;
        t.bateria = 2;
        t.volumeFinal = 0.82f;
        return t;
    }

    // ------------------------- CENA FINAL: calma (ele foi embora) -------------------------
    static Tema DepoisDaTempestade()
    {
        Tema t = new Tema();
        t.bpm = 76;
        t.baixo = new[] { 41, 40, 38, 34, 41, 36, 34, 36 };                 // F C/E Dm Bb F C Bb C
        t.acordes = new[]
        {
            new[] { 65, 69, 72, 77 }, new[] { 64, 67, 72, 76 }, new[] { 62, 65, 69, 74 }, new[] { 62, 65, 70, 74 },
            new[] { 65, 69, 72, 77 }, new[] { 64, 67, 72, 76 }, new[] { 62, 65, 70, 74 }, new[] { 64, 67, 72, 76 },
        };
        t.melodia = new int[,]
        {
            { 0, 0, 6, 81 }, { 0, 6, 2, 79 }, { 0, 8, 8, 77 },
            { 1, 0, 6, 76 }, { 1, 6, 2, 77 }, { 1, 8, 8, 79 },
            { 2, 0, 4, 81 }, { 2, 4, 4, 77 }, { 2, 8, 8, 74 },
            { 3, 0, 6, 74 }, { 3, 6, 2, 72 }, { 3, 8, 4, 74 }, { 3, 12, 4, 77 },
            { 4, 0, 6, 84 }, { 4, 6, 2, 81 }, { 4, 8, 8, 77 },
            { 5, 0, 6, 79 }, { 5, 6, 2, 76 }, { 5, 8, 8, 72 },
            { 6, 0, 4, 74 }, { 6, 4, 4, 77 }, { 6, 8, 4, 81 }, { 6, 12, 4, 79 },
            { 7, 0, 8, 76 }, { 7, 8, 8, 79 },
        };
        t.baixoAgitado = false;
        t.arpejoRapido = false;
        t.ondaArpejo = Onda.Triangular;
        t.volumeArpejo = 0.09f;
        t.ondaMelodia = Onda.PulsoFino;
        t.volumeMelodia = 0.075f;
        t.eco = true;
        t.bateria = -1;                                                       // sem bateria
        t.volumeFinal = 0.55f;
        return t;
    }

    // ------------------------- CENA FINAL: suspense / terror (a garra chegando) -------------------------
    // 8 compassos de 2,7 s. Vai crescendo até o compasso 2 (a garra quase pegando a heroína e
    // rachando) e depois fica tensa até voltar ao começo (o loop recomeça do "susto").
    static float[] Suspense()
    {
        const int bpm = 90, compassos = 8;
        int ap = Mathf.RoundToInt(60f / bpm / 4f * TAXA);               // amostras por passo (semicolcheia)
        int n = ap * 16 * compassos;
        float[] d = new float[n];
        uint semente = 666u;

        // o susto: acorde dissonante (Lá, Si bemol, Mi bemol) + bumbo forte
        foreach (int nota in new[] { 45, 46, 51, 57 })
            Nota(d, 0, ap * 10, Freq(nota), Onda.Quadrada, 0.06f, 0.2f);
        Bumbo(d, 0, 0.6f);

        // a força de cada compasso: cresce até o 2 (a garra quase pegando), depois vem uma segunda onda
        float[] forcas = { 0.25f, 0.55f, 1f, 0.85f, 0.5f, 0.65f, 0.85f, 0.75f };
        for (int c = 0; c < compassos; c++)
        {
            int ic = c * 16;
            float forca = forcas[c];

            // zumbido grave (Lá bem grave); no fim dos compassos 3 e 7 ele escorrega meio tom
            Nota(d, ic * ap, ap * 16, Freq(33), Onda.Triangular, 0.18f + 0.14f * forca, 0.85f);
            if (c == 3 || c == 7) Nota(d, (ic + 12) * ap, ap * 4, Freq(34), Onda.Triangular, 0.2f, 0.8f);

            // "dum-dum" de meio tom (Lá / Si bemol), cada vez mais rápido: semínimas, colcheias, semicolcheias
            int passo = c == 0 ? 4 : (c == 1 ? 2 : (c == 2 || c % 2 == 1 ? 1 : 2));
            for (int p = 0, k = 0; p < 16; p += passo, k++)
            {
                int nota = (k % 2 == 0 ? 45 : 46) + (c >= 2 && (k / 4) % 2 == 1 ? 12 : 0);
                Nota(d, (ic + p) * ap, ap * passo, Freq(nota), Onda.Quadrada, 0.05f + 0.08f * forca, 0.5f);
            }

            // coração batendo (tum-TUM): de 2 em 2 tempos no começo, depois a cada tempo
            int intervalo = c == 0 ? 8 : 4;
            for (int p = 0; p < 16; p += intervalo)
            {
                Bumbo(d, (ic + p) * ap, 0.3f + 0.22f * forca);
                Bumbo(d, (ic + p + 1) * ap, 0.2f + 0.15f * forca);
            }

            // caixinha de música desafinada lá em cima (com eco): trítono e meio tom
            if (c == 0 || c == 4)
            {
                Caixinha(d, ic, 4, 4, 88, ap); Caixinha(d, ic, 10, 2, 82, ap); Caixinha(d, ic, 12, 4, 81, ap);
            }
            else if (c == 1 || c == 5)
            {
                Caixinha(d, ic, 0, 4, 89, ap); Caixinha(d, ic, 4, 2, 88, ap); Caixinha(d, ic, 6, 2, 82, ap); Caixinha(d, ic, 8, 8, 81, ap);
            }
            else
            {
                // tremido agudo (como violinos de filme de terror): Mi/Fá alternando bem rápido
                for (int p = 0; p < 16; p++)
                    Nota(d, (ic + p) * ap, ap, Freq(p % 2 == 0 ? 88 : 89), Onda.PulsoFino, 0.02f + 0.03f * forca, 0.7f);
            }
        }

        // vento grave: cresce até o compasso 2, depois fica baixinho e volta a crescer
        Vento(d, 0, ap * 16 * 3, 0.02f, 0.2f, ref semente);
        Vento(d, ap * 16 * 3, ap * 16 * 5, 0.1f, 0.05f, ref semente);
        // o tom que SOBE (a garra chegando): do meio do compasso 0 até o fim do compasso 2
        Deslizar(d, ap * 8, ap * (16 * 3 - 8), Freq(45), Freq(81), Onda.Pulso, 0.0f, 0.07f);
        Deslizar(d, ap * 16 * 4, ap * 16 * 4, Freq(45), Freq(69), Onda.Pulso, 0.0f, 0.04f);

        Mixar(d, 0.8f);
        return d;
    }

    // ------------------------- CAPÍTULO 2: "A Névoa" (tensão: a arena congelando, os olhos na neblina) -------------------------
    static float[] NevoaTensa()
    {
        const int bpm = 70, compassos = 8;
        int ap = Mathf.RoundToInt(60f / bpm / 4f * TAXA);
        int n = ap * 16 * compassos;
        float[] d = new float[n];
        uint semente = 1717u;
        for (int c = 0; c < compassos; c++)
        {
            int ic = c * 16;
            float forca = (c + 1) / (float)compassos;
            // zumbido grave (Dó#) com a quinta bem baixinha; no fim de cada frase escorrega meio tom (Ré)
            Nota(d, ic * ap, ap * 16, Freq(c % 4 == 3 ? 38 : 37), Onda.Triangular, 0.17f, 0.9f);
            Nota(d, ic * ap, ap * 16, Freq(44), Onda.Triangular, 0.05f, 0.9f);
            // coração batendo (tum-TUM), mais forte com o tempo
            for (int p = 0; p < 16; p += 8)
            {
                Bumbo(d, (ic + p) * ap, 0.22f + 0.12f * forca);
                Bumbo(d, (ic + p + 1) * ap, 0.14f + 0.1f * forca);
            }
            // caixinha de cristal: Dó#, Sol (trítono), Dó (meio tom)
            if (c % 2 == 0)
            {
                Caixinha(d, ic, 2, 2, 85, ap); Caixinha(d, ic, 6, 2, 91, ap); Caixinha(d, ic, 10, 4, 84, ap);
            }
            else if (c == 3 || c == 7)
            {
                Caixinha(d, ic, 4, 4, 86, ap); Caixinha(d, ic, 10, 6, 80, ap);
            }
            // tremido de gelo lá em cima (cresce)
            if (c >= 2)
                for (int p = 0; p < 16; p++)
                    Nota(d, (ic + p) * ap, ap, Freq(p % 2 == 0 ? 85 : 86), Onda.PulsoFino, 0.008f + 0.012f * forca, 0.6f);
        }
        Vento(d, 0, n, 0.1f, 0.2f, ref semente);
        // um tom que sobe devagar na segunda metade (alguma coisa está chegando)
        Deslizar(d, ap * 16 * 4, ap * 16 * 4, Freq(49), Freq(61), Onda.Pulso, 0f, 0.05f);
        Mixar(d, 0.75f);
        return d;
    }

    // ------------------------- CAPÍTULO 2: "Espectro Glacial" (terror e ação; furia = fase 2) -------------------------
    static Tema TemaEspectro(bool furia)
    {
        Tema t = new Tema();
        t.bpm = furia ? 168 : 148;
        t.baixo = new[] { 37, 38, 37, 33, 37, 38, 34, 32 };                // Dó#m, Ré, Dó#m, Lá, Dó#m, Ré, Si bemol, Sol#
        t.acordes = new[]
        {
            new[] { 61, 64, 68, 73 }, new[] { 62, 66, 69, 74 }, new[] { 61, 64, 68, 73 }, new[] { 57, 61, 64, 69 },
            new[] { 61, 64, 68, 73 }, new[] { 62, 66, 69, 74 }, new[] { 58, 62, 65, 70 }, new[] { 56, 60, 63, 68 },
        };
        t.melodia = new int[,]
        {
            { 0, 0, 4, 73 }, { 0, 4, 2, 74 }, { 0, 6, 2, 73 }, { 0, 8, 8, 68 },
            { 1, 0, 4, 69 }, { 1, 4, 4, 66 }, { 1, 8, 8, 74 },
            { 2, 0, 4, 76 }, { 2, 4, 2, 74 }, { 2, 6, 2, 73 }, { 2, 8, 4, 71 }, { 2, 12, 4, 73 },
            { 3, 0, 12, 69 }, { 3, 12, 4, 68 },
            { 4, 0, 2, 85 }, { 4, 2, 2, 83 }, { 4, 4, 4, 81 }, { 4, 8, 8, 80 },
            { 5, 0, 4, 81 }, { 5, 4, 4, 78 }, { 5, 8, 8, 74 },
            { 6, 0, 4, 77 }, { 6, 4, 2, 76 }, { 6, 6, 2, 74 }, { 6, 8, 8, 70 },
            { 7, 0, 4, 68 }, { 7, 4, 4, 72 }, { 7, 8, 4, 75 }, { 7, 12, 4, 80 },
        };
        t.baixoAgitado = true;
        t.arpejoRapido = true;
        t.arpejoSobe = furia;
        t.ondaArpejo = Onda.PulsoFino;
        t.volumeArpejo = 0.04f;
        t.ondaMelodia = Onda.Quadrada;
        t.volumeMelodia = 0.085f;
        t.eco = true;
        t.bateria = furia ? 4 : 2;
        t.volumeFinal = 0.8f;
        return t;
    }

    static float[] EspectroGlacial(bool furia)
    {
        Tema t = TemaEspectro(furia);
        float[] d = Compor(t);
        int ap = Mathf.RoundToInt(60f / t.bpm / 4f * TAXA);
        uint semente = furia ? 9393u : 8383u;
        for (int c = 0; c < 16; c++)
        {
            int ic = c * 16;
            // acorde dissonante (Dó#, Sol: trítono, e Ré: meio tom) de 4 em 4 compassos
            if (c % 4 == 0)
                foreach (int nota in new[] { 49, 55, 50 })
                    Nota(d, ic * ap, ap * 3, Freq(nota), Onda.Quadrada, 0.035f, 0.3f);
            // tremido de gelo lá em cima: na segunda parte (na fúria, o tempo todo)
            if (furia || c >= 8)
                for (int p = 0; p < 16; p++)
                    Nota(d, (ic + p) * ap, ap, Freq(p % 2 == 0 ? 88 : 89), Onda.PulsoFino, 0.011f, 0.6f);
        }
        Vento(d, 0, d.Length, 0.035f, 0.035f, ref semente);
        Mixar(d, 0.82f);
        return d;
    }

    // ------------------------- CAPÍTULO 2: "A Porta" (a falsa vitória: o silêncio, a porta e os cristais) -------------------------
    static float[] APorta()
    {
        const int bpm = 60, compassos = 8;
        int ap = Mathf.RoundToInt(60f / bpm / 4f * TAXA);
        int n = ap * 16 * compassos;
        float[] d = new float[n];
        uint semente = 6060u;
        for (int c = 0; c < compassos; c++)
        {
            int ic = c * 16;
            // o zumbido bem grave (Dó#, com a oitava) e o meio tom (Ré) aparecendo: a porta "respira"
            Nota(d, ic * ap, ap * 16, Freq(37), Onda.Triangular, 0.2f, 0.95f);
            Nota(d, ic * ap, ap * 16, Freq(49), Onda.Triangular, 0.07f, 0.9f);
            if (c % 2 == 1) Nota(d, (ic + 8) * ap, ap * 8, Freq(50), Onda.Triangular, 0.05f, 0.8f);
            // um coro de quintas vazias que cresce em cada compasso
            Deslizar(d, ic * ap, ap * 16, Freq(61), Freq(61), Onda.Pulso, 0f, 0.022f);
            Deslizar(d, ic * ap, ap * 16, Freq(68), Freq(68), Onda.Pulso, 0f, 0.016f);
            // um coração lento
            Bumbo(d, ic * ap, 0.26f);
            Bumbo(d, (ic + 1) * ap, 0.16f);
            // sinos de gelo, de vez em quando (Dó#, Sol: trítono)
            if (c % 4 == 1) Caixinha(d, ic, 6, 6, 85, ap);
            if (c % 4 == 3) { Caixinha(d, ic, 2, 4, 91, ap); Caixinha(d, ic, 10, 6, 86, ap); }
        }
        Vento(d, 0, n, 0.08f, 0.12f, ref semente);
        Mixar(d, 0.7f);
        return d;
    }

    // ------------------------- CAPÍTULO 2: "A Verdadeira Forma" (a fase 3 do Espectro) -------------------------
    static Tema TemaVerdadeiraForma()
    {
        Tema t = new Tema();
        t.bpm = 172;
        t.baixo = new[] { 37, 38, 37, 42, 33, 34, 35, 36 };               // Dó#, Ré, Dó#, Fá#, Lá, Si bemol, Si, Dó (... e volta no Dó#)
        t.acordes = new[]
        {
            new[] { 61, 64, 68, 73 }, new[] { 62, 65, 69, 74 }, new[] { 61, 64, 68, 73 }, new[] { 66, 69, 73, 78 },
            new[] { 57, 61, 64, 69 }, new[] { 58, 62, 65, 70 }, new[] { 59, 63, 66, 71 }, new[] { 60, 63, 67, 72 },
        };
        t.melodia = new int[,]
        {
            { 0, 0, 2, 73 }, { 0, 2, 2, 76 }, { 0, 4, 4, 80 }, { 0, 8, 4, 79 }, { 0, 12, 4, 76 },
            { 1, 0, 6, 74 }, { 1, 6, 2, 73 }, { 1, 8, 8, 69 },
            { 2, 0, 2, 73 }, { 2, 2, 2, 76 }, { 2, 4, 4, 80 }, { 2, 8, 2, 81 }, { 2, 10, 2, 80 }, { 2, 12, 4, 76 },
            { 3, 0, 8, 78 }, { 3, 8, 4, 76 }, { 3, 12, 4, 73 },
            { 4, 0, 4, 81 }, { 4, 4, 4, 80 }, { 4, 8, 8, 76 },
            { 5, 0, 4, 82 }, { 5, 4, 4, 81 }, { 5, 8, 8, 77 },
            { 6, 0, 4, 83 }, { 6, 4, 4, 82 }, { 6, 8, 8, 78 },
            { 7, 0, 4, 84 }, { 7, 4, 4, 83 }, { 7, 8, 4, 79 }, { 7, 12, 4, 85 },
        };
        t.baixoAgitado = true;
        t.arpejoRapido = true;
        t.arpejoSobe = true;
        t.ondaArpejo = Onda.PulsoFino;
        t.volumeArpejo = 0.038f;
        t.ondaMelodia = Onda.Quadrada;
        t.volumeMelodia = 0.09f;
        t.eco = true;
        t.bateria = 4;
        t.volumeFinal = 0.82f;
        return t;
    }

    static float[] VerdadeiraForma()
    {
        Tema t = TemaVerdadeiraForma();
        float[] d = Compor(t);
        int ap = Mathf.RoundToInt(60f / t.bpm / 4f * TAXA);
        uint semente = 7171u;
        for (int c = 0; c < 16; c++)
        {
            int ic = c * 16;
            int[] ac = t.acordes[c % 8];
            // o coro: o acorde inteiro, longo, uma oitava abaixo (por baixo de tudo)
            foreach (int nota in ac) Nota(d, ic * ap, ap * 16, Freq(nota - 12), Onda.Triangular, 0.022f, 0.85f);
            // golpes dissonantes (trítono + meio tom) de 2 em 2 compassos
            if (c % 2 == 0)
                foreach (int nota in new[] { 49, 55, 50 })
                    Nota(d, ic * ap, ap * 2, Freq(nota), Onda.Quadrada, 0.04f, 0.3f);
            // o tremido de gelo o tempo todo e um sino no começo de cada frase
            for (int p = 0; p < 16; p++)
                Nota(d, (ic + p) * ap, ap, Freq(p % 2 == 0 ? 88 : 89), Onda.PulsoFino, 0.01f, 0.6f);
            if (c % 4 == 0) Caixinha(d, ic, 0, 8, 97, ap);
        }
        Vento(d, 0, d.Length, 0.04f, 0.04f, ref semente);
        Mixar(d, 0.84f);
        return d;
    }

    // ------------------------- CAPÍTULO 2: "Fonte Termal" -------------------------
    static float[] FonteTermal()
    {
        const int bpm = 72, compassos = 16;
        int ap = Mathf.RoundToInt(60f / bpm / 4f * TAXA);                 // amostras por passo (semicolcheia)
        int n = ap * 16 * compassos;
        float[] d = new float[n];
        uint semente = 1906u;

        // koto: oito colcheias por compasso (a harmonia se repete a cada 8 compassos)
        int[][] koto =
        {
            new[] { 50, 57, 62, 64, 65, 64, 62, 57 },   // Ré menor
            new[] { 46, 53, 58, 62, 65, 62, 58, 53 },   // Si bemol
            new[] { 53, 57, 62, 65, 69, 65, 62, 57 },   // Fá (Ré menor com Fá no baixo)
            new[] { 45, 52, 57, 64, 69, 64, 57, 52 },   // Lá (sem a terça)
            new[] { 50, 57, 62, 64, 65, 64, 62, 57 },
            new[] { 46, 53, 58, 62, 65, 62, 58, 53 },
            new[] { 45, 52, 57, 64, 70, 64, 57, 52 },
            new[] { 50, 57, 62, 69, 74, 69, 62, 57 },
        };
        int[] bordao = { 38, 34, 41, 33, 38, 34, 33, 38 };
        for (int c = 0; c < compassos; c++)
        {
            int ic = c * 16;
            int[] arp = koto[c % 8];
            for (int k = 0; k < 8; k++)
            {
                if (c % 8 == 7 && k >= 6) continue;                         // respiro no fim da frase
                float vol = (k == 0 ? 0.2f : 0.13f) * (k % 2 == 0 ? 1f : 0.8f);
                Koto(d, (ic + k * 2) * ap, Freq(arp[k]), vol, ref semente);
            }
            Nota(d, ic * ap, ap * 16, Freq(bordao[c % 8]), Onda.Triangular, 0.06f, 0.9f);   // bordão bem grave
            if (c % 2 == 0) Taiko(d, ic * ap, 0.2f);
            if (c % 4 == 3) Taiko(d, (ic + 12) * ap, 0.1f);
            if (c % 4 == 1 || c % 8 == 6) Sininho(d, (ic + 6 + (c % 3) * 2) * ap, ref semente);
        }

        // flauta: { compasso, passo, duração (passos), nota }  — entra no compasso 1 e no 9
        int[,] flauta =
        {
            { 1, 0, 8, 69 }, { 1, 8, 4, 65 }, { 1, 12, 4, 64 },
            { 2, 0, 12, 62 }, { 2, 12, 4, 64 },
            { 3, 0, 6, 65 }, { 3, 6, 2, 64 }, { 3, 8, 8, 69 },
            { 4, 0, 6, 70 }, { 4, 6, 2, 69 }, { 4, 8, 8, 65 },
            { 5, 0, 8, 64 }, { 5, 8, 4, 65 }, { 5, 12, 4, 69 },
            { 6, 0, 16, 74 },
            { 9, 0, 8, 74 }, { 9, 8, 4, 70 }, { 9, 12, 4, 69 },
            { 10, 0, 12, 65 }, { 10, 12, 4, 69 },
            { 11, 0, 6, 64 }, { 11, 6, 2, 62 }, { 11, 8, 8, 64 },
            { 12, 0, 6, 65 }, { 12, 6, 2, 64 }, { 12, 8, 8, 62 },
            { 13, 0, 8, 57 }, { 13, 8, 8, 64 },
            { 14, 0, 16, 62 },
        };
        for (int k = 0; k < flauta.GetLength(0); k++)
            Flauta(d, (flauta[k, 0] * 16 + flauta[k, 1]) * ap, flauta[k, 2] * ap, Freq(flauta[k, 3]), 0.1f, ref semente);

        Mixar(d, 0.72f);
        return d;
    }

    // Corda dedilhada (síntese Karplus-Strong): um ruído curtinho passa e repassa por uma "corda"
    // do tamanho certo para a nota e vai ficando liso, igual a uma corda de verdade (o som do koto)
    static void Koto(float[] d, int inicio, float freq, float volume, ref uint s)
    {
        int n = d.Length;
        int periodo = Mathf.Max(2, Mathf.RoundToInt(TAXA / freq));
        float[] corda = new float[periodo];
        for (int i = 0; i < periodo; i++) corda[i] = Ruido(ref s);
        int dur = Mathf.RoundToInt(2.4f * TAXA);
        int pos = 0;
        for (int i = 0; i < dur; i++)
        {
            int prox = pos + 1 == periodo ? 0 : pos + 1;
            float atual = corda[pos];
            corda[pos] = (atual + corda[prox]) * 0.5f * 0.9965f;
            pos = prox;
            float ataque = i < 30 ? i / 30f : 1f;
            float fim = i > dur - 600 ? (dur - i) / 600f : 1f;
            d[(inicio + i) % n] += atual * volume * ataque * fim;
        }
    }

    // Flauta de bambu: entra um pouquinho abaixo da nota e sobe, com sopro e um vibrato que aparece aos poucos
    static void Flauta(float[] d, int inicio, int duracao, float freq, float volume, ref uint s)
    {
        int n = d.Length;
        int ataque = Mathf.RoundToInt(0.09f * TAXA), soltura = Mathf.RoundToInt(0.14f * TAXA);
        int total = duracao + soltura;
        float fase = 0f, sopro = 0f;
        for (int i = 0; i < total; i++)
        {
            float t = i / (float)TAXA;
            float vib = Mathf.Clamp01((t - 0.25f) / 0.4f) * 0.012f * Mathf.Sin(2f * Mathf.PI * 5.2f * t);
            float dobra = i < ataque ? -0.03f * (1f - i / (float)ataque) : 0f;
            fase += freq * (1f + vib + dobra) / TAXA;
            float f = fase - Mathf.Floor(fase);
            float tom = Mathf.Sin(2f * Mathf.PI * f) * 0.8f + (4f * Mathf.Abs(f - 0.5f) - 1f) * 0.25f;
            sopro += (Ruido(ref s) - sopro) * 0.1f;          // sopro grave e suave (sem chiado agudo)
            float env = i < ataque ? i / (float)ataque : 1f;
            if (i > duracao) env *= 1f - (i - duracao) / (float)soltura;
            env *= 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 0.8f * t);
            d[(inicio + i) % n] += (tom + sopro * (i < ataque * 2 ? 0.3f : 0.07f)) * env * volume;
        }
    }

    // Tambor fundo (taiko bem de leve)
    static void Taiko(float[] d, int inicio, float volume)
    {
        int n = d.Length, dur = Mathf.RoundToInt(0.5f * TAXA);
        float fase = 0f;
        for (int i = 0; i < dur; i++)
        {
            float t = i / (float)TAXA;
            fase += Mathf.Lerp(95f, 58f, Mathf.Clamp01(t / 0.2f)) / TAXA;
            d[(inicio + i) % n] += Mathf.Sin(fase * 2f * Mathf.PI) * Mathf.Exp(-t * 7f) * volume;
        }
    }

    // Sininho de vento (fūrin): uma nota aguda que fica soando e tremendo
    static void Sininho(float[] d, int inicio, ref uint s)
    {
        int n = d.Length, dur = Mathf.RoundToInt(1.6f * TAXA);
        float f = 2350f + Ruido(ref s) * 150f;
        for (int i = 0; i < dur; i++)
        {
            float t = i / (float)TAXA;
            float v = Mathf.Sin(2f * Mathf.PI * f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * f * 2.76f * t) * 0.25f;
            d[(inicio + i) % n] += v * Mathf.Exp(-t * 2.8f) * 0.035f * (1f + 0.3f * Mathf.Sin(2f * Mathf.PI * 6f * t));
        }
    }

    // Nota da "caixinha de música" (aguda, fina, com eco atrasado)
    static void Caixinha(float[] d, int inicioCompasso, int passo, int duracao, int nota, int ap)
    {
        int i0 = (inicioCompasso + passo) * ap;
        Nota(d, i0, duracao * ap, Freq(nota), Onda.PulsoFino, 0.06f, 0.35f);
        Nota(d, i0 + ap * 3, duracao * ap, Freq(nota), Onda.PulsoFino, 0.022f, 0.3f);
    }

    // =================================================================
    //  COMPOSITOR: escreve todas as notas no "papel" e mistura
    // =================================================================
    static float[] Compor(Tema t)
    {
        int amostrasPasso = Mathf.RoundToInt(60f / t.bpm / 4f * TAXA); // um passo = uma semicolcheia
        const int compassos = 16;
        int n = amostrasPasso * 16 * compassos;
        float[] d = new float[n];
        uint semente = 2024u;

        for (int compasso = 0; compasso < compassos; compasso++)
        {
            int c = compasso % 8;                  // a harmonia se repete a cada 8 compassos
            int inicioCompasso = compasso * 16;

            // ---- BAIXO ----
            if (t.baixoAgitado)
            {
                for (int p = 0; p < 16; p += 2)
                {
                    int oitava = (p / 2) % 2 == 1 ? 12 : 0; // tum-TUM-tum-TUM
                    Nota(d, (inicioCompasso + p) * amostrasPasso, amostrasPasso * 2, Freq(t.baixo[c] + oitava), Onda.Quadrada, 0.13f, 0.6f);
                }
            }
            else
            {
                for (int p = 0; p < 16; p += 4)
                    Nota(d, (inicioCompasso + p) * amostrasPasso, amostrasPasso * 4, Freq(t.baixo[c]), Onda.Triangular, 0.32f, 0.55f);
            }

            // ---- ARPEJO ----
            int[] arp = t.acordes[c];
            int salto = t.arpejoRapido ? 1 : 2;
            for (int p = 0, k = 0; p < 16; p += salto, k++)
            {
                int nota = arp[k % arp.Length];
                if (t.arpejoSobe && k % 8 >= 4) nota += 12;
                Nota(d, (inicioCompasso + p) * amostrasPasso, amostrasPasso * salto, Freq(nota), t.ondaArpejo, t.volumeArpejo, 0.5f);
            }

            // ---- BATERIA (-1 = sem bateria) ----
            for (int p = 0; p < 16 && t.bateria >= 0; p++)
            {
                int i0 = (inicioCompasso + p) * amostrasPasso;
                switch (t.bateria)
                {
                    case 0: // só um "tum" grave (clima tenso)
                        if (p == 0) Bumbo(d, i0, 0.4f);
                        if (p == 10) Bumbo(d, i0, 0.22f);
                        break;
                    case 1: // suave
                        if (p == 0) Bumbo(d, i0, 0.35f);
                        if (p == 10) Bumbo(d, i0, 0.2f);
                        if (p == 4 || p == 12) Chimbal(d, i0, 0.07f, ref semente);
                        if (p % 4 == 2) Chimbal(d, i0, 0.035f, ref semente);
                        break;
                    case 2: // normal
                        if (p == 0 || p == 8) Bumbo(d, i0, 0.5f);
                        if (p == 4 || p == 12) Caixa(d, i0, 0.3f, ref semente);
                        if (p % 2 == 0) Chimbal(d, i0, p % 4 == 2 ? 0.09f : 0.055f, ref semente);
                        break;
                    case 3: // marcha (com rufar no fim de cada 2 compassos)
                        if (p == 0 || p == 8) Bumbo(d, i0, 0.5f);
                        if (p == 4 || p == 12) Caixa(d, i0, 0.32f, ref semente);
                        if (compasso % 2 == 1 && p >= 13) Caixa(d, i0, 0.16f, ref semente);
                        if (p % 2 == 0) Chimbal(d, i0, 0.06f, ref semente);
                        break;
                    default: // fúria
                        if (p == 0 || p == 6 || p == 8 || p == 14) Bumbo(d, i0, 0.5f);
                        if (p == 4 || p == 12) Caixa(d, i0, 0.3f, ref semente);
                        Chimbal(d, i0, p % 4 == 2 ? 0.09f : 0.055f, ref semente);
                        break;
                }
            }
        }

        // ---- MELODIA (parte A inteira; na parte B só a segunda metade) ----
        if (t.melodia != null)
        {
            int atrasoEco = amostrasPasso * 3;
            for (int k = 0; k < t.melodia.GetLength(0); k++)
            {
                int compassoNota = t.melodia[k, 0];
                for (int vez = 0; vez < 2; vez++)
                {
                    if (vez == 1 && compassoNota < 4) continue; // descanso no começo da parte B
                    int inicio = ((compassoNota + vez * 8) * 16 + t.melodia[k, 1]) * amostrasPasso;
                    int duracao = t.melodia[k, 2] * amostrasPasso;
                    float f = Freq(t.melodia[k, 3]);
                    Nota(d, inicio, duracao, f, t.ondaMelodia, t.volumeMelodia, 0.8f);
                    if (t.eco) Nota(d, inicio + atrasoEco, duracao, f, t.ondaMelodia, t.volumeMelodia * 0.35f, 0.6f);
                }
            }
        }

        Mixar(d, t.volumeFinal);
        return d;
    }

    // MIXAGEM: segura os picos e acerta o volume
    static void Mixar(float[] d, float volumeFinal)
    {
        int n = d.Length;
        float pico = 0.0001f;
        for (int i = 0; i < n; i++)
        {
            d[i] = d[i] / (1f + Mathf.Abs(d[i]) * 0.35f);
            pico = Mathf.Max(pico, Mathf.Abs(d[i]));
        }
        float ganho = volumeFinal / pico;
        for (int i = 0; i < n; i++) d[i] *= ganho;
    }

    static float Freq(int midi)
    {
        return 440f * Mathf.Pow(2f, (midi - 69) / 12f);
    }

    // Escreve uma nota (dá a volta no fim: a música fica em loop perfeito)
    static void Nota(float[] d, int inicio, int duracao, float freq, Onda onda, float volume, float sustentacao)
    {
        int n = d.Length;
        int soa = Mathf.Max(8, Mathf.RoundToInt(duracao * 0.9f)); // um respiro entre as notas
        int ataque = Mathf.Max(1, Mathf.Min(soa / 4, Mathf.RoundToInt(0.004f * TAXA)));
        int soltura = Mathf.Max(1, Mathf.Min(soa / 3, Mathf.RoundToInt(0.03f * TAXA)));
        float queda = 0.08f * TAXA;
        float fase = 0f, passo = freq / TAXA;
        for (int i = 0; i < soa; i++)
        {
            fase += passo;
            float s = Forma(onda, fase - Mathf.Floor(fase));
            float env = i < ataque ? i / (float)ataque : Mathf.Lerp(1f, sustentacao, Mathf.Clamp01((i - ataque) / queda));
            if (i > soa - soltura) env *= (soa - i) / (float)soltura;
            d[(inicio + i) % n] += s * env * volume;
        }
    }

    static float Forma(Onda onda, float f)
    {
        switch (onda)
        {
            case Onda.Quadrada: return f < 0.5f ? 1f : -1f;
            case Onda.Pulso: return f < 0.25f ? 1f : -1f;
            case Onda.PulsoFino: return f < 0.125f ? 1f : -1f;
            default: return 4f * Mathf.Abs(f - 0.5f) - 1f;
        }
    }

    // Um tom que DESLIZA de f0 até f1 (sobe ou desce igual em cada oitava), com o volume indo de v0 a v1
    static void Deslizar(float[] d, int inicio, int duracao, float f0, float f1, Onda onda, float v0, float v1)
    {
        int n = d.Length;
        float mult = Mathf.Pow(f1 / f0, 1f / duracao);
        float freq = f0, fase = 0f;
        int borda = Mathf.Min(duracao / 4, Mathf.RoundToInt(0.03f * TAXA));
        for (int i = 0; i < duracao; i++)
        {
            freq *= mult;
            fase += freq / TAXA;
            float env = Mathf.Lerp(v0, v1, i / (float)duracao);
            if (i < borda) env *= i / (float)borda;
            if (i > duracao - borda) env *= (duracao - i) / (float)borda;
            d[(inicio + i) % n] += Forma(onda, fase - Mathf.Floor(fase)) * env;
        }
    }

    // Vento: chiado GRAVE (o ruído passa por um filtro que tira os agudos) que vai e volta
    static void Vento(float[] d, int inicio, int duracao, float v0, float v1, ref uint s)
    {
        int n = d.Length;
        float grave = 0f, grave2 = 0f;
        int borda = Mathf.Min(duracao / 4, Mathf.RoundToInt(0.2f * TAXA));
        for (int i = 0; i < duracao; i++)
        {
            float r = Ruido(ref s);
            grave += (r - grave) * 0.06f;
            grave2 += (grave - grave2) * 0.06f;
            float uivo = 0.65f + 0.35f * Mathf.Sin(i / (float)TAXA * 2f * Mathf.PI * 0.37f);
            float env = Mathf.Lerp(v0, v1, i / (float)duracao) * uivo;
            if (i < borda) env *= i / (float)borda;
            if (i > duracao - borda) env *= (duracao - i) / (float)borda;
            d[(inicio + i) % n] += grave2 * env * 9f;
        }
    }

    static void Bumbo(float[] d, int inicio, float volume)
    {
        int n = d.Length, dur = Mathf.RoundToInt(0.16f * TAXA);
        float fase = 0f;
        for (int i = 0; i < dur; i++)
        {
            float t = i / (float)TAXA;
            fase += Mathf.Lerp(130f, 42f, Mathf.Clamp01(t / 0.09f)) / TAXA;
            d[(inicio + i) % n] += Mathf.Sin(fase * 2f * Mathf.PI) * Mathf.Exp(-t * 22f) * volume;
        }
    }

    static void Caixa(float[] d, int inicio, float volume, ref uint s)
    {
        int n = d.Length, dur = Mathf.RoundToInt(0.12f * TAXA);
        float fase = 0f;
        for (int i = 0; i < dur; i++)
        {
            float t = i / (float)TAXA;
            fase += 185f / TAXA;
            float ruido = Ruido(ref s) * Mathf.Exp(-t * 28f);
            float tom = Mathf.Sin(fase * 2f * Mathf.PI) * Mathf.Exp(-t * 45f) * 0.6f;
            d[(inicio + i) % n] += (ruido + tom) * volume;
        }
    }

    static void Chimbal(float[] d, int inicio, float volume, ref uint s)
    {
        int n = d.Length, dur = Mathf.RoundToInt(0.04f * TAXA);
        float anterior = 0f;
        for (int i = 0; i < dur; i++)
        {
            float t = i / (float)TAXA;
            float r = Ruido(ref s);
            float agudo = r - anterior; // filtro "passa-alta" bem simples: deixa só o chiado
            anterior = r;
            d[(inicio + i) % n] += agudo * Mathf.Exp(-t * 90f) * volume;
        }
    }

    static float Ruido(ref uint s)
    {
        s ^= s << 13;
        s ^= s >> 17;
        s ^= s << 5;
        return (s / (float)uint.MaxValue) * 2f - 1f;
    }
}
