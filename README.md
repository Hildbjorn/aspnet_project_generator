# apg — ASP.NET Project Generator

Интерактивный генератор готовых ASP.NET Core проектов: мастер → каркас → EF Core/SQLite → Identity → проверка → запуск в браузере.

Аналог [`django_project_generator`](https://github.com/Hildbjorn/django_project_generator) (commit `9f42ed7`): повторяем UX, состав пресетов и качество результата, но на .NET. Полное ТЗ и план — [`docs/SPEC.md`](docs/SPEC.md).

## Статус

Фазы 0–6: скелет, модель/CLI, пайплайн генерации, данные, авторизация, фичи и релизная упаковка. Инструмент создаёт рабочее решение: overlay `scaffold/base` или `scaffold/plain`, маркеры фич, подстановка плейсхолдеров, `dotnet new sln --format sln`, restore, build, тесты (при `--tests`), сид администратора и запуск `dotnet watch` с открытием браузера. Готовы `plain`, `minimal`, `standard`, `chartjs`, `full`, обе модели авторизации, EF Core/SQLite с готовыми миграциями, dev-почта и `--seed-admin`. В обоих режимах работают регистрация с капчей, вход/выход, профиль, сброс пароля, подтверждение почты, список пользователей для администратора и аватары (`custom`). Пресет `full` проходит `dotnet test`, поднимает `/api/*` и Chart.js; README сгенерированного проекта описывает только включённые фичи. `apg --self-test` проверяет scaffold и композицию, `dotnet pack` собирает пакет для установки как global tool.

## Требования

- .NET SDK 10.0.4xx (см. `global.json`, `rollForward: latestFeature`)
- Windows, Linux или macOS

## Быстрый старт

```powershell
dotnet build
dotnet run --project src/Apg -- --version
dotnet run --project src/Apg -- --self-test
dotnet test
```

Генерация проекта:

```powershell
dotnet run --project src/Apg -- --preset minimal --name MyShop --admin-email admin@example.com --admin-username admin
```

Пароль администратора мастер спросит скрыто, а в CI его можно передать в `APG_ADMIN_PASSWORD`. Пароль не попадает в git и в вывод: креды пишутся в user-secrets, администратор создаётся сразу после сборки.

Или после установки глобального инструмента:

```powershell
apg --preset standard --auth custom --name MyShop
```

Ещё вариант — готовый single-file в `dist/` (аналог `dist/` из Django-версии): `dist\apg.exe` (Windows) или `./dist/apg` уже лежат в репозитории, рядом ярлыки `start.bat`/`start.sh` и памятка `README.txt`. Каталог `dist/` можно скопировать в любое место; пересобирается он командой `pwsh tools/pack-dist.ps1`.

Сервер поднимется на `http://127.0.0.1:8000`, браузер откроется автоматически. Если 8000 занят (например, Django-версией генератора), инструмент возьмёт следующий свободный порт и покажет его в отчёте. Флаг `--no-runserver` останавливает работу после сборки, `--dry-run` печатает полный список файлов без записи.

## Структура репозитория

```text
src/Apg/                     инструмент (global tool, команда apg)
  Cli/                       разбор аргументов, резолвер, коды возврата, план
  Model/                     пресеты, фичи, auth, TFM, имя проекта
  Generation/                overlay scaffold, маркеры, запись, sln/restore/build, dev-сервер
  Diagnostics/               --self-test
tests/Apg.Tests/             unit-тесты (CLI, модель, маркеры, композиция)
tests/Apg.IntegrationTests/  запуск инструмента и сгенерированных проектов
scaffold/                    шаблоны: base, plain, features/*, migrations/*
dist/                        start.bat/start.sh и README.txt для single-file сборки
docs/                        SPEC, USAGE, DEVELOPMENT, TROUBLESHOOTING
Directory.Build.props        общие настройки сборки
Directory.Packages.props     Central Package Management
global.json                  версия SDK
```

Layout стандартный для .NET: решение в корне, проекты в `src/` и `tests/`, общие свойства — в `Directory.Build.props`.

## Roadmap

| Фаза | Содержание | Статус |
|---|---|---|
| 0. Bootstrap | SDK, репозиторий, CLI-скелет, CI | готово |
| 1. Модель и CLI | аргументы, промпты, пресеты, валидация | готово |
| 2. Пайплайн + база | scaffold base/plain, маркеры, статика, лендинг, sln/restore/build/run, браузер | готово |
| 3. Данные | EF Core, миграции в scaffold, `--seed-admin`, dev-почта, авто-миграции в Development | готово |
| 4. Авторизация | `identity` и `custom`, 9 страниц × 2, капча, письма, профиль, аватары, список пользователей | готово |
| 5. Фичи | `api`, `chartjs`, `tests`, `format`; README по фичам | готово |
| 6. Релиз | `--self-test`, упаковка, документация | готово |

## Документация

- [docs/SPEC.md](docs/SPEC.md) — ТЗ, контракты, roadmap и критерии приёмки
- [docs/USAGE.md](docs/USAGE.md) — установка, флаги, коды возврата, env-переменные
- [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) — устройство решения, сборка scaffold.zip, тесты, CI
- [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) — типовые проблемы
