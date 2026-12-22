# ASP.NET Project Generator (`apg`) — ТЗ и план реализации (v2)

**Статус:** план v2 (после сверки с референсом и проверки фактов 22.12.2026). Готов к реализации.
**Основа:** [`django_project_generator`](https://github.com/Hildbjorn/django_project_generator), commit `9f42ed7` (ветка `main`) — повторяем UX, состав пресетов и качество результата. Тегов в репозитории нет, `__version__ = 1.2.0`, рабочее дерево грязное — фиксируем именно commit hash, а не «v1.3.0».
**Цель:** интерактивный генератор готового ASP.NET Core-проекта: мастер → каркас → scaffold → БД → админ → проверка → запуск с браузером.

### Что изменилось в v2

1. TFM: инструмент `net10.0`; генерируемые проекты — 10/11; 8/9 — legacy (EOL) и только при наличии SDK.
2. `dotnet new` больше не используется для каркаса (только `sln --format sln`): scaffold пишется целиком, с явным prune-списком.
3. `.slnx` исключён: `dotnet new sln --format sln`.
4. Миграции поставляются готовыми (по одной на auth-режим); `dotnet ef` — опция, а не шаг генерации.
5. `IdentityRole<Guid>` вместо `IdentityRole` для `ApplicationUser : IdentityUser<Guid>`.
6. `/api/*` отдаёт 401, а не 302 на логин.
7. Все пути (`App_Data`, ключи, письма) — от `ContentRootPath`.
8. `UseStaticFiles()` явно в `Program.cs`.
9. Нон-интерактивный режим: `--name`, `--admin-*`, `--yes`, `--no-admin`.
10. `--seed-admin` засевает, применяет миграции и выходит; креды — из конфига, env — override.
11. Капча: свой endpoint, токен в cookie; только регистрация (как в референсе).
12. Политика паролей задаётся явно и зеркалируется в инструменте.
13. Без jQuery и без `_ValidationScriptsPartial`; `admin.css` не переносим.
14. Добавлены контракты: зависимости, маршруты, ключи конфигурации, exit codes, «свежий клон».
15. Уточнены отклонения от паритета (пресет `plain` без авторизации/админа) и оценка сроков.

---

## 1. Принятые решения (ADR)

| # | Решение | Обоснование |
|---|---|---|
| 1 | Инструмент — **нативный .NET global tool** на C# | Целевая аудитория уже имеет .NET SDK; идиоматичная установка и обновление |
| 2 | **Отдельный новый репозиторий** `aspnet_project_generator` | Другой стек, сборка и релизный цикл; не ломает существующий Django-инструмент |
| 3 | **Полный паритет** с Django-генератором в v1 | 5 пресетов, 2 auth-режима, тесты, формат, self-test, автозапуск. Отклонения перечислены в §2.1 |
| 4 | API — **Minimal API** | Меньше кода, идиоматично для .NET 10 |
| 5 | Капча — **Edi.Captcha 6.1.0** (MIT, `net8.0`/`net10.0`, stateless) | Ближайший аналог `django-simple-captcha`: self-hosted, офлайн, без нативных зависимостей. Картинку отдаём своим endpoint'ом (§13) |
| 6 | Секреты — **user-secrets**, конфиг — `appsettings*.json` | Идиоматично для .NET; `.env` не тащим. Единый источник — §12 |
| 7 | Генерация — **свой scaffold целиком**; `dotnet new` только для `.sln` | Ревизия v1: `dotnet new` приносит `.slnx`, `MapStaticAssets`, jQuery, `Privacy/Error` и версии пакетов, ломающие CPM. Мы всё равно перезаписывали 100% файлов |
| 8 | Шаблонизация — **маркеры фич + плейсхолдеры** | Паритет с механикой `# feature:<name>`; синтаксис расширен на C#/Razor/XML (§10) |
| 9 | **Политика TFM**: инструмент `net10.0`, генерируемые — `net10.0`/`net11.0` | .NET 8 EOL 10.11.2026, .NET 9 EOL 12.05.2026; поддерживаются 10 LTS и 11 |
| 10 | **Миграции в scaffold**, `dotnet ef` — опция | Убирает зависимость генерации от сети, версии `dotnet-ef` и Design-time хоста |
| 11 | **Нон-интерактивный контракт** (флаги + env) | Без него невозможны собственные интеграционные тесты и CI |
| 12 | Фронтенд **без jQuery** и без `_ValidationScriptsPartial` | Референс демонстративно без jQuery; Bootstrap/HTMX/Chart.js его не требуют. Валидация — серверная + Bootstrap-классы |
| 13 | **Один источник конфигурации** | `appsettings` — несекретное, user-secrets — секреты, env — override. Дублей нет |
| 14 | Язык CLI и генерируемого сайта — **русский** | Паритет с референсом; i18n-фреймворк в v1 не входит |

### Зафиксированные допущения

- Имя пакета `Apg.Tool`, команда `apg`.
- Инструмент: `net10.0`, `<RollForward>LatestMajor</RollForward>` (запуск на 10/11+).
- Минимальный SDK для генерации — .NET 10; .NET 11 поддерживается; 8/9 — legacy-режим с предупреждением.
- `global.json` генерируется с `"rollForward": "latestMajor"`; опция `--no-global-json` отключает файл.
- SCSS: поставляем исходники и **скомпилированный** CSS; сборка SCSS не обязательна для запуска.
- `--plain`/`--no-color` — режим вывода; «чистый проект» — `--preset plain`.
- `--plain` в ASP.NET **не содержит** авторизации и админа (в Django их даёт `django.contrib.admin`) — см. §2.1.

---

## 2. Границы

**Входит в v1:** мастер, 5 пресетов, 2 auth-режима, EF Core/SQLite, готовые миграции, сид админа, капча, dev-почта, API, Chart.js, xUnit, формат, `--self-test`, автозапуск, документация, NuGet-упаковка, нон-интерактивный режим.

**Не входит в v1:** PostgreSQL/SQL Server, Docker, JWT/внешние провайдеры входа, SPA/Blazor-варианты, CI-деплой, i18n-фреймворк, `.slnx`, jQuery, модальные окна login/signup (только страницы), Django-admin-специфичные стили.

### 2.1 Зафиксированные отклонения от паритета

| Отклонение | Причина | Как компенсируем |
|---|---|---|
| `plain` без авторизации и админа | В ASP.NET нет встроенного admin-UI, а `plain` по определению без БД | Мастер не спрашивает админа для `plain`; README прямо говорит, что это заглушка. Критерий приёмки №1 имеет исключение |
| Капча только на регистрации | Так в референсе (`signup.html`), меньше точек отказа | §13; тест «неверный код → отказ» |
| Капча: 4 символа, буквы | Референс: math-challenge, длина 7 | Читаемость и офлайн; алфавит без похожих символов |
| Нет модалок login/signup | Модалки дублируют страницы и тянут JS | URL-паритет сохранён, UX — страницы |
| Нет `Privacy.cshtml` (из старого шаблона) | В референсе её нет | Единая страница `/error` + `/account/access-denied` |
| `format` вместо `ruff` | .NET-аналог | `.editorconfig` + анализаторы + `dotnet format` |

---

## 3. Архитектура инструмента

- **Пакет:** NuGet `Apg.Tool`, `PackAsTool=true`, `ToolCommandName=apg`.
- **Рантайм:** `net10.0`, `<RollForward>LatestMajor</RollForward>`.
- **Зависимости:** только BCL (+ `System.IO.Compression`); UI-слой свой (баннер, шаги, спиннер, ANSI, `--plain`, `NO_COLOR`). Никакого Spectre.Console.
- **Ресурсы:** `scaffold/` пакуется в `scaffold.zip` MSBuild-таргетом, кладётся как embedded resource, распаковывается в temp при старте и удаляется при выходе (включая обработку `Ctrl+C`).
- **Файловая запись:** UTF-8 без BOM, LF для всех текстовых файлов; `.sln` — как создаёт `dotnet new sln --format sln`.
- **Exit codes:** `0` — успех; `1` — ошибка выполнения (сборка, restore, БД); `2` — ошибка конфигурации/аргументов; `130` — прервано пользователем.

### Слои

```
Apg/
├── Program.cs            # вход, orchestration, exit codes
├── Cli/                  # ArgParser, Prompts, ConsoleUi, Steps, Spinner, PlainMode
├── Model/                # Preset, Feature, AuthMode, FrameworkChoice, ProjectName, PasswordPolicy
├── Generation/           # ScaffoldPackage, ProjectComposer, MarkerProcessor, ProjectWriter, ProjectGenerator, UserSecretsWriter, DevServerLauncher
├── Diagnostics/          # --self-test: состав scaffold и рендер-проба
```

---

## 4. Структура нового репозитория

```text
aspnet_project_generator/
├── src/Apg/
│   ├── Apg.csproj                      # PackAsTool, ToolCommandName=apg
│   ├── Program.cs
│   ├── Cli/ Model/ Generation/ Diagnostics/
│   └── Resources/scaffold.zip          # генерируется MSBuild-таргетом
├── scaffold/
│   ├── base/                           # лендинг, layout, EF, Identity, static, captcha
│   ├── plain/                          # «чистый» ASP.NET
│   ├── features/
│   │   ├── api/
│   │   ├── chartjs/
│   │   ├── tests/
│   │   ├── format/
│   │   ├── auth_identity/
│   │   └── auth_custom/
│   └── migrations/
│       ├── auth_identity/              # готовая InitialCreate
│       └── auth_custom/
├── tests/Apg.Tests/                    # unit
├── tests/Apg.IntegrationTests/         # генерация в temp + build/run
├── tools/pack-scaffold.ps1             # ручная перепаковка (в CI не нужна)
├── tools/pack-dist.ps1                 # single-file apg в dist/ для релиза
├── dist/                               # start.bat/start.sh и README.txt; бинарники не в git
├── .github/workflows/ci.yml
├── docs/{SPEC,USAGE,TROUBLESHOOTING,DEVELOPMENT}.md
├── Directory.Build.props
├── Directory.Packages.props
├── .editorconfig
├── .gitignore
└── README.md
```

---

## 5. Структура генерируемого проекта

Дерево ниже — для не-`plain` пресета; элементы с пометкой фичи присутствуют только при её включении.

```text
<target>/
├── global.json                     # SDK + rollForward: latestMajor (можно отключить)
├── Directory.Build.props           # TFM, Nullable, ImplicitUsings, DefaultItemExcludes(App_Data)
├── Directory.Packages.props        # Central Package Management, ManagePackageVersionsCentrally
├── .config/dotnet-tools.json       # dotnet-ef (опционально, для будущих миграций)
├── .editorconfig                   # feature:format
├── THIRD-PARTY-NOTICES.md          # лицензии Bootstrap/Icons/HTMX/Chart.js/Roboto/Edi.Captcha
├── .gitignore
├── README.md                       # только про включённое
├── <Project>.sln                   # формат sln (не slnx)
└── src/
    ├── <Project>/
    │   ├── <Project>.csproj
    │   ├── Program.cs
    │   ├── appsettings.json
    │   ├── appsettings.Development.json
    │   ├── Properties/launchSettings.json     # http://127.0.0.1:8000
    │   ├── AppOptions.cs
    │   ├── Data/
    │   │   ├── AppDbContext.cs                # : IdentityDbContext<ApplicationUser, IdentityRole<TKey>, TKey>
    │   │   ├── ApplicationUser.cs
    │   │   ├── DbSeeder.cs
    │   │   └── Migrations/                    # копия из scaffold/migrations/<auth_mode>
    │   ├── Services/
    │   │   ├── DevEmailSender.cs
    │   │   ├── CaptchaService.cs              # обёртка над IStatelessCaptcha
    │   │   └── PasswordRules.cs               # те же правила, что в PasswordOptions
    │   ├── Endpoints/
    │   │   ├── CaptchaEndpoints.cs            # GET /captcha-image
    │   │   └── ApiEndpoints.cs                # feature:api
    │   ├── Pages/
    │   │   ├── _ViewImports.cshtml
    │   │   ├── _ViewStart.cshtml
    │   │   ├── Shared/{_Layout,_Header,_NavLinks,_Footer,_Favicons,_UserMenu}.cshtml
    │   │   ├── Index.cshtml(.cs)
    │   │   ├── Error.cshtml(.cs)              # код статуса в query
    │   │   └── Account/                       # auth-фичи, см. §8.4
    │   ├── App_Data/                          # app.db, keys/, emails/, uploads/ (gitignored)
    │   └── wwwroot/
    │       ├── lib/{bootstrap,bootstrap-icons,htmx,chartjs}/   # bootstrap — только js
    │       ├── css/{main.css,chartjs.css}
    │       ├── scss/{main.scss,_variables.scss,…}
    │       ├── js/{app.js,chartjs-init.js}   # site.js — имя шаблонного файла, не используем
    │       ├── fonts/
    │       └── img/                           # логотип, favicon-набор
    └── <Project>.Tests/                       # feature:tests
```

Замечания:

- Bootstrap **CSS** вкомпилирован в `main.css` (в референсе отдельного `bootstrap.css` нет); отдельно поставляется только `bootstrap-icons.css` + шрифт.
- `admin.css`/`admin.js` из референса — стили Django-admin, не переносим.
- `App_Data` исключается из watch и из git.

---

## 6. CLI

| Флаг | Назначение |
|---|---|
| `--target DIR` | каталог проекта (по умолчанию текущий) |
| `--name NAME` | имя проекта (C#-идентификатор); без флага — интерактивно / из имени каталога |
| `--port PORT` | порт dev-сервера (8000); если занят — следующий свободный |
| `--no-runserver` / `--no-run` | не запускать сервер |
| `--no-browser` | не открывать браузер |
| `--plain`, `--no-color` | без цветов, рамок, анимации |
| `-v`, `--verbose` | полный вывод команд |
| `--preset plain / minimal / standard / chartjs / full` | состав проекта (по умолчанию `standard`) |
| `--auth identity / custom` | режим авторизации |
| `--api/--no-api`, `--chartjs/--no-chartjs`, `--tests/--no-tests`, `--format/--no-format` | переключатели фич |
| `--framework 10 / 11` | целевой TFM (8/9 — legacy, с предупреждением) |
| `--admin-email EMAIL` | e-mail админа (нон-интерактивный режим) |
| `--admin-username NAME` | username админа (`identity`, по умолчанию `admin`) |
| `--no-admin` | не создавать админа и не спрашивать креды |
| `--yes` | принять все значения по умолчанию (CI) |
| `--no-global-json` | не создавать `global.json` |
| `--self-test` | проверить ресурсы и выйти |
| `--dry-run` | показать план без записи |
| `--version`, `-h/--help` | версия и справка |

Без аргументов в интерактивной консоли (в том числе при двойном клике по `apg.exe`) запускается мастер; с перенаправленным `stdin` печатается справка, чтобы CI не зависал.

### 6.1 Правила

- Если задан `--preset`, `--auth` или любой переключатель — вопрос о составе не задаётся; `--preset` без переключателей берёт состав пресета, auth = `custom` (или `--auth`).
- `--preset plain` несовместим с `--api/--chartjs/--tests/--format` → ошибка (exit 2). `--auth` для `plain` игнорируется **с предупреждением** (как в референсе).
- `--preset` без `--framework` и при нескольких SDK → вопрос о TFM; при одном SDK — без вопроса.
- Нон-интерактивный режим (`stdin` не TTY или `--yes`): при отсутствии `--name` берётся имя каталога, пароль админа — из `APG_ADMIN_PASSWORD`; если админ нужен, а пароля нет — ошибка exit 2 без зависания на промпте.
- Каталог проверяется до вопросов о пароле и пресете: непустой `--target` → сразу ошибка exit 2. В мастере занятый текущий каталог не ошибка — предлагается подпапка с именем проекта (по умолчанию), так что `apg.exe`, запущенный двойным кликом из своей папки, работает без ручного `--target`.
- Порт dev-сервера тоже проверяется перед запуском: занятый (8000 часто держит Django-версия) не роняет генерацию, а заменяется следующим свободным; в отчёте видно, какой порт выбран. Если заняты все 20 подряд — ошибка exit `1` с просьбой освободить порт или указать `--port`.
- `--self-test` не требует SDK и ничего не пишет на диск (кроме temp, удаляемого после).
- `--dry-run` печатает план и полный список файлов, ничего не создаёт.

### 6.2 Переменные окружения

| Переменная | Назначение |
|---|---|
| `APG_ADMIN_EMAIL` | e-mail админа, если не задан флагом |
| `APG_ADMIN_USERNAME` | username админа (`identity`) |
| `APG_ADMIN_PASSWORD` | пароль админа в нон-интерактивном режиме |
| `NO_COLOR`, `TERM=dumb` | как `--plain` |
| `APG_DOTNET` | путь к `dotnet`, если нужен не из `PATH` |

---

## 7. Мастер

Порядок:

1. Проверка ОС, `dotnet --list-sdks`, версии инструмента, ресурсов (`scaffold.zip` распакован, манифест цел).
2. Целевой каталог: создать при необходимости; отказ, если каталог не пуст или в нём уже есть `src/`. Для явного `--target` проверка идёт сразу, до вопросов; в мастере занятый текущий каталог (частый случай при двойном клике по `apg.exe`) даёт вопрос «Каталог проекта» с подпапкой `<текущий>/<Проект>` по умолчанию. Предупреждение, если рядом `scaffold/`/`.git` и это похоже на репозиторий-шаблон.
3. Имя проекта: по умолчанию имя каталога → транслитерация → `PascalCase`; валидация C#-идентификатора и зарезервированных имён (`Data`, `Pages`, `Services`, `Endpoints`, `Properties`, `App_Data`, `Shared`, `Account`, `wwwroot`, `bin`, `obj`, `src`, `App`, `Program`…). Site name = имя проекта, разбитое по границам слов (`MyProject` → `My Project`), т.е. `Regex.Replace(name, "(?<=[a-z0-9])(?=[A-Z])", " ")`; переопределение флагом не предусмотрено.
4. TFM — только из установленных SDK; если вариант один, вопрос не задаётся.
5. Пресет; при «ручном выборе» — сначала режим авторизации, затем фичи (как в референсе).
6. Режим авторизации (если ещё не выбран и не `plain`).
7. Админ (кроме `plain` и `--no-admin`): `custom` → e-mail; `identity` → username (по умолчанию `admin`) + e-mail. Пароль скрыто, дважды, минимум 8 символов; проверка локальными правилами (см. §8.3) сразу, без запуска приложения. Финальная проверка — сидером.
8. Сводка (проект, TFM, пресет, фичи, auth, логин, каталог, порт, режим вывода) + подтверждение «Создать проект?» (в `--yes`/нон-интерактиве — автоматически).
9. Генерация и отчёт.

Шаги прогресса (`Steps`, 9): окружение → зависимости → каркас → scaffold → конфигурация → миграции → сборка → админ → запуск.

---

## 8. Пресеты, фичи, авторизация

### 8.1 Пресеты

`PRESETS = plain, minimal, standard, chartjs, full`; `DEFAULT_PRESET = standard`. Каждый пресет — это ровно набор фич (`plain` — пустой набор плюс своя база), отдельной «логики пресета» в генераторе нет.

| Пресет | Состав |
|---|---|
| `plain` | `Program.cs` + `csproj` + `appsettings` + заглушка `/`; без EF, Identity, Bootstrap, HTMX, SCSS, капчи, админа |
| `minimal` | база: EF Core + SQLite + лендинг + локальные Bootstrap 5 (JS) / Bootstrap Icons / HTMX / шрифты + `main.css`/SCSS-исходники + капча + auth |
| `standard` | база + Minimal API (`/api/health`, `/api/me`) — пресет по умолчанию |
| `chartjs` | база + API + локальный Chart.js + секция «Скорость запуска» |
| `full` | база + API + Chart.js + xUnit + `format` |

### 8.2 Фичи

`FEATURE_ORDER = api, chartjs, tests, format`; `AUTH_FEATURES = auth_identity, auth_custom`.

- `api` — `Endpoints/ApiEndpoints.cs`, маркеры в `Program.cs` и меню; пакет не нужен (встроенный minimal API).
- `chartjs` — `wwwroot/lib/chartjs/chart.umd.min.js`, `wwwroot/js/chartjs-init.js`, `wwwroot/css/chartjs.css`, секция `#chartjs` в `Index.cshtml`, пункт меню и ссылка в подвале.
- `tests` — проект `src/<Project>.Tests` (xUnit + `Microsoft.AspNetCore.Mvc.Testing`); проект создаётся **только** при этой фиче.
- `format` — `.editorconfig` в корне + `EnableNETAnalyzers`/`AnalysisLevel=latest` в `Directory.Build.props` + README-раздел `dotnet format`. Без фичи анализаторы выключены, но `Nullable`/`ImplicitUsings` включены всегда.
- `auth_identity` / `auth_custom` — взаимоисключающие, ровно один на не-`plain` пресет.

### 8.3 Режимы авторизации (`AUTH_ORDER = identity, custom`, по умолчанию `custom`)

| Режим | Состав |
|---|---|
| `identity` | `ApplicationUser : IdentityUser` (ключ `string`), `AddIdentity<ApplicationUser, IdentityRole>` + **свои** Razor Pages (без `AddDefaultIdentity`), вход по username, регистрация с капчей, сброс пароля, профиль (`username`, e-mail, имя, фамилия), список пользователей. Подтверждение почты не требуется |
| `custom` | `ApplicationUser : IdentityUser<Guid>`, `AddIdentity<ApplicationUser, IdentityRole<Guid>>` + `IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`; вход по e-mail (`FindByEmailAsync` + `CheckPasswordAsync` + `SignInAsync`), `RequireConfirmedAccount = true`, профиль (`displayName`, company, phone, avatar), подтверждение почты, сброс пароля, список пользователей |

**Политика паролей** (общая, задаётся явно в `Program.cs` и зеркалируется в `PasswordPolicy` инструмента и `PasswordRules` генерируемого проекта):
`RequiredLength=8`, `RequireDigit=true`, `RequireLowercase=true`, `RequireUppercase=true`, `RequireNonAlphanumeric=true`, `RequiredUniqueChars=1`; lockout — 5 попыток / 5 минут. Мастер проверяет те же правила локально (без запуска приложения), сидер проверяет ещё раз через `UserManager` и падает с понятной ошибкой.

Общие правила:

- URL-паритет в обоих режимах: `/account/login`, `/account/signup`, `/account/logout`, `/account/profile`, `/account/users`, `/account/password-reset`, `/account/password-reset/confirm`, `/account/confirm-email`, `/account/access-denied`.
- Маршруты задаются явно (`@page "/account/login"`), не через area Identity.
- Cookie: `LoginPath=/account/login`, `AccessDeniedPath=/account/access-denied`, `SlidingExpiration=true`; для путей `/api/*` challenge → **401**, не редирект.
- Правки общих файлов (`Program.cs`, `_Layout.cshtml`, `_NavLinks.cshtml`, `_UserMenu.cshtml`, `_Footer.cshtml`, `Index.cshtml`, `ApiEndpoints.cs`, `README.md`) — в маркерах `feature:auth_identity` / `feature:auth_custom`.
- Админ создаётся подтверждённым, с ролью `Administrator`; роль создаётся сидером.
- Капча — только на регистрации (вход и сброс без капчи).

### 8.4 Маршруты

| URL | Страница/endpoint | Доступ |
|---|---|---|
| `/` | `Index` | анонимно |
| `/error` | `Error` (код в query) | анонимно |
| `/account/login` | `Account/Login` | анонимно, если уже вошёл — редирект на `/` |
| `/account/signup` | `Account/Signup` | анонимно |
| `/account/logout` | `Account/Logout` (POST) | авторизован |
| `/account/profile` | `Account/Profile` | авторизован |
| `/account/users` | `Account/Users` | роль `Administrator` |
| `/account/password-reset` | `Account/PasswordReset` | анонимно |
| `/account/password-reset/confirm` | `Account/PasswordResetConfirm` | анонимно, по токену |
| `/account/confirm-email` | `Account/ConfirmEmail` | анонимно, по токену |
| `/account/access-denied` | `Account/AccessDenied` | анонимно |
| `/account/avatar` | `GET`, файл из `App_Data/uploads/avatars` | владелец или `Administrator` (только `custom`) |
| `/captcha-image` | `GET`, PNG + cookie-токен | анонимно |
| `/api/health` | `GET` | анонимно (feature:api) |
| `/api/me` | `GET` | авторизован, иначе 401 (feature:api) |

---

## 9. Пайплайн генерации

1. Разбор args, проверка SDK и ресурсов, подготовка каталога, разрешение пресета/фич/auth.
2. Каркас:
   - `dotnet new sln -n <Project> --format sln` (явно `sln`, не `slnx`);
   - overlay `scaffold/base` или `scaffold/plain`;
   - overlay `scaffold/features/<name>` для каждой включённой фичи;
   - `dotnet sln add src/<Project>/<Project>.csproj` (+ тестовый проект при `tests`);
   - тестовый `.csproj` и `ProjectReference` берутся из scaffold, не из шаблона (CPM: никаких `Version` в `PackageReference`).
3. Конфигурационные файлы: `global.json` (если не `--no-global-json`), `Directory.Build.props`, `Directory.Packages.props`, `.config/dotnet-tools.json` — собираются генератором по выбранным TFM/фичам; `.gitignore` берётся из overlay.
4. Санитизация: пропустить `bin/`, `obj/`, `.vs/`, `.idea/`, `*.user`, `.gitkeep`; если в scaffold попали запрещённые файлы (`wwwroot/lib/jquery*`, `wwwroot/css/site.css`, `wwwroot/js/site.js`, `Pages/Privacy*`, `_ValidationScriptsPartial.cshtml`) — падать, а не молча удалять. Тот же список проверяется интеграционными тестами.
5. Обработка маркеров **по всему дереву** (удаление блоков выключенных фич; ошибка при несбалансированных/неизвестных маркерах) и подстановка `__PROJECT_NAME__`, `__ROOT_NAMESPACE__`, `__SITE_NAME__` — включая только что созданные конфиги.
6. Копирование миграций: `scaffold/migrations/<auth_mode>` → `src/<Project>/Data/Migrations`.
7. `dotnet restore` (единственная сетевая операция, кроме неё генерация офлайн).
8. Для не-`plain` и не-`--no-admin`: креды администратора пишутся прямо в user-secrets (`%APPDATA%\Microsoft\UserSecrets\<id>\secrets.json` или `~/.microsoft/usersecrets/<id>/secrets.json`) — это эквивалент `dotnet user-secrets set`, но пароль не попадает в аргументы процесса и в вывод. `UserSecretsId` уже есть в `.csproj`, `dotnet user-secrets init` не нужен. Строка подключения остаётся в `appsettings.json`.
9. `dotnet build`; при `tests` — `dotnet test`.
10. Сид админа: `dotnet run --project src/<Project> --no-build -- --seed-admin` с `App__SeedAdmin__Email/UserName/Password` в окружении (env перекрывает user-secrets). Приложение применяет миграции, создаёт админа с ролью `Administrator` и подтверждённой почтой, затем **выходит**, не поднимая Kestrel; повторный запуск идемпотентен. Шаг пропускается при `plain` и `--no-admin` (тогда миграции применятся при первом запуске в Development).
11. Итоговая сводка: логин администратора, путь к `App_Data/app.db` (если админ создан), URL, каталог, время, команды (`dotnet run`, `dotnet test`, `dotnet format`). Пароль не печатается.
12. Запуск: `dotnet watch run --project src/<Project> --no-hot-reload --no-launch-profile -- --urls http://127.0.0.1:<port>` плюс `ASPNETCORE_URLS` в окружении. Перед запуском порт проверяется: если он занят (частый случай — 8000 держит Django-версия или второй dev-сервер), берётся первый свободный из следующих 20 и в отчёте печатается «Порт 8000 занят — использую 8001». `--no-launch-profile` обязателен: иначе `launchSettings.json` с `applicationUrl` перебивает выбранный порт. `DOTNET_WATCH_SUPPRESS_EMOJIS=1`; `DefaultItemExcludes` уже исключает `App_Data` из watch. Polling готовности (`GET /` → 200/302, таймаут 30 с) → браузер → `Ctrl+C` останавливает дерево процессов.
13. `--self-test`: целостность zip, ключевые файлы, баланс и имена маркеров, отсутствие `__*__`, композиция `plain`/`minimal`/`full` в памяти, проверка состава по фичам; ничего не создаёт в целевом каталоге.

---

## 10. Сквозные правила шаблонов

- Плейсхолдеры: `__PROJECT_NAME__`, `__ROOT_NAMESPACE__`, `__SITE_NAME__`.
- Маркеры по типам файлов:

| Тип файла | Открытие | Закрытие |
|---|---|---|
| C#, JS, SCSS | `// # feature:api` | `// # /feature:api` |
| HTML, Razor, XML, `.csproj`/`.props`, Markdown | `<!-- # feature:api -->` | `<!-- # /feature:api -->` |
| Текст/`#`-совместимое (`.gitignore`, `.editorconfig`, `.txt`) | `# feature:api` | `# /feature:api` |

- Парсер определяет синтаксис по расширению файла (три формы из таблицы) и при генерации **падает** на несбалансированном маркере, чужом закрытии или неизвестном имени фичи (в референсе стек просто делает `pop()` — это исправляем).
- `--self-test` дополнительно проверяет имена маркеров по списку фич и отсутствие маркеров после рендера.
- JSON-файлы (`appsettings*.json`, `launchSettings.json`) маркеров не содержат: условные фрагменты собираются генератором до записи, файл обязан быть валидным JSON сразу после генерации.
- README генерируемого проекта собирается из блоков по включённым фичам.
- Все текстовые файлы — UTF-8 без BOM, LF.

---

## 11. Спецификация scaffold

### 11.1 База (`scaffold/base`)

`Program.cs` (порядок обязателен):

1. `var dataDir = Path.Combine(builder.Environment.ContentRootPath, "App_Data"); Directory.CreateDirectory(dataDir);`
2. `AddRazorPages()`, `AddDbContext<AppDbContext>(o => o.UseSqlite(connectionString))`, где строка берётся из `ConnectionStrings:Default`, а относительный `Data Source` превращается в абсолютный от `ContentRootPath` (через `SqliteConnectionStringBuilder`).
3. DataProtection: `PersistKeysToFileSystem(Path.Combine(dataDir, "keys"))` + `SetApplicationName("__PROJECT_NAME__")`.
4. Identity (маркеры режимов) + явные `PasswordOptions` (§8.3) + `ConfigureApplicationCookie` с `LoginPath`/`AccessDeniedPath`/`SlidingExpiration` и `OnRedirectToLogin` → 401 для `/api/*`.
5. `AddStatelessCaptcha(...)`, `AddScoped<ICaptchaService, CaptchaService>()`, `AddSingleton<IEmailSender<ApplicationUser>, DevEmailSender>()`.
6. `app.UseStatusCodePagesWithReExecute("/Error", "?code={0}")`, `app.UseStaticFiles()`, `app.UseRouting()`, `app.UseAuthentication()`, `app.UseAuthorization()`, `app.MapRazorPages()`, `app.MapCaptchaEndpoints()`, маркер `auth_custom` → `app.MapAvatarEndpoints()`, маркер `api` → `app.MapApiEndpoints()`.
7. `if (args.Contains("--seed-admin")) { await app.MigrateAndSeedAsync(); return; }` и `if (args.Contains("--send-test-email")) { await app.SendTestEmailAsync(адрес); return; }` **до** `app.Run()`. В Development — `db.Database.Migrate()` при старте; служебные команды Kestrel не запускают.
8. `public partial class Program { }` в конце файла (для `WebApplicationFactory`).

`UseStaticFiles()`, а не `MapStaticAssets()` — предсказуемо на всех поддерживаемых TFM; fingerprinting в стартере не нужен. Для Razor включён `WebEncoderOptions` с `UnicodeRanges.All`: русский текст остаётся читаемым, а не превращается в `&#x...;`. Для Identity нужен пакет `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (он не входит в shared framework).

Layout: `_Layout.cshtml` + `_Header`, `_NavLinks`, `_Footer`, `_Favicons` (favicon-набор, `theme-color`), `_UserMenu` (вход/профиль/выход либо ссылки login/signup). Спиннер, «наверх», flash-сообщения — простыми партиалами без JS-фреймворков.

Лендинг `Index.cshtml`: hero → «О шаблоне» → «Стек технологий» → (маркер) «Скорость запуска»; секции в высоту экрана, адаптивность; пункты меню и подвал — с маркерами фич. Тексты — русские.

Статика: перенести из репозитория-аналога (`scaffold/src/static/`) — `bootstrap/icons`, `bootstrap/js/bootstrap.bundle.min.js`, `htmx`, `fonts` (Roboto + bootstrap-icons), `img` (логотип/favicon), `css/main.css`, `scss/*`; добавить `THIRD-PARTY-NOTICES.md` и LICENSE-файлы библиотек.

`Data/AppDbContext.cs` + `ApplicationUser.cs` (базовая форма), `Data/DbSeeder.cs` (роль `Administrator`, админ из `App:SeedAdmin:*`, идемпотентно, плюс `ApplyMigrationsAsync` и `SendTestEmailAsync`), `Data/Migrations/*` — готовая миграция `InitialCreate` и снапшот модели для каждого режима auth (копируются из `scaffold/migrations/<mode>`).
`Services/DevEmailSender.cs`: `IEmailSender<ApplicationUser>` → консоль + `App_Data/emails/*.eml` (путь от `ContentRootPath`).
`appsettings*.json`: `ConnectionStrings:Default` (относительный путь, но код переопределяет его на абсолютный), `App:SiteName`, `App:SeedAdmin:*` (без пароля), логирование; `appsettings.Development.json` — dev-почта, `DetailedErrors`, логи EF.
`Properties/launchSettings.json`: только http, `http://127.0.0.1:8000`, `launchBrowser=false`.

`_ViewImports`/`_ViewStart`, `Error.cshtml(.cs)` (код статуса из query). `_ValidationScriptsPartial` **не используется** (нет jQuery).

`Pages/Account/` в базе содержит общие для обоих режимов страницы: `Logout`, `Users`, `PasswordReset`, `PasswordResetConfirm`, `AccessDenied`; flash-сообщения выводятся партиалом `Shared/_Messages.cshtml`. `Services/RussianIdentityErrorDescriber.cs` переводит ошибки Identity. Зависящие от режима страницы (`Login`, `Signup`, `Profile`, `ConfirmEmail`) и `Endpoints/AvatarEndpoints.cs` лежат в `features/auth_identity` / `features/auth_custom` (§11.3–11.4).

### 11.2 `plain`

Свой `Program.cs` (minimal API, `MapGet("/", ...)` с заглушкой), `csproj`, `appsettings.json`, `launchSettings.json`, `.gitignore`, README, `global.json`. Без EF/Identity/статики/капчи/админа. Секретов нет, `--seed-admin` не поддерживается.

### 11.3 `auth_identity`

`Pages/Account/{Login,Signup,Logout,Profile,Users,PasswordReset,PasswordResetConfirm,ConfirmEmail,AccessDenied}.cshtml(.cs)` с явными маршрутами `@page "/account/..."` (не стандартный `Areas/Identity`, не `AddDefaultIdentity`). Письма отправляются общим `DevEmailSender` из базы (§11.1) — отдельный отправитель не нужен.
Вход: `FindByNameAsync` + `PasswordSignInAsync` (lockout после 5 попыток, «Запомнить меня»), после успеха — `ReturnUrl`, если он локальный.
Регистрация: `Username`, `Email`, `Password`, `ConfirmPassword`, имя и фамилия; капча обязательна (§13), после создания пользователь сразу авторизован и попадает в профиль.
Профиль: username, e-mail, имя, фамилия; смена username/e-mail — через `SetUserNameAsync`/`SetEmailAsync`; ссылка на смену пароля.
Список пользователей: таблица (username, e-mail, роли, дата) без пагинации, доступ только роли `Administrator`; остальным — `/account/access-denied`.
E-mail не обязателен к подтверждению (`RequireConfirmedAccount=false`), страница `ConfirmEmail` носит справочный характер. Сброс пароля — через dev-почту, ответ одинаков для существующего и неизвестного адреса.
Ошибки Identity локализованы: `RussianIdentityErrorDescriber` в `Services/`; локальные правила пароля — `PasswordRules` (8 символов, цифра, строчная, заглавная, спецсимвол).

### 11.4 `auth_custom`

То же + `ApplicationUser : IdentityUser<Guid>` с `DisplayName`, `Company`, `Phone`, `AvatarPath`, `CreatedAt`; `IdentityRole<Guid>`; `UserName = Email`; вход по e-mail (`FindByEmailAsync` + `CheckPasswordAsync` + `SignInAsync`, счётчик неудач и блокировка); `RequireConfirmedAccount=true`.
Регистрация: e-mail, отображаемое имя, компания, телефон, пароль, капча; после создания пишется письмо подтверждения в `App_Data/emails`, пользователь попадает на `ConfirmEmail` (без токена — «проверьте почту», с токеном — подтверждение либо ошибка).
Профиль: отображаемое имя, компания, телефон и аватар; e-mail меняется только администратором (это логин). Аватар — в `App_Data/uploads/avatars` (не в `wwwroot`), принимаются PNG/JPEG/WebP до 2 МБ, отдаётся `GET /account/avatar` с проверкой владельца или роли `Administrator`. Подтверждение и сброс пароля — через dev-почту.

### 11.5 `api`

`Endpoints/ApiEndpoints.cs`:
- `GET /api/health` → `{ status, version, utc }` (анонимно);
- `GET /api/me` → 401 без аутентификации, иначе `{ id, email, userName, displayName, roles }` (`displayName` — из профиля для `custom`, `UserName` для `identity`);
- `TypedResults`, `RequireAuthorization()`.

Обязательно: обработчик cookie-событий, иначе `/api/me` вернёт 302 на `/account/login`:

```csharp
builder.Services.ConfigureApplicationCookie(o => o.Events.OnRedirectToLogin = ctx =>
{
    if (ctx.Request.Path.StartsWithSegments("/api"))
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }
    ctx.Response.Redirect(ctx.RedirectUri);
    return Task.CompletedTask;
});
```

### 11.6 `chartjs`

`wwwroot/lib/chartjs/chart.umd.min.js` (локальная сборка, без `sourceMappingURL`), `wwwroot/css/chartjs.css`, `wwwroot/js/chartjs-init.js`, секция `#chartjs` в `Index.cshtml` + маркеры в меню/подвале. Без jQuery.

### 11.7 `tests`

xUnit + `WebApplicationFactory<Program>` (`public partial class Program`), отдельная SQLite-БД в temp на прогон (не in-memory: нужны миграции Identity), удаление файла в `Dispose` после `SqliteConnection.ClearAllPools()`. Тестовая фабрика (`Support/TestAppFactory.cs`):
- переопределяет `ConnectionStrings:Default` через `ConfigureAppConfiguration` и отключает `App:SeedAdmin` (в памяти, поверх appsettings);
- подменяет `ICaptchaService` фейком с фиксированным кодом (`Support/FakeCaptchaService.cs`): токен и картинка свои, проверяется вся цепочка «cookie → форма → сервис»; в тестах используется реальный `GET /captcha-image`;
- создаёт пользователей напрямую через `UserManager` (подтверждённых) и выдаёт роль `Administrator`, чтобы не зависеть от почты.

Сценарии (`AccountTests`, `ApiTests`):
- `/` → 200; `/error` → страница ошибки;
- `/api/health` → 200 (при `api`);
- `/api/me` без куки → 401; с логином → 200;
- `chartjs`: на главной есть `canvas#chartjs-speed`, а `chartjs-init.js`, `chart.umd.min.js` и `chartjs.css` отдаются статикой;
- страницы `/account/*` анонимно → 200, `/account/profile` без входа → 302 на `/account/login`;
- регистрация без капчи → ошибка, с капчей → успех (в `identity` — сразу вход, в `custom` — письмо и ожидание подтверждения);
- вход/выход; `/account/users` не-админом → `/account/access-denied`, админом → 200;
- сброс пароля: письмо → ссылка → новый пароль → вход;
- для `custom`: подтверждение по ссылке из письма, загрузка аватара и запрет чужого аватара.

Сгенерированный набор проверяется интеграционными тестами генератора: `AccountPagesTests` (`--preset minimal --auth <mode> --tests`) и `FullPresetTests` (`--preset full`) прогоняют `dotnet test` внутри созданного решения и проверяют живой сайт.

### 11.8 `format`

`.editorconfig` (стиль C#, отступы, `dotnet_diagnostic`-правила) и в `Directory.Build.props`: `EnableNETAnalyzers=true`, `AnalysisLevel=latest`, `Nullable=enable`, `ImplicitUsings=enable`; README-раздел `dotnet format`. Без фичи — анализаторы выключены, `Nullable`/`ImplicitUsings`/`DefaultItemExcludes` остаются (это база, §5).

---

## 12. Конфигурация и секреты

### 12.1 Единый источник

| Ключ | Где живёт | Секрет |
|---|---|---|
| `ConnectionStrings:Default` | `appsettings.json` (относительный) + переопределение абсолютным путём в коде | нет |
| `App:SiteName` | `appsettings.json` (`__SITE_NAME__`) | нет |
| `App:SeedAdmin:Email` | `appsettings.json` (пусто) → user-secrets при генерации | да (PII) |
| `App:SeedAdmin:UserName` | `appsettings.json` (пусто) → user-secrets | нет |
| `App:SeedAdmin:Password` | **только** user-secrets / `APG_ADMIN_PASSWORD` | да |
| `Captcha` (Letters/CodeLength/TokenExpiration) | `appsettings.json` | нет |
| `DataProtection` (путь ключей) | код + `App_Data/keys` | нет |
| `Logging`, `DetailedErrors` | `appsettings*.json` | нет |

- `.csproj` содержит `UserSecretsId`, подставленный генератором (`__USER_SECRETS_ID__`); `dotnet user-secrets init` не требуется.
- `Captcha:SharedKey` **не используется**: `AddStatelessCaptcha` шифрует токен через DataProtection; shared-key режим не включаем.
- `App_Data/` в `.gitignore` (БД, ключи DataProtection, письма, аватары).
- DataProtection: `PersistKeysToFileSystem(Path.Combine(ContentRootPath, "App_Data", "keys"))`, `SetApplicationName(<Project>)` — обязательное условие работы stateless-капчи после рестарта.

### 12.2 Свежий клон

Приложение должно запускаться на новой машине без user-secrets:

- все несекретные ключи есть в `appsettings.json`/`appsettings.Development.json`;
- отсутствие `App:SeedAdmin:*` не мешает старту (сид — отдельная команда);
- README объясняет ключи `App:SeedAdmin:*`, переменные окружения `App__SeedAdmin__*` и то, что user-secrets не переносятся между машинами (и подключаются только в Development);
- БД создаётся миграциями в Development при старте.

### 12.3 Служебные команды приложения

| Команда | Действие |
|---|---|
| `dotnet run --project src/<Project> -- --seed-admin` | применить миграции, создать роль `Administrator` и админа, выйти с кодом 0; повторный запуск безопасен |
| `dotnet run --project src/<Project> -- --send-test-email <адрес>` | записать письмо в `App_Data/emails/*.eml`, проверить dev-почту без SMTP, выйти |

Обе команды не поднимают Kestrel. Креды сида читаются из user-secrets (только Development) или переменных окружения `App__SeedAdmin__*`.

---

## 13. Капча (Edi.Captcha 6.1.0)

- Пакет в `Directory.Packages.props`; версия пиньится (6.1.0, MIT, `net8.0`/`net10.0`).
- Режим **stateless** (`AddStatelessCaptcha`) — без сессии и Redis; токен шифруется DataProtection, поэтому ключи должны персиститься (§12.1).
- У пакета **нет** middleware для картинки: `IStatelessCaptcha.GenerateCaptcha(w, h)` возвращает `{ Token, ImageBytes }`, валидация — `Validate(code, token)`. Поэтому:
  - `GET /captcha-image` (свой endpoint) отдаёт PNG и ставит HttpOnly-cookie с токеном (`Path=/`, `SameSite=Lax`, `Max-Age=300`);
  - форма отправляет только код; страница берёт токен из cookie и вызывает `Validate`;
  - обновление картинки — `<img src="/captcha-image?t=...">` (cache-buster), без JS и jQuery;
  - при успехе cookie удаляется, при ошибке — сообщение и новая картинка. Оговорка: stateless-токен живёт до истечения `TokenExpiration`, поэтому «одноразовость» обеспечивается на уровне UX (удаление cookie), а не криптографически — для стартера это приемлемо.
- Альтернатива (если cookie мешает): JSON `{ token, imageBase64 }` + скрытое поле через 5 строк JS. В v1 выбираем cookie-вариант.
- Валидация — **до** `ModelState`-проверок Identity; ошибка капчи не раскрывает, существует ли e-mail.
- Настройки: `CodeLength=4`, `Letters="2346789ABCDEFGHJKLMNPRTUVWXYZ"` (без похожих), `TokenExpiration=5 мин`.
- Капча только на `/account/signup` (как в референсе). `plain` — без капчи и без пакета.

---

## 14. Тесты инструмента

**Unit (`Apg.Tests`):** транслитерация/`PascalCase`/валидация имён и резервированных слов; резолв пресетов, дефолт `standard`, конфликт `plain` + фичи (exit 2), игнор `--auth` для `plain`; парсер args (включая `--no-*`, `--yes`, `--no-admin`); резолв фич/auth; политика паролей; обработчик маркеров (три синтаксиса, вложенность, чужое закрытие, неизвестное имя → ошибка); плейсхолдеры; `ReadmeBuilder`; генерация `global.json`/`Directory.*.props`; exit codes.

**Integration (`Apg.IntegrationTests`):** нон-интерактивная генерация (`--name`, `--yes`, `APG_ADMIN_PASSWORD`) в temp. Матрица — сокращённая: `plain`, `minimal/custom`, `minimal/identity`, `full/custom`; остальные комбинации — рендер-тест без сборки. Для каждой: `dotnet build`, `dotnet test` при `tests`, старт на свободном порту с `ASPNETCORE_URLS`, `GET /`=200, `/captcha-image`=200 при auth; отсутствие плейсхолдеров; отсутствие файлов выключенных фич и запрещённых файлов (`jquery`, `site.css`, `Privacy`).

**Integration, страницы и фичи:** `AccountPagesTests` генерирует `minimal --tests` в обоих режимах auth, проверяет страницы `/account/*` на живом сайте и прогоняет `dotnet test` в созданном решении; `FullPresetTests` делает то же для `full`, проверяет `/api/health`, 401 у `/api/me`, ассеты Chart.js, README по фичам и `dotnet format --verify-no-changes`; `PackagingTests` собирает `Apg.Tool.*.nupkg`, ставит его во временный `--tool-path` и прогоняет `apg --version` и `apg --self-test` из установленного пакета.

**Integration, данные (`DataAndAdminTests`):** генерация с админом создаёт `App_Data/app.db`; в `AspNetUsers` есть подтверждённый пользователь с хэшем пароля и ролью `Administrator`; повторный `--seed-admin` без env работает из user-secrets и не плодит дубликатов; `--send-test-email` пишет `.eml` в `App_Data/emails`; после удаления базы старт в Development применяет миграции заново.

**Self-test:** целостность `scaffold.zip`; наличие ключевых файлов и ассетов (CSS/JS/шрифты/favicon); баланс и имена маркеров; отсутствие `__*__`; рендер scaffold во temp со всеми фичами и проверка состава (файлы включённых фич есть, выключенных — нет); отсутствие jQuery; `--self-test` не пишет в целевой каталог и возвращает 0.

---

## 15. CI

- `windows-latest` + `ubuntu-latest`, .NET SDK 10 (11 — отдельная job по желанию).
- Шаги: `restore` → `build -warnaserror` (инструмент) → `dotnet format --verify-no-changes` → `dotnet test` (unit + integration) → `dotnet pack` (`zip` собирается MSBuild-таргетом) → `apg --self-test`; `.nupkg` уходит артефактом job.
- `tools/pack-scaffold.ps1` — только для ручной перепаковки; сборка и пакет не зависят от него.
- Кэш NuGet; артефакт `.nupkg` на тег; отдельный шаг `dotnet format --verify-no-changes` для сгенерированного `full` (в integration).

---

## 16. Упаковка и релиз

- `dotnet pack src/Apg` → `Apg.Tool.<version>.nupkg`; zip детерминированный (фиксированные timestamps), иначе пакет «шумит» в diff.
- Локальная проверка: `dotnet tool install -g --add-source ./artifacts Apg.Tool`, затем `apg --version` и `apg --self-test`. То же автоматически делает `PackagingTests` во временном `--tool-path`.
- Публикация в NuGet + GitHub Release.
- Версионирование: `0.1.0` (прототип) → `1.0.0` (паритет v1) → далее semver.
- `dist/` — аналог `dist/cdp.pyz` из Django-версии: `pwsh tools/pack-dist.ps1` публикует framework-dependent single-file (`dist/apg.exe` для `win-x64`, `dist/apg` для `linux-x64`/`osx-arm64`), флаг `-SelfContained` даёт автономный вариант (~70 МБ). Готовые бинарники лежат в репозитории вместе с `dist/README.txt` (памятка) и `dist/start.bat`/`start.sh`, поэтому каталог `dist/` можно просто скопировать на другую машину и запустить; пересобираются они тем же скриптом перед релизом.

---

## 17. Roadmap по фазам

| Фаза | Задачи | Definition of Done |
|---|---|---|
| **0. Bootstrap** | Установить .NET SDK 10; создать репозиторий, `.sln` (`--format sln`), `Directory.*`, CI-скелет; вынести `Console`-слой, exit codes | `dotnet build` зелёный, `apg --version` работает |
| **1. Модель и CLI** | args, промпты, имя/валидация, `Preset/Feature/AuthMode/FrameworkChoice`, `PasswordPolicy`, `--dry-run`, нон-интерактивные флаги | Unit-тесты на модель и парсер зелёные |
| **2. Пайплайн + база** | свой scaffold, `sln`, маркеры, плейсхолдеры, санитизация, `plain`, `minimal`, лендинг, статика, restore, build, run, браузер | `--preset plain` и `--preset minimal` создают проект, `/`=200, нет запрещённых файлов, браузер открывается |
| **3. Данные** | EF Core/SQLite, `AppDbContext` + модели Identity (без UI), готовые миграции, `--seed-admin` (exit), dev-почта, DataProtection, абсолютные пути | Админ создан и подтверждён, письма пишутся в `App_Data/emails`, БД в `App_Data/app.db` |
| **4. Авторизация** | `identity`, затем `custom`: страницы, маршруты, профиль, сброс, подтверждение, капча, список пользователей, 401 для API | Все `/account/*` отвечают, вход/выход/сброс работают в обоих режимах; админ входит |
| **5. Фичи** | `api`, `chartjs`, `tests`, `format`; README по фичам | `--preset full` проходит `dotnet test`, `/api/*` и диаграмма работают |
| **6. Релиз** | `--self-test`, упаковка, docs, матрица проверок, `--no-color` | `apg --self-test` = 0; пакет ставится глобально; документация полная |

Статус: фазы 0–6 закрыты: работают все пресеты, миграции, сид администратора, страницы аккаунта, фичи (`api`, `chartjs`, `tests`, `format`); `apg --self-test` = 0, пакет собирается и ставится как tool. Дальше — публикация в NuGet и тег релиза.

Оценка: **20–30 рабочих дней** для одного разработчика; критический путь — фаза 4 (два режима с разными моделями данных, 9 страниц × 2, письма, капча). Фазы 0–3 дают рабочий `plain`/`minimal` примерно к 10–12-му дню; фаза 4 добавляет вход/регистрацию, профиль и админ-список в обоих режимах.

---

## 18. Критерии приёмки (паритет)

1. Мастер задаёт те же вопросы в том же порядке, что Django-версия; исключение — `plain` (там нет админа, отклонение зафиксировано в §2.1).
2. Все 5 пресетов генерируются; `plain` отвергает фичи (exit 2) и игнорирует `--auth` с предупреждением.
3. Оба auth-режима дают одинаковый набор URL и работающий сброс пароля.
4. Капча работает офлайн; неверный код блокирует регистрацию; после успеха cookie с токеном удаляется.
5. Сгенерированный проект собирается без предупреждений (для `format`+`full` — ноль warnings); `dotnet test` для `full` зелёный.
6. `/`=200, `/api/health`=200, `/api/me`=401 без входа.
7. Автозапуск открывает браузер на `http://127.0.0.1:8000/`; `Ctrl+C` останавливает сервер и не оставляет дочерних процессов.
8. `--self-test` не создаёт файлов в целевом каталоге, проверяет ресурсы и возвращает 0.
9. README и лендинг показывают только включённые фичи.
10. Инструмент ставится как global tool на Windows/Linux/macOS.
11. Нон-интерактивная генерация работает в CI (`--name --preset --auth --yes`, пароль из env), без промптов и зависаний.
12. В сгенерированном проекте нет запрещённых файлов: jQuery, `site.css`, `Privacy`, `_ValidationScriptsPartial`, `bootstrap.css`.

---

## 19. Риски

| Риск | Митигация |
|---|---|
| **.NET 8/9 EOL**, пользователь выбрал legacy-TFM | 8/9 — legacy с предупреждением; дефолт 10; CI на 10 (и 11 — отдельная job) |
| `.slnx` вместо `.sln` на SDK 10+ | `dotnet new sln --format sln`; тест на имя файла |
| CPM + версии в `PackageReference` (NU1008) | csproj полностью из scaffold, без `Version`; `dotnet new xunit` не используется |
| `IdentityUser<Guid>` + `IdentityRole` | `IdentityRole<Guid>` и `IdentityDbContext<..., Guid>`; unit-тест на согласованность типов |
| Cookie-challenge отдаёт 302 для `/api` | `OnRedirectToLogin` → 401 для `/api/*`; integration-тест |
| Относительные пути `App_Data` | Все пути от `ContentRootPath`; проверка «файл создан рядом с проектом» |
| `dotnet watch` рестартует от записи в `App_Data` | `DefaultItemExcludes=**/App_Data/**`, `--no-hot-reload`, `DOTNET_WATCH_SUPPRESS_EMOJIS` |
| Stateless-капча без middleware | Свой `/captcha-image` + cookie-токен; e2e «неверный → отказ», «верный → успех» |
| `dotnet ef` версии не совпадают с EF Core | Миграции готовые; `dotnet-ef` — только для будущих миграций, версия = major TFM |
| Нет SDK/сети на машине | Проверка SDK в фазе 0; restore — единственная сетевая операция; понятные ошибки |
| HTTPS dev-cert prompts | Только http, `--no-https` не нужен (свой csproj) |
| Письма требуют SMTP | Dev-отправитель пишет в консоль + `.eml`; SMTP — только конфиг |
| Капча нечитаема | 4 символа, алфавит без похожих, обновление cache-buster, e2e-тест |
| Объём v1 | Фазы 0–3 дают рабочий `plain`/`minimal` к середине; `format` и `chartjs` — самые дешёвые фичи |

---

## 20. Приложение A: соответствие Django → ASP.NET

| Django-генератор | ASP.NET-генератор |
|---|---|
| `env/` | `global.json` + `dotnet restore` + `.config/dotnet-tools.json` |
| `requirements.txt` | `PackageReference` + `Directory.Packages.props` |
| `django-admin startproject` | свой `scaffold/base` (без `dotnet new webapp`) + `.sln` |
| `scaffold/src` | `scaffold/base` |
| `scaffold/plain` | `scaffold/plain` |
| `features/<name>` | `features/<name>` |
| `.env` + `SECRET_KEY` | `appsettings*.json` + user-secrets; DataProtection-ключи |
| `makemigrations` | готовые миграции в `scaffold/migrations/<auth_mode>` |
| `migrate` | `db.Database.Migrate()` в Development и в `--seed-admin` |
| `createsuperuser` | `--seed-admin` (создаёт и выходит) |
| `manage.py check` | `dotnet build` + `dotnet test` |
| `ruff.toml` | `.editorconfig` + анализаторы + `dotnet format` |
| smoke-тесты | xUnit + `WebApplicationFactory` |
| `django-simple-captcha` | `Edi.Captcha` (stateless) + свой endpoint |
| `runserver` | `dotnet watch run --no-hot-reload` + `ASPNETCORE_URLS` |
| модалки login/signup | страницы `/account/*` (отклонение, §2.1) |

---

## 21. Приложение B: чеклист первого коммита

- [x] Установить .NET SDK 10, проверить `dotnet --list-sdks`
- [x] `dotnet new sln -n AspNetProjectGenerator --format sln`
- [x] `dotnet new console -n Apg -o src/Apg` + `net10.0`, `RollForward=LatestMajor`, `PackAsTool`, `ToolCommandName=apg`
- [x] `tests/Apg.Tests` (xunit), `tests/Apg.IntegrationTests`
- [x] `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `.gitignore`
- [x] `scaffold/` скелет (`base`, `plain`, `features/*`, `migrations/*`)
- [x] MSBuild-таргет `pack-scaffold` + embedded resource; `apg --self-test` (пустой)
- [x] `apg --version`, `apg --help`, `apg --dry-run`
- [x] CI-скелет (`build` + `unit`)
- [x] README с быстрым стартом и картой решений
- [x] Зафиксировать в README базовый commit референса (`9f42ed7`)

---

## 22. Приложение C: зависимости

Версии задаются в `Directory.Packages.props` (Central Package Management, `ManagePackageVersionsCentrally=true`); major синхронизируется с TFM (10.x для `net10.0`, 11.x для `net11.0`). Точный patch-номер фиксируется один раз в фазе 0 и коммитится — «плавающих» версий в пакете нет.

| Пакет | Версия | Назначение | Где |
|---|---|---|---|
| `Microsoft.EntityFrameworkCore.Sqlite` | 10.0.x / 11.0.x | EF Core + SQLite | генерируемый проект |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | 10.0.x / 11.0.x | Identity stores поверх EF | генерируемый проект |
| `Microsoft.EntityFrameworkCore.Design` (`PrivateAssets=all`) | 10.0.x / 11.0.x | будущие миграции | генерируемый проект |
| `Edi.Captcha` | `6.1.0` (единственная версия вне TFM-линии; поддерживает `net8.0`/`net10.0`) | капча | генерируемый проект (кроме `plain`) |
| `Microsoft.AspNetCore.Mvc.Testing` | 10.0.x / 11.0.x | `WebApplicationFactory` | проект тестов |
| `Microsoft.NET.Test.Sdk` | 17.x (актуальный на фазе 0) | раннер тестов | проект тестов |
| `xunit` | 2.9.x | тесты | проект тестов |
| `xunit.runner.visualstudio` | 3.x | адаптер VS/`dotnet test` | проект тестов |
| `dotnet-ef` (local tool) | major = TFM (10.x/11.x) | миграции по требованию | `.config/dotnet-tools.json` |

Для `net11.0` пакеты EF/Identity/Mvc.Testing 11.x должны существовать на момент генерации; если для выбранного TFM подходящей версии нет — генерация падает с понятной ошибкой (`exit 1`), а не подставляет 10.x (несовместимость major-версий EF и рантайма).

Инструмент `Apg` зависимостей не имеет (только BCL); тесты инструмента — xUnit.

---

## 23. Что делать с файлом дальше

1. Установить .NET SDK 10 (сейчас на машине только runtime 8.0.14, `dotnet --list-sdks` пуст).
2. Документ лежит в `docs/SPEC.md`; при изменении контрактов обновляйте его вместе с `README` и `docs/USAGE.md`.
3. Выполнить чеклист Приложения B.
4. Идти по фазам 0 → 6, не начиная следующую до зелёного DoD предыдущей.
5. Первым делом перенести статику и лендинг из репозитория-аналога (`scaffold/src/static/`) — Bootstrap Icons, HTMX, шрифты, `main.css`, SCSS, логотип/favicon — это экономит 1–2 дня фазы 2 и сохраняет визуальный паритет.
