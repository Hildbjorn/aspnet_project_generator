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
  Program.cs                 единственная строка: await ApgApp.RunAsync(args, ...)
  Cli/                       разбор аргументов, резолвер, промпты, вывод, коды возврата
  Model/                     пресеты, фичи, auth, TFM, имя проекта, политика паролей
  Generation/                ScaffoldPackage, ProjectComposer, FeatureMarkers, ProjectWriter,
                             ProjectGenerator (sln/restore/build/test/seed), UserSecretsWriter,
                             DevServerLauncher
  Diagnostics/               --self-test и проверки ресурсов
tests/Apg.Tests/             unit-тесты (CLI, модель, маркеры, композиция)
tests/Apg.IntegrationTests/  запуск инструмента и сгенерированных проектов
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
  → ProjectComposer      (overlay + маркеры + плейсхолдеры + JSON-валидация, в памяти)
  → PlanWriter           (--dry-run) / ProjectWriter + ProjectGenerator (sln, restore, build)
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

## Пайплайн генерации

`ProjectComposer` собирает проект **в памяти** и ничего не пишет, пока не пройдены все проверки:

1. overlay `scaffold/base` (или `scaffold/plain` для одноимённого пресета);
2. overlay `scaffold/features/<id>` для каждой включённой фичи, `scaffold/features/auth_<mode>` и `scaffold/migrations/auth_<mode>` (готовая миграция укладывается в `src/<Project>/Data/Migrations`);
3. генерация конфигов (`global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.config/dotnet-tools.json`) по TFM и набору фич;
4. маркеры `feature:<id>` по правилам из `SPEC.md` §10: синтаксис выбирается по расширению, неизвестная фича/чужое закрытие/незакрытый блок — `GenerationException`;
5. подстановка `__PROJECT_NAME__`, `__ROOT_NAMESPACE__`, `__SITE_NAME__`, `__USER_SECRETS_ID__` (включая namespace миграций);
6. проверки: обязательные файлы (в том числе миграция и снапшот модели), запрещённые файлы (`jquery`, `site.css`, `Privacy` и т. п.), валидность всех JSON.

`ProjectWriter` пишет текст как UTF-8 без BOM и LF, бинарники — как есть. Служебные `bin/`, `obj/`, `.vs/`, `.idea/`, `*.user`, `.gitkeep` отбрасываются ещё на этапе overlay.

`ProjectGenerator` выполняет `dotnet new sln --format sln`, `dotnet sln add`, `dotnet restore`, при админе — `UserSecretsWriter` (пишет `secrets.json` напрямую, чтобы пароль не попал в аргументы процесса), `dotnet build`, при фиче `tests` — `dotnet test --no-build`, затем `dotnet run -- --seed-admin` с `App__SeedAdmin__*` в окружении. Команды идут через `ICommandRunner` без shell, поэтому аргументы не экранируются повторно. При ошибке печатается хвост вывода (25 строк) и возвращается exit 1.

`DevServerLauncher` стартует `dotnet watch run --no-hot-reload` с `ASPNETCORE_URLS`, ждёт `GET /` до 20 с, открывает браузер и останавливает дерево процессов по `Ctrl+C`.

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
- **Integration** (`Apg.IntegrationTests`) запускают `dotnet run --project src/Apg --no-build -- <args>`. Поэтому перед `dotnet test --no-build` нужен `dotnet build` в конфигурации Debug: тесты не собирают инструмент сами. Сквозные тесты (`GeneratedProjectTests`) генерируют `plain` и `minimal` в temp, собирают их и проверяют `GET /` на запущенном сайте; `DataAndAdminTests` дополнительно проверяет миграции, сид администратора через user-secrets, dev-почту и авто-миграцию в Development, читая `App_Data/app.db` через `Microsoft.Data.Sqlite`; `AccountPagesTests` собирает `minimal --tests` в обоих режимах auth, проверяет маршруты `/account/*` на живом сайте и прогоняет `dotnet test` внутри сгенерированного решения; `FullPresetTests` делает то же для `full` и дополнительно проверяет `/api/*`, `canvas` Chart.js и разделы README по фичам; `PackagingTests` собирает `Apg.Tool.*.nupkg`, ставит его во временный `--tool-path` и прогоняет `apg --version` и `apg --self-test` из установленного пакета.

Страницы аккаунта живут в двух слоях: общие (`Logout`, `Users`, `PasswordReset`, `PasswordResetConfirm`, `AccessDenied`) — в `scaffold/base/src/__PROJECT_NAME__/Pages/Account/`, а зависящие от режима (`Login`, `Signup`, `Profile`, `ConfirmEmail`, `Endpoints/AvatarEndpoints.cs` для `custom`) — в `scaffold/features/auth_identity|auth_custom`. Тесты сгенерированного проекта (`scaffold/features/tests/.../AccountTests.cs`) размечаются теми же маркерами, поэтому один файл компилируется под оба режима.

### Как обновить миграции в scaffold

Миграции лежат в `scaffold/migrations/auth_<mode>/src/__PROJECT_NAME__/Data/Migrations/` и компилируются как обычный C#. Если меняется `AppDbContext`/`ApplicationUser`:

1. сгенерируйте временный проект: `dotnet run --project src/Apg -- --preset minimal --auth custom --name MigShop --target $env:TEMP\mig --no-admin --no-runserver --yes`;
2. в нём: `dotnet tool restore` и `dotnet tool run dotnet-ef migrations add <Name> --project src/MigShop --output-dir Data/Migrations`;
3. перенесите файлы в scaffold, замените namespace проекта на `__ROOT_NAMESPACE__.Data` и нормализуйте имя миграции;
4. повторите для `auth_identity` и обновите `RequiredFeatureFiles` в `ScaffoldSelfTest`.

```powershell
dotnet build
dotnet test
dotnet test --filter FullyQualifiedName~ToolProcessTests
dotnet test --filter FullyQualifiedName~GeneratedProjectTests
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

`Apg.Tool` содержит README (через `PackageReadmeFile`) и symbols-пакет. Быстрая ручная перепаковка scaffold без пакета — `pwsh tools/pack-scaffold.ps1` (в CI не нужна).

Для релиза есть `pwsh tools/pack-dist.ps1`: публикует framework-dependent single-file в `dist/apg.exe` или `dist/apg` (аналог `dist/cdp.pyz` из Django-версии), `-SelfContained` — автономный вариант. Бинарники коммитятся вместе с `dist/start.bat`, `dist/start.sh` и `dist/README.txt`, поэтому `dist/` работает сразу после клонирования; после правок в `src/Apg` или `scaffold/` их нужно пересобрать тем же скриптом.

## CI

`.github/workflows/ci.yml`: Windows + Ubuntu, SDK 10.0.x, шаги `restore` → `build -warnaserror` → `format --verify-no-changes` → `test` → `pack` → `--self-test`; `.nupkg` сохраняется артефактом. Локально те же шаги:

```powershell
dotnet build --no-restore -warnaserror
dotnet format AspNetProjectGenerator.sln --verify-no-changes --no-restore
dotnet test --no-build
dotnet pack src/Apg -c Release -o artifacts
dotnet run --project src/Apg --no-build -- --self-test
```

## Добавление фичи генератора

Порядок для будущих фаз (детали — в `SPEC.md`, §8–§11):

1. Модель: значение в `Model/Feature`, порядок в `Features.Order`, влияние на пресеты (`Presets.FeaturesOf`).
2. Шаблоны: `scaffold/features/<name>/`, правки общих файлов — в маркерах `feature:<name>`.
3. Генератор: добавить имя в `FeatureMarkers.KnownFeatures`, при необходимости — версии пакетов в `Directory.Packages.props` и `ProjectConfigFiles`.
4. Тесты: unit на резолв и рендер, integration на состав файлов и сборку.
5. Документация: `USAGE.md` (флаг), `SPEC.md` (если меняется контракт).

## Ветки и коммиты

- `main` — рабочая ветка, каждая фаза — отдельный коммит (или серия атомарных).
- Сообщение коммита: `<фаза>: <что сделано>`, например `фаза 0: скелет инструмента apg`.
