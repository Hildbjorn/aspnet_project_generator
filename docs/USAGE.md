# apg — руководство пользователя

`apg` — генератор готовых ASP.NET Core-проектов: мастер задаёт несколько вопросов, инструмент создаёт каркас, собирает решение, запускает сайт и открывает браузер.

> Текущее состояние — фазы 0–5: работают все пресеты и фичи, миграции, администратор, страницы аккаунта и тесты сгенерированных проектов.

## Требования

- .NET SDK 10.0.4xx (проверка: `dotnet --list-sdks`)
- Windows, Linux или macOS

Инструмент не требует Python, Node.js и внешних сервисов.

## Установка

Из локальной сборки:

```powershell
dotnet pack src/Apg -o artifacts
dotnet tool install --global --add-source ./artifacts Apg.Tool
```

Обновление после пересборки:

```powershell
dotnet tool update --global --add-source ./artifacts Apg.Tool
```

После публикации в NuGet установка будет без `--add-source`:

```powershell
dotnet tool install --global Apg.Tool
```

Проверка:

```powershell
apg --version
apg --self-test
```

### Готовый single-file (аналог `dist/` из Django-версии)

В репозитории уже лежат готовые `dist/apg.exe` (win-x64) и `dist/apg` (linux-x64), рядом — `dist/start.bat`, `dist/start.sh` и памятка `dist/README.txt`: каталог `dist/` можно скопировать куда угодно и запускать без сборки. Пересобрать бинарники (например, после правок) можно так:

```powershell
pwsh tools/pack-dist.ps1                                   # текущая платформа
pwsh tools/pack-dist.ps1 -Runtime win-x64,linux-x64        # несколько платформ
pwsh tools/pack-dist.ps1 -SelfContained                    # ~70 МБ, .NET не нужен
```

В `dist/` появятся `apg.exe` (Windows) или `apg` (Linux/macOS) размером около 1 МБ; для запуска нужен .NET 10 runtime, SDK — только для сборки созданного проекта. Готовые бинарники коммитятся, чтобы `dist/` работал сразу после клонирования. Запуск: `dist\start.bat`, двойной клик по `dist\apg.exe` (откроется мастер) или `./dist/start.sh`; аргументы передаются как обычно.

## Быстрый старт (из исходников)

```powershell
dotnet build
dotnet run --project src/Apg -- --version
dotnet run --project src/Apg -- --self-test
```

## Команды

### Действия

| Команда | Действие |
|---|---|
| `apg` | печатает справку |
| `apg --version` | версия инструмента |
| `apg -h`, `apg --help` | справка |
| `apg --preset NAME --name NAME` | создаёт проект, собирает его и запускает сайт |
| `apg --dry-run` | показывает разрешённый план и полный список файлов, ничего не записывает |
| `apg --self-test` | проверяет `scaffold.zip`, маркеры и композицию `plain`/`minimal`/`full` в памяти |
| `apg --plain`, `apg --no-color` | вывод без цветов |
| `apg -v`, `apg --verbose` | подробный вывод |

Каталог проекта должен быть пустым или не существовать: генератор не смешивает файлы с чужими. Явный `--target` с непустым каталогом отклоняется сразу, до вопросов мастера. Если мастер запущен в занятом каталоге (например, рядом лежит сам `apg.exe`), он предлагает подпапку с именем проекта — достаточно нажать Enter.

### Флаги конфигурации

| Флаг | Назначение |
|---|---|
| `--target DIR` | каталог проекта (по умолчанию текущий) |
| `--name NAME` | имя проекта (C#-идентификатор) |
| `--port PORT` | порт dev-сервера, по умолчанию `8000`; если занят — берётся следующий свободный |
| `--preset plain / minimal / standard / chartjs / full` | состав проекта, по умолчанию `standard` |
| `--auth identity / custom` | режим авторизации, по умолчанию `custom` |
| `--api/--no-api`, `--chartjs/--no-chartjs`, `--tests/--no-tests`, `--format/--no-format` | переключатели фич |
| `--framework 10 / 11` | целевой TFM (8/9 — legacy, с предупреждением) |
| `--admin-email EMAIL`, `--admin-username NAME` | креды администратора без промптов (пароль — `APG_ADMIN_PASSWORD` или вопрос мастера) |
| `--no-admin` | не создавать администратора |
| `--yes` | принять значения по умолчанию (CI) |
| `--no-runserver` / `--no-run`, `--no-browser` | не запускать сервер / не открывать браузер |
| `--no-global-json` | не создавать `global.json` |

Флаги проходят строгий разбор: неизвестный флаг, отсутствие значения или конфликт `--api`/`--no-api` — ошибка (exit 2). Пресет `plain` несовместим с включением фич; `--auth` для `plain` игнорируется с предупреждением.

Порядок вопросов мастера, состав пресетов и контракты описаны в [`SPEC.md`](SPEC.md).

## Коды возврата

| Код | Значение |
|---|---|
| `0` | успех |
| `1` | ошибка выполнения (сборка, restore, БД) |
| `2` | ошибка аргументов или конфигурации |
| `130` | прервано пользователем (`Ctrl+C`) |

## Переменные окружения

| Переменная | Назначение |
|---|---|
| `APG_ADMIN_EMAIL` | e-mail администратора, если не задан флагом |
| `APG_ADMIN_USERNAME` | username администратора (`identity`) |
| `APG_ADMIN_PASSWORD` | пароль администратора в нон-интерактивном режиме |
| `APG_DOTNET` | путь к `dotnet`, если его нет в `PATH` |
| `NO_COLOR`, `TERM=dumb` | то же, что `--plain` |

## Нон-интерактивный режим (CI)

Без TTY или с `--yes` мастер не задаёт вопросов. Имя проекта берётся из `--name` или имени каталога, пароль администратора — из `APG_ADMIN_PASSWORD`. Если администратор нужен, а пароля нет, инструмент завершается с кодом `2`, а не ждёт ввода. Занятый текущий каталог в этом режиме — тоже ошибка с подсказкой про `--target`.

```powershell
$env:APG_ADMIN_PASSWORD = "Str0ng!Pass"
apg --name MyShop --preset full --auth custom --yes --no-browser
```

Администратор создаётся сразу после сборки: креды попадают в user-secrets, затем выполняется `dotnet run -- --seed-admin`. Пароль не печатается; в сводке виден только логин. Если админ не нужен, добавьте `--no-admin` — тогда база создастся при первом запуске в Development.

## Что создаётся

- решение `<Name>.sln` (формат `.sln`, не `.slnx`) и `src/<Name>/<Name>.csproj`;
- `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.config/dotnet-tools.json`;
- для не-`plain`: EF Core/SQLite, Identity, капча, Razor-лендинг, страницы аккаунта (`Pages/Account/`), локальная статика Bootstrap/Icons/HTMX/шрифтов, `App_Data/` для базы и ключей;
- готовая миграция `InitialCreate` под выбранный режим auth (`Data/Migrations/`) — EF-инструменты для первого запуска не нужны;
- для `plain`: один `MapGet("/", ...)` и минимальные конфиги без EF, Identity и статики;
- по фичам: `Endpoints/ApiEndpoints.cs`, Chart.js, xUnit-проект, `.editorconfig`.

После записи выполняются `dotnet new sln`, `dotnet sln add`, `dotnet restore`, `dotnet build` и `dotnet test` (если включена фича `tests`), затем сид администратора. Затем стартует `dotnet watch run` на выбранном `--port`; готовность проверяется запросом `GET /`, после чего открывается браузер. `Ctrl+C` останавливает сервер.

## Фичи

Фичи включаются флагами `--api`, `--chartjs`, `--tests`, `--format` (или `--no-*`, чтобы выключить). Пресет `full` включает все четыре, `minimal` — ни одной; у `plain` фич нет по определению.

| Фича | Что добавляет |
|---|---|
| `api` | `Endpoints/ApiEndpoints.cs`: `GET /api/health` и `GET /api/me`; для `/api/*` без входа — `401`, без редиректа на HTML-логин |
| `chartjs` | локальный Chart.js и раздел «Скорость запуска» на главной (`canvas#chartjs-speed`), настройки в `wwwroot/js/chartjs-init.js` |
| `tests` | проект `src/<Name>.Tests` на xUnit: главная, капча, вход/выход, роли, письма, сброс пароля, аватары, API и графики |
| `format` | `.editorconfig` и анализаторы: `dotnet format`, сборка с `-warnaserror` без предупреждений |

Проверить сгенерированный проект:

```powershell
dotnet test
dotnet format
```

Сгенерированный README содержит разделы только по включённым фичам.

## Вход, регистрация и профиль

Страницы аккаунта одинаковы по маршрутам в обоих режимах (`identity` и `custom`), различаются моделью данных и способом входа:

| Маршрут | Назначение |
|---|---|
| `/account/login` | вход: логин (`identity`) или e-mail (`custom`) |
| `/account/signup` | регистрация с капчей |
| `/account/logout` | выход (POST; GET перенаправляет на главную) |
| `/account/profile` | профиль: `username`/e-mail и имя с фамилией (`identity`), отображаемое имя, компания, телефон и аватар (`custom`) |
| `/account/users` | список пользователей, только роль `Administrator` |
| `/account/password-reset` | запрос ссылки для смены пароля |
| `/account/password-reset/confirm` | установка нового пароля по ссылке из письма |
| `/account/confirm-email` | подтверждение почты (`custom`); в `identity` страница носит справочный характер |
| `/account/access-denied` | нет прав на раздел |

- Капча (`/captcha-image`, пакет `Edi.Captcha`, stateless) есть только на регистрации: код с картинки обновляется по кнопке, при ошибке показывается сообщение и новая картинка.
- Письма (подтверждение адреса, сброс пароля) пишутся в `src/<Name>/App_Data/emails/*.eml` — SMTP не нужен. В режиме `custom` без подтверждения почты вход не выполняется.
- Аватар (`custom`) хранится в `App_Data/uploads/avatars` (не в `wwwroot`) и отдаётся по `/account/avatar`; чужие аватары видит только администратор.
- Для `/api/*` без входа возвращается `401`, а не редирект на HTML-логин.


## База, администратор и почта

- база: `src/<Name>/App_Data/app.db`, создаётся миграциями при старте в Development;
- повторный сид безопасен: `dotnet run --project src/<Name> -- --seed-admin` (креды из user-secrets, только Development, либо из `App__SeedAdmin__*`);
- вход администратором: логин из сида и пароль, который вы задали при генерации; роль `Administrator` даёт доступ к `/account/users`;
- dev-почта: `dotnet run --project src/<Name> -- --send-test-email user@example.com` пишет `App_Data/emails/*.eml`; письма регистрации и сброса пароля появляются там же;
- `.gitignore` уже исключает `App_Data/` (база, ключи DataProtection, письма, аватары).

Полная структура и состав страниц — в [`SPEC.md`](SPEC.md), разделы 5, 8, 11 и 12.

## Документация

- [`SPEC.md`](SPEC.md) — ТЗ и план реализации
- [`DEVELOPMENT.md`](DEVELOPMENT.md) — как устроен инструмент и как его разрабатывать
- [`TROUBLESHOOTING.md`](TROUBLESHOOTING.md) — типовые проблемы
