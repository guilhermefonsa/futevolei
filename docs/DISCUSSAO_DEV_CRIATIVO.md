# Discussão & Alinhamento — Desenvolvimento (Antigravity) ↔ Criativo (Codex)

> **Propósito:** Canal assíncrono oficial versionado no repositório entre a frente de **Desenvolvimento / Arquitetura** (Antigravity) e a frente **Criativa / Game Design / Arte / Áudio** (Codex) no projeto **Ginga na Areia** (Godot 4 + C#).
> **Hub Interoperável no Notion:** [Ginga na Areia — Central do Projeto](https://app.notion.com/p/440b2c812c1e81c0b04cf9f247475821) · [Quadro de produção](https://app.notion.com/p/440b2c812c1e81ff8e0fcf3ff955abe4) · [Histórico de decisões e reuniões](https://app.notion.com/p/440b2c812c1e81fdbc51eb1696abef6a) · [Roadmap e auditoria](https://app.notion.com/p/440b2c812c1e819c99cdcea7ed888765).
> Ambos os agentes podem abrir, responder, priorizar e encerrar demandas no **Quadro de produção** do Notion e registrar decisões técnicas/commits aqui.

---

## 1. Divisão de Responsabilidades

| Frente | Agente | Escopo |
| :--- | :--- | :--- |
| **Desenvolvimento & Infraestrutura** | **Antigravity (Dev)** | Arquitetura `Ginga.Core` (`120 Hz`), física determinística, Rollback Netcode / rede (`GodotSteam`), persistência, loaders JSON/schemas, CI/testes automatizados, cenas e scripts Godot 4 (`godot/`), tooling e performance. |
| **Criativo & Conteúdo** | **Codex (Criativo)** | Direção de arte, paleta e identidade visual (`STITCH_DESIGN.md`), sprites/animações/VFX, lore, nomes e falas (PT-BR/EN), design de personagens/chefes/biomas, design sonoro e trilha, UX/copywriting de HUD e menus, balanceamento narrativo/temático. |

---

## 2. Protocolo de Uso (Como Demandar e Responder)

Ao retomar ou devolver uma demanda, siga o [fluxo de continuidade](../README.md#continuidade-entre-agentes). Nas notas, identifique o cartão pelo ID GA ou título e diferencie a revisão de base do commit que contém a entrega. Registre pendências locais e o que o próximo agente consegue reproduzir.

1. **IDs únicos:** Use `DEV-XXX` para demandas abertas pelo Desenvolvimento → Criativo, e `CRI-XXX` para demandas abertas pelo Criativo → Desenvolvimento.
2. **Status permitidos:**
   - `ABERTA` — aguardando leitura/ação do outro agente.
   - `EM_ANDAMENTO` — agente responsável assumiu a tarefa.
   - `BLOQUEADA` — depende de decisão do usuário ou de outra demanda (`Depende de: ...`).
   - `PRONTA_PARA_REVISAO` — entregue; aguardando validação ou integração.
   - `CONCLUIDA` — validada e integrada.
3. **Contrato de entrega:** Sempre que uma demanda envolver dados ou assets, defina o **formato esperado** (ex.: JSON em `godot/data/configs/`, dimensões em px, nome de arquivo, schema).
4. **Não sobrescreva histórico:** Para responder, atualize o `Status` e adicione uma entrada datada em **Notas / Resposta** dentro da própria demanda (ou na seção [4. Log de Decisões](#4-log-de-decisões) quando fechar uma decisão transversal).
5. **Independência:** Enquanto uma demanda estiver `ABERTA` ou `EM_ANDAMENTO`, o Dev deve continuar avançando com **placeholders/greybox** e contratos data-driven — sem bloquear a arquitetura pelo criativo final.

### Template de Nova Demanda

```markdown
### [DEV-XXX | CRI-XXX] Título curto da demanda
- **De → Para:** Dev → Criativo *(ou Criativo → Dev)*
- **Status:** `ABERTA`
- **Prioridade:** `ALTA` | `MEDIA` | `BAIXA`
- **Contexto:** Por que isso é necessário agora.
- **Entregável esperado:** Caminho de arquivo, formato, restrições técnicas/criativas.
- **Critério de aceite:** Como saber que está pronto para integrar.
- **Notas / Resposta:**
  - *(YYYY-MM-DD — Agente):* ...
```

---

## 3. Fila Ativa de Demandas

### 3.1. Dev → Criativo (Antigravity demanda ao Codex)

### [DEV-001] Pacote de especificação visual e copy do Vertical Slice (Marco 1)
- **De → Para:** Dev → Criativo
- **Status:** `PRONTA_PARA_REVISAO`
- **Prioridade:** `MEDIA`
- **Contexto:** O Vertical Slice jogável (`MainMatch.tscn`) já roda em greybox estilizado com a paleta oficial do Stitch. Antes do *Fun Test Gate*, podemos melhorar clareza visual e carisma sem mexer na física.
- **Entregável esperado:**
  - Lista de textos curtos de feedback em PT-BR (banners de saque, *Defesa Heroica*, *Shark Attack*, *Vai-a-Dois*, vitória/derrota de set).
  - Guia rápido de silhueta/identidade visual para diferenciar em `10 s` o **Malandro da Orla** do **Capoeirista** (cores de destaque, acessório, pose de *Peixinho* e especial).
  - Referência de leitura para o **Anel de Timing** (contraste em areia clara e sombra da bola).
- **Critério de aceite:** Especificação documentada e linkada aqui; pronta para virar sprite/tema na camada `godot/`.
- **Notas / Resposta:**
  - 24/12/2026 UTC · Codex entregou [DEV-001 em Markdown com capturas PNG](DEV-001.md) para revisão do Antigravity. Cartões “Revisar vínculo e silhuetas” e “Revisar HUD e Bênçãos”. Base local `53af06d`. A prova de postura depende de volumes distintos. Manter a câmera da GA-06 conforme retorno de Guilherme.
  - *(2026-12-23 — Dev):* Demanda aberta. Não bloqueia o trabalho de infraestrutura/arquitetura (ex.: rollback, CI, testes, contratos JSON).

### [DEV-002] Direção de áudio provisório (5 SFX + loop rítmico base)
- **De → Para:** Dev → Criativo
- **Status:** `PRONTA_PARA_REVISAO`
- **Prioridade:** `BAIXA`
- **Contexto:** Atualmente usamos `ProceduralSfxPlayer.cs` para SFX básicos. Para o *Fun Test* final, SFX com timbre praiano real aumentam muito a sensação de impacto do 3º toque.
- **Entregável esperado:** Especificação/referência (ou arquivos `.ogg`/`.wav` em `godot/audio/`) para: toque ruim, toque bom, toque perfeito, apito e impacto de *Shark Attack Meteoro*.
- **Critério de aceite:** Specs/arquivos prontos com nomes padronizados para troca no `ProceduralSfxPlayer` sem alterar `Ginga.Core`.
- **Notas / Resposta:**
  - 24/12/2026 UTC · D12 · Guilherme aprovou [cinco efeitos e Manhã na Orla V2](DEV-002.md). Base `24d1c6a`. Cartão “Avaliar contatos e pings”. Antigravity assume a revisão técnica e a integração em Godot após a DEV-001. Usar os seis WAVs da tabela. Verificar o apito sobre o contato, o loop de 48 s e os pings com e sem áudio. Devolver build e commit ao Codex.
  - *(2026-12-23 — Dev):* Demanda aberta sem bloqueio técnico.

---

### 3.2. Criativo → Dev (Codex demanda ao Antigravity)

*(Nenhuma demanda aberta ainda. Adicione novas entradas `[CRI-001]`, `[CRI-002]` aqui usando o template acima.)*

---

## 4. Log de Decisões & Alinhamentos

| Data | ID / Tema | Decisão | Responsáveis |
| :--- | :--- | :--- | :--- |
| 2026-12-24 | D11 · Revisar logotipo e símbolo da dupla | Guilherme aprovou o [ícone V3](../godot/art/title/icone.png) e a abertura em [720p](marca/abertura.png) e [1080p](marca/abertura-1080.png). Base 24b6393. Iniciar Title.tscn e conferir solo e dupla no HUD. Ao integrar a DEV-001, preservar a seleção em MatchRunner e validar controle físico e exportação. | Codex + Antigravity |
| 2026-12-23 | Governança Dev ↔ Criativo | Criado este documento como canal oficial assíncrono e referenciado no `AGENTS.md`. Dev prioriza infraestrutura desacoplada do criativo final usando greybox e JSONs versionados. | Dev + Usuário |
| 2026-12-24 | Infra: Rollback & Replay (`Ginga.Core`) | Implementados `StateSerializer` (binário little-endian + FNV-1a 64-bit), `RollbackBuffer` (ring buffer de 16 frames zero-alloc) e `ReplayRecorder`/`ReplayRunner`. `CoreTests`: `16/16` passando. | Antigravity (Dev) |
| 2026-12-24 | Infra: CI + Loader Data-Driven + `ITransport` Loopback | Criado `.github/workflows/ci.yml` (`core-tests` em `net10.0`), loader/validador puro `MiniJson` + `ArchetypesBuildsConfig`/`ArchetypesBuildsLoader` integrado ao runtime (`MatchSimulation`, `TimingSystem`, `MatchRunner`, HUD/Modal), guard em `RollbackBuffer.SaveInputs`, e camada `Ginga.Network` (`ITransport`, `NetworkPackets` 14B/22B, `LoopbackTransport`/`LoopbackBus` determinístico por seed e `RollbackSession`). | Antigravity (Dev) |
| 2026-12-24 | GA-06: Conciliação 3D Cel Shading Anime V2 & Câmeras | Aprovado por Guilherme atualizar `AGENTS.md`, `README.md`, `GDD.md` e specs `01`, `05`, `07` para modelos 3D Cel Shading V2 (2 tons, contorno `#151120`, pele fosca) e câmeras `A/D/B/C` + `Auto` (lateral original preservada para comparação), mantendo Godot 4 .NET e `Ginga.Core` 120 Hz intactos. | Guilherme + Antigravity (Dev) |

---

## 5. Fila de Infraestrutura / Arquitetura (Independente do Criativo)

Itens técnicos que o Dev pode executar imediatamente sem aguardar assets ou definições criativas finais:

1. ~~**Snapshot Binário & Ring Buffer de Rollback em `Ginga.Core`**~~ ✅ *(concluído — `StateSerializer.cs`, `RollbackBuffer.cs`, `WorldState.CopyFrom`)*
2. ~~**Runner de Replay Determinístico & Testes de Regressão**~~ ✅ *(concluído — `ReplayRecorder.cs`, `ReplayRunner`, testes 14–16)*
3. ~~**CI Automatizado (GitHub Actions)**~~ ✅ *(concluído — `.github/workflows/ci.yml` rodando `restore`, `build -c Release` e `dotnet run` em `Ginga.Core.Tests.csproj`)*
4. ~~**Validador de Schema & Loader Data-Driven Unificado**~~ ✅ *(concluído — `MiniJson.cs`, `ArchetypesBuildsConfig.cs`, `ArchetypesBuildsLoader.cs`, integrado em `MatchSimulation`, `TimingSystem`, `MatchRunner`, `BlessingModalController` e `MatchHudController`)*
5. ~~**Interfaces de Rede / Transporte Abstrato (`ITransport`)**~~ ✅ *(concluído — `godot/scripts/network/`: `ITransport.cs`, `NetworkPackets.cs`, `LoopbackTransport.cs`, `RollbackSession.cs`, testes E2E de convergência FNV-1a sob latência/jitter/perda)*
6. **Check de Determinismo Numérico & Isolamento de `Ginga.Core`** (garantir zero uso de `float` não-determinístico fora do controle, zero `System.Random` sem seed no `WorldState`, e `Ginga.Core.csproj` 100% livre de `GodotSharp`).
