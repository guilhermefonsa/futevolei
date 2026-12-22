# Etapa 3 — Estrutura da Run, Economia, Biomas & Chefes

> **Status:** Especificação v1.0 (Aprovada via alinhamento interativo)  
> **Dependências:** [01-core-gameplay-fisica.md](01-core-gameplay-fisica.md) (`modifiers_hooks`, sets/pontuação) e [02-personagens-itens-builds.md](02-personagens-itens-builds.md) (4 raridades, Bênçãos, Artefatos, Bolas)  
> **Alinhamento Visual:** [STITCH_DESIGN.md](../STITCH_DESIGN.md) (Telas `Circuito da Orla`, `Barraca do Ambulante`, `Escolha de Bênçãos`)

---

## 1. Decisões Travadas da Etapa 3

| Pilar | Decisão | Impacto no Fluxo |
| :--- | :--- | :--- |
| **Tamanho do Bioma** | **4 a 5 nós por Bioma + Dupla Chefe** (`4` Biomas = ~`20–25 min` por run completa). | Ritmo ágil de arcade com progressão clara de build antes de cada chefe. |
| **Sistema de Vidas (Águas de Coco)** | **3 Águas de Coco iniciais.** Derrota consome `1` e abre **Revanche Imediata** na mesma quadra (com `+15` Barra de Ginga inicial). Zerar encerra a run → volta ao *Calçadão*. | Mantém tensão roguelite sem punir brutalmente uma falha de timing isolada. |
| **Formato dos Chefes** | **Melhor de 3 sets curtos (`5 pontos`, teto `7` no vai-a-dois)** com transição para **Fase 2 ("Modo Brabo")** a partir do 2º set. | Dá sensação real de batalha de chefe com escalada dramática de música e arena. |
| **Economia Co-op 2P** | **Carteira compartilhada da dupla** (cofre único de Tampinhas na Barraca). | Incentiva conversa e estratégia conjunta no sofá ou por voz. |

---

## 2. Grafo Procedural do Circuito da Orla (Estrutura da Run)

Cada um dos **4 Biomas** é gerado como um grafo direcionado da **esquerda para a direita** (alinhado à Tela 3 do Stitch), composto por **5 colunas** (4–5 encontros selecionáveis + nó final fixo do Chefe):

```mermaid
flowchart LR
    C1["Col 1: Saque Inicial (Partida)"] --> C2A["Col 2: Quadra Braba"]
    C1 --> C2B["Col 2: Desafio da Altinha"]
    C2A --> C3A["Col 3: Barraca do Ambulante"]
    C2A --> C3B["Col 3: Rodinha de Aposta"]
    C2B --> C3A
    C2B --> C3C["Col 3: Quadra de Sinergia"]
    C3A --> C4A["Col 4: Quadra Elite / Prep"]
    C3B --> C4A
    C3C --> C4B["Col 4: Barraca Pré-Chefe"]
    C4A --> BOSS["Col 5: DUPLA CHEFE"]
    C4B --> BOSS
```

### Regras de Geração Procedural por Bioma
* **Coluna 1 (Fixa):** `1` nó de **Partida Normal (Saque Inicial)** — aquece a dupla no clima do bioma e garante a 1ª Bênção do bioma.
* **Colunas 2 a 4 (Ramificação 2–3 caminhos):**
  * Garantia mínima de **1 Barraca do Ambulante** entre as colunas 3 e 4 (nunca duas Barracas consecutivas no mesmo caminho).
  * Garantia de **pelo menos 1 Evento** (*Desafio da Altinha* ou *Rodinha de Aposta*) disponível em algum caminho do bioma.
  * Máximo de **2 linhas cruzadas** entre colunas adjacentes para manter o mapa legível no controle.
* **Coluna 5 (Fixa):** **Dupla Chefe do Bioma**. Ao vencer, a dupla recebe **1 Artefato Raro/Épico garantido**, cura `+1` Água de Coco (até o teto de `3`), ganha **Estrelas do Mar** e avança para o próximo Bioma.

---

## 3. Regras dos 5 Tipos de Nós

1. **Partida Normal (Quadra da Orla):**
   * Set único até `7` pontos (*vai-a-dois*, teto `9`).
   * Cada nó exibe no mapa qual **foco de recompensa** oferece: *Bênção de Ataque*, *Bênção de Defesa/Peixinho*, *Bênção de Levantamento/Recepção* ou *Sinergia 2P*.
2. **Barraca do Ambulante (*Zé do Isopor*):**
   * Abre a loja com **5 itens + botão de Reroll**:
     * Slot 1 (Fixo): **Água de Coco Bendita** (`+1` vida, se abaixo do máximo; se cheio, vira *Mate Energético* que dá `+25` Ginga inicial na próxima partida).
     * Slots 2–5: Mistura ponderada por bioma de **Artefatos** (Comum → Lendário) e **Evolução de Bênção** (`+1 Nível` em um slot equipado).
   * **Reroll (*Atualizar Isopor*):** Custa `25` Tampinhas na 1ª vez e sobe `+15` a cada uso na mesma loja (`25 → 40 → 55`).
3. **Desafio da Altinha (Evento Bônus — `30 s`):**
   * Minigame sem adversários: a dupla precisa manter a bola no ar na sua metade (ou quadra aberta) por **`30 segundos`** enquanto *hazards* do bioma (caranguejos, vento, guarda-sol) tentam derrubar a bola.
   * **Recompensa por Patamar:**
     * Sobreviveu `30 s` com `0` quedas → **+90 Tampinhas + 1 Artefato Raro**!
     * `1` queda → **+55 Tampinhas**.
     * `2+` quedas → **+25 Tampinhas** (sem perda de Água de Coco).
4. **Rodinha de Aposta (Risco / Recompensa):**
   * Partida até `7` pontos com **1 Modificador Caótico** ativo (sorteado e mostrado no mapa antes de entrar):
     * *Areia de Sabão:* `sand_decel_m_s2` reduzido em `50%` (todo mundo desliza).
     * *Bola Gigante:* Raio da bola `1,8x`, gravidade `0,85x`.
     * *Saque Relâmpago:* Velocidade de saque `+25%` e rally já começa acelerado.
     * *Sem 2º Toque:* Apenas `1` ou `3` toques permitidos (ou devolve de primeira ou faz combo completo).
   * **Recompensa:** **Tampinhas em dobro** + escolha de **1 Bênção + 1 Artefato Comum/Raro**.
5. **Dupla Chefe do Bioma:**
   * Melhor de 3 sets (`5 pontos`, teto `7`). Transição cinematográfica no início do 2º set para o **Modo Brabo (Fase 2)**.

---

## 4. Economia da Run & Meta-Progressão (*O Calçadão*)

### 4.1 Fontes de Tampinhas (Moeda da Run — Cofre Compartilhado)
| Ação / Fonte | Bioma 1 | Bioma 2 | Bioma 3 | Bioma 4 |
| :--- | :---: | :---: | :---: | :---: |
| **Vitória em Partida Normal** | `35` | `45` | `55` | `65` |
| **Vitória em Rodinha de Aposta** | `70` | `90` | `110` | `130` |
| **Vitória em Dupla Chefe** | `80` | `100` | `120` | `150` |
| **Bônus por Ace (Saque direto)** | `+5` | `+5` | `+5` | `+5` |
| **Bônus por Combo 3 Toques Perfeitos** | `+4` *(máx. 5x/set)* | `+4` | `+4` | `+4` |
| **Bônus por Defesa Heroica (Super)** | `+8` | `+8` | `+8` | `+8` |
| **Bônus Vitória Sem Sofrer Pontos (7×0)** | `+20` | `+25` | `+30` | `+35` |

*Média esperada de Tampinhas ganhas por Bioma:* **`160 a 220` Tampinhas** — o suficiente para comprar `1` Água de Coco + `1–2` Artefatos relevantes por visita à Barraca, sem inflacionar a ponto de comprar a loja inteira.

### 4.2 Tabela de Preços da Barraca do Ambulante (Alinhada à Tela 6 do Stitch)
| Item / Categoria | Preço Base (Tampinhas) | Probabilidade por Bioma (B1 / B2 / B3 / B4) |
| :--- | :---: | :--- |
| **Água de Coco Bendita (+1 Vida)** | `40` | Fixo (Slot 1) |
| **Artefato Comum** | `50` | `55% / 40% / 25% / 15%` |
| **Artefato Raro** | `65` | `32% / 38% / 38% / 30%` |
| **Artefato Épico** | `90` | `11% / 17% / 27% / 35%` |
| **Artefato Lendário** | `110` | `2% / 5% / 10% / 20%` |
| **Evolução de Bênção (+1 Nv.)** | `55` | `1` slot dedicado opcional |
| **Atualizar Isopor (Reroll)** | `25` *(+15/uso)* | Ilimitado enquanto tiver saldo |

### 4.3 Meta-Progressão (*O Calçadão* — Estrelas do Mar `★`)
As **Estrelas do Mar (`★`)** são mantidas permanentemente entre runs (ganhas: `★ 10` por nó vencido, `★ 35` por Chefe derrotado, `★ 100` por zerar a run pela 1ª vez):

| Categoria no Calçadão | Desbloqueios & Custos | Filosofia de Balanceamento |
| :--- | :--- | :--- |
| **Novos Arquétipos** | *Surfista da Ressaca* (`★ 120`), *Sambista do Calçadão* (`★ 180`) | Amplia variedade de gameplay sem power creep direto. |
| **Bolas da Run** | *Bola de Capotão* (`★ 60`), *Bola Inflável* (`★ 90`), *Coco Verde* (`★ 140`) | Muda física e estratégia inicial da run. |
| **Pool de Artefatos** | Pacote *Relíquias do Luau* (`★ 100`) e *Sinergias Avançadas* (`★ 150`) | Adiciona itens mais malucos à loja e drops. |
| **Qualidade de Vida (QoL)** | *1º Reroll Grátis na Barraca* (`★ 110`), *Começar com +20 Tampinhas* (`★ 80`), *Prévia de Modificador na Aposta* (`★ 50`) | Pequenos confortos que não trivializam o desafio. |

---

## 5. Os 4 Biomas & Eventos Caóticos de Quadra (*Hazards*)

Todos os *hazards* seguem a **Regra de Ouro de Telemetria**: aviso visual/sonoro mínimo de **`1,0 s`** antes de afetar qualquer jogador ou a bola.

| Bioma | Atmosfera / Paleta | Modificador Ambiental (`modifiers_hooks`) | Hazards da Quadra (Frequência & Efeito) |
| :--- | :--- | :--- | :--- |
| **1. Manhã na Orla** *(Copacabana / Ipanema)* | Sol suave, areia dourada clara, mar turquesa calmo | Padrão (`gravity = 1.0`, `wind = [0, 0]`) | • **Caranguejos Ladrões** (`a cada 12 s`): Cruzam uma faixa da areia; encostar causa pulo de susto (`0,35 s` sem toque).<br>• **Ambulante na Lateral** (`1x/set`): Joga um *Buff de Mate* (`+20% vel.` por `5 s`) na borda da quadra para quem alcançar primeiro. |
| **2. Sol a Pino (Meio-Dia)** *(Areia Escaldante)* | Luz estourada, calor vibrante, miragens no horizonte | `drag_mult = 0.96` (ar quente mais rápido) | • **Areia Escaldante** (contínuo): Ficar parado no mesmo ponto (`raio 0,5 m`) por `> 2,0 s` queima o pé (pulo involuntário + fumaça), forçando movimentação constante.<br>• **Ofuscamento Solar** (`a cada 18 s`): Flash dourado de `1,2 s` reduz contraste do anel de timing (anulado por *Óculos Escuro*). |
| **3. Tempestade de Verão** *(Vento Sul no Arpoador)* | Céu roxo-turquesa, nuvens pesadas, chuva fina | Rajadas de `wind_vec_xy` até `±3,5 m/s²` (seta de biruta na rede) | • **Onda da Ressaca** (`a cada 16 s`): Maré invade o terço inferior (`y < 3,0 m`) por `5 s`, aplicando *drift* (`sand_decel_m_s2 × 0.45`).<br>• **Guarda-Sol Voador** (`a cada 20 s`): Atravessa a quadra; se a bola bater nele, rebate em ângulo surpresa! |
| **4. Luau da Lua Cheia** *(Final Mística)* | Noite tropical, tochas acesas, brilho lunar na areia | Pulsos de **Gravidade Lunar** (`gravity_mult = 0.78` por `8 s` a cada `22 s`) | • **Brasas da Fogueira** (`a cada 14 s`): 2 áreas incandescentes (`raio 1,3 m`) surgem na areia; bola que passa por cima pega fogo (`+15% vel.`).<br>• **Sombras Dançantes**: Durante a Gravidade Lunar, arcos ficam mais altos e exigem leitura aérea precisa. |

---

## 6. As 4 Duplas Chefes (Melhor de 3 Sets de 5 Pontos)

| Bioma | Dupla Chefe | Fase 1 (Set 1 — Padrão) | Fase 2 ("Modo Brabo" — Sets 2 e 3) | Recompensa Exclusiva |
| :--- | :--- | :--- | :--- | :--- |
| **1** | **Zé do Apito & Dona Bete** *(Os Donos da Quadra)* | Zé marca jogadas defensivas sólidas; Bete joga pingos cirúrgicos perto da rede. | **Apito de Autoridade:** A cada 2 pontos, Zé apita e **encolhe ou desloca a linha de fundo** em `1,5 m`, mudando o que é "dentro/fora"! | Artefato Raro + `★ 35` |
| **2** | **Siri Cascudo & Solzão** *(Os Bravos do Meio-Dia)* | Siri dá dashes laterais ultrarrápidos; Solzão dispara ataques altos em arco escaldante. | **Chão de Brasa:** Cada ataque *Perfeito* do Solzão deixa 2 poças de areia em chamas (`5 s`) e bolas flamejantes quicam `1x` com velocidade extra. | Artefato Épico + `★ 45` |
| **3** | **Trovão & Maré Alta** *(Senhores da Ressaca)* | Maré empurra ondas na parte inferior da quadra; Trovão tem bloqueio forte na rede. | **Tempestade Perfeita:** Raios caem em 3 círculos telegrafados (`1,2 s` de aviso) que atordoam por `0,8 s`, enquanto a direção do vento inverte a cada troca de rede! | Artefato Épico/Lendário + `★ 55` |
| **4** | **Os Lendários do Futevôlei Fantasma** *(Boss Final)* | Alternam estilos de dois arquétipos aleatórios e executam combos completos de 3 toques. | **Clímax do Luau:** Ativam **Jogadas de Placa em Dupla** (ex.: *Bola Miragem + Shark Attack Meteoro*), gravidade lunar alternada e rally em aceleração dupla após 8 trocas. | Troféu da Orla + `★ 100` |

---

## 7. Schema Base JSON (Geração da Run & Biomas — Etapa 7)

```json
{
  "run_config": {
    "biomes_count": 4,
    "columns_per_biome": 5,
    "starting_coconut_lives": 3,
    "max_coconut_lives": 3,
    "rematch_starting_ginga": 15,
    "shared_coop_wallet": true,
    "boss_match_format": { "best_of_sets": 3, "points_per_set": 5, "point_cap": 7, "phase2_trigger_set": 2 }
  },
  "shop_prices": {
    "agua_de_coco": 40,
    "artifact_common": 50,
    "artifact_rare": 65,
    "artifact_epic": 90,
    "artifact_legendary": 110,
    "blessing_upgrade": 55,
    "reroll_base": 25,
    "reroll_increment": 15
  },
  "hazard_telemetry_min_warning_s": 1.0
}
```
