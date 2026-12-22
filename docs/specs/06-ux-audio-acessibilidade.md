# Etapa 6 — UX, Fluxo de Telas, Áudio & Acessibilidade

> **Status:** Especificação v1.0 (Aprovada via alinhamento interativo)  
> **Dependências:** [01-core-gameplay-fisica.md](01-core-gameplay-fisica.md) (HUD, controles, rally `≥ 12`), [02-personagens-itens-builds.md](02-personagens-itens-builds.md) (raridades), [05-multiplayer-pvp.md](05-multiplayer-pvp.md) (2 cursores Co-op, PvP Draft) e [STITCH_DESIGN.md](../STITCH_DESIGN.md)

---

## 1. Decisões Travadas da Etapa 6

| Pilar | Decisão | Objetivo |
| :--- | :--- | :--- |
| **Onboarding** | **Treino Jogável de `60 s` na Areia** (interativo e pulável com o *Zé do Isopor*) + **Modo Treino Livre** no menu. | Ensinar *Anel de Timing*, *3 Toques*, *Peixinho* e *Jogada de Placa* sem parede de texto. |
| **Identidade Sonora** | **Trilha dinâmica em camadas** (Percussão BR + Samba-Rock + Surf Rock) + **Locução/Gritos Praianos** carismáticos + SFX de timing ultra-limpos. | Dar alma brasileira inconfundível e reforçar leitura auditiva do tempo de bola. |
| **Idiomas & Acessibilidade** | **PT-BR nativo + EN (Inglês)** desde o lançamento + acessibilidade completa (modo daltônico, alto contraste da sombra, slider de *screen shake* e **Modo Brisa** `+25%` timing). | Alcançar público global na Steam sem perder o tempero brasileiro e acolher jogadores de todos os níveis. |

---

## 2. Máquina de Estados de Telas (Fluxo Completo de UI)

```mermaid
flowchart TD
    S1["1. Tela Inicial & Modo (Stitch #1)"] --> TUT["Treino na Areia 60s (1ª vez / Menu)"]
    S1 --> LOBBY["Lobby Online 2v2 / Código de Sala"]
    S1 --> S2["2. O Calçadão: Dupla, Bola & Meta (Stitch #2)"]
    LOBBY --> S2
    TUT --> S2
    S2 --> S3["3. Circuito da Orla — Mapa da Run (Stitch #3)"]
    S3 --> S4["4. Gameplay 2.5D & HUD (Stitch #4)"]
    S3 --> S6["6. Barraca do Ambulante (Stitch #6)"]
    S6 --> S3
    S4 --> PAUSE["Menu de Pause (Local / Online)"]
    PAUSE --> CFG["Configurações & Acessibilidade"]
    S1 --> CFG
    S4 -->|"Vitória"| S5["5. Escolha de Bênçãos 1 de 3 (Stitch #5)"]
    S5 --> S3
    S4 -->|"Fim da Run / Vitória Final"| END["Resumo da Run (Vitória / Derrota)"]
    END --> S2
    S1 -->|"Fase 2 PvP"| DRAFT["Mesa de Draft PvP (Entre Sets)"]
    DRAFT --> S4
```

### Inventário de Telas (6 no Stitch + 5 Complementares)
| Tela | Status no Stitch | Elementos-Chave de UX |
| :--- | :--- | :--- |
| **1–6 (Core Loop)** | Criadas ([STITCH_DESIGN.md](../STITCH_DESIGN.md)) | Menu, Calçadão, Mapa da Orla, Quadra 2.5D + HUD, Bênçãos, Barraca do Ambulante. |
| **7. Treino na Areia** | Nova (mesma base da Tela 4) | Overlay mínimo de objetivos (`1/4` a `4/4`), balão do *Zé do Isopor* e botão `Pular Treino`. |
| **8. Resumo da Run** | Nova | Bioma alcançado, estatísticas (*Toques Perfeitos*, *Defesas Heroicas*, *Rallies*), build final, Estrelas do Mar ganhas (`★`) e botão rápido **"Nova Run"**. |
| **9. Menu de Pause** | Nova | *Continuar*, *Ver Build da Dupla* (tooltip de todos os artefatos/bênçãos), *Configurações*, *Reiniciar/Sair*. No Online, o jogo não congela — abre overlay compacto lateral. |
| **10. Lobby Online** | Nova | Slots `Time A (P1/P2)` vs. `Time B (P3/P4 ou IA)`, código de 5 letras (`ORLA7`), botão **Convidar via Steam**, indicador de ping (`ms`) e seletor de *Input Delay*. |
| **11. Configurações** | Nova | Abas: *Gameplay & Acessibilidade*, *Controles*, *Vídeo*, *Áudio*, *Idioma*. |

### Backlog de Sincronização no Stitch (`edit_screens`)
1. **Tela 4 (`Gameplay 2.5D & HUD`):** Garantir placar `0–9` com badges *Vai-a-Dois* / *Ponto de Ouro*, indicador `1/3 • 2/3 • 3/3`, Barra de Ginga compartilhada e mini-arco de cooldown do Peixinho.
2. **Tela 5 (`Escolha de Bênçãos`):** Criar variante **Co-op 2P Simultânea** (2 colunas de 3 cartas: P1 Coral à esquerda, P2 Turquesa à direita).
3. **Design System:** Formalizar os 4 tokens semânticos de raridade (`#e5c278`, `#84d2e4`, `#ff5e3a`, `#ffd166`) + tom neutro `#9a8f82` (*Areia opaca* para faixa *Ruim* do Anel de Timing).

---

## 3. Onboarding: Treino Jogável de `60 s` ("Aquecimento com o Zé")

Ativado automaticamente na 1ª abertura do jogo (com botão **"Pular (`Start`/`Esc`)"** sempre visível) e rejogável no menu:
1. **Passo 1 (`15 s`) — Tempo de Bola:** O *Zé do Isopor* lança 2 bolas fáceis; o Anel de Timing fecha devagar (`0.8x`) para o jogador acertar `1` **Toque Perfeito**.
2. **Passo 2 (`15 s`) — Regra dos 3 Toques:** O jogador recebe (`1º`), o parceiro IA levanta automaticamente (`2º`) e o jogador finaliza (`3º`).
3. **Passo 3 (`15 s`) — Peixinho na Areia:** O Zé joga uma bola longa no canto para o jogador salvar com *Peixinho*.
4. **Passo 4 (`15 s`) — Jogada de Placa:** A Barra de Ginga enche para `100%` e o jogador dispara o **Shark Attack Meteoro**, abrindo a cratera na quadra do Zé e liberando o acesso ao **Calçadão**!

---

## 4. Design de Áudio, Trilha Dinâmica & Locução

### 4.1 Trilha Dinâmica em Camadas (Interactive Music)
Cada Bioma possui 1 tema base (Mistura de *Percussão BR + Samba-Rock + Surf Rock*) dividido em **4 camadas sincronizadas**:
* **Camada 1 (Base / Menus & Saque):** Violão/guitarra surf + pandeiro e ondas suaves ao fundo.
* **Camada 2 (Rally Ativo):** Entra baixo groove + surdo/tamborim marcando o ritmo.
* **Camada 3 (Tensão — `rally_count ≥ 12` ou *Match Point*):** Tempo sobe `+8%`, entram metais/berimbau agudo e palmas da torcida.
* **Camada 4 (Modo Brabo do Chefe — Set 2/3):** Virada de bateria de escola de samba + guitarra distorcida tropical.

### 4.2 SFX Críticos de Jogabilidade (Prioridade Alta na Mixagem)
| Evento | Assinatura Sonora | Função de Gameplay |
| :--- | :--- | :--- |
| **Toque Ruim / Bom / Perfeito** | Som abafado → estalo seco → **estalo cristalino + acorde curto de cavaquinho/sino** | Confirma instantaneamente o timing sem precisar olhar texto. |
| **Levantamento Imantado (2º Toque)** | Zumbido ascendente + brilho metálico suave | Avisa ao parceiro que a bola está pronta pro 3º toque turbinado. |
| **Barra de Ginga `100%`** | Apito curto de samba + som de chama acendendo | Sinaliza que a Jogada de Placa está disponível. |
| **Aviso de *Hazard* (`1,0 s` antes)** | Garra de caranguejo / trovão distante / som de onda quebrando | Alerta espacial antes do perigo atingir a areia. |
| **Defesa Heroica (vs. Super)** | Impacto grave + estalo de escudo + grito da torcida | Recompensa auditiva máxima para salvamento no *sweet spot*. |

### 4.3 Locução & Gritos Praianos (Toggleável nas Configurações)
Vozes curtas e energéticas (localizadas em **PT-BR** e **EN** com sabor tropical):
* *"É DE PLACA!"* / *"WHAT A STRIKE!"* (Jogada de Placa)
* *"PERFEITO!"* / *"PERFECT!"* (Combo 3x Perfeito)
* *"SALVOU NA RAÇA!"* / *"HEROIC SAVE!"* (Defesa Heroica)
* *"OLHA O MATE!"* / *"FRESH MATE!"* (Ambulante na lateral)
* *"VAI-A-DOIS!"* / *"DEUCE!"* e *"PONTO DE OURO!"* / *"GOLDEN POINT!"*

---

## 5. Menu de Configurações & Acessibilidade

### 5.1 Acessibilidade (First-Class)
* **Modo Daltônico (Protanopia / Deuteranopia / Tritanopia + Alto Contraste):**
  * O **Anel de Timing** combina cor + **formato geométrico**: *Ruim* = linha tracejada fina, *Bom* = círculo sólido, *Perfeito* = **estrela/anel duplo brilhante**.
  * Indicadores `P1` / `P2` / `IA` usam ícones de forma distintos (Triângulo, Círculo, Quadrado) além de Coral/Turquesa.
* **Alto Contraste da Sombra na Areia:** Aumenta opacidade e adiciona contorno escuro à sombra da bola (essencial para leitura 2.5D).
* **Intensidade de *Screen Shake* e *Flash*:** Slider `0%` a `100%` (e toggle para desativar o flash branco do *Ofuscamento Solar* no Bioma 2, trocando por vinheta âmbar suave).
* **Modo Brisa *(Assist Mode estilo Hades God Mode)*:** Toggle opcional para PvE que amplia a janela de *Timing Perfeito* em **`+25%`** (`perfect_window_mult = 1.25`) e começa a run com `+1` Água de Coco — sem bloquear conquistas de história!

### 5.2 Controles, Vídeo, Áudio & Idioma
* **Controles:** Remapeamento completo (Gamepad e Teclado), deadzone do analógico (`0.05–0.35`), intensidade de vibração (`0–100%`), opção **"Sempre jogar na Esquerda"** no Online.
* **Vídeo:** Tela cheia / Sem bordas / Janela, V-Sync, limite de FPS (`60 / 120 / 144 / Ilimitado` — desacoplado da simulação `120 Hz`), escala de HUD (`80%–120%`).
* **Áudio:** Sliders independentes (*Master*, *Música*, *SFX de Gameplay*, *Locução/Gritos*, *Ambiente de Praia*).
* **Idioma:** `Português (Brasil)` e `English` (troca em tempo real sem reiniciar o jogo).

---

## 6. Schema Base JSON (Preferências do Jogador — Steam Cloud)

```json
{
  "user_settings": {
    "language": "pt-BR",
    "audio": { "master": 0.85, "music": 0.75, "sfx": 0.95, "announcer": 0.85, "ambience": 0.60 },
    "video": { "display_mode": "borderless", "fps_cap": 120, "vsync": true, "hud_scale": 1.0 },
    "accessibility": {
      "colorblind_mode": "none",
      "high_contrast_ball_shadow": false,
      "screen_shake_intensity": 0.80,
      "reduce_solar_flash": false,
      "breeze_mode_pve": false
    },
    "controls": {
      "stick_deadzone": 0.15,
      "rumble_intensity": 0.80,
      "online_always_left_side": false,
      "preferred_input_delay_frames": 2
    }
  }
}
```
