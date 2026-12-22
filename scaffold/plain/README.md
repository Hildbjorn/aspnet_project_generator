# __SITE_NAME__

Минимальный проект на ASP.NET Core, созданный генератором `apg`.

## Запуск

```bash
dotnet run --project src/__PROJECT_NAME__
```

Сайт: <http://127.0.0.1:8000/>.

## Что внутри

- только ASP.NET Core: без EF Core, Identity, Bootstrap, капчи и админа;
- один endpoint `/` с заглушкой в `Program.cs`;
- `Directory.Build.props` с целевым TFM и `Directory.Packages.props`
  для централизованных версий пакетов;
- `global.json` фиксирует установленный SDK.

Пакеты добавляйте по мере необходимости:

```bash
dotnet add src/__PROJECT_NAME__ package <PackageId>
```
