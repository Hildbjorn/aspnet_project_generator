using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace __ROOT_NAMESPACE__.Pages;

public sealed class ErrorModel : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? Code { get; set; }

    public string Title => Code switch
    {
        400 => "Некорректный запрос",
        401 => "Требуется вход",
        403 => "Доступ запрещён",
        404 => "Страница не существует",
        500 => "Внутренняя ошибка сервера",
        _ => "Что-то пошло не так",
    };

    public string Description => Code switch
    {
        401 => "Войдите в аккаунт, чтобы открыть эту страницу.",
        403 => "У вашей учётной записи нет прав на этот раздел.",
        404 => "Проверьте адрес или вернитесь на главную.",
        500 => "Мы уже знаем о проблеме. Попробуйте повторить запрос позже.",
        _ => "Проверьте адрес или вернитесь на главную.",
    };

    public void OnGet()
    {
        Code ??= 500;
    }
}
