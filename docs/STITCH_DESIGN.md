# Design no Google Stitch — Ginga na Areia

* **Projeto Stitch:** [Ginga na Areia — Futevôlei Roguelite](https://stitch.withgoogle.com/projects/16526568662730245937)
* **Project ID:** `16526568662730245937`
* **Design System:** `Ginga na Areia` (`assets/3539f1965552412194b6cfbb71dd9972`)
  * **Superfície / Base:** `#151120` (crepuscular/madeira escura com contorno estilizado)
  * **Primária (Coral Pôr-do-Sol):** `#ff5e3a` / `#ffb4a3`
  * **Secundária (Areia Dourada):** `#e5c278`
  * **Terciária (Turquesa Oceano):** `#84d2e4`

## Telas Geradas

| # | Tela | Título no Stitch | Screen ID |
| :-: | :--- | :--- | :--- |
| 1 | **Tela Inicial & Seleção de Modo** | `GINGA NA AREIA — Title Screen & Mode Select` | `48da6538dc42427191c7718ad2d54e3f` |
| 2 | **O Calçadão (Dupla & Bola)** | `GINGA NA AREIA — O Calçadão (Seleção de Dupla & Bola)` | `11aef724eb49457cb4f31abdd7deb48a` |
| 3 | **Mapa da Run (Circuito da Orla)** | `GINGA NA AREIA — Circuito da Orla (Run Map)` | `2d71ad9a0926474cb111e9634efb3d79` |
| 4 | **Gameplay 2.5D & HUD** | `GINGA NA AREIA — Gameplay 2.5D & HUD Mockup` | `1a64b0f560754a8eae14bf891a55b0af` |
| 5 | **Escolha de Bênçãos (1 de 3)** | `GINGA NA AREIA — Blessing/Upgrade Selection Modal` | `5c2b8af5433b4f5fb382ead01143f7a0` |
| 6 | **Barraca do Ambulante (Loja)** | `GINGA NA AREIA — Barraca do Ambulante` | `ce952d2bcec243b7af1d4a185cf0d71c` |

## Fluxo de Navegação

```mermaid
flowchart LR
    T1["1. Tela Inicial"] --> T2["2. O Calçadão (Dupla & Bola)"]
    T2 --> T3["3. Circuito da Orla (Mapa da Run)"]
    T3 --> T4["4. Gameplay 2.5D & HUD"]
    T4 -->|"Vitória"| T5["5. Escolha de Bênçãos (1 de 3)"]
    T5 --> T3
    T3 -->|"Nó Loja"| T6["6. Barraca do Ambulante"]
    T6 --> T3
```
