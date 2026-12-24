# Etapa 1 — Core Gameplay, Física 2.5D & Tempo de Bola

> **Versão:** `v1.1` (Pronto para Protótipo / Vertical Slice)  
> **Projeto:** **Ginga na Areia** — Futevôlei Arcade Roguelite 2v2  
> **Documentos Relacionados:** [GDD Executivo](../GDD.md) · [Design System Stitch](../STITCH_DESIGN.md) · [Escopo & Contratos](../../PROJECT.md)  
> **Escopo:** Define o espaço lógico 2.5D, câmera, leitura espacial, física determinística da bola (120 Hz), Sistema de Tempo de Bola (*Anel de Timing*), Regra dos 3 Toques, Barra de Ginga, Regras do Arcade Híbrido, Controles (PC Steam Gamepad + Teclado, *console-ready*), Schema JSON base e hooks de integração para as Etapas 2–7.

---

## Sumário

1. [Decisões Travadas da Etapa 1](#1-decisões-travadas-da-etapa-1)
2. [Espaço de Jogo, Câmera 2.5D & Leitura Espacial](#2-espaço-de-jogo-câmera-25d--leitura-espacial)
3. [Física da Bola (120 Hz Determinística)](#3-física-da-bola-120-hz-determinística)
4. [Sistema de Tempo de Bola (Anel de Timing), Regra dos 3 Toques & Barra de Ginga](#4-sistema-de-tempo-de-bola-anel-de-timing-regra-dos-3-toques--barra-de-ginga)
5. [Regras Oficiais do Arcade Híbrido](#5-regras-oficiais-do-arcade-híbrido)
6. [Controles (PC Steam Gamepad + Teclado) & Game Feel](#6-controles-pc-steam-gamepad--teclado--game-feel)
7. [Schema de Configuração JSON, Hooks (Etapas 2–6) & Alinhamento Stitch](#7-schema-de-configuração-json-hooks-etapas-26--alinhamento-stitch)

---

## 1. Decisões Travadas da Etapa 1

Todas as definições abaixo foram validadas com o criador do projeto e funcionam como **contrato imutável** para as etapas subsequentes:

| Eixo | Decisão Travada | Impacto Direto na Especificação |
| :--- | :--- | :--- |
| **Título & Idioma** | **Ginga na Areia** · Português (PT-BR) | Glossário canônico unificado (*Circuito da Orla*, *O Calçadão*, *Tampinhas*, *Estrelas do Mar*, *Águas de Coco*, *Anel de Timing*, *Barra de Ginga*, *Jogadas de Placa*, *Peixinho*, *Fita da Rede*, *Vai-a-dois*). |
| **Plataforma-Alvo** | **PC (Steam / Controle + Teclado)**, portas abertas para consoles | Mapeamento nativo XInput (Xbox), PlayStation, Nintendo Switch e Teclado (1P e 2P local), com *fixed timestep* determinístico de `120 Hz` preparado para *Rollback Netcode*. |
| **Pontuação & Ritmo** | **Sets rápidos de 7 pontos** (*vai-a-dois* opcional, teto de **9 pontos**) | Duração alvo de **2 a 3 minutos por set**; empate em `8–8` ativa o **Ponto de Ouro** (morte súbita). |
| **Rigor das Regras** | **Arcade Híbrido** | Rede na vertical (`2,20 m`), até **3 toques obrigatórios**, **bola na fita continua valendo** e **sem falta de toque duplo no 1º toque (recepção)**. |
| **Profundidade Numérica** | **Tabelas prontas para protótipo** | Todos os parâmetros de quadra, gravidade, arrasto, Magnus, janelas em `ms`, economia de Ginga e movimentação na areia espelhados em um **Schema JSON** validado (Seção 7). |

---

## 2. Espaço de Jogo, Câmera 2.5D & Leitura Espacial

### 2.1 Sistema de Coordenadas Lógicas (Mundo 3D → Projeção 2.5D)

A simulação física roda integralmente em **espaço 3D lógico em metros**, com origem `(0, 0, 0)` no centro geométrico da quadra, ao nível da areia sob a rede:

- **Eixo `X` (Horizontal / Através da Rede):** `-X` = lado da Dupla Jogadora (Esquerda); `+X` = lado da Dupla Adversária (Direita); `X = 0` = plano vertical da rede.
- **Eixo `Y` (Profundidade / Ao Longo da Rede):** `-Y` = fundo/topo da tela (lado do mar/calçadão); `+Y` = frente/base da tela (lado da torcida/arquibancada).
- **Eixo `Z` (Altura):** `Z = 0` = superfície da areia; `+Z` = altura vertical pura.

### 2.2 Dimensões da Quadra (Escala Arcade 16,0 m × 9,0 m)

A quadra oficial de futevôlei mede `18,0 m × 9,0 m` com rede a `2,20 m`. Para maximizar a leitura de sprites em monitores `16:9` (1080p) sem *split-screen* em 2P local e manter o ritmo arcade ágil, adotamos a **Escala Arcade Calibrada de `16,0 m × 9,0 m`** (`8,0 m × 9,0 m` por lado — redução de apenas 11% no eixo `X`, preservando largura e altura da rede autênticas):

| Parâmetro | Valor Lógico | Intervalo / Geometria | Justificativa de Design |
| :--- | :---: | :--- | :--- |
| **Comprimento Total (`L_quadra`)** | `16,00 m` | `X ∈ [-8,00, +8,00]` | Meia-quadra `8×9 m` encaixa em proporção `1,76:1` (quase `16:9` exato) com margens |
| **Largura Total (`W_quadra`)** | `9,00 m` | `Y ∈ [-4,50, +4,50]` | Largura oficial; cada jogador cobre ~`4,5 m` de faixa lateral |
| **Altura da Rede (`Z_rede`)** | `2,20 m` | Fita superior: `Z ∈ [2,12, 2,20]` | Altura oficial masculina; recompensa o levantamento aéreo para chapas rasantes |
| **Faixa de Malha da Rede** | `1,32 m` | `Z ∈ [0,80, 2,12]` | Abaixo de `0,80 m` existe vão livre; cruzar `X = 0` por baixo (`Z < 0,80 m`) é falta |
| **Plano de Colisão da Rede (CCD)** | `X = 0` (render `0,08 m`) | `|Y| ≤ 4,75 m` (selado até os postes) | Colisão **Swept / CCD** no plano `X = 0` elimina *tunneling* e *multi-hit*; `0,08 m` (`net_thickness_x_m`) é espessura **apenas visual** |
| **Postes da Rede** | `2 postes` | `(0, ±4,75)`, `R = 0,06 m`, `Z ∈ [0, 2,35]` | `0,25 m` fora das linhas laterais; colisão metálica viva sem fresta entre rede e poste |
| **Zona de Saque** | `2,50 m × 9,00 m` | `X ∈ [-10,50, -8,00]` e `[+8,00, +10,50]` | Atrás da linha de fundo; servidor não pode pisar em `|X| < 8,00` antes do contato |
| **Margem Fora-de-Quadra (Run-off)** | `3,00 m` (X) / `2,25 m` (Y) | Arena jogável total: `22,0 m × 13,5 m` | Espaço para defesas heroicas e *Peixinhos* fora das linhas |
| **Largura das Linhas (Fita na Areia)** | `0,06 m` | Contadas **para dentro** | Qualquer toque da bola sobre a fita da linha é **DENTRO** |

### 2.3 Câmera, Projeção e Sombra Dinâmica (Lateral de Referência vs. Traseira 3D V2)

- **Direção V2 (em avaliação — GA-06):** A camada de apresentação usa `Camera3D` real em perspectiva com **4 presets traseiros** orientados do fundo da equipe local para a rede — **A (Imersiva)**, **D (Ginga — padrão)**, **B (Clássica)** e **C (Tática)** — além do modo **Auto** e proteção dinâmica de enquadramento (margem de `6%` + área efetiva do HUD). Os parâmetros vivem em `godot/data/configs/camera_v2.json` e a simulação física em `Ginga.Core` permanece inalterada.
- **Referência Lateral Fixa (Original / Comparação):** Câmera top-down inclinada estilo *Hades* / *Moonlighter* com inclinação fixa de **`51°`** em relação ao solo, enquadrando 100% da arena sem *split-screen* em Co-op Local.
- **Fórmula de Projeção da Referência Lateral (Mundo → Tela em pixels, escala base `PPU = 84 px/m` em `1920×1080`, `X_centro = 960 px`, `Y_centro = 600 px`):**
  ```text
  X_tela = 960 + X * PPU
  Y_tela = 600 + (Y * 0,78 - Z * 0,65) * PPU
  ```
  - Com arena total `22,0 m × 13,5 m` e `Y_centro = 600 px` (`camera_center_y_1080p`), a projeção ocupa `1848 px` de largura útil (`96,2%`) e o plano da areia ocupa `Y_tela ∈ [158, 1042] px` (`884,5 px`), mantendo um levantamento alto (`Z = 4,21 m`) na linha lateral superior (`Y = -4,50 m`) em `Y_tela ≈ 75 px` — abaixo da faixa do HUD superior (`64 px`).
  - *Nota trigonométrica:* `Y_scale = 0,78 ≈ sin(51°) = 0,777`, enquanto `Z_scale = 0,65` aplica uma elevação vertical estilizada de `+3,3%` sobre `cos(51°) = 0,629` para reforçar a legibilidade de altura da rede e levantamentos.
  - Na vista traseira 3D V2, a projeção usa diretamente a matriz da `Camera3D` (não a fórmula lateral em pixels).
- **Micro-Zoom Dinâmico:** Em **Levantamentos Perfeitos (2º Toque)** e ativações de **Jogada de Placa**, a câmera aplica zoom suave de **`+6%` a `+10%`** (`lerp 120 ms`) focado no ponto médio entre a bola e o atacante, retornando ao enquadramento base em **`220 ms`** após o impacto — limitado à folga de enquadramento disponível e desativado quando **Movimento Reduzido** está ativo.
- **Sombra Dinâmica na Areia (Leitura de Altura `Z`):**
  - Projetada sempre diretamente sob a bola em `(X_bola, Y_bola, 0)`.
  - **Escala da Sombra:** `S_sombra(Z) = clamp(1,00 - 0,11 * Z, 0,38, 1,00)` (a `Z = 0 m` possui raio base `0,22 m`; a `Z ≥ 5,64 m` estabiliza no mínimo de `38%`).
  - **Opacidade da Sombra:** `A_sombra(Z) = clamp(0,68 - 0,075 * Z, 0,24, 0,68)` (escurece e ganha nitidez conforme a bola se aproxima da areia).
  - **Indicador de Bola Alta (Gatilho em *Screen Space*, `Y_tela < 64 px`):** Em vez de um teto fixo em `Z` mundial, sempre que a posição projetada da bola ultrapassar a margem segura do HUD superior (`Y_tela < high_ball_hud_top_px = 64 px`), uma seta flutuante na borda superior acompanha `X_tela` exibindo a altura/distância vertical restante até a queda.

### 2.4 Contrato Visual & HUD (Design System *Ginga na Areia* + Acessibilidade)

Todos os elementos visuais de leitura espacial e HUD vinculam-se diretamente aos **4 tokens oficiais** documentados em [docs/STITCH_DESIGN.md](../STITCH_DESIGN.md), adicionando redundância por **forma, espessura e padrão de linha** para o modo daltônico (detalhado na Etapa 6):

| Elemento Visual / HUD | Espaço | Token Stitch (`STITCH_DESIGN.md`) | Redundância Visual (Acessibilidade / Daltonismo) |
| :--- | :--- | :--- | :--- |
| **Quadra 2.5D & Rede Vertical** | Mundo (`Z ≥ 0`) | Areia base `#e5c278`; postes/fita com contorno `#151120` | Fita superior listrada de alto contraste; linhas de quadra com contorno escuro `#151120` |
| **Sombra Dinâmica da Bola** | Chão (`Z = 0`) | Base escura `#151120` (`A ∈ [0,24; 0,68]`) | Modo Alto Contraste adiciona anel fino branco/`#ffb4a3` ao redor da elipse de sombra |
| **Anel de Timing** | Chão (ponto de queda) | Externo `#84d2e4` → Bom `#e5c278` / `#84d2e4` → Perfeito `#ff5e3a` + núcleo `#e5c278` | **Perfeito:** anel duplo sólido + estrela; **Bom:** anel tracejado médio; **Ruim:** anel pontilhado fino; **Miss:** `✕` piscante |
| **Rastro da Bola** | Ar `(X, Y, Z)` | Neutro `#e5c278` → Carregado `#ffb4a3` → Fogo/Elétrico `#ff5e3a` + `#84d2e4` | Espessura progressiva (1x → 1,6x → 2,4x) + partículas de faísca/fogo em combo e rally alto |
| **Indicador de 3 Toques** | HUD Superior / Diegético | Placa `#151120`; marcadores `#e5c278` / `#ff5e3a` | 3 bolinhas preenchidas (`1/3`, `2/3`, `3/3`) + pulso dourado no 2º toque "imantado" |
| **Barra de Ginga** | HUD Inferior da Dupla | Base `#151120`; preenchimento `#e5c278` → `#ff5e3a`; cheia `#ffb4a3` | Segmentos de 25%, ícone de raio/chama pulsante e rótulo `"PRONTO!"` ao atingir `100%` |
| **Placar (Sets de 7 pts)** | HUD Superior Central | Placa `#151120` com contorno estilizado; dígitos `#ffb4a3` / `#e5c278` | Comporta dígitos `0–9`, badge de *Match Point*, *Vai-a-Dois*, *Ponto de Ouro* e Águas de Coco |
| **Indicadores P1 / P2 / IA & Pings** | Diegético (pés) | P1 `#ff5e3a` (Coral) vs. P2/IA `#84d2e4` (Turquesa) | Rótulo fixo `P1` / `P2` / `IA`, mini-arco de cooldown do Peixinho e balão textual (*"Sobe!"* / *"Solta!"*) |

> **Consistência de Contraste entre Biomas:** A placa `#151120` permanece fixa no HUD em todos os 4 biomas (inclusive *Manhã na Orla* e *Sol a Pino*), garantindo leitura instantânea sobre areia brilhante `#e5c278`.

---

## 3. Física da Bola (120 Hz Determinística)

### 3.1 Constantes Físicas Fundamentais (`120 Hz`, `Δt = 8,333 ms`)

A física da bola executa em **fixed timestep determinístico de `120 Hz`** (2 sub-steps por frame em 60 fps). Essa decisão elimina *tunneling* contra a fita da rede e prepara a base matemática para *Rollback Netcode* na Etapa 5.

| Parâmetro | Símbolo | Valor Base (*Bola Clássica*) | Comportamento / Fórmula |
| :--- | :---: | :---: | :--- |
| **Taxa de Simulação** | `f_sim` | `120 Hz` (`Δt = 8,333 ms`) | Integração determinística (RK4 ou Semi-Implicit Euler fixo) |
| **Raio da Bola** | `R_bola` | `0,11 m` (Ø `22 cm`) | Padrão oficial; sprite renderizado em `1,35x` para leitura arcade |
| **Gravidade Base** | `g_0` | `9,80 m/s²` | Gera *hang time* natural de `1,45–1,55 s` em levantamentos altos |
| **Arrasto Linear do Ar** | `k_drag` | `0,035 s⁻¹` | `a_drag = -k_drag · v` (arcos limpos e previsíveis) |
| **Magnus Lateral (`spin_z`)** | `k_mag_lat` | `0,022` | `a_x = -k_mag_lat · ω_z · v_y`; `a_y = +k_mag_lat · ω_z · v_x` (ref.: ataque `T ≈ 0,85–0,90 s`, `v_x ≈ 11 m/s` → `15 rad/s: ΔY ≈ 1,41 m`; `30 rad/s: ΔY ≈ 2,74 m`; `45 rad/s: ΔY ≈ 3,92 m`) |
| **Magnus Topspin (`spin_y`)** | `k_mag_top` | `0,025` | `a_z -= k_mag_top · ω_top · |v_x|` (mergulho agressivo pós-rede) |
| **Restituição na Areia** | `e_areia` | `0,42` (Z) / `0,65` (XY) | Quique amortecido em ponto morto ou ao ativar *Protetor Solar FPS 1000* |
| **Restituição na Malha** | `e_malha` | `0,25` | Absorve impacto e derruba a bola quase na vertical |
| **Restituição na Fita Superior** | `e_fita` | `0,55` (favorável) / `0,35` (contra) | Regra dedicada de *rollover* (Seção 3.2) |
| **Restituição nos Postes** | `e_poste` | `0,72` | Rebote metálico vivo com SFX de *clang* |
| **Velocidade Máxima Absoluta** | `v_max` | `22,0 m/s` | Teto de segurança mesmo combinando Jogada de Placa + Rally 25 |

### 3.2 Colisão com a Rede e Fita da Rede ("Bola na Fita Continua Valendo")

A detecção de colisão com a rede é obrigatoriamente **Swept / Continuous Collision Detection (CCD)** contra o plano vertical `X = 0` (`prev_x · curr_x ≤ 0`), válida em toda a largura selada até os postes (`|Y| ≤ post_offset_y_m = 4,75 m`, eliminando qualquer fresta de `8 cm` entre a borda da rede `4,50 m` e os postes `4,75 m`). Ao detectar o cruzamento:

- Interpola-se a fração exata `t_hit = -prev_x / (curr_x - prev_x)`, obtendo `y_hit` e `z_hit`;
- Resolve-se o contato **exatamente uma vez** por cruzamento e avança-se o restante do sub-step `(1 - t_hit) · Δt` já com a velocidade pós-colisão (eliminando tanto *tunneling* `26%–56%` acima de `9,6 m/s` quanto *multi-hit* `100%` em bolas lentas a `4 m/s`; `net_thickness_x_m = 0,08 m` é espessura **exclusivamente visual/render**).

Conforme `z_hit` no plano `X = 0` (`|Y_hit| ≤ 4,75 m`):

1. **Passagem Limpa (`Z > 2,31 m`):** Cruza sem qualquer contato (`Z_rede + R_bola = 2,20 + 0,11`).
2. **Fita Favorável / Rollover (`2,20 m ≤ Z ≤ 2,31 m`):** A bola "beija" a fita e passa "chorada" para o campo adversário:
   - `v_x' = 0,55 · v_x` · `v_y' = 0,85 · v_y` · `v_z' = max(0,40 · v_z, +1,80 m/s)`.
   - Dispara SFX de nylon estalado + partículas de poeira da fita + micro-shake (`40 ms`). **Ponto continua valendo** (inclusive no saque).
3. **Fita Contra (`2,12 m ≤ Z < 2,20 m`):** Impacto frontal na borda superior; rebate de volta ao lado do batedor:
   - `v_x' = -0,35 · v_x` · `v_y' = 0,85 · v_y` · `v_z' = +2,20 m/s`.
   - **No Saque:** É **Falta Imediata de Saque** (nunca jogável via `toques < 3`). **Em Rally:** A bola permanece **viva** se `toques < 3`; em rebote do **3º toque**, a bola segue viva apenas até tocar a areia (ou sofrer um 4º toque = falta imediata, pois a dupla tem `0` toques restantes).
4. **Malha da Rede (`0,80 m ≤ Z < 2,12 m`):** Amortecida pela rede, caindo junto à rede do lado do batedor:
   - `v_x' = -0,25 · v_x` · `v_y' = 0,50 · v_y` · `v_z' = min(v_z, +0,50 m/s)`.
   - **No Saque:** **Falta Imediata de Saque**. **Em Rally:** Mesma regra da Fita Contra (jogável se `toques < 3`; no 3º toque, viva apenas até tocar a areia ou 4º toque = falta).
5. **Por Baixo da Rede (`Z < 0,80 m`):** Cruzar `X = 0` pelo vão inferior encerra o ponto imediatamente como **Falta (Bola por Baixo da Rede)**.

### 3.3 Solver Balístico Assistido & Perfis de Trajetória

Para garantir responsividade arcade sem exigir mira de simulador, todo toque executa um **solver balístico assistido**: a partir do ponto de contato `(x_0, y_0, z_0)` e do alvo escolhido pelo direcional `(x_alvo, y_alvo, z_alvo)`, o sistema calcula `(v_x, v_y, v_z)` sujeito a uma **restrição de altura mínima na rede** (`z_net ≥ 2,46 m` em toques *Bom/Perfeito* padrão, ou `≥ 2,33 m` em ataques rasantes/arriscados):

| Tipo de Jogada | Altura Contato (`z_0`) | Velocidade `v_0` | Tempo de Voo (`T`) | Altura na Rede (`z_net`) | Função Tática |
| :--- | :---: | :---: | :---: | :---: | :--- |
| **Saque Padrão (Bom)** | `0,90 m` | `11,4 m/s` | `1,55 s` | `3,02 m` | Seguro, fácil de direcionar no fundo (`land_x ≈ 5,0 m`) |
| **Saque Viagem (Perfeito)** | `1,00 m` | `13,0 m/s` | `1,29 s` | `2,38 m` | Rasante com curva Magnus (`±1,4 m` em Y; `land_x ≈ 6,4 m`) |
| **1º Toque — Recepção (Bom)** | `0,80 m` | `7,6 m/s` | `1,47 s` | N/A (mesmo lado) | Pico `3,52 m`; direciona para a zona de conforto do parceiro |
| **2º Toque — Levantamento** | `1,10 m` | `8,0 m/s` | `1,52 s` | N/A (mesmo lado) | Pico `4,21 m`; entrega bola a `1,6 m` da rede na janela aérea |
| **3º Toque — Chapa Ruim** | `2,35 m` | `7,3 m/s` | `1,18 s` | `3,00 m` | "Bola de graça" alta e lenta, fácil de contra-atacar |
| **3º Toque — Chapa Bom** | `2,35 m` | `10,3 m/s` | `0,80 s` | `2,43 m` | Ataque firme mirando o terço final (`~6,5 m`) |
| **3º Toque — Chapa Perfeita** | `2,35 m` | `13,0 m/s` | `0,67 s` | `2,34 m` | Topspin agressivo; mergulha dentro da linha de `8,0 m` (`~7,0 m`) |
| **Shark Attack (Aéreo Perfeito)** | `2,50 m` | `14,5 m/s` | `0,56 s` | `2,33 m` | Exige salto pós-Levantamento; maior velocidade sem especial |
| **Pingo Curto (Drop Shot)** | `1,90 m` | `4,9 m/s` | `1,07 s` | `2,42 m` | Cai a `~2,0 m` da rede; pune defensores recuados no fundo |
| **Devolução de 1ª (Fundo)** | `1,10 m` | `10,6 m/s` | `1,35 s` | `2,64 m` | Surpresa tática, porém arco mais lento que o combo de 3 toques |
| **Peixinho (Salvamento)** | `0,35 m` | `8,4 m/s` | `1,58 s` | N/A (mesmo lado) | Bola alta (`3,70 m`) dando tempo para a dupla se reposicionar |

### 3.4 Escalada Anti-Rally Infinito (Após 10 Trocas sobre a Rede)

Para evitar rallies intermináveis mantendo **invariância geométrica exata** da trajetória (inclusive com arrasto, topspin, curva lateral e teto de velocidade `v_max`), aplicamos **dilatação temporal completa** com fator efetivo limitado por `v_max` a cada cruzamento de rede (`rally_count > 10`):

```text
s_raw      = min(1,60, 1,00 + 0,04 * max(0, rally_count - 10))
s_eff      = min(s_raw, v_max / v_base)
v_eff      = s_eff * v_base
g_eff      = (s_eff ^ 2) * g_0
k_drag_eff = s_eff * k_drag
ω_eff      = s_eff * ω_base
```

- **Equivalência de Integração (`120 Hz`):** Escalar `(v, g, k_drag, ω)` por `(s_eff, s_eff², s_eff, s_eff)` equivale exatamente a integrar a EDO da bola com passo efetivo `Δt_eff = s_eff · Δt` dentro do *fixed step* de `120 Hz` (mantendo `|Δz_net| < 0,005 m` e `|Δx_land|, |Δy_land| < 0,01 m` para golpes sem spin, com topspin `ω_top = 35` e curva lateral `ω_z = 30`).
- **Proteção de `v_max` (`22,0 m/s`):** Ao limitar `s_eff = min(s_raw, v_max / v_base)`, golpes de altíssima velocidade como *Shark Attack* (`14,5 m/s → s_eff ≤ 1,517x`) e *Chapa Ginga Pura* (`14,3 m/s → s_eff ≤ 1,538x`) nunca quebram a razão `g_eff / v_eff²` nem encurtam artificialmente o ponto de queda. *(Nota Etapa 3: vento constante `wind_vec_xy` também deve ser escalado por `s_eff²` se invariância de arco sob tempestade for desejada.)*

| Troca de Rede (`rally_count`) | Fator `s_raw` | Gravidade `g_eff` | Tempo Pós-Rede — Ataque Padrão / Drive de Fundo (`T = 1,02 s`, `z_net = 2,45 m`) | Tempo Pós-Rede — Chapa Perfeita (`T = 0,67 s`, `z_net = 2,34 m`) | Feedback Visual & Áudio |
| :---: | :---: | :---: | :---: | :---: | :--- |
| **1 – 10** | `1,00x` | `9,80 m/s²` | `804 ms` | `553 ms` | Normal (Rastro Areia / Dourado) |
| **12** | `1,08x` | `11,43 m/s²` | `744 ms` | `512 ms` | Trilha acelera `+5%` BPM; faíscas leves |
| **15** | `1,20x` | `14,11 m/s²` | `670 ms` | `461 ms` | Rastro Fogo/Coral `#ff5e3a`; torcida em pé |
| **20** | `1,40x` | `19,21 m/s²` | `574 ms` | `395 ms` | **"RALLY EM CHAMAS!"** — rastro elétrico `#84d2e4` + percussão máxima |
| **25+ (Teto)** | `1,60x` | `25,09 m/s²` | `502 ms` (`~500 ms`) | `346 ms` | Pressão máxima: `~500 ms` em ataques padrão e `~346 ms` em Chapas Perfeitas (exige leitura antecipada / Peixinho) |

> **Regra de Justiça (Memória Muscular):** As janelas do **Anel de Timing em milissegundos NÃO encolhem** durante a escalada de rally. A pressão aumenta exclusivamente pela redução do tempo de deslocamento e reação entre toques.

### 3.5 Máquina de Estados da Bola & Hooks de Modificadores

```mermaid
stateDiagram-v2
    [*] --> SERVE_READY : Início do Ponto
    SERVE_READY --> LIVE : Saque Executado
    LIVE --> SPECIAL_SUPER : Jogada de Placa Ativada
    SPECIAL_SUPER --> LIVE : Defendida / Fim do Efeito
    LIVE --> DEAD : Tocou Areia (após graça 90ms / sem quique extra) / Fora / Falta
    SPECIAL_SUPER --> DEAD : Tocou Areia (efeito de impacto)
    DEAD --> SERVE_READY : Reset após 2,2s (ou fim de set)
```

- **`SERVE_READY`:** Bola acoplada ao servidor na Zona de Saque; gravidade pausada; Anel de Saque ativo.
- **`LIVE`:** Simulação completa `120 Hz` (gravidade, arrasto, Magnus, colisão CCD com rede/fita/postes/jogadores/hazards).
- **Graça do Peixinho (`90 ms`) vs. `LIVE → DEAD` e Prioridade com *Protetor Solar FPS 1000*:** Quando a bola encosta na areia (`Z ≤ R_bola`), se houver um defensor ativamente em mergulho de **Peixinho** rumo ao ponto de queda, a transição `LIVE → DEAD` é **adiada por até `peixinho_coyote_grace_ms = 90 ms`** (com micro-spray de areia). Se o hitbox do mergulho conectar dentro dos `90 ms`, o salvamento é concedido (*"Salvamento no Limite!"*) e a bola permanece **`LIVE`** sem encerrar o ponto. **Ordem de prioridade:** a graça de `90 ms` do Peixinho é avaliada **PRIMEIRO** (não consome o quique extra do artefato); somente se nenhum Peixinho conectar em `90 ms` consome-se `extra_sand_bounce_count` (se `> 0`, quicando com `e_areia = 0,42` e mantendo `LIVE`); caso contrário, a bola transita para **`DEAD`**.
- **`SPECIAL_SUPER`:** Sobrescreve temporariamente regras físicas específicas de uma Jogada de Placa (ex.: *Pingo Submarino* desativa colisão `Z = 0` e trafega sob a areia com alerta visual; *Bola Miragem* instancia 2 entidades visuais fantasma; *Shark Attack Meteoro* multiplica `g_eff` por `1,8x` na descida e cria cratera de *slow* por `6 s`). Ao ser defendida por um adversário, retorna imediatamente para `LIVE`.
- **`DEAD`:** Ponto encerrado; a bola quica livremente com `e_areia = 0,42` sem interagir com jogadores até o reset.
- **Hooks Multiplicativos (Etapas 2 e 3):** A simulação aplica `gravity_mult`, `drag_mult`, `magnus_mult`, `wind_vec_xy` e `extra_sand_bounce_count` diretamente sobre as constantes base de `LIVE` — suportando *Bolas Desbloqueáveis* (*Capotão*, *Praia Inflável*, *Coco Verde*), *Biomas* (*Tempestade de Verão*, *Gravidade Lunar*) e *Artefatos* (*Protetor Solar FPS 1000*).

---

## 4. Sistema de Tempo de Bola (Anel de Timing), Regra dos 3 Toques & Barra de Ginga

### 4.1 Mecânica Visual e Fórmula do Anel de Timing

Quando a bola entra na fase descendente rumo à altura ideal de contato (`Z_ideal = 1,05 m` no solo; `Z_ideal = 2,35 m` em levantamento aéreo), o **Anel de Timing** surge na areia no ponto projetado `(x_hit, y_hit, 0)`:

- **Antecedência de Surgimento:** `t_spawn = 600 ms` antes de `t_ideal`, iniciando em `R_max = 1,40 m`.
- **Contração Linear até o Núcleo (`R_core = 0,28 m`):**
  ```text
  R(|Δt|) = R_core + (R_max - R_core) * clamp(|Δt| / 600, 0, 1)
  ```
  - Antes de `t_ideal` (`Δt > 0`), o anel contrai continuamente de `1,40 m` até `0,28 m`. Após passar `t_ideal` (`Δt < 0`, durante a janela de graça tardia até `+280 ms`), o anel visual **pulsa/brilha fixo em `R_core`** enquanto `|Δt|` continua definindo a faixa de acerto (Perfeito/Bom/Ruim).
- **Alcance Horizontal de Toque do Jogador:** `R_alcance = 1,35 m` (normal) ou `2,45 m` (raio total efetivo de salvamento a partir do início do *Peixinho*).

### 4.2 Tabela de Faixas de Acerto, Recompensas e Game Feel

| Faixa (Tier) | Janela `\|Δt\|` (ms) | Frames (`60 Hz` piso estrito / aprox.) | Raio Visual `R(\|Δt\|)` | Cores Stitch + Forma (Daltônico) | Mult. Vel. Saída | Cone de Precisão | Carga de Ginga | Hitstop (ms) | VFX / SFX |
| :--- | :---: | :---: | :---: | :--- | :---: | :---: | :---: | :---: | :--- |
| **Perfeito (*Sweet Spot*)** | `≤ 65 ms` *(130 ms total)* | `±3 f` (`~±4 f`) · `±7 steps @ 120 Hz` | `0,28 – 0,40 m` | Coral `#ff5e3a` + Núcleo `#e5c278` · *Anel duplo sólido + estrela* | **`1,25x`** | `±2°` (Cirúrgico) | **`+12%`** | `55 ms` (Ataque) / `35 ms` (Passe) | Flash dourado, onda de areia, estralo seco + voz `"BOA!"` |
| **Bom** | `66 – 165 ms` | `±4 a ±9 f` (`~±10 f`) · `±19 steps @ 120 Hz` | `0,40 – 0,59 m` `(> 0,40 m)` | Turquesa `#84d2e4` · *Anel tracejado médio* | **`1,00x`** | `±8°` (Controlado) | **`+6%`** | `20 ms` (Ataque) / `0 ms` (Passe) | Partícula leve de areia, som limpo de toque |
| **Ruim / Curto** | `166 – 280 ms` | `±10 a ±16 f` (`~±17 f`) · `±33 steps @ 120 Hz` | `0,59 – 0,80 m` `(> 0,59 m)` | Areia opaca `#9a8f82` · *Anel pontilhado fino* | **`0,75x`** | `±18°` (Impreciso) | **`+2%`** | `0 ms` | Poeira fraca, som abafado ("espirrada") |
| **Miss (Furada)** | `> 280 ms` ou fora de alcance | `> 16 f` (`> 17 f` aprox.) | `> 0,80 m` | Vermelho escuro piscante · *Ícone `✕`* | `0` (não toca) | N/A | **`0%`** | `0 ms` | Animação de furada (`180 ms` recovery), som de *whoosh* |

> **Regra de Empilhamento de Modificadores de Janela (Etapa 2):** A ordem oficial é **`janela_efetiva = (base_ms × mult_artefatos) + bonus_flat_ms`**. Exemplo: *Óculos Escuro Espelhado* (`+20%` na janela *Perfeito*) amplia `±65 ms → ±78 ms`; somado a um *Levantamento Perfeito* (`+20 ms` flat), resulta em `65 × 1,20 + 20 = ±98 ms` (`196 ms` totais), expandindo *Perfeito* sobre a parte interna de *Bom* **sem encolher o teto externo de *Bom* (`165 ms`)**.

### 4.3 Comportamento por Toque (Regra dos 3 Toques)

1. **1º Toque — Recepção (Peito / Coxa / Ombro):**
   - **Perfeito:** Anula 100% do *knockback* de ataques fortes, direciona a bola para a zona ideal do parceiro (`T ≈ 1,45 s`) e concede **`+12%` Ginga**.
   - **Bom:** Recepção limpa na própria quadra (`+6%` Ginga).
   - **Ruim:** Sobe curta/imprecisa (`+2%` Ginga), forçando corrida ou *Peixinho* do parceiro.
2. **2º Toque — Levantamento (Cabeça / Ombro / Peito):**
   - **Perfeito ("Imanta" a Bola):** Brilho dourado `#e5c278`, micro-zoom de **`+6%`**, **expande a janela de Perfeito do 3º Toque em `+20 ms` flat** (`±65 ms → ±85 ms`, aplicado após multiplicadores de artefatos) e entrega a bola na zona aérea ideal (`Z = 2,35 m`, `|X| = 1,6 m`), destravando **Shark Attack** e **Bicicleta**.
   - **Bom:** Levantamento padrão (`Z_peak ≈ 4,0 m`) permitindo chapa normal.
   - **Ruim:** Levantamento afastado da rede (`|X| > 3,5 m`) ou baixo demais, inviabilizando ataque aéreo.
3. **3º Toque — Finalização & Bônus de Combo:**
   - **Perfeito:** Aplica topspin agressivo, multiplicador `1,25x`, `hitstop` de `55 ms` e rastro Coral/Fogo.
   - **Combo de 3 Toques (todos `≥ Bom`, alternando jogadores):** **`+8%` Ginga bônus** (total `26%` a `38%`).
   - **"Ginga Pura" (3 Toques Perfeitos consecutivos):** **`+16%` Ginga bônus (substitui o bônus de `+8%`, não acumulativo)** → total **`52%`** em uma única posse (`3 × 12% + 16%`) + aura flamejante na bola + **`+10%` velocidade extra** na finalização.
4. **Peixinho / Dash (Timing Simplificado em 2 Faixas):**
   - Para recompensar salvamentos heroicos sem frustração: **Perfeito (`≤ 85 ms`)** → bola alta perfeita para o parceiro + **`+20%` Ginga total** (`+8%` base de salvamento `dive_good_gain` + `+12%` `hero_dive_bonus`); **Bom (`86 – 240 ms`)** → bola alta defensiva no centro da própria quadra (**`+8%` Ginga** `dive_good_gain`).

### 4.4 Economia da Barra de Ginga & Contrato de Gatilho (Jogada de Placa vs. Especial)

- **Capacidade & Propriedade:** `0` a `100`, **compartilhada pela dupla por padrão** (alinhada ao `GDD.md:53` para estimular cooperação). *Hook Etapa 2:* Caso o usuário opte por barra individual na Etapa 2, os ganhos por toque deverão ser reescalados em `~1,5x` para manter o mesmo ritmo.
- **Ganhos:** Toques (`+2% / +6% / +12%`), Combo 3 Toques (`+8%`), Ginga Pura (`+16%`, substitui `+8%`), Peixinho Bom (`+8%`) / Peixinho Perfeito (`+20%` total = `+8%` base + `+12%` bônus heroico), Defesa de Jogada de Placa adversária (`+25%`).
- **Decaimento:** **Zero** durante o set (reseta para `0` somente ao iniciar um novo set).
- **Cadência Calibrada (Monte Carlo por Set de 7 Pontos, custo `100%`):** Em média **`2 a 4` Jogadas de Placa por set** para duplas intermediárias (`~1,5–3` iniciantes; `2,5–3,6` intermediárias em placares `7–2`/`7–5`; `5+` em sets longos `9–8` ou duplas de alto nível).
- **Contrato de Input Limpo (Sem Disparo Acidental):**
  - **Jogada de Placa (`100%` Barra de Ginga):** Acionada explicitamente pressionando o botão dedicado **Especial / Jogada de Placa** (`Y` / `△` / `X` / `U` ou `LT+RT`) na janela de toque de ataque (exigindo ao menos tier *Bom* ou *Perfeito*, evitando desperdício em *Ruim/Miss*).
  - **Especial do Arquétipo (Hook Etapa 2):** Separado conceitualmente da Jogada de Placa. O botão **Especial** funciona de forma contextual (ou em gatilho dedicado definido na Etapa 2): quando a Barra de Ginga `< 100%`, ativa o Especial do Arquétipo (se pronto em cooldown/custo parcial); quando a Barra de Ginga `= 100%` em situação de ataque, prioriza a **Jogada de Placa** (ou conforme escolha final do usuário na Etapa 2).

---

## 5. Regras Oficiais do Arcade Híbrido

### 5.1 Pontuação, Duração e Formatos de Encontro

- **Set Padrão:** **`7 pontos`** (meta de **2 a 3 minutos** por set).
- **Vai-a-Dois (Opcional — Padrão `LIGADO`, configurável na Etapa 6):**
  - Empate em `6–6` exige 2 pontos de vantagem (`8–6`).
  - **Teto / Ponto de Ouro em `8–8`:** O ponto seguinte (`9–8`) encerra o set imediatamente (música no ápice, borda de câmera pulsante).
- **Estimativa de Ritmo por Placar:**
  - Placar rápido (`7–2`, 9 pontos): **`1,7 – 2,3 min`**
  - Placar equilibrado (`7–5`, 12 pontos): **`2,3 – 3,0 min`**
  - Placar máximo (`9–7` / `9–8`, 16–17 pontos): **`3,1 – 4,0 min`**
- **Formatos por Modo:**
  - *Partida de Quadra (Run Normal):* **Melhor de 1 Set (Md1)** de 7 pontos.
  - *Dupla Chefe (Final de Bioma):* **Melhor de 3 Sets (Md3)** de 7 pontos.
  - *PvP "Draft de Orla" (Fase 2 / Etapa 5):* **Melhor de 5 Sets (Md5)** curtos.

### 5.2 Regras da Quadra (Arcade Híbrido)

| Regra | Definição Oficial em *Ginga na Areia* |
| :--- | :--- |
| **Posse & Rotação de Saque** | **Ponto corrido (*Rally Point*):** Quem vence o ponto soma `+1` e mantém o saque. A cada troca de posse de saque, os dois parceiros alternam quem saca. |
| **Execução do Saque** | Servidor posiciona-se na Zona de Saque (`\|X\| ∈ [8,0; 10,5]`), mira com o direcional e aciona Toque/Ataque no Anel de Saque. *Ruim* apenas gera saque alto fácil (sem erro frustrante na rede). **Timer limite: `4,0 s`** (executa saque automático *Bom* ao expirar). |
| **Limite dos 3 Toques** | **Obrigatório:** Máximo de **3 toques** por dupla antes de cruzar a rede. Devolução de 1ª ou 2ª é permitida. Um **4º toque** é **Falta imediata**. |
| **Toque Duplo (*Double-Hit*) & Toques Consecutivos** | **1º Toque (Recepção): SEM FALTA.** Um jogador pode amortecer/ajeitar a bola na recepção, e contatos simultâneos em dois membros dentro de **`200 ms`** (`first_touch_multi_limb_grace_ms`) contam como 1 único toque. **Regra de Posse (`last_touch_player_id`):** Após encerrada a graça de `200 ms`, **o mesmo jogador NÃO pode realizar 2 toques consecutivos na mesma posse** (auto-levantamento `1º → 2º` é **proibido**; o parceiro deve tocar em seguida — forçar um 2º contato pelo mesmo `last_touch_player_id` é falta). O parâmetro `same_player_touch_lock_ms = 350 ms` atua **estritamente como *input debounce*** anti-duplo-clique acidental logo após o contato, e não como único bloqueio da regra. |
| **Bola na Fita da Rede** | **Continua valendo!** No saque ou em rally, tocar a fita superior (`2,20–2,31 m`) e cruzar para o outro lado mantém o ponto vivo. Rebater em **Fita Contra** (`2,12–2,20 m`) ou **Malha** (`0,80–2,12 m`) **no Saque** é **Falta Imediata de Saque**; em rally, segue viva se `toques < 3` (no 3º toque, viva apenas até tocar a areia ou 4º toque = falta). |
| **Invasão de Rede** | **Sem falta punitiva:** Uma barreira física invisível em `\|X\| = 0,45 m` impede atravessar a rede pelo solo. No salto aéreo, o contato no plano da rede é permitido; bloquear a bola do lado adversário antes do 3º toque deles é impedido pela colisão. |
| **Partes Legais do Corpo** | Pé, coxa, peito, ombro e cabeça (nunca mãos/braços — garantido pelas animações). |
| **Resolução de Ponto** | Ponto encerrado quando: (1) bola toca a areia dentro das linhas (`\|X\| ≤ 8,0`, `\|Y\| ≤ 4,5`), **após** expirar a graça de `90 ms` de um *Peixinho* ativo (prioridade 1) e na ausência de quique extra de *Protetor Solar FPS 1000* (`extra_sand_bounce_count`, prioridade 2); (2) bola cai fora das linhas após toque adversário; (3) 4º toque na mesma quadra; (4) bola cruza `X = 0` por baixo da rede (`Z < 0,80 m`); (5) 2º toque consecutivo ilegal pelo mesmo jogador (`last_touch_player_id`) após a graça de `200 ms`; (6) rebote em Fita Contra ou Malha durante o **Saque**. |

### 5.3 Máquina de Estados da Partida (*Match Flow*)

```mermaid
stateDiagram-v2
    [*] --> MATCH_INTRO : Apresentação da Dupla (1,8s)
    MATCH_INTRO --> SERVE_SETUP : Posiciona jogadores na Zona de Saque
    SERVE_SETUP --> RALLY_ACTIVE : Saque executado (ou timer 4,0s)
    RALLY_ACTIVE --> POINT_SCORED : Bola DEAD / Falta
    POINT_SCORED --> SERVE_SETUP : Set não encerrado (pausa 2,2s)
    POINT_SCORED --> SET_END : 7 pts (dif. 2), teto 9 pts ou 7 pts direto (Vai-a-Dois OFF)
    SET_END --> SERVE_SETUP : Próximo Set (Md3 / Md5)
    SET_END --> MATCH_END : Vencedor da Partida definido
```

---

## 6. Controles (PC Steam Gamepad + Teclado) & Game Feel

### 6.1 Mapeamento Completo (Gamepad Multiplataforma + Teclado 1P e 2P Local)

> **Remapeamento:** Todos os comandos abaixo serão 100% remapeáveis no menu de Configurações (Etapa 6), com detecção automática de glifos (Xbox / PlayStation / Switch / Teclado).

| Ação | Xbox / XInput | PlayStation | Nintendo Switch | Teclado 1P | Teclado 2P Local | Função Contextual |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **Mover / Mirar** | Analógico Esq. / D-Pad | L-Stick / D-Pad | L-Stick / D-Pad | `W A S D` | `↑ ↓ ← →` | Desloca na areia e mira o alvo da bola no momento do toque |
| **Toque / Passe** | `A` | `✕` (Cross) | `B` | `J` ou `Espaço` | `Numpad 1` ou `,` | 1º Toque (Recepção) / 2º Toque (Levantamento) / Saque Seguro |
| **Ataque / Chapa** | `X` | `□` (Square) | `Y` | `K` | `Numpad 2` ou `.` | Finalização (Chapa / Shark aéreo). **Frente + Tap leve** = Pingo |
| **Dash / Peixinho** | `B` ou `RT` | `○` ou `R2` | `A` ou `ZR` | `L` ou `Shift Esq.` | `Numpad 3` ou `;` | Mergulho rápido na areia para salvar bolas distantes |
| **Especial / Jogada de Placa** | `Y` ou `LT+RT` | `△` ou `L2+R2` | `X` ou `ZL+ZR` | `U` ou `E` | `Numpad 0` ou `Enter` | Dispara Jogada de Placa (Ginga `100%`) ou Especial do Arquétipo |
| **Ping "Sobe!"** | `LB` | `L1` | `L` | `Q` ou `1` | `Numpad 7` ou `[` | Pede levantamento alto ao parceiro IA (ou alerta visual ao 2P) |
| **Ping "Solta!"** | `RB` | `R1` | `R` | `F` ou `2` | `Numpad 9` ou `]` | Autoriza parceiro IA a finalizar / chama `"é sua!"` |
| **Pause** | `Menu` | `Options` | `+` | `Esc` | `Backspace` | Abre o menu de pausa |

> **Desambiguação de Acorde (`LT+RT` vs. `RT` Peixinho):** Para evitar disparo acidental de *Peixinho* quando o jogador aperta `LT+RT` (`L2+R2`/`ZL+ZR`) sob `input_buffer_ms = 120 ms`, o acorde exige `LT` pressionado antes de `RT` **ou** aplica uma janela de cancelamento/desambiguação de **`35 ms`** (`super_chord_window_ms`) sobre o início do *Peixinho*. O botão dedicado (`Y` / `△` / `X`) permanece recomendado como gatilho primário de latência zero.

### 6.2 Movimentação na Areia & Parâmetros de Game Feel

| Parâmetro | Valor Base | Detalhe de Feel & Justificativa |
| :--- | :---: | :--- |
| **Velocidade Máxima na Areia** | `5,80 m/s` | Partindo do repouso: cruza meia-quadra (`8,0 m`) em **`1,48 s`** e faixa individual (`4,5 m`) em **`0,88 s`** *(em velocidade de cruzeiro `v_max`: `1,38 s` e `0,78 s`)* |
| **Aceleração na Areia** | `28,0 m/s²` | Atinge velocidade máxima em `~207 ms` (peso tátil de areia fofa sem parecer lento) |
| **Desaceleração / Atrito** | `32,0 m/s²` | Frenagem firme em `~181 ms` com partículas de areia e pegadas |
| **Boost de Troca de Direção** | `1,35x` aceleração | Inversões de `180°` ganham resposta imediata, evitando sensação de "gelo" |
| **Input Buffering** | `120 ms` (`7 frames`) | Toque/Ataque/Peixinho pressionado cedo demais dispara no 1º frame válido (`35 ms` de janela de acorde `LT+RT`) |
| **Coyote Time / Graça do Peixinho** | `90 ms` (`5–6 frames`) | Adia `LIVE → DEAD` por até `90 ms` se um *Peixinho* ativo estiver em direção à bola (*"Salvamento no Limite!"*); avaliado **antes** de consumir *Protetor Solar FPS 1000* |
| **Velocidade & Duração do Peixinho** | `10,5 m/s` por `260 ms` | Deslocamento de `2,73 m` em deslize; **`player_reach_peixinho_m = 2,45 m`** representa o **raio total efetivo de salvamento** a partir do início do mergulho (não cumulativo sobre `2,73 m`) |
| **Recovery do Peixinho** | `320 ms` | Tempo levantando da areia; janela tática de vulnerabilidade (cancelável por itens como *Mate Gelado com Limão*) |
| **Cooldown do Peixinho** | `1,40 s` | Evita spam contínuo de mergulhos; exibido em mini-arco nos pés do jogador |
| **Hitstop por Impacto** | `0 / 20 / 35 / 55 / 95 ms` | `0 ms` (Ruim / Passe Bom), `20 ms` (Ataque Bom), `35 ms` (Passe Perfeito), `55 ms` (Ataque Perfeito), `95 ms` (Jogada de Placa) |

---

## 7. Schema de Configuração JSON, Hooks (Etapas 2–6) & Alinhamento Stitch

### 7.1 Schema Base JSON (Pronto para Protótipo — Etapa 7)

Todos os números abaixo espelham exatamente as tabelas das Seções 2 a 6 e podem ser carregados diretamente como arquivo de configuração *data-driven* (`config/core_gameplay.json`) no Vertical Slice:

```json
{
  "schema_version": "1.1.0",
  "court": {
    "length_x_m": 16.0,
    "width_y_m": 9.0,
    "net_height_z_m": 2.20,
    "net_tape_height_m": 0.08,
    "net_bottom_gap_z_m": 0.80,
    "net_thickness_x_m": 0.08,
    "net_collision_mode": "swept_ccd_plane_x0",
    "net_collision_half_width_y_m": 4.75,
    "post_offset_y_m": 4.75,
    "post_radius_m": 0.06,
    "post_height_z_m": 2.35,
    "serve_zone_depth_x_m": 2.50,
    "runoff_x_m": 3.00,
    "runoff_y_m": 2.25,
    "line_width_m": 0.06,
    "player_net_barrier_x_m": 0.45
  },
  "camera_25d": {
    "pitch_deg": 51.0,
    "y_projection_scale": 0.78,
    "z_projection_scale": 0.65,
    "base_ppu_1080p": 84.0,
    "camera_center_y_1080p": 600,
    "high_ball_hud_top_px": 64,
    "micro_zoom_min_pct": 6.0,
    "micro_zoom_max_pct": 10.0,
    "micro_zoom_in_ms": 120,
    "micro_zoom_out_ms": 220,
    "shadow_base_radius_m": 0.22,
    "shadow_scale_min": 0.38,
    "shadow_scale_max": 1.00,
    "shadow_scale_slope_per_m": 0.11,
    "shadow_alpha_min": 0.24,
    "shadow_alpha_max": 0.68,
    "shadow_alpha_slope_per_m": 0.075
  },
  "ball_physics": {
    "fixed_step_hz": 120,
    "radius_m": 0.11,
    "visual_scale_mult": 1.35,
    "gravity_m_s2": 9.80,
    "linear_drag_per_s": 0.035,
    "magnus_lateral_k": 0.022,
    "magnus_topspin_k": 0.025,
    "restitution_sand_z": 0.42,
    "restitution_sand_xy": 0.65,
    "restitution_net_mesh": 0.25,
    "restitution_net_tape_over": 0.55,
    "restitution_net_tape_back": 0.35,
    "restitution_post": 0.72,
    "net_tape_rollover": {
      "vy_mult": 0.85,
      "vz_mult": 0.40,
      "vz_min_m_s": 1.80,
      "shake_ms": 40
    },
    "net_tape_back": {
      "vy_mult": 0.85,
      "rebound_vz_m_s": 2.20
    },
    "net_mesh": {
      "vy_mult": 0.50,
      "rebound_vz_max_m_s": 0.50
    },
    "solver_min_z_net_m": {
      "standard": 2.46,
      "low_attack": 2.33
    },
    "max_speed_m_s": 22.0,
    "rally_escalation": {
      "start_crossing": 10,
      "time_scale_step_per_crossing": 0.04,
      "max_time_scale": 1.60,
      "time_dilation_mode": "full_capped_s_eff",
      "shrink_timing_windows": false
    }
  },
  "timing_ring": {
    "spawn_lead_ms": 600,
    "outer_radius_m": 1.40,
    "core_radius_m": 0.28,
    "z_ideal_ground_m": 1.05,
    "z_ideal_air_m": 2.35,
    "player_reach_normal_m": 1.35,
    "player_reach_peixinho_m": 2.45,
    "perfect_window_ms": 65,
    "good_window_ms": 165,
    "poor_window_ms": 280,
    "dive_perfect_window_ms": 85,
    "dive_good_window_ms": 240,
    "perfect_set_bonus_ms": 20,
    "miss_recovery_ms": 180,
    "precision_cone_deg": {
      "perfect": 2.0,
      "good": 8.0,
      "poor": 18.0
    },
    "speed_mult_perfect": 1.25,
    "speed_mult_good": 1.00,
    "speed_mult_poor": 0.75,
    "hitstop_ms": {
      "poor": 0,
      "good_pass": 0,
      "good_attack": 20,
      "perfect_pass": 35,
      "perfect_attack": 55,
      "jogada_de_placa": 95
    }
  },
  "ginga_bar": {
    "shared_by_duo": true,
    "max_value": 100,
    "decay_per_s": 0.0,
    "reset_on_new_set": true,
    "gain_poor": 2,
    "gain_good": 6,
    "gain_perfect": 12,
    "combo_3_touch_bonus": 8,
    "combo_3_perfect_bonus": 16,
    "combo_3_bonuses_exclusive": true,
    "ginga_pura_speed_bonus_mult": 1.10,
    "dive_good_gain": 8,
    "hero_dive_bonus": 12,
    "super_defense_bonus": 25
  },
  "rules": {
    "points_to_win_set": 7,
    "win_by_two": true,
    "point_cap": 9,
    "max_touches_per_side": 3,
    "allow_first_touch_double_hit": true,
    "first_touch_multi_limb_grace_ms": 200,
    "forbid_same_player_consecutive_touch": true,
    "same_player_touch_lock_ms": 350,
    "net_tape_live": true,
    "serve_net_rebound_is_fault": true,
    "peixinho_grace_before_extra_bounce": true,
    "match_intro_duration_s": 1.8,
    "serve_timer_s": 4.0,
    "point_reset_delay_s": 2.2
  },
  "controls_feel": {
    "move_max_speed_m_s": 5.80,
    "sand_accel_m_s2": 28.0,
    "sand_decel_m_s2": 32.0,
    "turn_accel_multiplier": 1.35,
    "input_buffer_ms": 120,
    "super_chord_window_ms": 35,
    "peixinho_coyote_grace_ms": 90,
    "peixinho_speed_m_s": 10.5,
    "peixinho_duration_ms": 260,
    "peixinho_recovery_ms": 320,
    "peixinho_cooldown_s": 1.40
  },
  "modifiers_hooks": {
    "gravity_mult": 1.0,
    "drag_mult": 1.0,
    "magnus_mult": 1.0,
    "perfect_window_mult": 1.0,
    "move_speed_mult": 1.0,
    "wind_vec_xy_m_s2": [0.0, 0.0],
    "extra_sand_bounce_count": 0
  }
}
```

### 7.2 Hooks de Integração com as Próximas Etapas (Etapas 2–6)

| Etapa Destino | Parâmetros / Contratos Consumidos da Etapa 1 |
| :--- | :--- |
| **Etapa 2 (`02-personagens-itens-builds.md`)** | Consome `modifiers_hooks` para *Bolas Desbloqueáveis* (gravidade/drag/quique), *Arquétipos* (`move_speed_mult`, `magnus_mult`), *Artefatos* (`perfect_window_mult`, `extra_sand_bounce_count`, cancelamento de `peixinho_recovery_ms`) e define a regra final de *Barra de Ginga* compartilhada vs. individual + *Especial do Arquétipo* vs. *Jogada de Placa*. |
| **Etapa 3 (`03-run-biomas-chefes.md`)** | Aplica `wind_vec_xy_m_s2` (Tempestade de Verão), `gravity_mult` (Gravidade Lunar no Luau) e zonas de *slow* sobre `move_speed_mult` (crateras, areia escaldante, onda da ressaca). |
| **Etapa 4 (`04-ia-parceiro-inimigos.md`)** | Consome as janelas exatas (`±65 / ±165 / ±280 ms`), tempos pós-rede diferenciados por golpe (`500–804 ms` em *Ataque Padrão / Drive de Fundo* e `346–553 ms` em *Chapa Perfeita*), alcance de toque (`1,35 m` / `2,45 m`), rastreamento `last_touch_player_id` + *debounce* (`350 ms`) e os 2 Pings Rápidos (*"Sobe!"*, *"Solta!"*) na FSM do Parceiro IA e humanização de erros dos adversários. |
| **Etapa 5 (`05-multiplayer-pvp.md`)** | Apoia-se no `fixed_step_hz: 120` determinístico e nos estados finitos da bola (`SERVE_READY`, `LIVE`, `SPECIAL_SUPER`, `DEAD`) para suportar *Rollback Netcode* / predição de trajetória no Co-op Online e PvP *Draft de Orla*. |
| **Etapa 6 (`06-ux-audio-acessibilidade.md`)** | Implementa o remapeamento completo da Seção 6.1, o modo daltônico (formas/padrões da Seção 2.4 e 4.2), alto contraste da sombra dinâmica, slider de *screen shake* e os gatilhos de SFX/trilha dinâmica da escalada de rally (`rally_count ≥ 12`). |

### 7.3 Notas de Alinhamento Stitch (`edit_screens` — Backlog para Etapa 6)

Com base na auditoria de [docs/STITCH_DESIGN.md](../STITCH_DESIGN.md), registram-se os seguintes ajustes visuais para sincronização futura via `edit_screens` no Projeto Stitch `16526568662730245937`:

1. **Tela 4 (`Gameplay 2.5D & HUD` — `1a64b0f560754a8eae14bf891a55b0af`):** Confirmar que o placar central exibe dígitos `0–9` com badges de *Vai-a-Dois* / *Ponto de Ouro*, indicador claro dos **3 toques** (`1/3`, `2/3`, `3/3`), **Barra de Ginga** compartilhada e indicadores `P1`/`P2`/`IA` com mini-arco de cooldown do Peixinho.
2. **Tela 5 (`Escolha de Bênçãos` — `5c2b8af5433b4f5fb382ead01143f7a0`):** Prever variante de seleção simultânea ou abas para 2 jogadores em Co-op Local/Online (detalhado na Etapa 5/6).
3. **Design System (`docs/STITCH_DESIGN.md`):** Enriquecer na Etapa 6 com tokens de tipografia, cores semânticas das 4 raridades de Artefatos e formalizar o tom neutro `#9a8f82` (*Areia opaca*, usado na faixa *Ruim / Curto* do Anel de Timing), mantendo `#151120`, `#ff5e3a`/`#ffb4a3`, `#e5c278` e `#84d2e4` como base oficial.
