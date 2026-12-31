# Архитектура и карта кода

> **Назначение:** быстрая навигация по проекту и рецепты типовых правок — чтобы вносить
> изменения, читая минимальный контекст.
> **Правило:** при изменении структуры (новые файлы/частичные классы/слои) — обновить эту
> карту в той же правке.

## Слои и зависимости

Один csproj; разделение — папками и namespace. Направление зависимостей:
`Domain ← Application ← Infrastructure ← Presentation` (тесты ссылаются на всё).

| Слой | Папка | Ответственность |
|---|---|---|
| **Domain** | `Domain/` | Сущности мира и правила без внешних зависимостей: `World` (единственная точка движения денег — `Transfer`), `Resident`, `Business`, `Job`, `Government` (+ `KnownTaxNames`), `Cartel`, `ResourceDefinition`, `Personality`, `RecipeInput`, `DebugFlags`, `Enums`, `DeterministicRandom`, `IndexedCollection` (O(1)-поиск сущностей по id); журналы денег/ресурсов (`Domain/Money/`: `AccountIds`, `MoneyLedger`, `ResourceLedger`, записи, причины); константы модели (`Domain/Constants/`) и стартовый набор ресурсов (`DefaultResources.cs`) |
| **Application** | `Application/` | Симуляция: `SimulationEngine` (тик = порядок систем + денежный инвариант), `IWorldSystem`, 16 систем (`Systems/`), `MarketEstimator` (спрос/предложение — единый источник истины), аналитика (`AnalyticsCalculator`, `AnalyticsHistory`), сборка мира (`Setup/`: `SimulationBuilder` + `SimulationOptions`, `SimulationDefaults`) |
| **Infrastructure** | `Infrastructure/` | SQLite-персистентность: `SqliteWorldRepository` + 5 partial-частей (ниже), `IWorldRepository`; детерминированные имена (`Names/NameGenerator.cs`) |
| **Presentation** | `Presentation/Web/` | `SimulationHost` + 4 partial-части, Minimal API (`ApiEndpoints.cs`), DTO-контракты (`ApiContracts.cs`); фронтенд `wwwroot/` — vanilla JS без сборки: `index.html`, `styles.css`, `i18n.js` + 8 модулей UI (см. «Фронтенд-модули») |
| **Tests** | `EconomicSimulation.Tests/` | xUnit: домен и деньги, системы, PRNG, репозиторий, golden-master, имена, аналитика, владение бизнесами, цены, запасы ресурсов, переманивание |

## Partial-части «боли-файлов»

`SqliteWorldRepository` (`Infrastructure\Persistence\`) — общее состояние только
`_connectionString`; все части `sealed partial`:

| Часть | Что внутри |
|---|---|
| `SqliteWorldRepository.cs` | Оркестратор: конструктор, `OpenConnection`, `ConnectionString`, `Save`, `Load`, утилиты (`Exec`, `TableHasRows`, `GetMeta`) |
| `…Schema.cs` | `CREATE TABLE`-скрипт + `EnsureSchemaColumns` (идемпотентные миграции; specs-массив — единый источник колонок) |
| `…Insert.cs` | `InsertResource/Resident/Business/Job/Cartel/CartelMember/Government` + `UpsertMeta` |
| `…Load.cs` | `LoadResources/Residents/Businesses/Jobs/Cartels/Government` + `ReconstructResidentOwnership` + `EnsureReferentialIntegrity` (чинит висячие ссылки) |
| `…Ledger.cs` | `PersistLedger` (инкрементально, счётчик в Meta) + `InsertLedgerRange` + `LoadLedger` |
| `…History.cs` | `PersistHistory`/`LoadHistory`/`ClearHistory` — инкрементальная история аналитики (таблица `AnalyticsHistory`, окно = capacity буфера) |

`SimulationHost` (`Presentation\Web\`) — общее состояние (`_lock`, `_repo`, `_slotRepo`,
`_engine`, `_names`, `_builder`, `_settings`, `_world`, `_history`) объявлено в основном
файле; публичный API при разбиении не менялся:

| Часть | Что внутри |
|---|---|
| `SimulationHost.cs` | Ядро: поля, конструктор, `Tick`, `GetSnapshot`, `GetHistory`, `UpdateDebugFlags` |
| `…Settings.cs` | `GetSettings`, `RebuildWithSettings`, `LoadSettings`, `SaveSettings` |
| `…Actions.cs` | Мутации: налоги, казна, подарки, картели, `Rebuild`, `Save`/`Load`, `SeedNames` |
| `…Snapshot.cs` | `BuildDefaultWorld`, `InsertNames`, `BuildSnapshot`, `BuildGovernmentBudget`, `BuildAnalytics` |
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

## Порядок систем тика (`Application\Simulation\SimulationEngine.cs`)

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
1. `Domain\Business.cs` — поле;
2. кто задаёт/меняет: `Application\Simulation\Systems\*.cs` или `Application\Setup\SimulationBuilder.cs`;
3. `Presentation\Web\ApiContracts.cs` — поле в DTO;
4. `Presentation\Web\SimulationHost.Snapshot.cs` — маппинг в `BuildSnapshot`;
5. `SqliteWorldRepository.Schema.cs` — spec в `EnsureSchemaColumns` (**с DEFAULT** — legacy-строки должны получить значение);
6. `SqliteWorldRepository.Insert.cs` + `…Load.cs` — вставка/чтение (+ миграция старых сохранений, если нужно);
7. `wwwroot` — рендер в модуле таблицы (жители/бизнесы/ресурсы — `tables.js`; журнал — `ledger.js`); `wwwroot\i18n.js` — ключи в **обоих** блоках (ru/en);
8. `EconomicSimulation.Tests\` — тесты (golden-master поймает регрессию денег/детерминизма).

### Добавить систему симуляции
1. `Application\Simulation\Systems\XSystem.cs` — `sealed class XSystem : IWorldSystem`;
2. `SimulationEngine.cs` — регистрация в правильной позиции тика (см. порядок выше);
3. константы — `Domain\Constants\`;
4. тесты — `EconomicSimulation.Tests\`.

### Добавить API-эндпоинт
1. `ApiContracts.cs` — record/DTO запроса и ответа;
2. `ApiEndpoints.cs` — `MapGet`/`MapPost` через обёртку `Guard(...)` (ошибки → 400);
3. `SimulationHost.cs` (или уместная partial-часть) — метод под `lock (_lock)`.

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

- Движение денег — **только** `Domain\World.cs` → `Transfer(...)`; инвариант — `SimulationEngine`;
- виртуальные счета (`emission`/`burned`/`initial`) — `Domain\Money\AccountIds.cs`;
- вся случайность — `world.Rng` (`Domain\DeterministicRandom.cs`); `Random.Shared` не используется;
- whitelist налогов — `Domain\Government.cs` → `KnownTaxNames`;
- аналитика — `AnalyticsCalculator.cs`; история — `AnalyticsHistory.cs` (кольцевой буфер 1000 точек, **персистится** в таблицу `AnalyticsHistory`, инкрементально; очистка при Rebuild/Load);
- O(1)-поиск сущностей — `Domain\IndexedCollection.cs` (`World.Residents/Businesses/Resources` индексированы; `GetJob` пока линейный);
- предупреждения инварианта — `SimulationEngine.RecentWarnings` + `GET /api/debug/warnings` (UI-баннер `warn-banner`);
- настройки старта — `Application\Setup\` (`SimulationOptions`) + `SimulationHost.Settings.cs`;
- i18n — `wwwroot\i18n.js`: словари `DICTS.ru`/`.en`, функции `t()`/`tf()`, разметка через `data-i18n`;
- состояние фронтенда — `state` (`core.js`) + `window.__lastState` (выставляет `render()` из `tables.js`).

## Запуск и тесты

```powershell
dotnet build EconomicSimulation.slnx          # сборка solution
dotnet test  EconomicSimulation.Tests\EconomicSimulation.Tests.csproj   # все тесты
dotnet run                                    # UI: http://localhost:5000
```

Порт: `appsettings.json` (`Urls`) / `--urls <url>` / `ASPNETCORE_URLS`.
БД: `world.db` (основная) и `world_slot.db` (ручной слот сохранения) в корне проекта.