# Etapa 5 — Multiplayer Local, Online (2v2) & Modo PvP "Draft de Orla"

> **Status:** Especificação v1.0 (Aprovada via alinhamento interativo)  
> **Dependências:** [01-core-gameplay-fisica.md](01-core-gameplay-fisica.md) (`fixed_step_hz: 120`, estados finitos da bola), [02-personagens-itens-builds.md](02-personagens-itens-builds.md) (Bênçãos, Artefatos, Sinergias 2P) e [03-run-biomas-chefes.md](03-run-biomas-chefes.md) (cofre compartilhado)

---

## 1. Decisões Travadas da Etapa 5

| Pilar | Decisão | Benefício Principal |
| :--- | :--- | :--- |
| **UX Co-op Local (Sofá)** | **Seleção simultânea com 2 cursores** (`P1` Coral `#ff5e3a`, `P2` Turquesa `#84d2e4`) em *O Calçadão*, *Mapa da Orla*, *Bênçãos* e *Barraca do Ambulante*. | Mantém o ritmo ágil sem filas de turno entre amigos. |
| **Arquitetura Online (PC/Steam)** | **P2P via Steam Networking Sockets (Relay) + Rollback Netcode** sobre a simulação determinística de `120 Hz`. | Custo zero de servidores dedicados, proteção de IP via Relay e resposta instantânea no Anel de Timing. |
| **Modo PvP 2v2 (*Draft de Orla*)** | **Melhor de 5 sets curtos (`5 pontos`, teto `7`)** com **Draft estilo *Rounds*** entre sets (dupla que perdeu o set escolhe primeiro). | Cria viradas épicas e alta rejogabilidade competitiva/caótica. |

---

## 2. Co-op Local (Mesma Tela — 2P + Steam Remote Play Together)

Tanto na vista lateral de referência quanto na câmera traseira 3D V2 (`A/D/B/C` + `Auto`), a tela é **compartilhada sem split-screen** — a proteção de enquadramento garante pés/cabeças da dupla, bola, sombra e anel visíveis em 2P. Suporta `2 Gamepads`, `1 Gamepad + 1 Teclado` ou `Teclado Dividido` (mapeado na Etapa 1), com conversão dos eixos de movimento conforme a orientação da câmera ativa antes de gravar o `InputFrame` (na traseira em `X` negativo: `(frente, -direita)`; na extremidade oposta: inversão de ambos os sinais; IA mantém eixos lógicos).

### Fluxo de Menus com 2 Cursores Simultâneos
* **O Calçadão (Seleção de Dupla):** P1 e P2 escolhem arquétipos simultaneamente nos cards esquerdo e direito; ambos precisam apertar **Pronto (`A`)** para iniciar a run. A escolha da **Bola da Run** aceita input de ambos (com voto visual).
* **Mapa da Orla (Circuito):** Ambos movem seus cursores sobre os nós; se apontarem para o mesmo nó e confirmarem, avança na hora. Se discordarem, um timer curto (`3 s`) de voto ou o voto do **Líder da Sala (P1)** desempata.
* **Escolha de Bênçãos (1 de 3):**
  * **Layout Co-op:** A tela divide-se em **2 colunas compactas** (Esquerda = 3 cartas do P1; Direita = 3 cartas do P2) — ambos escolhem ao mesmo tempo sem esperar um pelo outro!
  * *Nota de Alinhamento Stitch:* Prever variante Co-op da Tela 5 (`Escolha de Bênçãos`) na Etapa 6.
* **Barraca do Ambulante (Cofre Compartilhado):**
  * Ambos navegam livremente pela prateleira com seus cursores.
  * **Proteção Anti-Compra Dupla:** Itens individuais (como *Evolução de Bênção*) vão para quem comprou; Artefatos de equipe aplicam à dupla; há um *debounce* de `300 ms` ao clicar no mesmo slot para evitar gasto duplo acidental.
  * Só sai da Barraca quando **ambos** confirmam *"Pronto para a Orla"*.

---

## 3. Multiplayer Online (2P Co-op & 2v2 PvP)

### 3.1 Arquitetura de Rede: Steam Relay + Rollback Netcode
A física determinística de `120 Hz` definida na Etapa 1 foi projetada especificamente para **Rollback Netcode** (estilo *GGPO / Windjammers 2*):

| Parâmetro de Rede | Valor Alvo | Função |
| :--- | :---: | :--- |
| **Transporte** | Steam Networking Sockets (Relay P2P) | NAT traversal automático, sem expor IP do jogador, custo zero de servidor. |
| **Simulação Lógica** | `120 Hz` fixo (`Δt = 8,333 ms`), ponto flutuante determinístico / *fixed-point* | Garante que todas as máquinas cheguem exatamente à mesma posição da bola dado o mesmo input. |
| **Input Delay Base** | `1` a `2` frames (`8–16 ms`) — ajustável por ping | Absorve jitter mínimo sem rollback visível. |
| **Janela Máxima de Rollback** | `10` frames (`83 ms`, suportando até `~160 ms` RTT com conforto) | Re-simula instantaneamente se um toque/peixinho remoto chegar atrasado. |
| **Payload por Frame** | `< 16 bytes` (bitmask de botões + analógico quantizado em 8 bits) | Tráfego minúsculo (`~2 KB/s` por jogador). |
| **Sincronia de RNG** | PRNG determinístico com *seed* compartilhada no início da run/set | Garante que *hazards*, cartas da loja, curvas e *Bola Miragem* sejam 100% idênticos em todos os clientes. |

### 3.2 Lobbies, Convites & Reconexão
* **Criação de Sala:** Integração nativa com **Convite de Amigos Steam** + **Código de Sala de 5 caracteres** (ex.: `ORLA7`) para partidas privadas.
* **Combinações Suportadas (2v2):** Qualquer mistura de jogadores locais + remotos (ex.: `2 amigos no sofá` vs. `2 amigos online`, ou `4 jogadores online`, ou `2P Co-op Online` vs. IA).
* **Desconexão / Queda de Internet:**
  * **Em Co-op PvE:** Pausa de `15 s` aguardando reconexão automática; se não voltar, o **Parceiro IA** assume o personagem desconectado até o amigo reconectar (não mata a run!).
  * **Em PvP 2v2:** Pausa de `20 s` para reconexão; após isso, a dupla adversária pode escolher entre continuar contra IA substituta ou encerrar a partida como vitória técnica.

---

## 4. Modo PvP 2v2 — "Draft de Orla" (Fase 2)

Transforma toda a loucura roguelite do jogo em um **party/competitivo viciante estilo *Rounds* + *Mario Strikers***:

### 4.1 Regras da Partida
* **Formato:** **Melhor de 5 sets** (quem vencer `3` sets primeiro ganha o campeonato).
* **Pontuação por Set:** **`5 pontos`** (*vai-a-dois*, teto de **`7`**) — duração de `1,5 a 2 min` por set (`~8–10 min` a partida completa).
* **Seleção Inicial:** Ambas as duplas escolhem seus Arquétipos e votam no **Bioma** (ou *Aleatório* — cada set muda o Bioma se a opção *"Circuito Dinâmico"* estiver ativa!) e na **Bola**.

### 4.2 Mecânica do Draft entre Sets (Estilo *Rounds*)
Ao final de cada set (1→2, 2→3, 3→4, 4→5), abre-se a **Mesa de Draft** com **6 cartas abertas** (mistura de *Bênçãos*, *Artefatos* e *Jogadas de Placa*):
1. **Ordem de Escolha (Catch-Up Justo):**
   * A **Dupla Perdedora** do set escolhe primeiro (**1 carta para cada jogador**, total `2` cartas).
   * A **Dupla Vencedora** escolhe em seguida (**1 carta para a dupla** ou **1 carta por jogador** das restantes — *padrão recomendado:* 1 carta por jogador do pool restante, com a dupla perdedora escolhendo as 2 melhores primeiro!).
2. **Escalada de Raridade por Set:**
   * Após Set 1: Comuns e Raros.
   * Após Set 2: Raros e Épicos.
   * Após Set 3 e 4: Épicos, Lendários e **Sinergias 2P** (clímax caótico!).

### 4.3 Ajustes de Balanceamento Exclusivos do PvP
* **Itens de Economia PvE removidos do pool PvP:** *Pulseira de Fitinha do Bonfim* (`+Tampinhas`) e *Água de Coco* não aparecem no Draft PvP.
* **Protetor Solar FPS 1000 (Lendário):** Mantido (1 quique extra por set — cria momentos inesquecíveis de sofá!).
* **Espelhamento de Câmera:** No Online, ambos os times podem ativar a opção **"Sempre jogar na Esquerda"** (espelhando apenas a renderização local), enquanto no Local (sofá) Time A fica à Esquerda e Time B à Direita.

---

## 5. Schema Base JSON (Multiplayer & PvP — Etapa 7)

```json
{
  "netcode": {
    "transport": "steam_networking_sockets_relay",
    "model": "p2p_rollback",
    "sim_hz": 120,
    "default_input_delay_frames": 2,
    "max_rollback_frames": 10,
    "disconnect_grace_coop_s": 15,
    "disconnect_grace_pvp_s": 20,
    "ai_takeover_on_disconnect": true
  },
  "pvp_draft_orla": {
    "best_of_sets": 5,
    "points_per_set": 5,
    "point_cap": 7,
    "draft_pool_size": 6,
    "loser_picks_first": true,
    "picks_per_player_between_sets": 1,
    "excluded_pve_only_items": ["pulseira_bonfim", "agua_de_coco"]
  }
}
```
