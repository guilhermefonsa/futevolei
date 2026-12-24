# Game Design Document (GDD) — *Ginga na Areia*

> **Status:** Especificação Completa v1.0 (Todas as 7 Etapas Concluídas — Vertical Slice em Godot 4 (.NET / C#))  
> **Gênero:** Futevôlei Arcade / Roguelite 2v2  
> **Plataforma-Alvo:** PC (Steam — Gamepad + Teclado), com portas abertas para Consoles  
> **Modos:** Single-Player (`1P + IA`), Co-op Local & Online (`2P vs. IA`) e PvP 2v2 *Draft de Orla* *(Fase 2)*  
> **Referências:** *Hades*, *Don't Starve*, *Moonlighter*, *Mario Strikers*, *Windjammers*, *Rounds*

---

## 1. Visão Executiva (Elevator Pitch)

**Ginga na Areia** é um jogo de **futevôlei arcade roguelite 2v2** em **3D Cel Shading Anime V2** (dois tons, contornos ameixa `#151120`, pele fosca), lúdico e inspirado na **cultura brasileira praiana**. Em **câmera traseira ajustável em avaliação** (`A/D/B/C` + `Auto`, preservando a vista lateral inclinada como referência de teste), você e seu parceiro (local, online ou IA) atravessam o **Circuito da Orla** em runs de `20–25 min`. O **tempo de bola** (Anel de Timing + cadeia de 3 toques) carrega **Jogadas de Placa** caóticas estilo *Mario Strikers*, enquanto Bênçãos (4 slots estilo *Hades*), Artefatos praianos e Sinergias 2P transformam cada partida.

---

## 2. Índice Mestre de Especificações (`docs/specs/`)

| Etapa | Documento | O que Define |
| :-: | :--- | :--- |
| **01** | [01-core-gameplay-fisica.md](specs/01-core-gameplay-fisica.md) | Quadra 2.5D (`16 × 9 m`), física determinística `120 Hz`, Anel de Timing (`±65/±165/±280 ms`), Regra dos 3 Toques, Barra de Ginga, sets de 7 pontos (teto 9) e controles PC/console. |
| **02** | [02-personagens-itens-builds.md](specs/02-personagens-itens-builds.md) | 6 Arquétipos (4 iniciais + 2 desbloqueáveis), 4 Jogadas de Placa + *Defesa Heroica*, 16 Bênçãos (4 slots), 16 Artefatos (4 raridades), 6 Sinergias 2P, 4 Bolas e *caps* de segurança. |
| **03** | [03-run-biomas-chefes.md](specs/03-run-biomas-chefes.md) | Grafo procedural (5 colunas/bioma), 3 Águas de Coco (revanche imediata), cofre compartilhado de Tampinhas, Barraca do Ambulante, Desafio da Altinha, 4 Biomas e 4 Duplas Chefes (Md3 sets de 5). |
| **04** | [04-ia-parceiro-inimigos.md](specs/04-ia-parceiro-inimigos.md) | FSM do Parceiro IA, arbitragem "quem vai na bola", pings *"Sobe!"* / *"Solta!"* (sem gastar Ginga sozinho), *Cegueira Justa* dos inimigos e escalada de dificuldade (Biomas 1–4). |
| **05** | [05-multiplayer-pvp.md](specs/05-multiplayer-pvp.md) | Co-op Local com 2 cursores simultâneos, Online **Steam Relay P2P + Rollback Netcode (`120 Hz`)**, reconexão com IA e Modo PvP 2v2 **Draft de Orla** (Md5 sets de 5 estilo *Rounds*). |
| **06** | [06-ux-audio-acessibilidade.md](specs/06-ux-audio-acessibilidade.md) | Fluxo de 11 telas (6 do Stitch + 5 complementares), Treino de 60s com o *Zé do Isopor*, trilha brasileira dinâmica em 4 camadas + locução PT-BR/EN, acessibilidade e **Modo Brisa**. |
| **07** | [07-arquitetura-mvp.md](specs/07-arquitetura-mvp.md) | Arquitetura **Godot 4 (.NET / C#) + GodotSteam** separando `Ginga.Core` (`120 Hz` puro) da camada visual, pipeline data-driven JSON, escopo do **Vertical Slice (Greybox Estilizado)** e critérios do *Fun Test*. |

---

## 3. Design Visual & Protótipo de Telas (Google Stitch)

* **[STITCH_DESIGN.md](STITCH_DESIGN.md)** — Projeto Stitch `16526568662730245937`, Design System **Ginga na Areia** (`#151120`, `#ff5e3a`, `#e5c278`, `#84d2e4`) e as 6 telas principais geradas.

---

## 4. Próximo Passo: Iniciar o Marco 1 (Vertical Slice)

Todas as decisões de design e arquitetura estão fechadas. O próximo passo técnico é evoluir o projeto Godot 4 (`godot/`) seguindo [07-arquitetura-mvp.md](specs/07-arquitetura-mvp.md), começando pelo núcleo determinístico `Ginga.Core` (`120 Hz`) e os testes unitários de física/regras.
