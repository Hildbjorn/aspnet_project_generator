# Разработка apg

Документ для тех, кто меняет сам инструмент. Пользовательская документация — [`USAGE.md`](USAGE.md), контракты и план — [`SPEC.md`](SPEC.md).

## Окружение

- .NET SDK 10.0.4xx. Версия закреплена в `global.json` (`rollForward: latestFeature`), поэтому 10.0.5xx тоже подойдёт.
- Любая ОС; CI гоняет Windows и Linux.

```powershell
dotnet --list-sdks
dotnet restore
dotnet build
dotnet test
```

## Структура решения

```text
AspNetProjectGenerator.sln
Directory.Build.props        общие свойства: TFM, Nullable, анализаторы, deterministic
Directory.Packages.props     Central Package Management: все версии пакетов
global.json                  пин SDK
.editorconfig                стиль кода
src/Apg/
  Apg.csproj                 global tool: PackAsTool, ToolCommandName=apg
  Program.cs                 единственная строка: ApgApp.Run(args, ...)
  Cli/                       разбор аргументов, резолвер, промпты, вывод, коды возврата
  Model/                     пресеты, фичи, auth, TFM, имя проекта, политика паролей
  Diagnostics/               --self-test и проверки ресурсов
tests/Apg.Tests/             unit-тесты (CLI, модель, генерация)
tests/Apg.IntegrationTests/  запуск собранного инструмента как процесса
scaffold/                    шаблоны генерируемого проекта (пакуются в zip)
  base/ plain/ features/* migrations/*
```

Правило: `Program.cs` не содержит логики — всё в `Cli/ApgApp.cs` и ниже, чтобы поведение тестировалось без запуска процесса.

## Модель и резолвер

Поток данных:

```text
string[] args
  → ArgParser.Parse      (строгий разбор, unknown/missing value/конфликт → exit 2)
  → CliOptions           (сырые значения, без валидации)
  → OptionsResolver      (флаги + env + промпты + установленные SDK)
  → GenerationOptions    (всё разрешено: имя, пресет, фичи, auth, TFM, админ)
  → PlanWriter           (--dry-run) / генератор (фаза 2)
```

Ключевые типы (`src/Apg/Model`):

- `Preset`, `Feature`, `AuthMode`, `FrameworkChoice` — перечисления с `Id()`/`TryParse`; порядок задан в `Features.Order`, `Presets.Order`, `AuthModes.Order`.
- `Presets.FeaturesOf` — единственное место, где пресет превращается в набор фич.
- `ProjectName` — транслитерация, PascalCase, `SiteName`, валидация C#-идентификатора и зарезервированных имён.
- `PasswordPolicy` — зеркало `PasswordOptions` генерируемого проекта; те же правила проверяет мастер.
- `GenerationOptions` — результат резолва, `Preset = null` означает «свой набор».

Правила резолвера, которые нельзя менять без правки спеки:

- по умолчанию `standard` + `custom` + `net10.0`;
- `plain` несовместим с включением фич (exit 2), `--auth` для `plain` игнорируется с предупреждением;
- TFM выбирается из установленных SDK: один — без вопроса, несколько — вопрос (в интерактиве), иначе 10, если есть;
- явно запрошенный TFM обязан быть установлен;
- админ: e-mail и пароль обязательны, если не `plain` и не `--no-admin`; пароль — из `APG_ADMIN_PASSWORD` или промпта;
- `--yes` и перенаправленный stdin отключают промпты: недостающие данные — ошибка, а не зависание.

Промпты скрыты за `IUserPrompt`; в тестах используется `FakePrompt` с очередями ответов, `NullPrompt` падает при любом вопросе.

## Пакеты и версии

Версии пакетов задаются **только** в `Directory.Packages.props`. В `PackageReference` указывается лишь `Include` — иначе CPM выдаёт `NU1008`.

Добавление пакета:

```xml
<!-- Directory.Packages.props -->
<PackageVersion Include="Foo" Version="1.2.3" />
```

```xml
<!-- csproj -->
<PackageReference Include="Foo" />
```

## Scaffold и embedded resource

`scaffold/` — это не копия решения, а набор шаблонов. При сборке таргет `PackScaffold` в `src/Apg/Apg.csproj`:

1. собирает `scaffold/**/*` (включая `.gitkeep`, которые позже отфильтрует overlay);
2. пакует в `obj/<Configuration>/net10.0/scaffold.zip`;
3. регистрирует zip как `EmbeddedResource` с именем `Apg.Resources.scaffold.zip`.

Порядок важен: таргет висит на `BeforeTargets="PrepareResourceNames"`, потому что `CreateManifestResourceNames` должен увидеть файл. Если перенести его на `PrepareResources`, ресурс молча не попадёт в сборку — это ловится тестом `Self_test_runs_as_process` и командой `apg --self-test`.

Диагностика:

```powershell
dotnet build src/Apg -v:diag | Select-String -Pattern 'scaffold|ManifestResource'
```

## Тесты

- **Unit** (`Apg.Tests`) вызывают `ApgApp.Run(args, output, error)` с `StringWriter` — быстро и без процессов.
- **Integration** (`Apg.IntegrationTests`) запускают `dotnet run --project src/Apg --no-build -- <args>`. Поэтому перед `dotnet test --no-build` нужен `dotnet build` в конфигурации Debug: тесты не собирают инструмент сами.

```powershell
dotnet build
dotnet test
dotnet test --filter FullyQualifiedName~ToolProcessTests
```

## Соглашения кода

- Файлы — UTF-8 без BOM, LF (зафиксировано в `.gitattributes`; solution-файлы — CRLF).
- `Nullable` и `ImplicitUsings` включены, анализаторы — тоже (`AnalysisLevel=latest`).
- Комментарии и пользовательские сообщения — по-русски, идентификаторы — по-английски.
- Никаких сторонних зависимостей в `Apg` без необходимости: BCL + `System.IO.Compression`. UI (цвета, спиннер) — свой.
- Новые CLI-флаги: добавить в справку, в `docs/USAGE.md` и в тесты; неизвестный флаг — `exit 2`.

## Сборка пакета

```powershell
dotnet pack src/Apg -o artifacts
dotnet tool install --global --add-source ./artifacts Apg.Tool
```

`Apg.Tool` содержит README (через `PackageReadmeFile`) и symbols-пакет.

## CI

`.github/workflows/ci.yml`: Windows + Ubuntu, SDK 10.0.x, шаги `restore` → `build -warnaserror` → `test` → `--self-test`. Локально те же шаги:

```powershell
dotnet build --no-restore -warnaserror
dotnet test --no-build
dotnet run --project src/Apg --no-build -- --self-test
```

## Добавление фичи генератора

Порядок для будущих фаз (детали — в `SPEC.md`, §8–§11):

1. Модель: значение в `Model/Feature`, порядок в `FEATURE_ORDER`, влияние на пресеты.
2. Шаблоны: `scaffold/features/<name>/`, правки общих файлов — в маркерах `feature:<name>`.
3. Генератор: overlay фичи, маркеры, README-блок.
4. Тесты: unit на резолв и рендер, integration на состав файлов.
5. Документация: `USAGE.md` (флаг), `SPEC.md` (если меняется контракт).

## Ветки и коммиты

- `main` — рабочая ветка, каждая фаза — отдельный коммит (или серия атомарных).
- Сообщение коммита: `<фаза>: <что сделано>`, например `фаза 0: скелет инструмента apg`.
