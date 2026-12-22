# apg — руководство пользователя

`apg` — генератор готовых ASP.NET Core-проектов: мастер задаёт несколько вопросов, инструмент создаёт каркас, применяет миграции, создаёт администратора и запускает сайт в браузере.

> Документ описывает и текущее состояние (фазы 0–1), и целевое поведение. У каждого раздела явно указан статус.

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
```

## Быстрый старт (из исходников)

```powershell
dotnet build
dotnet run --project src/Apg -- --version
dotnet run --project src/Apg -- --self-test
```

## Команды

### Действия (реализовано)

| Команда | Действие |
|---|---|
| `apg` | печатает справку |
| `apg --version` | версия инструмента |
| `apg -h`, `apg --help` | справка |
| `apg --dry-run` | показывает разрешённый план (пресет, auth, TFM, админ), ничего не записывает |
| `apg --self-test` | проверяет встроенный `scaffold.zip` (наличие и состав) |
| `apg --plain`, `apg --no-color` | вывод без цветов (пока no-op) |
| `apg -v`, `apg --verbose` | подробный вывод (пока no-op) |

### Флаги конфигурации (реализованы в фазе 1)

| Флаг | Назначение |
|---|---|
| `--target DIR` | каталог проекта (по умолчанию текущий) |
| `--name NAME` | имя проекта (C#-идентификатор) |
| `--port PORT` | порт dev-сервера, по умолчанию `8000` |
| `--preset plain / minimal / standard / chartjs / full` | состав проекта, по умолчанию `standard` |
| `--auth identity / custom` | режим авторизации, по умолчанию `custom` |
| `--api/--no-api`, `--chartjs/--no-chartjs`, `--tests/--no-tests`, `--format/--no-format` | переключатели фич |
| `--framework 10 / 11` | целевой TFM (8/9 — legacy, с предупреждением) |
| `--admin-email EMAIL`, `--admin-username NAME` | креды администратора без промптов |
| `--no-admin` | не создавать администратора |
| `--yes` | принять значения по умолчанию (CI) |
| `--no-runserver` / `--no-run`, `--no-browser` | не запускать сервер / не открывать браузер |
| `--no-global-json` | не создавать `global.json` |

Флаги проходят строгий разбор: неизвестный флаг, отсутствие значения или конфликт `--api`/`--no-api` — ошибка (exit 2). В фазе 1 флаги влияют на план `--dry-run` и на вопросы мастера; запись файлов появится в фазе 2.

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

Планируемое поведение: без TTY или с `--yes` мастер не задаёт вопросов. Имя проекта берётся из `--name` или имени каталога, пароль администратора — из `APG_ADMIN_PASSWORD`. Если администратор нужен, а пароля нет, инструмент завершается с кодом `2`, а не ждёт ввода.

```powershell
$env:APG_ADMIN_PASSWORD = "Str0ng!Pass"
apg --name MyShop --preset full --auth custom --yes --no-browser
```

## Что создаётся

Состав генерируемого проекта (структура каталогов, страницы, конфигурация) описан в [`SPEC.md`](SPEC.md), разделы 5, 8 и 11.

## Документация

- [`SPEC.md`](SPEC.md) — ТЗ и план реализации
- [`DEVELOPMENT.md`](DEVELOPMENT.md) — как устроен инструмент и как его разрабатывать
- [`TROUBLESHOOTING.md`](TROUBLESHOOTING.md) — типовые проблемы
