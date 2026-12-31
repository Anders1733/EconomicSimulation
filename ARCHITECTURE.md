# Архитектура и карта кода

> **Назначение:** быстрая навигация по проекту и рецепты типовых правок — чтобы вносить
> изменения, читая минимальный контекст.
> **Правило:** при изменении структуры (новые файлы/частичные классы/слои) — обновить эту
> карту в той же правке.
> **Парадигма:** проект организован по GOD (Gravity-Oriented Development) — ядро + орбиты.
> Концепция и правила: [GOD.md](GOD.md).

## GOD-структура и зависимости

Один csproj; разделение — папками и namespace. Направление зависимостей — к ядру:
орбиты не зависят друг от друга горизонтально; единственный, кому разрешено знать
все орбиты, — композиционный корень (`Program.cs`). Правила механически проверяются:
`tools/god-check.ps1` (запущен в CI).

| Зона | Папка | Ответственность |
|---|---|---|
| 🪐 **Nucleus.State** | `Nucleus/State/` | Сущности мира и правила без внешних зависимостей: `World` (единственная точка движения денег — `Transfer`), `Resident`, `Business`, `Job`, `Government` (+ `KnownTaxNames`), `Cartel`, `ResourceDefinition`, `Personality`, `RecipeInput`, `DebugFlags`, `Enums`, `DeterministicRandom`, `IndexedCollection` (O(1)-поиск сущностей по id) |
| 🪐 **Nucleus.Money** | `Nucleus/Money/` | Журналы денег/ресурсов: `AccountIds`, `MoneyLedger`, `ResourceLedger`, записи, причины |
| 🪐 **Nucleus.Constants** | `Nucleus/Constants/` | Константы модели и стартовый набор ресурсов (`DefaultResources.cs`) |
| 🪐 **Nucleus.Engine** | `Nucleus/Engine/` | Ядро (движок событий / конечный автомат тика): `SimulationEngine` (тик = порядок систем + денежный инвариант), `IWorldSystem`, 16 систем (`Engine/Systems/`), `MarketEstimator` (спрос/предложение — единый источник истины) |
| 🪐 **Nucleus.Observation** | `Nucleus/Observation/` | Наблюдаемость ядра: `AnalyticsCalculator`, `AnalyticsHistory` (кольцевой буфер + персистентность через порт) |
| 🪐 **Nucleus.Setup** | `Nucleus/Setup/` | Сборка мира: `SimulationBuilder` + `SimulationOptions`, `SimulationDefaults` |
| 🪐 **Nucleus.Ports** | `Nucleus/Ports/` | Контракты ядра для орбит: `IWorldRepository` (мир, история, Meta, SeedNames), `INameSource` (имена) |
| 🛰️ **Орбита: Визуализация** | `Orbits/Visualization/` | `SimulationHost` + 4 partial-части, Minimal API (`ApiEndpoints.cs`), DTO-контракты (`ApiContracts.cs`); фронтенд `wwwroot/` — vanilla JS без сборки (логически часть орбиты; лежит в корне проекта — требование ASP.NET): `index.html`, `styles.css`, `i18n.js` + 8 модулей UI (см. «Фронтенд-модули») |
| 🛰️ **Орбита: Персистентность** | `Orbits/Persistence/` | `SqliteWorldRepository` (реализует порт `IWorldRepository`) + 6 partial-частей (ниже), `NameGenerator` (реализует `INameSource`) |
| 🛰️ **Орбита: Семантика** | — | Пока не создана (Emergence over Design: вне ядра не повторилось паттернов абстракций) |
| **Tests** | `EconomicSimulation.Tests/` | xUnit: ядро и деньги, системы, PRNG, репозиторий, golden-master, имена, аналитика, владение бизнесами, цены, запасы ресурсов, переманивание |

## Partial-части «боли-файлов» (митоз)

`SqliteWorldRepository` (`Orbits\Persistence\`) — общее состояние только
`_connectionString`; все части `sealed partial`; реализует порт ядра
`IWorldRepository` (`Nucleus\Ports\`):

| Часть | Что внутри |
|---|---|
| `SqliteWorldRepository.cs` | Оркестратор: конструктор, `OpenConnection`, `ConnectionString`, `Save`, `Load`, публичные `GetMeta`/`UpsertMeta` (порт), утилиты (`Exec`, `TableHasRows`, `GetMeta`, `UpsertMeta`) |
| `…Schema.cs` | `CREATE TABLE`-скрипт + `EnsureSchemaColumns` (идемпотентные миграции; specs-массив — единый источник колонок) |
| `…Insert.cs` | `InsertResource/Resident/Business/Job/Cartel/CartelMember/Government` + `UpsertMeta` |
| `…Load.cs` | `LoadResources/Residents/Businesses/Jobs/Cartels/Government` + `ReconstructResidentOwnership` + `EnsureReferentialIntegrity` (чинит висячие ссылки) |
| `…Ledger.cs` | `PersistLedger` (инкрементально, счётчик в Meta) + `InsertLedgerRange` + `LoadLedger` |
| `…History.cs` | `PersistHistory`/`LoadHistory`/`ClearHistory` — инкрементальная история аналитики (таблица `AnalyticsHistory`, окно = capacity буфера) |
| `…Names.cs` | `SeedNames` — посев справочника имён (`NameLookup`); данные и SQL — зона ответственности орбиты |

`SimulationHost` (`Orbits\Visualization\`) — общее состояние (`_lock`, `_repo`, `_slotRepo`,
`_engine`, `_names`, `_builder`, `_settings`, `_world`, `_history`) объявлено в основном
файле; орбиты подключаются извне (композиционный корень — `Program.cs`), хост знает ядро
только через порты (`IWorldRepository`, `INameSource`); публичный API при разбиении
не менялся:

| Часть | Что внутри |
|---|---|
| `SimulationHost.cs` | Ядро: поля, конструктор, `Tick`, `GetSnapshot`, `GetHistory`, `GetWarnings` |
| `…Settings.cs` | `GetSettings`, `RebuildWithSettings`, `LoadSettings`/`SaveSettings` (через порт `GetMeta`/`UpsertMeta`) |
| `…Actions.cs` | Мутации: налоги, казна, подарки, картели, `Rebuild`, `Save`/`Load`, `SeedNames` (вызов порта), `UpdateDebugFlags` |
| `…Snapshot.cs` | `BuildDefaultWorld`, `BuildSnapshot`, `BuildGovernmentBudget`, `BuildAnalytics` |
| `…Ledger.cs` | Запросы журналов: деньги/ресурсы, сводки, `ClearLedger` |

## Фронтенд-модули (`wwwroot/`, подключение — в `index.html`, порядок важен)

Plain JS без сборки и без ES-модулей: глобалы + загрузка script-тегами. Кросс-вызовы
между модулями — только в рантайме (после загрузки всех файлов); `wire.js` грузится
последним и вызывает `init()`.

| Файл | Ответственность |
|---|---|
| `i18n.js` | Словари ru/en, движок `I18N` (`t`/`tf`/`has`/`onChange`), перевод `data-i18n` |
| `core.js` | `state`, `api()`, `toast`, форматтеры (`fmtMoney`/`fmtPct`), `escapeHtml`, `reasonLabel`/`resourceLabel` |
| `multiselect.js` | Компонент `MultiSelect` (чипы + поиск) и экземпляры фильтров журналов |
| `charts.js` | `drawChart`, `renderChartLegend`, графики аналитики и баланса бизнесов |
| `tables.js` | `render()` (оркестратор + дашборд-карточки), рендеры: жители, бизнесы (+детали), ресурсы, картели, рынок |
| `gov.js` | Панель государства: слайдеры налогов, сборы, ценовые ограничения, бюджет |
| `ledger.js` | Журналы денег/ресурсов: фильтры, рендер записей, сводки, режимы |
| `actions.js` | Действия: тики, `refresh`, мутации через API, save/load/rebuild, авто-тик |
| `wire.js` | `wireEvents()`, `applyLocale()`, `init()` — грузится последним |

Правило: новый UI-код класть в соответствующий модуль (таблица — `tables.js`, график —
`charts.js`, действие — `actions.js`, событие — `wire.js`); при добавлении глобала
обновлять шапку модуля и эту карту.

## Порядок систем тика (`Nucleus\Engine\SimulationEngine.cs`)

1. `ResourceRegenerationSystem` — восстановление мировых запасов (`RegenerationRate = 0` — истощение);
2. `PriceControlSystem` — госпол/потолок цен;
3. `SubsidySystem` — субсидии жителям и бизнесам;
4. `BusinessInputSystem` — закупка бизнесами ингредиентов;
5. `ProductionSystem` — производство; ресурсы без рецепта добываются из мирового запаса;
6. `ConsumptionSystem` — потребление жителями, рация при дефиците;
7. `GovContractsSystem` — госзаказ: государство закупает ресурсы у производителей из казны (стабилизация спроса);
8. `MarketPriceSystem` — рыночная корректировка цен (тâtonnement, коридор 0.5×…2× базовой);
9. `OwnerFundingSystem` — довливания владельца;
10. `WageSystem` — зарплаты (+ `WageShortfall` при нехватке кэша);
11. `BusinessAccountingSystem` — учёт, дистресс, банкротство;
12. `TaxSystem` — сборы каждый тик; подоходный — прогрессивная шкала (ставки — TaxConstants, пороги дохода — рычаги государства), ежемесячная уплата;
13. `JobMarketSystem` — найм, безработица, переманивание (кулдаун + потолок ставки; карьерная защита новичков);
14. `BusinessDecisionSystem` — открытие/закрытие/расширение (лимит: 1 бизнес на тип производства; кулдаун открытия — антимонополия);
15. `QualitySystem` — качество продукции;
16. `ReproductionSystem` — демография: рожают только работающие родители (стабильность населения); рычаги государства — MaxChildrenPerResident и MaxResidents (0 — без ограничения).

После каждого тика — `CheckMoneyInvariant` (допуск 1e-6 на decimal-остатки).

## Рецепты типовых правок

### Добавить поле сущности (напр. `Business.X`)
1. `Nucleus\State\Business.cs` — поле;
2. кто задаёт/меняет: `Nucleus\Engine\Systems\*.cs` или `Nucleus\Setup\SimulationBuilder.cs`;
3. `Orbits\Visualization\ApiContracts.cs` — поле в DTO;
4. `Orbits\Visualization\SimulationHost.Snapshot.cs` — маппинг в `BuildSnapshot`;
5. `Orbits\Persistence\SqliteWorldRepository.Schema.cs` — spec в `EnsureSchemaColumns` (**с DEFAULT** — legacy-строки должны получить значение);
6. `Orbits\Persistence\SqliteWorldRepository.Insert.cs` + `…Load.cs` — вставка/чтение (+ миграция старых сохранений, если нужно);
7. `wwwroot` — рендер в модуле таблицы (жители/бизнесы/ресурсы — `tables.js`; журнал — `ledger.js`); `wwwroot\i18n.js` — ключи в **обоих** блоках (ru/en);
8. `EconomicSimulation.Tests\` — тесты (golden-master поймает регрессию денег/детерминизма);
9. если фича пронизывает слои — дополнить многообразие в `tools\ftags.json`.

### Добавить систему симуляции
1. `Nucleus\Engine\Systems\XSystem.cs` — `sealed class XSystem : IWorldSystem`;
2. `Nucleus\Engine\SimulationEngine.cs` — регистрация в правильной позиции тика (см. порядок выше);
3. константы — `Nucleus\Constants\`;
4. тесты — `EconomicSimulation.Tests\`.

### Добавить API-эндпоинт
1. `Orbits\Visualization\ApiContracts.cs` — record/DTO запроса и ответа;
2. `Orbits\Visualization\ApiEndpoints.cs` — `MapGet`/`MapPost` через обёртку `Guard(...)` (ошибки → 400);
3. `Orbits\Visualization\SimulationHost.cs` (или уместная partial-часть) — метод под `lock (_lock)`; обращение к хранилищу — только через порты ядра (`Nucleus\Ports\`).

### Добавить вкладку/графики в UI
1. `wwwroot\index.html` — панель + атрибуты `data-i18n`;
2. модуль рендера (`tables.js` / `charts.js` / `ledger.js`…) + хуки в `actions.js` (`tick()`/`refresh()`);
3. `wwwroot\i18n.js` — ключи в `ru` и `en`;
4. `wwwroot\styles.css` — стили (переменные темы `--panel`, `--border`, `--bg`…);
5. графики: общий `drawChart(canvasId, series, ticks)` + `CHART_COLORS` в `charts.js`;
   история метрик — `state.history` из `GET /api/history`.

### Миграция колонки БД
`EnsureSchemaColumns` идемпотентна (PRAGMA + ALTER); legacy-строки получают DEFAULT из DDL.
См. рецепт «поле сущности», шаги 5–6.

## Где что лежит (быстрая справка)

- Движение денег — **только** `Nucleus\State\World.cs` → `Transfer(...)`; инвариант — `Nucleus\Engine\SimulationEngine.cs`;
- виртуальные счета (`emission`/`burned`/`initial`) — `Nucleus\Money\AccountIds.cs`;
- вся случайность — `world.Rng` (`Nucleus\State\DeterministicRandom.cs`); `Random.Shared` не используется;
- whitelist налогов — `Nucleus\State\Government.cs` → `KnownTaxNames`;
- аналитика — `Nucleus\Observation\AnalyticsCalculator.cs`; история — `Nucleus\Observation\AnalyticsHistory.cs` (кольцевой буфер 1000 точек, **персистится** в таблицу `AnalyticsHistory` через порт `IWorldRepository`, инкрементально; очистка при Rebuild/Load);
- порты ядра — `Nucleus\Ports\`: `IWorldRepository` (мир/история/Meta/SeedNames), `INameSource` (имена); реализации — `Orbits\Persistence\`, соединение — `Program.cs`;
- O(1)-поиск сущностей — `Nucleus\State\IndexedCollection.cs` (`World.Residents/Businesses/Resources` индексированы; `GetJob` пока линейный);
- предупреждения инварианта — `SimulationEngine.RecentWarnings` + `GET /api/debug/warnings` (UI-баннер `warn-banner`);
- настройки старта — `Nucleus\Setup\` (`SimulationOptions`) + `Orbits\Visualization\SimulationHost.Settings.cs`;
- ограничения GOD — `tools\god-check.ps1` (гравитация зависимостей, митоз ≤ 400 строк, F-теги из `tools\ftags.json`);
- i18n — `wwwroot\i18n.js`: словари `DICTS.ru`/`.en`, функции `t()`/`tf()`, разметка через `data-i18n`;
- состояние фронтенда — `state` (`core.js`) + `window.__lastState` (выставляет `render()` из `tables.js`).

## Запуск и тесты

```powershell
dotnet build EconomicSimulation.slnx          # сборка solution
dotnet test  EconomicSimulation.Tests\EconomicSimulation.Tests.csproj   # все тесты
pwsh tools/god-check.ps1                      # ограничения GOD: гравитация, митоз, F-теги
dotnet run                                    # UI: http://localhost:5000
```

Порт: `appsettings.json` (`Urls`) / `--urls <url>` / `ASPNETCORE_URLS`.
БД: `world.db` (основная) и `world_slot.db` (ручной слот сохранения) в корне проекта.