# __SITE_NAME__

Веб-проект на ASP.NET Core, созданный генератором `apg`.

## Быстрый старт

```bash
dotnet run --project src/__PROJECT_NAME__
```

Сайт: <http://127.0.0.1:8000/>.

## Что внутри

- ASP.NET Core Razor Pages и минимальный лендинг;
- EF Core + SQLite: база и ключи Data Protection лежат в `App_Data/`;
- Bootstrap 5, Bootstrap Icons, HTMX и шрифты подключены локально;
- стили собраны из SCSS в `src/__PROJECT_NAME__/wwwroot/css/main.css`;
- SMTP не нужен: в разработке письма пишутся в `App_Data/emails/`.
<!-- # feature:auth_custom -->
- вход по e-mail: `ApplicationUser : IdentityUser<Guid>`, подтверждение почты,
  профиль с аватаром и список пользователей для администратора;
<!-- # /feature:auth_custom -->
<!-- # feature:auth_identity -->
- вход по username: `ApplicationUser : IdentityUser`, регистрация, профиль
  и список пользователей для администратора;
<!-- # /feature:auth_identity -->
<!-- # feature:api -->
- Minimal API: `GET /api/health` и `GET /api/me`.
<!-- # /feature:api -->

<!-- # feature:chartjs -->
## Графики

Chart.js лежит локально в `wwwroot/lib/chartjs/chart.umd.min.js` и подключён
в `_Layout.cshtml`. На главной странице есть раздел «Скорость запуска»:
данные и настройки графика — в `wwwroot/js/chartjs-init.js`, стили — в
`wwwroot/css/chartjs.css`. Сетевые запросы к CDN не выполняются.
<!-- # /feature:chartjs -->

## Аккаунт

| Страница | Адрес |
|---|---|
| Вход | `/account/login` |
| Регистрация | `/account/signup` |
| Профиль | `/account/profile` |
| Пользователи (только админ) | `/account/users` |
| Сброс пароля | `/account/password-reset` |
| Подтверждение почты | `/account/confirm-email` |

- регистрация защищена капчей (`/captcha-image`), остальные формы — без неё;
- пароль: не короче 8 символов, с заглавной и строчной буквой, цифрой и
  спецсимволом;
- письма не уходят по SMTP: подтверждение и сброс пароля приходят в
  `App_Data/emails/*.eml` — откройте файл и перейдите по ссылке;
<!-- # feature:auth_custom -->
- вход по e-mail; без подтверждения адреса вход не выполняется;
- аватар хранится в `App_Data/uploads/avatars` и отдаётся по `/account/avatar`
  только владельцу или администратору;
<!-- # /feature:auth_custom -->
<!-- # feature:auth_identity -->
- вход по логину; подтверждение e-mail не требуется;
<!-- # /feature:auth_identity -->
- роль `Administrator` даёт доступ к `/account/users`, остальным — страница
  «Доступ запрещён».

<!-- # feature:api -->
## API

- `GET /api/health` — проверка доступности, без авторизации;
- `GET /api/me` — профиль текущего пользователя, требуется вход.

Для `/api/*` неаутентифицированный запрос возвращает `401`, а не редирект
на страницу входа.
<!-- # /feature:api -->

<!-- # feature:tests -->
## Тесты

```bash
dotnet test
```

Проверяются главная страница, регистрация с капчей, вход/выход, доступ к
`/account/users` по роли, смена пароля по ссылке из письма, подтверждение
почты и аватары (в режиме `custom`), а также canvas и файлы Chart.js (при
фиче `chartjs`). Тестовая фабрика подменяет капчу фиксированным кодом и
создаёт свою SQLite-базу в temp.
<!-- # /feature:tests -->

<!-- # feature:format -->
## Форматирование

```bash
dotnet format
```

Правила анализаторов и стиля заданы в `.editorconfig` и
`Directory.Build.props`. Сборка с `-warnaserror` должна проходить без
предупреждений.
<!-- # /feature:format -->

## База данных и администратор

Миграции уже лежат в проекте (`Data/Migrations/`), поэтому в Development база
создаётся при первом запуске: `src/__PROJECT_NAME__/App_Data/app.db`.
Отдельный `dotnet ef database update` не нужен.

Администратора создаёт сидер (повторный запуск безопасен, дубликата не будет):

```bash
dotnet run --project src/__PROJECT_NAME__ -- --seed-admin
```

Креды берутся из user-secrets (`App:SeedAdmin:Email`, `App:SeedAdmin:UserName`,
`App:SeedAdmin:Password`) или переменных окружения `App__SeedAdmin__Email`,
`App__SeedAdmin__Password`. Пароль не попадает ни в git, ни в `appsettings.json`.
User-secrets подключаются только в окружении Development — в Production задавайте
переменные окружения.

Проверить dev-почту, не поднимая сайт:

```bash
dotnet run --project src/__PROJECT_NAME__ -- --send-test-email user@example.com
```

Письмо появится в `src/__PROJECT_NAME__/App_Data/emails/*.eml`. Обе служебные
команды Kestrel не запускают и завершаются с кодом 0.

## Настройки

- `src/__PROJECT_NAME__/appsettings.json` — название сайта, капча, логирование;
- `App:SeedAdmin:*` — данные администратора; пароль хранится только в
  user-secrets (`dotnet user-secrets list --project src/__PROJECT_NAME__`);
- `App_Data/` — база, ключи, письма и загрузки; каталог исключён из git.

## Структура

```text
src/
└── __PROJECT_NAME__/
    ├── Data/            # DbContext, пользователь, сидер
    ├── Endpoints/       # капча и API
    ├── Pages/           # Razor Pages: лендинг, ошибки, аккаунт
    ├── Services/        # почта, капча, правила паролей
    ├── wwwroot/         # CSS, JS, шрифты, изображения
    └── App_Data/        # создаётся при запуске и не коммитится
```

## Полезные команды

```bash
dotnet watch run --project src/__PROJECT_NAME__
dotnet build
dotnet test
dotnet ef migrations add <Name> --project src/__PROJECT_NAME__
```
