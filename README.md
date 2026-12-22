# apg — ASP.NET Project Generator

Интерактивный генератор готовых ASP.NET Core проектов: мастер → каркас → EF Core/SQLite → Identity → проверка → запуск в браузере.

Аналог [`django_project_generator`](https://github.com/Hildbjorn/django_project_generator) (commit `9f42ed7`): повторяем UX, состав пресетов и качество результата, но на .NET. Полное ТЗ и план — [`docs/SPEC.md`](docs/SPEC.md).

## Статус

Фазы 0–2: скелет, модель/CLI и пайплайн генерации. Инструмент создаёт рабочее решение: overlay `scaffold/base` или `scaffold/plain`, маркеры фич, подстановка плейсхолдеров, `dotnet new sln --format sln`, restore, build, тесты (при `--tests`), запуск `dotnet watch` и открытие браузера. Готовы `plain`, `minimal`, `standard`, `chartjs`, `full` и обе модели авторизации на уровне каркаса; страницы входа, миграции и создание администратора — фазы 3–4.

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
dotnet run --project src/Apg -- --preset minimal --name MyShop --no-admin
```

Или после установки глобального инструмента:

```powershell
apg --preset standard --auth custom --name MyShop
```

Сервер поднимется на `http://127.0.0.1:8000`, браузер откроется автоматически. Флаг `--no-runserver` останавливает работу после сборки, `--dry-run` печатает полный список файлов без записи.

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
| 3. Данные | EF Core, миграции, `--seed-admin`, dev-почта | — |
| 4. Авторизация | `identity` и `custom`, 9 страниц × 2 | — |
| 5. Фичи | overlay `api`, `chartjs`, `tests`, `format` готов; расширенные сценарии тестов — после auth | частично |
| 6. Релиз | `--self-test`, упаковка, документация | — |

## Документация

- [docs/SPEC.md](docs/SPEC.md) — ТЗ, контракты, roadmap и критерии приёмки
- [docs/USAGE.md](docs/USAGE.md) — установка, флаги, коды возврата, env-переменные
- [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) — устройство решения, сборка scaffold.zip, тесты, CI
- [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) — типовые проблемы
