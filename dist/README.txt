apg — генератор ASP.NET Core проектов
=====================================

Что это
-------
Генератор готовых проектов ASP.NET Core: мастер задаёт несколько вопросов,
инструмент создаёт каркас, собирает решение, применяет миграции, создаёт
администратора и запускает сайт, открывая браузер.
Всё, что нужно для запуска, — этот каталог: apg.exe (Windows) или apg
(Linux/macOS) и файлы start.bat / start.sh. Бинарники уже собраны;
пересобрать их можно командой `pwsh tools/pack-dist.ps1` в репозитории.

Требования
----------
- .NET 10 (runtime достаточно для запуска apg, SDK нужен для сборки
  созданного проекта).
- Windows, Linux или macOS.
- Интернет нужен только для restore пакетов созданного проекта.

Запуск
------
Windows — двойной клик по apg.exe: откроется окно консоли и запустится
мастер; после выхода окно ждёт Enter, чтобы можно было прочитать итог.
Мастер создаёт проект в текущем каталоге; если каталог занят (например,
в нём лежит сам apg.exe), он предложит подпапку с именем проекта —
достаточно нажать Enter.

Windows (PowerShell или cmd):
  apg.exe
  apg.exe --target C:\projects\myshop

  | или ярлык:
  | start.bat

Linux / macOS:
  chmod +x apg
  ./apg
  ./apg --target ~/projects/myshop

  | или:
  | ./start.sh

Сервер работает в текущем окне терминала. Остановка: Ctrl+C.

Если запустить без аргументов, мастер задаст вопросы в консоли; с
перенаправленным вводом (CI) вместо вопросов печатается справка.

Параметры:
  --target DIR      каталог проекта (по умолчанию текущий)
  --name NAME       имя проекта (C#-идентификатор)
  --port PORT       порт dev-сервера (по умолчанию 8000; если занят —
                    берётся следующий свободный)
  --preset NAME     шаблон: plain, minimal, standard, chartjs, full
                    (по умолчанию standard)
  --auth MODE       identity или custom (по умолчанию custom)
  --framework MAJOR 10 или 11; 8/9 — legacy, только при наличии SDK
  --api / --no-api          Minimal API (/api/health, /api/me)
  --chartjs / --no-chartjs  локальный Chart.js
  --tests / --no-tests      xUnit-проект с тестами
  --format / --no-format    .editorconfig и анализаторы
  --admin-email EMAIL       e-mail администратора
  --admin-username NAME     username администратора (identity)
  --no-admin                не создавать администратора
  --no-global-json          не создавать global.json
  --no-run, --no-runserver  не запускать сервер
  --no-browser              не открывать браузер
  --yes                     принять значения по умолчанию (CI)
  --dry-run                 показать план, ничего не записывая
  --self-test               проверить встроенные ресурсы и выйти
  --plain, --no-color       вывод без цветов
  -v, --verbose             подробный вывод
  --version                 показать версию
  --help                    справка

Пресеты:
  plain     - только ASP.NET Core: без Bootstrap, HTMX, SCSS, статики,
              Identity и EF Core; без страниц аккаунта
  minimal   - база: EF Core/SQLite, Identity, Bootstrap, HTMX, SCSS,
              страницы аккаунта, миграции, dev-почта
  standard  - minimal + Minimal API (/api/health, /api/me)
  chartjs   - standard + Chart.js и график на главной
  full      - chartjs + xUnit-тесты + .editorconfig и анализаторы

Фичи включаются флагами, `--no-*` их выключает. В `plain` фич нет:
попытка включить `--api`, `--chartjs`, `--tests` или `--format` завершается
ошибкой, `--auth` для `plain` игнорируется.

Авторизация:
  custom    - ApplicationUser : IdentityUser<Guid>: вход по e-mail,
              подтверждение почты, профиль с аватаром, компания, телефон
  identity  - ApplicationUser : IdentityUser: вход по username,
              регистрация, профиль (имя, фамилия), e-mail без подтверждения
  В обоих режимах: капча на регистрации, сброс пароля, список
  пользователей для роли Administrator, 401 для /api/*.

Данные администратора пишутся в user-secrets проекта; пароль не печатается
и не попадает в git.

Письма в разработке не уходят по SMTP: подтверждение и сброс пароля
появляются в src/<Project>/App_Data/emails/*.eml.

Если не указан --preset, --auth или другой параметр, мастер спросит
значение. С --yes вопросов не задаёт — удобно для CI.
