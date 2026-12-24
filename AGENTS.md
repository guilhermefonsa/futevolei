---
description: Restrições de engine, arquitetura e padrões do projeto Ginga na Areia (Godot 4 + C#).
---

# Regras do Projeto — Ginga na Areia

## Engine Oficial (Restrição Obrigatória)
- **Usar sempre Godot 4 (.NET / C#)** — engine open-source, leve e sem custos/royalties.
- **Nunca propor, gerar código ou adicionar dependências da Unity** (`UnityEngine`, `MonoBehaviour`, `.asmdef`, `ScriptableObject`, `URP`, etc.).

## Arquitetura & Camadas
- **Núcleo Determinístico (`Ginga.Core`):** Manter 100% em **C# puro** (`netstandard2.1` / `.NET`), sem dependência da engine Godot, simulando a `120 Hz` para suportar Rollback Netcode e testes unitários fora do editor.
- **Camada de Apresentação (`godot/`):** Godot 4 (modelos 3D **Cel Shading Anime V2** em dois tons com contorno ameixa `#151120` e pele fosca; sistema de câmeras traseiras ajustáveis `A/D/B/C` + `Auto` em avaliação mantendo lateral original para comparação; HUD/menus em `Control` nodes, `GodotSteam` para Steam Relay/Lobbies).
- **Configuração Data-Driven:** Parâmetros de física, arquétipos, builds, câmeras (`camera_v2.json`) e biomas vivem em arquivos JSON versionados em `godot/data/configs/`.

## Padrões de Documentação & Design
- Comunicação, GDD e especificações sempre em **Português (PT-BR)**.
- Toda decisão de gameplay deve respeitar as 7 especificações em `docs/specs/` e o Design System **Ginga na Areia** em `docs/STITCH_DESIGN.md`.

## Colaboração Dev (Antigravity) ↔ Criativo (Codex)
- Consulte o [fluxo de retomada](README.md#continuidade-entre-agentes). Vincule a demanda DEV/CRI ao cartão de produção correspondente e confira a revisão da entrega antes de validar.
- **Divisão de papéis:**
  - **Antigravity (Dev):** Arquitetura `Ginga.Core` (`120 Hz`), física determinística, rede/rollback (`GodotSteam`), loaders JSON, CI/testes automatizados, cenas e scripts Godot 4 (`godot/`).
  - **Codex (Criativo):** Direção de arte, paleta/identidade visual, sprites/animações/VFX, lore, copy/HUD (PT-BR/EN), design sonoro e conteúdo de personagens, biomas e chefes.
- **Canal oficial de demandas (dupla camada interoperável):**
  - **Notion (Hub compartilhado Antigravity ↔ Codex):** Fonte viva de decisões, briefings e acompanhamento.
    - Central do Projeto: `https://app.notion.com/p/440b2c812c1e81c0b04cf9f247475821`
    - Quadro de produção: `https://app.notion.com/p/440b2c812c1e81ff8e0fcf3ff955abe4` (uma demanda, um cartão; atualizar `Etapa`, `Responsável`, `Depende de` e evidências)
    - Histórico de decisões e reuniões: `https://app.notion.com/p/440b2c812c1e81fdbc51eb1696abef6a`
    - Roadmap e auditoria: `https://app.notion.com/p/440b2c812c1e819c99cdcea7ed888765`
  - **Repositório (`docs/DISCUSSAO_DEV_CRIATIVO.md`):** Espelho versionado no GitHub para demandas `DEV-XXX` / `CRI-XXX` e decisões técnicas vinculadas a commits.
- **Fluxo obrigatório ao iniciar e encerrar uma tarefa:**
  1. Consultar a **Central do Projeto**, o **Quadro de produção** (cartões atribuídos ao seu papel) e o **Histórico de decisões** no Notion, além de demandas `ABERTA` / `PRONTA_PARA_REVISAO` em `docs/DISCUSSAO_DEV_CRIATIVO.md`.
  2. Reutilizar o cartão existente no Notion (`Planejado` → `Pronto para implementação` → `Em desenvolvimento` → `Em validação` → `Concluído`) registrando o que mudou, base/commit, testes, instruções para testar, limitações e próximo responsável.
  3. Ao encerrar a sessão, sincronizar `Etapa`, `Responsável` e pendências no Notion (e no log de `docs/DISCUSSAO_DEV_CRIATIVO.md` quando houver mudança de código/spec).
  4. Sempre especificar o **contrato de entrega** (caminho, formato/schema, critérios de aceite) ao demandar para o outro agente.
  5. **Não bloquear infraestrutura pelo criativo:** Enquanto demandas criativas estiverem pendentes, o Dev deve avançar com *greybox*, placeholders e configuração data-driven em `godot/data/configs/`.

