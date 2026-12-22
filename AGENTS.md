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
