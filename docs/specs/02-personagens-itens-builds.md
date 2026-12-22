# Etapa 2 — Arquétipos, Jogadas de Placa & Sistema de Builds

> **Status:** Especificação v1.0 (Aprovada via alinhamento interativo)  
> **Dependência Direta:** [01-core-gameplay-fisica.md](01-core-gameplay-fisica.md) (`fixed_step_hz: 120`, `modifiers_hooks`, `ginga_bar`, `controls_feel`)  
> **Alinhamento Visual:** [STITCH_DESIGN.md](../STITCH_DESIGN.md) (Telas `O Calçadão`, `Escolha de Bênçãos`, `Barraca do Ambulante`)

---

## 1. Decisões Travadas da Etapa 2

| Pilar | Decisão | Contrato com a Etapa 1 |
| :--- | :--- | :--- |
| **Barra de Ginga vs. Especial** | **Barra de Ginga compartilhada (0–100)** exclusiva para **Jogadas de Placa** (custo `100`). **Especial do Arquétipo** opera com **cooldown individual** (`10–12 s`). | Consome `ginga_bar` da Etapa 1 (`super_defense_bonus: 25`, `super_chord_window_ms: 35`). |
| **Inventário / Slots (Estilo *Hades*)** | **4 Slots de Bênçãos** por jogador (*Recepção*, *Levantamento*, *Ataque*, *Peixinho*), substituíveis ou evoluíveis (`Nv. 1 → Nv. 3`). **Artefatos Passivos** sem limite de slots (com *caps* de segurança). | Cada Bênção/Artefato escreve sobre `modifiers_hooks` ou eventos de toque (`1º`, `2º`, `3º`, `PEIXINHO`). |
| **Counterplay de Super Golpes** | **Defesa Heroica:** Toda Jogada de Placa tem aviso visual claro e pode ser salva com *Timing Perfeito* (`±65 ms`) ou *Peixinho* no tempo, cancelando o ponto e concedendo `+25` de Barra de Ginga. | Integrado diretamente a `super_defense_bonus: 25` e `peixinho_coyote_grace_ms: 90`. |
| **Escopo do Catálogo v1.0** | **4 Arquétipos iniciais + 2 desbloqueáveis**, **4 Jogadas de Placa**, **16 Bênçãos** (4 por slot), **16 Artefatos** (4 por raridade), **6 Sinergias 2P** e **4 Bolas**. | Pronto para data-driven JSON (Etapa 7) e economia da Barraca (Etapa 3). |

---

## 2. Arquétipos Jogáveis (Personagens)

Todos os personagens partem das constantes base da Etapa 1 (`move_max_speed_m_s = 5.80`, `perfect_window = ±65 ms`, `peixinho_cooldown_s = 1.40`) e aplicam multiplicadores leves para preservar a leitura do tempo de bola enquanto criam identidades distintas.

### 2.1 Atributos Base e Comparativo

| Arquétipo | Desbloqueio | Papel | Vel. (`move_speed_mult`) | Curva (`magnus_mult`) | Alcance / Peixinho | Janela Perfeita (`perfect_window_mult`) | Cooldown Especial |
| :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: |
| **1. Malandro da Orla** | Inicial | Técnico / Caótico | `1.06` | `1.30` | Padrão (`1.00`) | `1.00` | `10,0 s` |
| **2. Capoeirista** | Inicial | Aéreo / Acrobata | `1.04` | `1.05` | Alcance `+18%`, CD `1,15 s` | `1.00` | `11,0 s` |
| **3. Brutamontes da Barraca** | Inicial | Força / Destruição | `0.92` | `0.90` | Empurrão `+35%` | `0.95` | `12,0 s` |
| **4. Mística do Luau** | Inicial | Controle / Suporte | `1.00` | `1.15` | Padrão (`1.00`) | `1.05` | `11,0 s` |
| **5. Surfista da Ressaca** | Calçadão | Mobilidade / Terreno | `1.08` | `1.10` | Imune a *slow* d'água/areia | `1.00` | `10,5 s` |
| **6. Sambista do Calçadão** | Calçadão | Ritmo / Combo 3 Toques | `1.02` | `1.05` | Padrão (`1.00`) | `1.15` (`±75 ms`) | `10,0 s` |

### 2.2 Detalhamento de Passiva e Especial de Cada Arquétipo

1. **Malandro da Orla** *(Inicial — Técnico / Caótico)*
   * **Passiva — *Efeito de Malandragem*:** Pingos e ataques ganham `+30%` de força Magnus (curva lateral acentuada) e reduzem em `10%` a nitidez inicial da sombra nos primeiros `200 ms` pós-rede.
   * **Especial — *Letra Enganosa* (`CD 10,0 s`):** Ao ativar no toque de ataque, a bola inverte o sentido da curva lateral `120 ms` após cruzar o plano da rede (`x = 0`), deslocando o alvo final em até `1,8 m` no eixo Y.
2. **Capoeirista** *(Inicial — Aéreo / Acrobata)*
   * **Passiva — *Ginga de Aú*:** O Peixinho vira um *aú*/mortal acrobático com alcance `+18%`, cooldown reduzido (`1,15 s`) e `peixinho_recovery_ms` reduzido em `25%` (`240 ms`).
   * **Especial — *Meia-Lua Aérea* (`CD 11,0 s`):** Salto giratório que intercepta bolas até `3,2 m` de altura (`z`), convertendo um levantamento alto ou bola inimiga próxima à rede em corte veloz (`+18%` velocidade).
3. **Brutamontes da Barraca** *(Inicial — Força / Destruição)*
   * **Passiva — *Peso Pesado*:** Ataques *Bons* ou *Perfeitos* aplicam *knockback* (`1,2 m`) em quem defender e abrem micro-crateras (`raio 0,8 m`, duração `3 s`, `-20%` velocidade) no ponto de impacto.
   * **Especial — *Patada na Areia* (`CD 12,0 s`):** Pisão na areia que envia uma onda sísmica sob a rede (largura `2,2 m`), desequilibrando inimigos na trajetória (`0,45 s` de *slow* `-45%`) e erguendo a bola se ela estiver baixa (`z < 1,2 m`).
4. **Mística do Luau** *(Inicial — Controle / Suporte)*
   * **Passiva — *Brisa do Parceiro*:** Todo levantamento *Perfeito* feito pela Mística concede ao parceiro `+20%` de velocidade e `+15%` de janela perfeita pelos próximos `2,5 s`.
   * **Especial — *Brisa Encantada* (`CD 11,0 s`):** Cria uma zona de vento (`raio 2,4 m`, duração `4,5 s`) no lado aliado ou inimigo; no lado aliado desacelera a bola inimiga em `-25%` (facilitando a defesa), no lado inimigo desvia a bola em `wind_vec_xy` de `4,0 m/s²`.
5. **Surfista da Ressaca** *(Desbloqueável no Calçadão — Mobilidade / Terreno)*
   * **Passiva — *Pé na Prancha*:** Ignora penalidades de terreno (crateras, água da ressaca, areia escaldante) e desliza `0,6 m` extra com velocidade constante ao finalizar o Peixinho.
   * **Especial — *Tubo de Espuma* (`CD 10,5 s`):** Dispara uma marola curta em linha reta no chão; se a bola tocar a espuma, quica automaticamente para o alto em formato de levantamento *Bom* (salvamento tático).
6. **Sambista do Calçadão** *(Desbloqueável no Calçadão — Ritmo / Combo)*
   * **Passiva — *Cadência Perfeita*:** Acertar 2 toques *Perfeitos* seguidos na equipe aumenta o ganho de Barra de Ginga em `+25%` até o fim do ponto e amplia a janela perfeita pessoal (`1.15x`).
   * **Especial — *Virada de Bateria* (`CD 10,0 s`):** Pulso rítmico que estende em `+40%` a janela de *Timing Perfeito* para ambos os jogadores da dupla por `3,5 s` e garante que o próximo toque conte como *Perfeito* se cair na faixa *Boa*.

---

## 3. Jogadas de Placa (Super Golpes — Custo `100` Barra de Ginga)

As **Jogadas de Placa** são o ápice do caos estilo *Mario Strikers*. Só podem ser disparadas com `Barra de Ginga == 100` (preferencialmente no 3º toque, mas liberadas em qualquer toque de ataque válido) usando o botão dedicado (`RB / E` ou *chord* `Ataque + Especial`). Todas disparam um *hitstop* cinematográfico (`180 ms`) + *callout* na tela.

| Jogada de Placa | Como Desbloquear na Run | Mecânica & Física | Telemetria & Counterplay (**Defesa Heroica**) |
| :--- | :--- | :--- | :--- |
| **1. Shark Attack Meteoro** | Inicial (padrão) ou Bênção de Ataque | Salto de sola que despenca a bola a `1,45x` a velocidade padrão em arco íngreme. No ponto de queda (mesmo se defendida), abre uma **Cratera na Areia** (`raio 1,6 m`, duração `6,0 s`, `-40%` velocidade). | Anel de Timing fica **vermelho-dourado pulsante** `450 ms` antes do impacto. Salvar no *sweet spot* (`±65 ms`) ou com *Peixinho* cancela o ponto, anula o knockback e concede **`+25` Barra de Ginga**. |
| **2. Bicicleta Tornado** | Bênção / Pool da Run | Chute acrobático que envolve a bola em um funil de areia (`raio 2,0 m` ao longo do trajeto), aplicando empurrão radial (`2,5 m`) nos adversários próximos à linha de voo. | Cone translúcido de vento indica a faixa de passagem. Defender fora do eixo central ou com *Peixinho Perfeito* atravessa o vento e devolve com `+25` Ginga. |
| **3. Pingo Submarino** | Bênção / Pool da Run | A bola mergulha na areia ao cruzar a rede (`x = 0`), fica invisível no ar por `380 ms` enquanto deixa uma **trilha de bolhas/areia levantada** no chão, e emerge num quique curto e alto em ponto imprevisível. | A trilha na areia e um anel turquesa surgem `320 ms` antes da emersão. Toque *Perfeito* na emersão rebate em velocidade alta e dá `+25` Ginga. |
| **4. Bola Miragem** | Bênção / Pool da Run | Ao cruzar a rede, a bola se divide em **3 cópias** em leque (separação de `2,2 m` no eixo Y). Apenas **1 é real**; tocar uma cópia falsa dissolve a ilusão com um pequeno susto (`0,25 s` de micro-slow `-25%`). | A bola verdadeira emite um leve brilho dourado contínuo na sombra do chão (enquanto cópias têm sombra tremulante). Defender a real no *sweet spot* desfaz todas as miragens e gera `+25` Ginga. |

> **Regra de Empate de Super:** Se um defensor realiza **Defesa Heroica** e já tiver `100` de Barra de Ginga, pode encadear um **Contra-Super** imediato no 1º toque com *hitstop* amplificado (`220 ms`).

---

## 4. Sistema de Bênçãos (4 Slots Estilo *Hades*)

Ao vencer uma partida de quadra, cada jogador escolhe **1 de 3 Bênçãos**. Cada jogador possui **4 slots fixos** (*Recepção*, *Levantamento*, *Ataque*, *Peixinho*). Pegar uma Bênção para um slot vazio a equipa no **Nv. 1**; pegar a mesma Bênção novamente a evolui (**Nv. 1 → Nv. 2 → Nv. 3**); pegar uma diferente permite **substituir** a atual (mantendo o nível se a raridade for maior).

### 4.1 Slot: Recepção (1º Toque)
| ID | Nome | Tag de Build | Efeito (Nv. 1 / Nv. 2 / Nv. 3) |
| :--- | :--- | :--- | :--- |
| `bl_rec_01` | **Peito de Aço** | *Defesa / Contra-Ataque* | Recepção *Perfeita* anula `100%` do *knockback* e gera `+6 / +10 / +15` de Barra de Ginga extra. |
| `bl_rec_02` | **Amortecimento de Espuma** | *Combo 3 Toques* | Amplia a janela de *Timing Perfeito* do próximo levantamento do parceiro em `+20% / +35% / +50%`. |
| `bl_rec_03` | **Saque-Vento de Volta** | *Vento & Curva* | Recepção *Boa* ou *Perfeita* carrega a bola com *spin* lateral (`+15% / +25% / +35%` Magnus no ataque seguinte). |
| `bl_rec_04` | **Areia Movediça** | *Crateras & Impacto* | Ao receber um ataque forte, solta uma onda curta que desacelera inimigos perto da rede (`-20% / -30% / -40%` por `2,5 s`). |

### 4.2 Slot: Levantamento (2º Toque)
| ID | Nome | Tag de Build | Efeito (Nv. 1 / Nv. 2 / Nv. 3) |
| :--- | :--- | :--- | :--- |
| `bl_set_01` | **Levantamento de Letra** | *Combo 3 Toques* | Bola levantada fica imantada em fogo; o 3º toque do parceiro ganha `+15% / +22% / +30%` de velocidade final. |
| `bl_set_02` | **Balão na Brisa** | *Vento & Curva* | Aumenta o tempo de suspensão no ar (`gravity_mult = 0.85 / 0.80 / 0.75` no levantamento), dando tempo extra pro parceiro se posicionar. |
| `bl_set_03` | **Sobe com Pressão** | *Crateras & Impacto* | Se o parceiro atacar este levantamento no *sweet spot*, o impacto gera uma mini-cratera (`raio 0,9 / 1,2 / 1,5 m`, `4 s`). |
| `bl_set_04` | **Passe Telepático** | *Defesa / Contra-Ataque* | Levantamento puxa levemente o parceiro em direção ao ponto de ataque (`+15% / +25% / +35%` de velocidade por `1,5 s`). |

### 4.3 Slot: Ataque (3º Toque / Finalização)
| ID | Nome | Tag de Build | Efeito (Nv. 1 / Nv. 2 / Nv. 3) |
| :--- | :--- | :--- | :--- |
| `bl_atk_01` | **Chapa Vulcânica** | *Crateras & Impacto* | Ataque *Perfeito* incendeia a bola; se tocar a areia ou for defendido com *Ruim*, causa *knockback* (`1,0 / 1,5 / 2,0 m`). |
| `bl_atk_02` | **Pingo Fantasma** | *Vento & Curva* | Ataque curto desacelera bruscamente (`-25% / -35% / -45%` de velocidade horizontal) logo após cruzar a rede. |
| `bl_atk_03` | **Sola Estrelada** | *Combo 3 Toques* | Finalizar um combo de 3 toques *Perfeitos* reduz o cooldown do Especial em `-2,5 / -4,0 / -5,5 s`. |
| `bl_atk_04` | **Bola Dividida Menor** | *Vento & Curva* | Ataque *Perfeito* cria `1` cópia ilusória por `0,5 / 0,7 / 0,9 s` (sem custo de Ginga). |

### 4.4 Slot: Peixinho / Dash
| ID | Nome | Tag de Build | Efeito (Nv. 1 / Nv. 2 / Nv. 3) |
| :--- | :--- | :--- | :--- |
| `bl_div_01` | **Peixinho Foguete** | *Defesa / Contra-Ataque* | Aumenta alcance do Peixinho em `+15% / +25% / +35%` e reduz `peixinho_recovery_ms` em `-20% / -35% / -50%`. |
| `bl_div_02` | **Cortina de Areia** | *Crateras & Impacto* | Mergulhar deixa uma nuvem de areia (`raio 1,5 / 1,9 / 2,3 m`, `3 s`) que dificulta a visão inimiga se perto da rede. |
| `bl_div_03` | **Surf na Espuma** | *Vento & Curva* | Salvar uma bola de Peixinho aplica `+20% / +30% / +40%` de curva aleatória na devolução. |
| `bl_div_04` | **Impulso de Dupla** | *Combo 3 Toques* | Após salvar de Peixinho, o próximo toque do parceiro conta automaticamente como pelo menos *Bom* (`+10 / +15 / +20` Ginga). |

---

## 5. Catálogo de Artefatos Passivos (16 Relíquias — 4 Raridades)

Artefatos não ocupam slots limitados e são obtidos na **Barraca do Ambulante**, no **Desafio da Altinha**, em **Rodinhas de Aposta** ou derrotando **Chefes**.

### Cores Semânticas das Raridades (Extensão do Design System *Ginga na Areia*)
* **Comum:** `#e5c278` (Areia Dourada)
* **Raro:** `#84d2e4` (Turquesa Oceano)
* **Épico:** `#ff5e3a` (Coral Pôr-do-Sol)
* **Lendário:** `#ffd166` + brilho prismático (Ouro do Luau)

### 5.1 Comuns (4)
1. **Óculos Escuro Espelhado:** Imune a ofuscamento solar + amplia `perfect_window_mult` em `+15%`.
2. **Toalha Canga Leve:** `+8%` de velocidade de movimento (`move_speed_mult`) quando a bola está no lado inimigo.
3. **Pulseira de Fitinha do Bonfim:** `+15%` de ganho de Tampinhas ao vencer uma partida.
4. **Boné Virado pra Trás:** Reduz o tempo de recuperação do Peixinho (`peixinho_recovery_ms`) em `-18%`.

### 5.2 Raros (4)
5. **Chinelo com Prego:** Seu Peixinho levanta uma nuvem de areia que oculta o Anel de Timing adversário por `1,0 s` (CD `8 s`).
6. **Cadeira de Praia Dobrável:** Bloquear ou receber um ataque forte a até `2,0 m` da rede devolve a bola com `+20%` de velocidade extra.
7. **Caixa de Som Portátil:** A cada 4 trocas no rally, ambos os jogadores ganham `+4%` de velocidade (até `+20%`).
8. **Raquete de Frescobol Velha:** Devoluções de 1º toque (bola de primeira) ganham `+18%` de velocidade e não sofrem penalidade de precisão.

### 5.3 Épicos (4)
9. **Biscoito Globo Místico:** Após 3 toques *Perfeitos* seguidos da dupla, a bola fica "leve" (`drag_mult = 0.85`, `magnus_mult = 1.45`) e faz curvas imprevisíveis até o fim do ponto.
10. **Espetinho de Queijo Coalho Flamejante:** Seu Especial do Arquétipo deixa a bola pegando fogo por `1` troca, adicionando `+12` de Barra de Ginga ao acertar o alvo.
11. **Viseira de Salva-Vidas:** A primeira **Defesa Heroica** de cada set recarrega instantaneamente o Especial de ambos os jogadores.
12. **Guarda-Sol Turbinado:** Qualquer rajada de vento na quadra afeta `50%` menos sua dupla e `35%` mais os adversários.

### 5.4 Lendários (4)
13. **Protetor Solar FPS 1000:** `1x` por set, a primeira bola que tocar a areia do seu lado quica **uma vez extra** (`extra_sand_bounce_count = 1`) em arco alto salvável!
14. **Bola de Ouro do Rei da Praia:** A Barra de Ginga começa cada set em `35/100` e toda *Jogada de Placa* custa `85` em vez de `100`.
15. **Amuleto de Iemanjá:** Quando uma *Jogada de Placa* inimiga cruza a rede, cria automaticamente uma zona de câmera lenta local (`-20%` vel. da bola nos últimos `300 ms`) facilitando a Defesa Heroica.
16. **Isopor Infinito do Zé:** Ao ativar *Bola Miragem*, **2 das 3 bolas** são reais até uma delas ser tocada; em outras Jogadas de Placa, duplica o raio de crateras/ondas.

---

## 6. Sinergias Exclusivas de Dupla (6 Itens 2P)

Itens especiais (raridade **Sinergia 2P** — moldura Dourada Dupla) que só disparam quando **os dois jogadores cooperam** (funciona tanto em 2P Co-op quanto com o Parceiro IA):

1. **Mate Gelado com Limão:** Sempre que seu parceiro faz um levantamento *Perfeito*, seu cooldown de Peixinho zera instantaneamente.
2. **Tabela de Calçadão:** Passar a bola do P1 para o P2 (2º toque) aumenta a velocidade do 3º toque em `+25%` (e concede `+10` Ginga).
3. **Salva-Vidas em Dupla:** Se um jogador salvar a bola com Peixinho no limite (`z < 0,35 m`), o parceiro ganha `+30%` de velocidade e janela perfeita ampliada por `3,0 s`.
4. **Samba Sincronizado:** Quando P1 e P2 acertam toques *Perfeitos* em sequência no mesmo ponto, ambos reduzem o cooldown do Especial em `-3,0 s`.
5. **Muralha de Copacabana:** Se ambos os jogadores estiverem a menos de `2,5 m` um do outro no momento da defesa, criam um escudo de areia que anula *slow* de crateras e *knockback*.
6. **Alley-Oop da Orla:** Quando o parceiro usa o ping *"Sobe!"* (ou faz levantamento acima de `4,5 m`), o ataque seguinte tem custo de Barra de Ginga reduzido em `15` se for Jogada de Placa.

---

## 7. Bolas Desbloqueáveis (Modificadores de Run)

Escolhidas em **O Calçadão** antes de entrar na areia, alteram os `modifiers_hooks` da Etapa 1 durante toda a run:

| Bola | Desbloqueio | `gravity_mult` | `drag_mult` | `magnus_mult` | Modificador Especial |
| :--- | :--- | :---: | :---: | :---: | :--- |
| **1. Bola Clássica da Orla** | Inicial | `1.00` | `1.00` | `1.00` | Física padrão equilibrada. |
| **2. Bola de Capotão** | Calçadão (`★ 60`) | `1.18` | `0.90` | `0.75` | `+40%` de *knockback* na defesa e abre mini-crateras em ataques *Perfeitos*. |
| **3. Bola de Praia Inflável** | Calçadão (`★ 90`) | `0.76` | `1.25` | `1.60` | Flutua muito; curvas absurdas e `+50%` de sensibilidade a ventos. |
| **4. Coco Verde** | Calçadão (`★ 140`) | `1.12` | `0.95` | `0.85` | Quique caótico na fita da rede; atingir o corpo do adversário sem toque válido aplica micro-stun (`0,35 s`). |

---

## 8. Matriz de Arquétipos de Build & Caps de Segurança

Para garantir rejogabilidade real estilo *Hades*, os itens convergem em **4 Arquétipos de Build** claros:

| Arquétipo de Build | Core (Arquétipos / Bola) | Bênçãos-Chave | Artefatos & Sinergias |
| :--- | :--- | :--- | :--- |
| **1. Crateras & Impacto** | Brutamontes + Capotão | *Sobe com Pressão*, *Chapa Vulcânica*, *Areia Movediça* | *Queijo Coalho Flamejante*, *Isopor Infinito*, *Muralha de Copacabana* |
| **2. Vento & Curvas Impossíveis** | Malandro + Mística + Bola Inflável | *Balão na Brisa*, *Pingo Fantasma*, *Bola Dividida Menor* | *Biscoito Globo Místico*, *Guarda-Sol Turbinado*, *Chinelo com Prego* |
| **3. Peixinho & Contra-Ataque** | Capoeirista + Surfista | *Peito de Aço*, *Peixinho Foguete*, *Passe Telepático* | *Protetor Solar FPS 1000*, *Cadeira de Praia*, *Viseira de Salva-Vidas*, *Mate Gelado* |
| **4. Combo 3 Toques Infinito** | Sambista + Malandro + Bola Clássica | *Amortecimento de Espuma*, *Levantamento de Letra*, *Sola Estrelada* | *Bola de Ouro*, *Tabela de Calçadão*, *Samba Sincronizado* |

### Regras de Empilhamento e Caps de Segurança (Anti-Quebra da Física `120 Hz`)
Para evitar que combos extremos de artefatos quebrem a jogabilidade ou a leitura da tela:
* **`move_speed_mult`:** Clamp global entre `0.55` (sob *slow* máximo) e `1.45` (`8,41 m/s`).
* **`perfect_window_mult`:** Clamp global entre `0.75` e `1.65` (teto de `±107 ms` — nunca vira acerto automático sem timing).
* **Velocidade final da bola:** Teto absoluto de `24,0 m/s` em ataques normais e `28,0 m/s` em *Jogadas de Placa* (garantindo que o *Swept CCD* a `120 Hz` e o tempo mínimo de reação permaneçam justos).
* **Cooldown mínimo do Peixinho:** Nunca abaixo de `0,45 s` (exceto reset instantâneo por evento como *Mate Gelado com Limão*).
* **`extra_sand_bounce_count`:** Máximo de `1` quique extra por set (não empilha infinitamente).

---

## 9. Schema Base JSON (Pronto para Protótipo — Etapa 7)

```json
{
  "archetypes": [
    {
      "id": "malandro_orla",
      "name": "Malandro da Orla",
      "unlock_cost_stars": 0,
      "modifiers": { "move_speed_mult": 1.06, "magnus_mult": 1.30, "perfect_window_mult": 1.0 },
      "special": { "id": "letra_enganosa", "cooldown_s": 10.0, "post_net_delay_ms": 120, "lateral_shift_m": 1.8 }
    }
  ],
  "super_moves": [
    {
      "id": "shark_attack_meteoro",
      "ginga_cost": 100,
      "speed_mult": 1.45,
      "hitstop_ms": 180,
      "crater_radius_m": 1.6,
      "crater_duration_s": 6.0,
      "crater_slow_mult": 0.60,
      "heroic_defense_ginga_bonus": 25
    }
  ],
  "safety_caps": {
    "move_speed_mult_min": 0.55,
    "move_speed_mult_max": 1.45,
    "perfect_window_mult_max": 1.65,
    "ball_max_speed_normal_m_s": 24.0,
    "ball_max_speed_super_m_s": 28.0,
    "peixinho_min_cooldown_s": 0.45,
    "max_extra_sand_bounce_per_set": 1
  }
}
```
