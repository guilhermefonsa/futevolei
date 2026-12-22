# Etapa 7 — Decisões Técnicas, Engine (Unity C#) & Escopo do Vertical Slice (MVP)

> **Status:** Especificação v1.0 (Aprovada via alinhamento interativo)  
> **Dependências:** Todas as especificações anteriores (`01` a `06`) e [STITCH_DESIGN.md](../STITCH_DESIGN.md)

---

## 1. Decisões Travadas da Etapa 7

| Pilar | Decisão | Justificativa Técnica |
| :--- | :--- | :--- |
| **Engine & Linguagem** | **Unity (C# — URP)** | Ecossistema maduro para PC/Steam e Consoles, câmera 2.5D inclinada com sprites 2D estilizados (estilo *Don't Starve*/*Hades*), e fácil separação de um núcleo C# puro determinístico para Rollback Netcode. |
| **Escopo do Vertical Slice (MVP #1)** | **Fatia Jogável Enxuta (*Core Feel*)** | Validar primeiro se o loop **Tempo de Bola + 3 Toques + Shark Attack Meteoro + Bênção** é genuinamente viciante antes de produzir 4 biomas, 4 chefes e 30+ itens. |
| **Arte no Protótipo** | **Greybox Estilizado (Paleta oficial Stitch)** | Foco total em leitura espacial (sombra, Anel de Timing, *hitstop*, partículas, áudio) usando `#151120`, `#ff5e3a`, `#e5c278` e `#84d2e4`; arte final ilustrada entra após aprovação no *Fun Test*. |

---

## 2. Arquitetura em Unity (Separação Simulação vs. Apresentação)

Para suportar **simulação determinística a `120 Hz`** (Etapa 1) e **Rollback Netcode P2P** (Etapa 5) sem depender do *PhysX* (não-determinístico) do Unity, o projeto divide-se estritamente em **2 camadas**:

```mermaid
flowchart LR
    subgraph CORE["Camada 1: GingaCore (C# Puro — Sem UnityEngine)"]
        SIM["Simulação 120 Hz (RK4 / Fixed-Point)"]
        RULES["Regras 3 Toques, Placar & Barra de Ginga"]
        AI["FSM Parceiro IA & Fair Perception (20 Hz)"]
        STATE["WorldState Struct (Snapshot / Rollback)"]
        SIM <--> RULES
        SIM <--> AI
        SIM <--> STATE
    end

    subgraph UNITY["Camada 2: Unity Presentation (MonoBehaviours / URP)"]
        INPUT["Unity Input System (Gamepad + Teclado)"]
        VIEW["Câmera 2.5D, Sprites, Sombra & Anel de Timing"]
        VFX["Hitstop, Screen Shake, Partículas & FMOD/Audio"]
        NET["Steamworks Relay + Rollback Runner"]
    end

    INPUT --> NET
    NET --> SIM
    STATE --> VIEW
    STATE --> VFX
```

### Pilares da Arquitetura Unity
* **Assembly Definition Isolada (`Ginga.Core.asmdef`):** Zero referência a `UnityEngine`. Toda física da bola, colisões (quadra/rede/fita/crateras), janelas de timing (`±65 / ±165 / ±280 ms`) e FSM da IA rodam em C# puro, permitindo **testes unitários determinísticos (`NUnit`)** em milissegundos no CI sem abrir o Editor!
* **Snapshot & Rollback:** Todo o estado da partida vive em um `struct WorldState` serializável (`< 4 KB`), permitindo salvar os últimos `16` frames em *ring buffer* e re-simular instantaneamente no Online (Etapa 5).
* **Pipeline Data-Driven (JSON + ScriptableObjects):**
  * Os schemas JSON definidos nas Etapas `01` a `06` residem em `Assets/Data/Configs/*.json` (versionados em Git para diffs legíveis de balanceamento) e são carregados na inicialização (com gerador opcional de `ScriptableObjects` para edição visual no Inspector).
* **Stack de Pacotes Recomendada (Unity LTS + URP):**
  * **Input:** `Unity Input System` (suporte nativo a múltiplos gamepads, teclado dividido e remapeamento).
  * **Steam & Rede:** `Facepunch.Steamworks` ou `Steamworks.NET` (Steam Networking Sockets Relay, Lobbies, Convites, Remote Play Together, Steam Cloud).
  * **Áudio Dinâmico:** `FMOD Studio` (ideal para as 4 camadas sincronizadas de percussão/samba-rock da Etapa 6) ou `Unity AudioMixer` no Vertical Slice inicial.
  * **Localização:** `Unity Localization Package` (`pt-BR` e `en-US`).

---

## 3. Estrutura de Pastas Proposta (Repositório Unity)

```text
futevolei/
├── docs/
│   ├── GDD.md                        # Índice mestre
│   ├── STITCH_DESIGN.md              # Telas e Design System no Stitch
│   └── specs/                        # Especificações 01 a 07
└── unity/                            # (Criado ao iniciar o protótipo)
    ├── Assets/
    │   ├── Data/Configs/             # JSONs de física, personagens, itens, biomas, IA
    │   ├── Scripts/
    │   │   ├── Core/                 # Ginga.Core.asmdef (C# puro 120 Hz)
    │   │   ├── Presentation/         # Câmera 2.5D, Anel de Timing, VFX, HUD
    │   │   ├── Network/              # Steam Relay + Rollback Wrapper
    │   │   └── UI/                   # Menus, 2 Cursores Co-op, Acessibilidade
    │   ├── Art/Greybox/              # Materiais e sprites placeholder (Paleta Stitch)
    │   └── Audio/                    # SFX de timing + loop base de percussão
    └── Tests/CoreTests/              # Testes unitários NUnit (determinismo, RK4, regras)
```

---

## 4. Escopo Fechado do Vertical Slice (MVP Jogável #1 — "Core Feel")

**Objetivo:** Provar em **2 a 4 semanas** de desenvolvimento que o *tempo de bola + 3 toques + caos arcade* é viciante o suficiente para justificar a produção completa.

### O que ENTRA no Vertical Slice
1. **Quadra 2.5D (*Manhã na Orla* — Greybox Estilizado):** Câmera inclinada, rede vertical (`16,0 × 9,0 m`), sombra dinâmica da bola e **Anel de Timing** (`±65 / ±165 / ±280 ms`).
2. **Física `120 Hz` + Regras do Arcade Híbrido:** Saque, 3 toques, bola na fita valendo, set até `7` pontos (*vai-a-dois*, teto `9`), *Peixinho* com *input buffer* e *coyote time*.
3. **Modos de Teste:** `1P + Parceiro IA` (com pings *"Sobe!"* / *"Solta!"*) e `2P Co-op Local` (2 controles ou teclado dividido) contra 1 dupla inimiga (perfil Bioma 1).
4. **2 Arquétipos Jogáveis:** **Malandro da Orla** (*Letra Enganosa*) e **Capoeirista** (*Meia-Lua Aérea*).
5. **1 Jogada de Placa Completa:** **Shark Attack Meteoro** (custo `100` Ginga, *hitstop* `180 ms`, cratera na areia `6 s`, e **Defesa Heroica** dando `+25` Ginga).
6. **1 Mini-Loop Roguelite:** Ao vencer o set, abre a tela de **Escolha de Bênção (1 de 3)** com 4 Bênçãos reais implementadas (*Peito de Aço*, *Levantamento de Letra*, *Chapa Vulcânica*, *Peixinho Foguete*) + botão **"Jogar Próximo Set com a Build"** para sentir a evolução imediata!
7. **Juice & Feedback Essencial:** *Hitstop*, *screen shake* ajustável, partículas de areia e 5 SFX provisórios (toque ruim/bom/perfeito, apito, impacto de meteoro).

### O que FICA DE FORA do Vertical Slice (Marcos Posteriores)
* Multiplayer Online / Steam Relay (entra no **Marco 2** após o *Core Feel* local estar validado — mas a separação `Ginga.Core` já nasce pronta para ele!).
* Biomas 2, 3 e 4, os 4 Chefes, *Desafio da Altinha*, *Barraca do Ambulante* e *Calçadão* (entram no **Marco 2 — Bioma 1 Completo** e **Marco 3 — Conteúdo v1.0**).
* Modo PvP 2v2 *Draft de Orla* (**Fase 2 / Marco 4**).
* Arte final ilustrada e trilha FMOD completa (**Marco 3+**).

---

## 5. Critérios de Validação do Vertical Slice ("Fun Test Gate")

O Vertical Slice só é considerado aprovado para avançar ao Marco 2 quando atingir **todos** os critérios abaixo em sessões de playtest (solo e 2P no sofá):

- [ ] **Leitura em 10 segundos:** Um testador novo entende onde a bola vai cair (sombra + Anel de Timing) sem precisar de explicação verbal.
- [ ] **Satisfação do 3º Toque:** Encadear *Recepção → Levantamento → Chapa/Shark Attack* gera reação espontânea de empolgação (*juice* claro).
- [ ] **Parceiro IA confiável:** No `1P + IA`, o parceiro não rouba bolas óbvias do jogador e responde imediatamente a *"Sobe!"* e *"Solta!"*.
- [ ] **Impacto perceptível da Bênção:** Escolher 1 de 3 Bênçãos após o set muda visivelmente o ritmo ou a estratégia do set seguinte.
- [ ] **Determinismo comprovado:** Rodar a mesma sequência de inputs `2x` no `CoreTests` produz exatamente a mesma posição final da bola (`erro == 0`).

---

## 6. Roadmap Macro até o Lançamento

| Marco | Escopo Principal | Meta |
| :--- | :--- | :--- |
| **Marco 1 — Vertical Slice** | Core `120 Hz`, 2 arquétipos, 1P+IA / 2P Local, *Shark Attack*, 1 ciclo de Bênção (Greybox). | Passar no *Fun Test Gate*. |
| **Marco 2 — Demo Bioma 1** | Mapa da Orla, *Barraca do Ambulante*, *Desafio da Altinha*, 4 arquétipos, Boss *Zé & Bete*, Rollback P2P Online (Steam). | Playtest fechado na Steam + Steam Next Fest. |
| **Marco 3 — Conteúdo v1.0** | Biomas 2–4, 4 Chefes, catálogo completo (16 Bênçãos, 16 Artefatos, 6 Sinergias, 4 Bolas, Calçadão), arte ilustrada final e áudio FMOD. | Lançamento v1.0 (PC/Steam). |
| **Marco 4 — Expansão PvP** | Modo **Draft de Orla (2v2 PvP Local & Online)** + balanceamento competitivo e portas para Consoles. | Atualização pós-lançamento / Cross-play. |
