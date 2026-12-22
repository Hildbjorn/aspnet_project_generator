# Типовые проблемы

## `No .NET SDKs were found`

Симптом: `dotnet --version` пишет, что SDK не найден, хотя `dotnet --list-runtimes` что-то показывает.

Причина: установлен только runtime.

Решение:

```powershell
winget install Microsoft.DotNet.SDK.10 --accept-package-agreements --accept-source-agreements
dotnet --list-sdks
```

После установки откройте новый терминал — старый процесс мог закешировать `PATH`.

## `global.json` требует версию, которой нет

Симптом: `A compatible .NET SDK was not found`.

Причина: в `global.json` закреплён `10.0.405`, а установлен, например, только `10.0.300`.

Варианты:

- установить SDK из `global.json`;
- обновить `global.json` (`dotnet new globaljson --sdk-version <версия> --roll-forward latestFeature --force`);
- `rollForward: latestFeature` допускает более новый feature-band, но не более старый.

## `NU1008`: версия в `PackageReference` при CPM

Симптом: ошибка про `Version` в `PackageReference`, хотя проект собирался.

Причина: версии живут в `Directory.Packages.props`. Это же ломает `dotnet new xunit`: шаблон приносит `Version="..."` в csproj.

Решение: оставить в `PackageReference` только `Include`, версию добавить в `Directory.Packages.props` как `PackageVersion`.

## `apg --self-test` пишет «ресурс Apg.Resources.scaffold.zip не найден»

Причина: порядок MSBuild-таргетов. Zip должен быть создан **до** `CreateManifestResourceNames`, иначе `EmbeddedResource` не попадает в манифест.

Проверка:

```powershell
dotnet build src/Apg -v:diag | Select-String -Pattern 'scaffold|ManifestResource'
```

В выводе должно быть `Пакует каталог ... scaffold ... в ... obj\Debug\net10.0\scaffold.zip`. Если zip создаётся в корне проекта (`src/Apg/scaffold.zip`), значит `IntermediateOutputPath` вычисляется слишком рано — свойство надо задавать внутри таргета или через `BaseIntermediateOutputPath`.

Быстрый обход: `dotnet clean src/Apg; dotnet build`.

## Тесты падают с «Не удалось запустить dotnet run» или `--no-build`

Причина: integration-тесты запускают `dotnet run --no-build`, а сборка Debug ещё не выполнялась.

Решение:

```powershell
dotnet build
dotnet test
```

## Git предупреждает «LF will be replaced by CRLF»

Причина: локальный `core.autocrlf=true` и файлы с LF.

Решение уже в репозитории: `.gitattributes` фиксирует `eol=lf` для текста и `eol=crlf` для `.sln`. Предупреждение может появиться один раз при добавлении нового файла до `git add --renormalize .`.

## `dotnet pack` предупреждает об отсутствии README

Причина: в пакете нет `PackageReadmeFile`.

Решение: в `Apg.csproj` заданы `PackageReadmeFile` и `None Include="../../README.md" Pack="true"`. Если добавляете новый csproj с `PackAsTool`, повторите это.

## `dotnet new sln` создаёт `.slnx`

Причина: .NET 10 по умолчанию использует новый формат.

Решение: `dotnet new sln --format sln`. Инструмент-генератор всегда передаёт `--format sln` явно; `.slnx` в v1 не поддерживается.

## Генератор пишет «Каталог не пуст»

`apg` пишет только в пустой или ещё не существующий каталог, чтобы не смешивать файлы с чужими.

Решение: укажите новый каталог (`--target .\MyShop`) или очистите текущий. `--dry-run` работает и в непустом каталоге: он ничего не пишет.

## `/account/login` отвечает 404 после генерации

Причина: проект собран до появления страниц аккаунта, либо `Pages/Account/` была удалена вручную. В актуальной версии страницы входят и в `minimal`, и в `custom`/`identity`.

Решение: проверьте, что в `src/<Project>/Pages/Account/` лежат `Login.cshtml`, `Signup.cshtml` и остальные из списка в `SPEC.md` (§11.3), и пересоберите проект. В `plain` страниц аккаунта нет по определению — там нет Identity.

## Вход не выполняется: «Подтвердите e-mail»

Это режим `custom`: `RequireConfirmedAccount=true`, поэтому до подтверждения адреса вход закрыт.

Решение: откройте письмо в `src/<Project>/App_Data/emails/*.eml` и перейдите по ссылке `/account/confirm-email?...`. В режиме `identity` подтверждение не требуется.

## Аватар не отображается (`custom`)

Причина: файла нет, он не сохранился или запрос идёт от чужого пользователя.

Проверка:

- файл должен лежать в `src/<Project>/App_Data/uploads/avatars/`, а не в `wwwroot`;
- `/account/avatar` требует входа и отдаёт аватар только владельцу или администратору (остальным — редирект на `/account/access-denied`);
- поддерживаются PNG, JPEG и WebP до 2 МБ.

## `/account/users` уводит на `/account/access-denied`

Страница доступна только роли `Administrator`. Роль выдаётся администратору при генерации (`--seed-admin`); обычному пользователю её нужно добавить вручную через `UserManager.AddToRoleAsync` или свой сид.

## Капча не принимается

Код живёт в cookie `apg_captcha`, которую ставит `GET /captcha-image`; cookie живёт 5 минут и не переживает очистку cookies. Если картинка устарела, нажмите кнопку обновления рядом с полем — страница запросит новый токен.

## `apg --preset minimal` просит e-mail администратора

Для не-`plain` пресетов админ создаётся по умолчанию. Если он не нужен (например, в CI без пароля), добавьте `--no-admin`:

```powershell
apg --preset minimal --name MyShop --no-admin
```

Либо задайте креды заранее: `--admin-email`, `--admin-username` и `APG_ADMIN_PASSWORD`.

## `seed-admin` падает: «No user-secrets found» / пустой пароль

Причина: user-secrets подключаются только в окружении `Development`, а сид запускается вне `dotnet run` с профилем.

Решение: запускайте сид так же, как это делает генератор:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/MyShop -- --seed-admin
```

Либо передайте креды переменными окружения `App__SeedAdmin__Email`, `App__SeedAdmin__UserName`, `App__SeedAdmin__Password` — они перекрывают user-secrets и работают в любом окружении.

## В `App_Data/emails` нет писем

Причина: SMTP в разработке не используется, письма пишет `DevEmailSender` в `App_Data/emails/*.eml`.

Проверка без запуска сайта:

```powershell
dotnet run --project src/MyShop -- --send-test-email user@example.com
```

Если каталог пуст, проверьте, что команда завершилась с кодом 0 и что смотрите в `src/<Project>/App_Data/emails`, а не в `bin/`.

## `App_Data/app.db` не создаётся

Авто-миграции выполняются только в Development. В Production база создаётся командой `--seed-admin` или явным `dotnet ef database update`. Относительный `Data Source` в строке подключения разрешается от `ContentRootPath`, поэтому запускайте приложение из каталога проекта.

## Порт 8000 занят

Симптом: сгенерированный проект не стартует, в логе `address already in use`.

Решение: `apg --port 8010` или `ASPNETCORE_URLS=http://127.0.0.1:8010 dotnet run`.

## HTTPS-предупреждения при запуске

Сгенерированные проекты работают только по HTTP (`http://127.0.0.1:8000`), dev-сертификат не нужен. Если предупреждение всё же появилось, проверьте, что запускается проект из `src/<Project>`, а не шаблон `dotnet new webapp`.

## Первый `restore` долгий или падает без сети

`dotnet restore` — единственная сетевая операция инструмента. Без сети:

- сборка самого `apg` невозможна без локального кеша NuGet;
- генерация проекта тоже требует restore, если пакеты не закешированы.

Проверьте кеш: `dotnet nuget locals all --list`. Для офлайн-среды заранее прогрейте кеш (`dotnet restore` на машине с сетью или локальный фид).
