# Jogo Survivors Japonês (nome provisório: JogoJapones)

Documento base do projeto. Serve de contexto para qualquer agente de código (Claude Code, Codex) e para o próprio desenvolvedor. Se for usar no Codex, copie este arquivo como `AGENTS.md`.

Fale com o desenvolvedor em **português**, de forma direta e em etapas pequenas.

---

## 1. Visão geral

Jogo de ação no estilo **survivors-like** (Vampire Survivors), com **temática japonesa**: youkais, samurais, shinobis, templos, florestas de bambu, efeitos de tinta sumi-e.

- O jogador controla só o movimento. Os ataques são automáticos.
- Hordas de inimigos vêm de todos os lados. Matar inimigos dá experiência, e cada nível sobe gera uma escolha de upgrade.
- As partidas são divididas em etapas com mini bosses e um boss final.
- **Plataforma**: **Steam, PC Windows e Steam Deck** (decisão de 01/12/2026, no lugar do navegador e do celular). O Steam Deck roda a build Windows pelo Proton, em 1280x800 (16:10). Não há mais versão de navegador nem de celular. Suporte a controle (gamepad) vem depois.
- **Primeira versão grátis**, sem anúncios e sem compras. Monetização entra depois, mas a arquitetura já deve estar preparada para ela (ver seção 10).
- Toda a arte e os personagens devem ser **originais**. As referências servem de inspiração, nunca para copiar personagens, nomes ou assets.

## 2. Referências

| Jogo | O que aproveitar |
|---|---|
| **Pokébonk** (principal) | Estrutura de região, zonas e santuário; HUD; tela de seleção; modos e dificuldades; visual 2.5D (sprites em cenário 3D) |
| **Megabonk** | Ritmo rápido, upgrades dentro da partida, mundo 3D com verticalidade |
| **Warhammer Survivors** | Pixel art, horda densa, números de dano grandes, efeitos brilhantes sobre fundo escuro |
| **Vampire Survivors** | Loop base do gênero |

## 3. Estrutura da partida

### Hierarquia
- **Região**: é o mapa. Cada região tem um tema, um clima e tipos de inimigo próprios.
- **Zona**: cada região tem **3 zonas** jogadas em sequência.
- **Santuário**: a etapa final da região. Só o **boss da região**, sem inimigos comuns, sem loot e sem exploração.

Partida completa no modo Clássico: Zona 1 → Zona 2 → Zona 3 → Santuário.

### Zonas
- Cada zona tem **teto de 10 minutos** (contagem regressiva).
- O tempo é um **limite, não uma obrigação**: se o jogador ficar forte o bastante, pode chamar o guardião antes.
- Dentro da zona existem:
  - **Inimigos comuns**: chegam em ondas cada vez mais densas.
  - **Elites**: mini bosses que aparecem ao longo da zona, mais fortes e com recompensa melhor.
  - **Guardião**: o mini boss da zona. Derrotá-lo encerra a zona. Cada zona tem uma lista de guardiões possíveis e **um é sorteado por partida**.
- O jogador explora o mapa e pega itens, baús e pontos de interesse marcados no minimapa.
- **Timer zerado**: o guardião aparece automaticamente, sem punição extra (decisão provisória de 23/11/2026, configurável). O timer para enquanto o guardião está em campo.

### Fases no protótipo
- **Jogar** no menu abre a escolha de fase (um botão por região da lista `regions` do `GameCatalog`, mais Voltar/Esc). A escolha fica em `RegionSelection` e o `ZoneController` usa ela; dando Play direto na cena `Prototype`, vale a região da cena (Fase 1).
- **Fase 1**: `Region_BambooForest`, chefe Kage-Oni.
- **Fase 2** (03/12/2026): `Region_Phase2` ("Bairro das Gueixas", nome provisório), montada por **JogoJapones > Setup > Fase 2 (Gueixa)** (`Phase2Setup`). Mesmo esquema da Fase 1 (Zona 1 → 2 → 3 → Santuário) e, por enquanto, as mesmas zonas, inimigos e mapa, porque ainda não há arte própria. Muda o chefe do Santuário (Gueixa do Vento, sem onda de choque: `bossAttackInterval = 0`) e a luz do Santuário. As duas fases estão liberadas; o desbloqueio aos poucos vem depois.

### Exemplo de regiões (provisório)
Floresta de Bambu, Vila Costeira, Montanha Vulcânica, Templo Nevado, Cemitério de Youkais. Nomes, temas e inimigos serão definidos depois.

## 4. Combate e progressão dentro da partida

- **Ataque automático**: as habilidades disparam sozinhas, em intervalos.
- **Experiência**: inimigos derrubam experiência. Ao subir de nível, aparecem **cartas de upgrade** para escolher uma. Tipos de carta:
  - nova habilidade;
  - fortalecer habilidade que já tem;
  - passiva ou bônus de atributo.
- **Tetos**: existe teto de nível de cada habilidade e teto de quantidade de habilidades e passivas.
- **Espaços (layout inicial, ajustar no balanceamento)**:
  - 1 habilidade principal + 3 espaços de habilidades;
  - 3 espaços de passivas;
  - 1 habilidade ativa com recarga (tecla R; botão no controle no futuro);
  - 1 ultimate (tecla C; botão no controle no futuro).
- **Fusão por receitas**: duas habilidades no **nível máximo** podem se fundir numa habilidade nova e mais forte (ex.: fogo + pedra = habilidade de fogo e pedra). As receitas são **descobertas** pelo jogador e ficam registradas numa coleção (página Fusões do menu).
  - **A fusão só acontece num Altar de Fusão** (decisão de 23/11/2026): cada zona tem um altar num ponto do mapa, marcado no minimapa e no mapa. Ao chegar nele com uma receita pronta, o jogador escolhe fundir. Depois de usado, o altar se apaga até a próxima zona. Não há altar no Santuário.
  - Os dois ingredientes somem e não voltam mais nas cartas daquela partida; o resultado ocupa um espaço de habilidade.
- **Catálogo de habilidades, armas e itens**: ainda **não definido**. Usar habilidades provisórias simples no protótipo.

## 5. Fora da partida (meta-jogo)

Inspirado na tela de seleção do Pokébonk:

- **Seleção de região**: regiões são desbloqueadas aos poucos. Cada uma mostra tema, tipos de inimigo, descrição curta e os guardiões possíveis de cada zona e o boss do santuário.
- **Seleção de personagem**: escolher entre os personagens desbloqueados.
- **Modos**:
  - **Clássico**: zonas, guardiões e santuário.
  - **Sobrevivência**: hordas infinitas com marcos.
- **Dificuldades**: Normal, Difícil e Pesadelo, desbloqueadas aos poucos. Dificuldades maiores aumentam a força dos inimigos e multiplicam a moeda de progressão.
- **Metas**: recorde de abates, medalhas por tempo de conclusão (bronze, prata, ouro), recordes por região.
- **Mochila**: o jogador leva até 2 itens para a partida.
- **Coleções** (já no protótipo, cena `MainMenu`): **Manual de Criaturas** e **Habilidades**, mostrando o que o jogador já encontrou e o que falta (silhueta "???"). O registro fica no perfil do jogador.
- **Futuro**: temporadas, ranking global e por região, clãs, modo ranqueado.

## 6. HUD da partida

- **Topo esquerdo**: retrato do personagem, nome, nível da conta e nível dentro da partida.
- **Topo central**: nome da região, zona atual (ex.: 1/3), dificuldade, contagem regressiva da zona, tempo total, recorde, contadores de moedas e abates.
- **Topo direito**: minimapa redondo com pontos de interesse.
- **Centro**: barra de vida sob o personagem, com regeneração.
- **Embaixo**: espaços de habilidades e passivas, habilidade ativa e ultimate com indicador de recarga.
- **Controle (futuro)**: o jogo é pensado para o Steam Deck, então tudo deve dar para fazer sem mouse quando o suporte a controle entrar.
- **Mapa da fase**: tecla **M** (ou clicar no minimapa) abre o mapa inteiro, com o jogador, o Altar de Fusão, elites, guardião e chefe. O jogo pausa enquanto o mapa está aberto.
- **Atalhos**: R ativa, C ultimate, G chamar guardião, M mapa, F fundir no altar, Esc volta/fecha (e leva ao menu nas telas de vitória e derrota).
- **Atalhos de teste (temporários)**: J chama/mata o Oni Alfa, K chama/mata o Boss 1 (Kage-Oni) e L chama a Gueixa (boss da 2ª região): o 2º aperto deixa ela com 50% da vida (para ver a segunda fase) e o 3º mata, também por botões no canto superior esquerdo. Montados por **JogoJapones > Setup > Atalhos de teste** (`DebugSetup`). Só funcionam no editor e na build de diagnóstico: na build normal (Steam) os atalhos, os botões e o texto de FPS/onda (`HordeDebugHUD`) se desligam sozinhos (`Debug.isDebugBuild`).
- **Números de dano**: grandes, em amarelo e branco, saindo dos inimigos atingidos.

## 7. Estilo visual

- **2.5D**: cenário em 3D com relevo (crateras, paredões, morros) e personagens, inimigos, plantas e efeitos como **sprites 2D em pixel art** sempre virados para a câmera (billboard).
- Texturas do terreno também em pixel art, com filtro **Point** (sem suavizar).
- Câmera de cima, inclinada, em perspectiva, seguindo o jogador.
- Paleta inspirada em ukiyo-e: vermelho de torii, dourado, preto, verdes e azuis. Efeitos de golpe com cara de tinta.
- Personagens pequenos na tela (sprites de 32 a 64 px), com silhueta fácil de reconhecer no meio da horda.
- **Protótipo**: arte provisória simples (formas e cores sólidas ou pixel art básico). A arte final vem depois.
- **Cenário (vila Edo)**: folha do desenvolvedor em `referencias/cenario/vila_edo_folha.png`, recortada em `Sprites/Environment` (objetos com fundo transparente, pivô no pé; chãos de grama, terra e pedra). Montado na cena `Prototype` pelo script de Editor **JogoJapones > Setup > Montar vila (cenário)** (`EnvironmentSetup.BuildVillage`): grama, rua de pedra (N-S) e de terra (L-O), 12 construções com colisão na base, árvores, bambus, lanternas e objetos. Construções e objetos ficam em pé, virados para a câmera; a ordem de desenho é pelo pé (eixo Z), então quem passa atrás de uma casa fica escondido. O canal com ponte (de `referencias/cenario/canal_ponte_folha.png`) foi **tirado** em 01/12/2026 porque estava bugando; as peças continuam no projeto e voltam com `BuildCanal = true` no `EnvironmentSetup`. Só usar arte enviada pelo desenvolvedor.
- **Jogador (ronin)**: spritesheet `Sprites/Player_Ronin.png` (células de 106x84 px, pivô nos pés, 44 pixels por unidade, filtro Point, sem compressão; o desenho olha para a direita e é espelhado para a esquerda). Quadros e velocidades em `ScriptableObjects/Player/RoninAnimations.asset`, tocados pelo `PlayerSpriteAnimator` (idle, andar, ataque no golpe da katana, dano, morte).
- **Inimigos com spritesheet**: `Sprites/Enemy_OniRed.png` (Oni), `Enemy_OniBlue.png` (Oni Azul, no lugar da Hitodama comum), `Elite_OniAlpha.png` (elite Oni Vermelho), `Boss_Lantern.png` (guardião Ō-Oni das zonas e chefe Kage-Oni do santuário) e `Boss_Geisha.png` (Gueixa do Vento, chefe da 2ª região, de `referencias/sprite boss 2.png`: linha 2 da folha = andar, linha 3 = correr/deslizar, depois leque com rajada de vento, dano e morte; a 2ª região ainda não existe, então por enquanto ela só entra pelo atalho L). Pivô nos pés, olhando para a direita. As animações ficam em `ScriptableObjects/Enemies/Animations` e entram pelo campo `animations` do `EnemyData`: andar, parado, ataque ao encostar no jogador (o boss também no golpe de área), dano ao levar hit e morte (o corpo fica no chão até a animação acabar e depois volta ao pool). Inimigo sem `animations` continua com o sprite simples antigo. O campo opcional `run` (corrida) toca no lugar do andar quando o inimigo está acelerado (multiplicador de velocidade a partir de `runSpeedThreshold`, ex.: boss furioso).
- **Ataque à distância**: campo `rangedAttack` do `EnemyData` (asset `EnemyRangedAttack`), executado pelo `EnemyRangedAttackSystem` da cena (projéteis e explosões com pooling). Hoje só o Kage-Oni tem: para, arremessa a lanterna em chamas (`Boss_Lantern_Throw.png`, `FX_LanternShot.png`, `FX_LanternExplosion.png`, de `referencias/boss1_ataque_lanterna.jpg`) onde o jogador estava, e ela explode com dano em área. Abaixo de 50% da vida (segunda fase, junto com o modo furioso do Santuário) ele pisca em dourado, anda 1,6x mais rápido e passa a lançar um leque de 5 lanternas (120° de abertura). A **Gueixa** usa o mesmo sistema com a **rajada de vento** (`Boss_Geisha_Wind`, montado por **JogoJapones > Setup > Rajada de vento da gueixa**, `GeishaWindSetup`): luta de longe (campo `keepDistance` do `EnemyData`: mantém uns 9 m do jogador e recua se ele chegar perto), abre o leque a cada 2,5 s e solta um redemoinho de vento (`FX_WindGust.png`, recortado do próprio ataque dela na folha) na direção do jogador; abaixo de 50% da vida solta 5 rajadas em leque (120°), igual ao Boss 1, e passa a correr. Inimigos com `healthBarHeight` no `EnemyData` (Kage-Oni e Gueixa) mostram uma barra de vida sobre a cabeça (`EnemyHealthBarSystem`), que fica laranja na segunda fase. Montado por **JogoJapones > Setup > Arremesso de lanterna do boss** (`BossRangedSetup`). A elite **Hitodama Dourada** e o guardião **Onibi-Ō** estão fora das zonas e do Manual até terem arte própria (26/11/2026); hoje o guardião das zonas é sempre o Ō-Oni.

## 8. Stack

### Jogo
- **Engine**: Unity 6.3 LTS (versão do projeto: 6000.3.29f1, instalada em D:/6000.3.29f1). Linguagem C#. Build target: Windows 64 bits (Mono).
- **Render**: URP.
- **Cenário**: Unity Terrain ou ProBuilder, com texturas em pixel art.
- **Câmera**: Cinemachine.
- **Controles**: Input System (novo), teclado e mouse agora; controle (gamepad) no futuro.
- **Interface**: UGUI + TextMeshPro. Minimapa com uma segunda câmera e Render Texture.
- **Horda**: pooling de objetos (`UnityEngine.Pool`) e sprites agrupados. Se o desempenho não der conta, migrar a parte crítica para Jobs + Burst. Não usar DOTS/ECS no começo.

### Arte e áudio
- Pixel art: Aseprite (ou LibreSprite).
- Conceitos: Higgsfield (geração de imagens).
- Áudio: sistema de áudio da Unity.

### Servidor (entra depois do protótipo)
- **Supabase**: login anônimo (convidado) com conversão para conta, Postgres para progresso, inventário, recordes, temporadas e clãs, e Edge Functions para validar recordes no servidor.

### Monetização (futuro)
- Venda na Steam. Sem anúncios. Integração com a Steam (Steamworks: conquistas, nuvem) entra depois.

### Ferramentas e publicação
- Código: Claude Code / Codex na pasta do projeto; editor VS Code ou Rider.
- Versionamento: Git + GitHub, com **Git LFS** para imagens, áudio e modelos.
- Builds: só **Windows 64 bits** para a Steam (o Steam Deck roda pelo Proton).
  - Gerar: menu **JogoJapones > Build > Windows (Steam)** no editor, ou `Unity.exe -batchmode -quit -projectPath . -buildTarget Win64 -executeMethod BuildWindows.Build`. Sai em `Builds/Windows/JogoJapones.exe` (fora do Git). Abre em tela cheia na resolução do monitor; Alt+Enter alterna para janela (começa em 1280x800 e pode ser redimensionada). Há também **JogoJapones > Build > Windows (diagnóstico)**.
  - Testar: abrir `Builds/Windows/JogoJapones.exe`. Para conferir o Steam Deck no PC, usar janela em 1280x800.

## 9. Arquitetura e convenções

### Pastas
```
Assets/_Project/
  Scenes/
  Scripts/
    Core/          (estado do jogo, fluxo de partida, eventos)
    Player/
    Enemies/
    Combat/        (habilidades, projéteis, dano)
    Progression/   (XP, níveis, cartas, fusões)
    World/         (regiões, zonas, spawn, timer)
    UI/
    Utils/
  Sprites/
  Prefabs/
  Materials/
  ScriptableObjects/
  Audio/
```

### Regras de código
- Nomes de classes, métodos e variáveis em **inglês**. Comentários em **português**.
- Um `MonoBehaviour` por arquivo, com o mesmo nome do arquivo.
- **Todo dado de balanceamento em ScriptableObjects**, nunca fixo no código: regiões, zonas, inimigos, elites, guardiões, bosses, habilidades, passivas, receitas de fusão, curva de XP, dificuldades.
- Inimigos, projéteis, números de dano e itens no chão sempre com **pooling**. Nada de `Instantiate`/`Destroy` por frame.
- Comunicação entre sistemas por **eventos** (C# events ou ScriptableObject events), evitando referências diretas espalhadas.
- Evitar `Find` e `GetComponent` dentro de `Update`.
- Código simples e legível. O desenvolvedor programa com ajuda de IA, então prefira clareza a truques.

### Desempenho (alvo)
- Rodar a 60 fps no Steam Deck com pelo menos **300 inimigos** na tela. Pooling e sprites leves são obrigatórios desde o início.
- Medir com o Profiler da Unity antes de otimizar.

## 10. Preparação para monetização futura

Não implementar monetização agora, mas deixar a base pronta:

- **Conta do jogador**: mesmo como convidado, o progresso deve poder ser salvo num perfil ligado a um ID.
- **Inventário separado**: personagens, skins e desbloqueios ficam numa lista do jogador, não fixos no código. Liberar algo deve ser só acrescentar um item nessa lista.
- **Moeda do jogo**: uma moeda ganha jogando (nome provisório) desde o início.
- Possibilidades futuras: skins e personagens cosméticos, anúncio recompensado opcional (reviver, dobrar loot), passe de temporada cosmético, versão paga sem anúncios.

## 11. Roteiro do protótipo

Cada etapa deve terminar **jogável** e com **commit** no Git. Fazer uma etapa por vez e esperar o desenvolvedor testar.

0. **Ambiente**: projeto Unity URP criado, pacotes (Input System, TextMeshPro, Cinemachine), estrutura de pastas, `.gitignore` de Unity, Git + LFS, cena `Prototype` com chão, blocos de alturas diferentes, luz e câmera inclinada, e script `Billboard.cs`.
1. **Movimento**: personagem sprite andando com teclado e joystick virtual, câmera seguindo, colisão com o cenário.
2. **Horda**: inimigos nascendo ao redor fora da tela e perseguindo o jogador, com pooling e ondas que aumentam com o tempo.
3. **Combate**: uma habilidade automática, vida dos inimigos, morte, números de dano, vida e morte do jogador.
4. **Progressão**: experiência derrubada pelos inimigos, barra de XP, level-up com 3 cartas, 3 ou 4 habilidades provisórias e tetos de nível.
5. **Zona**: timer de 10 minutos, elites, guardião sorteado, opção de chamar o guardião antes, transição para a próxima zona.
6. **Região completa**: Zona 1 → 2 → 3 → Santuário com boss, tela de vitória e derrota.
7. **HUD completo**: layout da seção 6, incluindo minimapa.
7b. **Menu inicial** (pedido antes da etapa 8): cena `MainMenu` com Jogar, Manual de Criaturas e Habilidades.
8. **Fusão**: primeira receita funcionando (duas habilidades no máximo viram uma nova).
9. **Build de teste**: WebGL rodando no navegador do PC e do celular (feito; trocado pela build Windows em 01/12/2026).

Depois do protótipo: tela de seleção (seção 5), Supabase, arte definitiva, catálogo de habilidades.

## 12. Fora do escopo agora

- Catálogo final de habilidades, armas, itens e receitas.
- Arte, música e efeitos definitivos.
- Servidor, contas, rankings, clãs e temporadas.
- Monetização.
- Celular e navegador (abandonados em 01/12/2026).
- Suporte a controle (gamepad): depois.

## 13. Como o agente deve trabalhar

- Antes de começar uma etapa, explique em poucas linhas o que vai fazer.
- Faça mudanças pequenas, testáveis, e um commit por etapa.
- Não instale programas no sistema sem perguntar. Pacotes da Unity pelo `manifest.json` podem ser adicionados.
- Se algo só puder ser feito dentro do editor da Unity (arrastar referências, configurar cena), explique o passo a passo de forma simples ou, quando possível, faça por script de Editor.
- Ao terminar, diga: o que foi feito, como testar (o que apertar e o que deve acontecer) e o que ficou pendente.
- Mantenha este arquivo atualizado quando uma decisão de projeto mudar.
