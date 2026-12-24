# Ginga na Areia — Futevôlei Roguelite

Jogo de **futevôlei arcade roguelite 2v2** em **3D Cel Shading Anime V2** (**Godot 4 — .NET / C#**), com câmera traseira ajustável em avaliação (`A/D/B/C` + `Auto`, mantendo lateral original para comparação), lúdico e inspirado na cultura brasileira praiana — combinando **tempo de bola**, **caos arcade estilo *Mario Strikers*** e **sinergias de dupla**.

## Continuidade entre agentes

1. Leia [AGENTS.md](AGENTS.md) e as demandas abertas ou em revisão em [Discussão Dev e Criativo](docs/DISCUSSAO_DEV_CRIATIVO.md). No Notion privado, procure **Ginga na Areia — Central do Projeto**, consulte o **Histórico de decisões e reuniões** e localize o cartão no **Quadro de produção** pelo ID GA ou título. Confira Material, Depende de e Aceite. Responsável indica quem age a seguir.
2. Na raiz, confira `git status --short --branch` e `git rev-parse HEAD`. Compare com a entrega recebida. Para conferir se um arquivo existe naquela revisão, use `git ls-tree -r --name-only HEAD -- caminho`. Identifique arquivos apenas locais e preserve edições alheias.
3. Codex prepara o briefing e valida a experiência. Guilherme aprova direção, escopo e marcos. Antigravity conduz engenharia, testes, builds e versionamento. O Notion registra decisões, o Git guarda especificações e código, e a build demonstra o que funciona. Se houver divergência, registre as duas fontes e continue apenas a parte independente até resolver a pendência.
4. Antes de devolver, releia o cartão, preserve atualizações de terceiros, registre o resumo abaixo e confira a gravação. Atualize Etapa e Responsável conforme o resultado. Sem acesso ao Notion, entregue o mesmo resumo na conversa e indique a sincronização pendente. Reutilize o cartão ao recuperar acesso.

### Vínculo entre Git e Notion

Use o ID DEV ou CRI da solicitação técnica nas notas do cartão e o ID GA ou título do cartão nas notas da solicitação. Preserve os IDs existentes. Registre caminho, formato, aceite e resposta datada no Git, sem expor links privados. Uma demanda técnica concluída pode integrar um cartão que ainda aguarda validação de produto. Registre essa diferença nos dois locais.

### Resumo para retomada

- Cartão, ID DEV/CRI quando aplicável, data UTC, autor, etapa e próximo responsável
- Decisão ou briefing de origem, dependências e critérios de aceite
- Branch, commit ou alterações locais, arquivos e build disponível
- Como reproduzir, resultado por critério, evidências e testes pendentes
- Bloqueio, impacto nas especificações e próxima ação concreta

Para alterações na simulação, execute na raiz `dotnet run --project godot/tests/CoreTests/Ginga.Core.Tests.csproj`. Valide câmera, controles e leitura visual na build do Godot e registre o modo de jogo testado.

## Documentação de Game Design
- **[Game Design Document — Índice Mestre](docs/GDD.md)**
- **[Design no Google Stitch](docs/STITCH_DESIGN.md)** — Design System **Ginga na Areia** e as 6 telas principais.

### Especificações Detalhadas (`docs/specs/`)
1. [Core Gameplay, Física 2.5D & Tempo de Bola](docs/specs/01-core-gameplay-fisica.md)
2. [Arquétipos, Jogadas de Placa & Sistema de Builds](docs/specs/02-personagens-itens-builds.md)
3. [Estrutura da Run, Economia, Biomas & Chefes](docs/specs/03-run-biomas-chefes.md)
4. [Inteligência Artificial (Parceiro IA & Adversários)](docs/specs/04-ia-parceiro-inimigos.md)
5. [Multiplayer Local, Online (2v2) & Modo PvP "Draft de Orla"](docs/specs/05-multiplayer-pvp.md)
6. [UX, Fluxo de Telas, Áudio & Acessibilidade](docs/specs/06-ux-audio-acessibilidade.md)
7. [Decisões Técnicas, Engine (Godot 4 .NET / C#) + GodotSteam & Escopo do Vertical Slice (MVP)](docs/specs/07-arquitetura-mvp.md)
