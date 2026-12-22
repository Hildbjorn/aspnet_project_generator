var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => Results.Content(
    """
    <!DOCTYPE html>
    <html lang="ru">
      <head>
        <meta charset="utf-8" />
        <meta name="viewport" content="width=device-width, initial-scale=1" />
        <title>__SITE_NAME__</title>
        <style>
          body { font-family: system-ui, sans-serif; margin: 0; min-height: 100vh;
                 display: grid; place-items: center; background: #f6f8fb; color: #1a2b63; }
          main { max-width: 40rem; padding: 2rem; text-align: center; }
          code { background: #e8edf7; padding: .15rem .4rem; border-radius: .25rem; }
        </style>
      </head>
      <body>
        <main>
          <h1>__SITE_NAME__</h1>
          <p>Чистый ASP.NET Core-проект без EF Core, Identity и статики.</p>
          <p>Дальше можно добавлять только то, что нужно: <code>dotnet add package ...</code>.</p>
        </main>
      </body>
    </html>
    """,
    "text/html; charset=utf-8"));

app.Run();

public partial class Program;
