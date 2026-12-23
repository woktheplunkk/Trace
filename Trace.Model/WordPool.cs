namespace Trace.Model;

/// <summary>Слова для подбора пароля. Все одной длины, чтобы совпадения букв было с чем сравнивать.</summary>
public static class WordPool
{
    public static IReadOnlyList<string> Words { get; } = new[]
    {
        "КРЕДИТ", "ДОСТУП", "БАНКИР", "ПАРОЛЬ", "ПРОКСИ", "СЕРВЕР", "СЕКРЕТ",
        "ДОКЛАД", "ТРАФИК", "СИГНАЛ", "ВИРУСЫ", "КЛИЕНТ", "ЖУРНАЛ"
    };
}
