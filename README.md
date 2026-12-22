# apg — ASP.NET Project Generator

Интерактивный генератор готовых ASP.NET Core проектов: мастер → каркас → EF Core/SQLite → Identity → проверка → запуск в браузере.

Аналог [`django_project_generator`](https://github.com/Hildbjorn/django_project_generator) (commit `9f42ed7`): повторяем UX, состав пресетов и качество результата, но на .NET. Полное ТЗ и план — [`ASP.NET_SPEC.md`](ASP.NET_SPEC.md).

## Статус

Фаза 0 — скелет репозитория. Инструмент уже умеет `--version`, `--help`, `--dry-run`, `--self-test`; мастер генерации и флаги состава появятся в следующих фазах.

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

Генерация проекта (появится после фазы 2) будет выглядеть так:

```powershell
apg --preset standard --auth custom
```

## Структура репозитория

```text
src/Apg/                     инструмент (global tool, команда apg)
  Cli/                       точка входа, коды возврата
  Diagnostics/               --self-test
  scaffold.zip               создаётся при сборке из scaffold/
tests/Apg.Tests/             unit-тесты
tests/Apg.IntegrationTests/  запуск собранного инструмента как процесса
scaffold/                    шаблоны: base, plain, features/*, migrations/*
Directory.Build.props        общие настройки сборки
Directory.Packages.props     Central Package Management
ASP.NET_SPEC.md              ТЗ и план реализации (v2)
```

## Roadmap

| Фаза | Содержание | Статус |
|---|---|---|
| 0. Bootstrap | SDK, репозиторий, CLI-скелет, CI | готово |
| 1. Модель и CLI | аргументы, промпты, пресеты, валидация | — |
| 2. Пайплайн + база | scaffold, маркеры, `plain`/`minimal`, запуск | — |
| 3. Данные | EF Core, миграции, `--seed-admin`, dev-почта | — |
| 4. Авторизация | `identity` и `custom`, 9 страниц × 2 | — |
| 5. Фичи | `api`, `chartjs`, `tests`, `format` | — |
| 6. Релиз | `--self-test`, упаковка, документация | — |
