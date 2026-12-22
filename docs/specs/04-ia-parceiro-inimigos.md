# Etapa 4 — Inteligência Artificial (Parceiro IA & Adversários)

> **Status:** Especificação v1.0 (Aprovada via alinhamento interativo)  
> **Dependências:** [01-core-gameplay-fisica.md](01-core-gameplay-fisica.md) (`last_touch_player_id`, `same_player_touch_lock_ms: 350`, janelas `±65/±165/±280 ms`, tempos pós-rede) e [02-personagens-itens-builds.md](02-personagens-itens-builds.md) (6 arquétipos, Jogadas de Placa, Especial)

---

## 1. Decisões Travadas da Etapa 4

| Pilar | Decisão | Objetivo de Game Feel |
| :--- | :--- | :--- |
| **Arbitragem "Quem Vai na Bola"** | **Prioridade inteligente por intenção e proximidade:** O jogador humano sempre vence a disputa se estiver indo na direção do ponto de queda; o IA cobre a zona complementar, assume o 2º toque (levantamento) e salva emergências. | Evitar frustração de "IA roubando minha bola" ou de dois bonecos parados olhando a bola cair. |
| **Uso da Barra de Ginga pelo IA** | **Protagonismo do Jogador:** O Parceiro IA **nunca** gasta a Barra de Ginga (`100`) sozinho — só executa *Jogada de Placa* se o jogador comandar via ping **`"Solta!"`** (`LT`) com barra cheia. O **Especial de cooldown** é usado de forma autônoma. | O jogador sempre decide quando disparar o Super da dupla. |
| **IA dos Adversários** | **Escalada orgânica + "Cegueira Justa" (*Fair Perception*):** Inimigos não leem o estado secreto da bola; reagem com atraso humano e realmente são enganados por curvas, *Pingo Submarino*, *Bola Miragem* e nuvens de areia. | Garantir que builds caóticas e habilidades de engodo funcionem tão bem no PvE quanto no PvP. |

---

## 2. Parceiro IA (Single-Player — `1P + IA`)

### 2.1 Máquina de Estados Finitos (FSM)

```mermaid
stateDiagram-v2
    [*] --> COVER_SPACE
    COVER_SPACE --> INTERCEPT_BALL : IA vence arbitragem de 1º/2º/3º toque
    COVER_SPACE --> PREPARE_SET : Jogador fez 1º toque (IA arma 2º toque)
    COVER_SPACE --> EMERGENCY_DIVE : Bola sem cobertura e tempo < 380ms
    PREPARE_SET --> INTERCEPT_BALL : Bola descendo no arco de levantamento
    INTERCEPT_BALL --> COVER_SPACE : Toque executado (respeita 350ms lock)
    EMERGENCY_DIVE --> COVER_SPACE : Peixinho concluído
    COVER_SPACE --> CAST_SPECIAL : Condição tática do arquétipo + CD pronto
    CAST_SPECIAL --> COVER_SPACE : Especial concluído
```

### 2.2 Algoritmo de Arbitragem ("Quem Vai na Bola")
Avaliado a cada `50 ms` (`20 Hz` de decisão lógica, separado da física `120 Hz`) sempre que a bola está vindo para o lado da dupla (`x < 0` ou cruzando `x = 0` para a esquerda):

1. **Bloqueio de Toque Consecutivo (`350 ms`):** Se `last_touch_player_id == P1`, o IA assume automaticamente a prioridade do **2º toque** (levantamento) para incentivar a cadeia de 3 toques — exceto se o P1 forçar recepção dupla válida no 1º toque. Se `last_touch_player_id == IA`, o IA recua para `COVER_SPACE` e cede o próximo toque ao P1.
2. **Score de Intenção do Jogador (`P1_intent`):**
   * Calcula-se o produto escalar entre o vetor de movimento do P1 e o vetor até o ponto de queda previsto (`landing_xy`).
   * Se `P1_intent > 0.55` **e** o P1 consegue chegar antes do impacto com folga (`t_chegada_P1 ≤ t_impacto + 0,10 s`), **o P1 tem prioridade absoluta** — o IA se posiciona no quadrante complementar (rede ou fundo, oposto ao P1) pronto para o próximo toque.
3. **Regra de Emergência (`EMERGENCY_DIVE`):**
   * Se faltam `< 380 ms` para a bola tocar a areia e o P1 está fora de alcance (`dist_P1 > 2,45 m` sem Peixinho ativo), o IA aciona `EMERGENCY_DIVE` imediatamente para salvar o ponto.

### 2.3 Contratos dos 2 Pings Rápidos (Single-Player)
* **`"Sobe!"` (`LB` / `Q`):**
  * Validade do comando: `2,5 s` (com balão visual acima do IA).
  * Força o próximo toque do IA a ser um **Levantamento Alto e Seguro** direcionado a `1,8 m` à frente da posição atual do P1 (ativando sinergias como *Alley-Oop da Orla* e *Levantamento de Letra*).
* **`"Solta!"` (`LT` / `R`):**
  * Validade do comando: `2,5 s`.
  * Autoriza o IA a **atacar diretamente** a próxima bola (mesmo no 2º toque).
  * **Se `Barra de Ginga == 100`:** O IA dispara automaticamente a **Jogada de Placa** equipada no próximo toque de ataque!

### 2.4 Personalidade do Parceiro IA por Arquétipo
| Arquétipo (Parceiro IA) | Posição Base (`COVER_SPACE`) | Uso Autônomo do Especial (`CD`) | Tendência de Ataque (quando autorizado) |
| :--- | :--- | :--- | :--- |
| **Malandro da Orla** | Meio-rede (`x = -3,2 m`) | Usa *Letra Enganosa* quando inimigos estão alinhados | Prefere pingos curtos e curvas abertas |
| **Capoeirista** | Flutuante central (`x = -4,0 m`) | Usa *Meia-Lua Aérea* em bolas altas (`z > 2,2 m`) perto da rede | Agressivo em cortes aéreos e salvamentos de Peixinho |
| **Brutamontes** | Fundo/meio forte (`x = -4,8 m`) | Usa *Patada na Areia* quando inimigos avançam na rede | Ataques pesados no fundo para abrir crateras |
| **Mística do Luau** | Suporte central (`x = -4,5 m`) | Usa *Brisa Encantada* ao detectar ataque inimigo rápido | Prioriza levantamentos perfeitos para buffar o P1 |
| **Surfista da Ressaca** | Cobertura de borda (`x = -4,2 m`) | Usa *Tubo de Espuma* como rede de segurança se P1 estiver longe | Joga sem medo dentro de ondas/crateras |
| **Sambista** | Ritmo central (`x = -3,8 m`) | Usa *Virada de Bateria* no 2º toque para garantir combo 3x | Foca em encadear toques *Perfeitos* em sequência |

---

## 3. IA dos Adversários & "Cegueira Justa" (*Fair Perception*)

Para que o jogo pareça **divertido e responsivo** (e não um bot que lê coordenadas da memória), toda IA inimiga opera através de um **Filtro Perceptual**:

1. **Atraso de Reação (`reaction_delay_ms`):** Quando a bola muda de trajetória (toque do jogador, *Letra Enganosa*, fita da rede ou guarda-sol), o adversário só "enxerga" a nova trajetória após `reaction_delay_ms`.
2. **Projeção Linear sem Spoiler:** A IA calcula onde a bola vai cair projetando a velocidade atual + gravidade padrão — **ela ignora** curvas futuras ainda não reveladas (como a inversão pós-rede da *Letra Enganosa*) até o instante em que a curva acontece.
3. **Reação a *Bola Miragem*:** Ao ver 3 cópias, a IA sorteia um alvo com probabilidade de acerto da real baseada no bioma (`35%` no B1 → `65%` no B4), correndo de verdade atrás de cópias falsas quando erra!
4. **Reação a *Pingo Submarino* e *Chinelo com Prego*:** Enquanto a bola está oculta ou o Anel de Timing está encoberto por nuvem de areia, o ruído de posicionamento da IA aumenta (`±1,4 m`), forçando defesas de emergência ou erros de timing.
5. **Consciência de *Hazards*:** Inimigos tentam desviar de crateras e raios telegrafados, mas com margem imperfeita — permitindo que o jogador empurre adversários para dentro de *hazards* com *knockback*!

---

## 4. Tabela de Escalada de Dificuldade (Biomas 1 a 4 & Chefes)

| Patamar | `reaction_delay_ms` | Timing *Ruim / Bom / Perfeito* | Taxa de *Peixinho* | Taxa de Defesa Heroica (vs. Super) | Uso de Combo 3 Toques |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Bioma 1 (Manhã)** | `240 ms` | `25% / 55% / 20%` | `25%` | `10%` | `30%` |
| **Bioma 2 (Sol a Pino)** | `190 ms` | `18% / 50% / 32%` | `40%` | `20%` | `50%` |
| **Bioma 3 (Tempestade)** | `150 ms` | `12% / 43% / 45%` | `55%` | `32%` | `68%` |
| **Bioma 4 (Luau)** | `120 ms` | `8% / 32% / 60%` | `70%` | `45%` | `82%` |
| **Duplas Chefes (Fase 2)** | `105–150 ms` *(por bioma)* | `+10%` *Perfeito* sobre o bioma | `+15%` | `+15%` | `85%+` |
| **Parceiro IA (Aliado)** | `135 ms` | `5% / 50% / 45%` *(escala c/ buffs)* | `65%` | `35%` | `90%` *(prioriza 2º toque)* |

---

## 5. Perfis de Duplas Inimigas Comuns (Variedade de Encontros)
Para que partidas normais tenham personalidade distinta entre si, cada encontro sorteia 1 de 4 arquétipos táticos de dupla adversária:
* **Os Pingueiros:** Um fica colado à rede buscando pingos curtos; o outro cobre o fundo.
* **Os Marretas:** Jogam recuados buscando levantamentos altos e cortes pesados no fundo da quadra.
* **Os Peixeiros:** Alta taxa de Peixinho (`+20%`) e rallies longos — testam a paciência e a escalada anti-rally.
* **Os Caóticos:** Usam especiais no cooldown máximo e empurram a bola perto de *hazards* ativos.

---

## 6. Schema Base JSON (Configuração de IA — Etapa 7)

```json
{
  "ai_partner": {
    "decision_tick_hz": 20,
    "player_intent_dot_threshold": 0.55,
    "emergency_dive_time_s": 0.38,
    "ping_command_ttl_s": 2.5,
    "allow_autonomous_super": false,
    "allow_autonomous_special": true,
    "timing_distribution": { "poor": 0.05, "good": 0.50, "perfect": 0.45 }
  },
  "ai_enemy_scaling": [
    { "biome": 1, "reaction_delay_ms": 240, "mirage_real_pick_chance": 0.35, "timing": { "poor": 0.25, "good": 0.55, "perfect": 0.20 }, "heroic_defense_chance": 0.10 },
    { "biome": 2, "reaction_delay_ms": 190, "mirage_real_pick_chance": 0.45, "timing": { "poor": 0.18, "good": 0.50, "perfect": 0.32 }, "heroic_defense_chance": 0.20 },
    { "biome": 3, "reaction_delay_ms": 150, "mirage_real_pick_chance": 0.55, "timing": { "poor": 0.12, "good": 0.43, "perfect": 0.45 }, "heroic_defense_chance": 0.32 },
    { "biome": 4, "reaction_delay_ms": 120, "mirage_real_pick_chance": 0.65, "timing": { "poor": 0.08, "good": 0.32, "perfect": 0.60 }, "heroic_defense_chance": 0.45 }
  ]
}
```
