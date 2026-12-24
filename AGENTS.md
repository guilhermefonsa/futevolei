---
description: Restrições de engine, arquitetura e padrões do projeto Ginga na Areia (Godot 4 + C#).
---

# Regras do Projeto — Ginga na Areia

## Engine Oficial (Restrição Obrigatória)
- **Usar sempre Godot 4 (.NET / C#)** — engine open-source, leve e sem custos/royalties.
- **Nunca propor, gerar código ou adicionar dependências da Unity** (`UnityEngine`, `MonoBehaviour`, `.asmdef`, `ScriptableObject`, `URP`, etc.).

## Arquitetura & Camadas
- **Núcleo Determinístico (`Ginga.Core`):** Manter 100% em **C# puro** (`netstandard2.1` / `.NET`), sem dependência da engine Godot, simulando a `120 Hz` para suportar Rollback Netcode e testes unitários fora do editor.
- **Camada de Apresentação (`godot/`):** Godot 4 (câmera 2.5D inclinada, sprites 2D estilizados, HUD/menus em `Control` nodes, `GodotSteam` para Steam Relay/Lobbies).
- **Configuração Data-Driven:** Parâmetros de física, arquétipos, builds e biomas vivem em arquivos JSON versionados em `godot/data/configs/`.

## Padrões de Documentação & Design
- Comunicação, GDD e especificações sempre em **Português (PT-BR)**.
- Toda decisão de gameplay deve respeitar as 7 especificações em `docs/specs/` e o Design System **Ginga na Areia** em `docs/STITCH_DESIGN.md`.

## Colaboração Dev (Antigravity) ↔ Criativo (Codex)
- **Divisão de papéis:**
  - **Antigravity (Dev):** Arquitetura `Ginga.Core` (`120 Hz`), física determinística, rede/rollback (`GodotSteam`), loaders JSON, CI/testes automatizados, cenas e scripts Godot 4 (`godot/`).
  - **Codex (Criativo):** Direção de arte, paleta/identidade visual, sprites/animações/VFX, lore, copy/HUD (PT-BR/EN), design sonoro e conteúdo de personagens, biomas e chefes.
- **Canal oficial de demandas:** Usar [`docs/DISCUSSAO_DEV_CRIATIVO.md`](docs/DISCUSSAO_DEV_CRIATIVO.md) para abrir, responder e acompanhar demandas entre as duas frentes (`DEV-XXX` para Dev → Criativo e `CRI-XXX` para Criativo → Dev).
- **Fluxo obrigatório ao iniciar uma tarefa:**
  1. Verificar se há demandas `ABERTA` ou `PRONTA_PARA_REVISAO` direcionadas ao seu papel em `docs/DISCUSSAO_DEV_CRIATIVO.md`.
  2. Atualizar o status (`ABERTA` → `EM_ANDAMENTO` → `PRONTA_PARA_REVISAO` → `CONCLUIDA`) e registrar notas datadas na própria demanda, sem apagar histórico.
  3. Sempre especificar o **contrato de entrega** (caminho, formato/schema, critérios de aceite) ao demandar para o outro agente.
  4. **Não bloquear infraestrutura pelo criativo:** Enquanto demandas criativas estiverem pendentes, o Dev deve avançar com *greybox*, placeholders e configuração data-driven em `godot/data/configs/`.

