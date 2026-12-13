# Darklight Knight

2D top-down pixel-art action roguelike вдохновлённый *Soul Knight* с ключевой механикой тьмы и динамического света: подземелье погружено во тьму, а видимость дают только свет вокруг героя, пули, магия, сигнальные ракеты (flares) и факелы/жаровни.

## Стек
- **Unity 6 (`6000.3.11f1`)**
- **2D URP (`17.3.0`)** + 2D Lights & Post-Processing (Bloom, Vignette, ACES Tonemapping)
- **Unity New Input System** (`activeInputHandler: 1`)
- Локализация **RU / EN**, 6 играбельных героев, 14 видов оружия (пушки + магия), процедурные этажи, события, перки и босс (**Void Warden**).

## Структура репозитория
- `DarklightKnight/` — основной проект Unity (`Assets/`, `Packages/`, `ProjectSettings/`).
- `ArtSources_Aseprite/` — исходники кастомных пиксель-арт спрайтов в `.aseprite`.
- `GDD.md` — дизайн-документ игры.
- `ROADMAP.md` — план разработки.

## Управление
| Действие | Клавиши |
|---|---|
| Передвижение | `W A S D` / стрелки |
| Огонь / атака | `ЛКМ` |
| Сигнальная ракета (Flare) | `ПКМ` / `Q` |
| Рывок (Dash) | `Space` / `Shift` |
| Смена оружия | `1` / `2` / колёсико мыши |
| Взаимодействие | `E` |
| Миникарта | `Tab` |
| Пауза | `Esc` |
| Быстрый рестарт забега | `R` |
| Счётчик FPS | `F3` |

## Запуск и сборка
1. Откройте папку `DarklightKnight` в **Unity Hub** (требуется Unity `6000.3.11f1`).
2. Запустите сцену `Assets/Scenes/MainMenu.unity` в Play Mode.
3. Для релизной сборки под Windows x64 (требуется модуль **Windows Build Support (Mono)**): выберите в меню Unity **`DarklightKnight → Build Windows x64 (.exe)`** — билд и готовый архив появятся в `DarklightKnight/Builds/`.
