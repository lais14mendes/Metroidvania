# METROIDVANIA

Jogo de plataforma 2D de ação feito na Unity com C#, como projeto final da disciplina Game Development (ADS, UNIFECAF).

Autora: Lais Gonçalves Mendes

## Sobre o jogo

Uma heroína atravessa um reino em ruínas com uma espada, ganha uma habilidade nova a cada fase e enfrenta chefes que exigem atenção aos golpes.

- Capítulo 1: quatro fases e a luta contra Fulgor, o Cavaleiro do Trovão.
- Capítulo 2: a heroína aprende magia com a Maga Friren, atravessa as Montanhas da Nevasca e enfrenta o Espectro Glacial, um chefe com três fases.

Golpe com contorno amarelo pode ser aparado com parry. Golpe vermelho precisa ser evitado com pulo ou dash.

## Controles

| Ação | Teclado |
|---|---|
| Andar | A / D ou setas |
| Correr | Shift |
| Pular | Espaço |
| Atacar | J ou clique esquerdo |
| Parry | K ou clique direito |
| Dash | L |
| Magia | F |
| Conversar | E ou Enter |
| Pausa | Esc |

As teclas podem ser trocadas no menu Controles. Também funciona com controle (joystick).

## Como jogar

Baixe o arquivo `Metroidvania.zip` em **Releases**, extraia a pasta e abra `Metroidvania.exe`.

## Como abrir o projeto na Unity

1. Baixe este repositório (botão verde **Code > Download ZIP**) e extraia.
2. No Unity Hub, clique em Add e escolha a pasta extraída (Unity 6 ou 2022.3 LTS).
3. Ao abrir, clique em **Montar** quando o Unity perguntar pelas cenas (ou use o menu Metroidvania > Construir TUDO).
4. Aperte Play.

## Estrutura

- `Assets/Metroidvania/Scripts`: os 88 scripts em C#, separados em Nucleo, Jogador, Inimigos, Chefe, Fase, UI, Arte, Magia, Tutorial e Capitulo2.
- `Assets/Metroidvania/Editor`: scripts que montam as cenas e as animações.
- `Assets/Metroidvania/Resources`: sprites dos personagens, efeitos e cenário.
- `Prints`: imagens do jogo.

## Áudio

O jogo não usa arquivos de som. As 16 faixas de música e os 50 efeitos sonoros são gerados por código nos scripts `MusicaProcedural.cs` e `SonsProcedurais.cs`, no estilo chiptune.
