using Trace.Controllers;
using Trace.Model;

namespace Trace.App.Views;

/// <summary>Все тексты интерфейса на русском языке.</summary>
public static class Texts
{
    public const string GameTitle = "СЛЕД";

    public static string TypeName(NodeType type) => type switch
    {
        NodeType.Entry => "Твой терминал",
        NodeType.Proxy => "Прокси-сервер",
        NodeType.Firewall => "Брандмауэр",
        NodeType.Ids => "Система обнаружения",
        NodeType.Honeypot => "Приманка",
        NodeType.Target => "Цель",
        _ => type.ToString()
    };

    public static string MenuLabel(MenuAction action, GameScreen screen) => action switch
    {
        MenuAction.Play => "Играть",
        MenuAction.SelectMission => "Выбор миссии",
        MenuAction.OpenShop => "Магазин",
        MenuAction.NextMission => "Следующая миссия",
        MenuAction.ToTitle => "В главное меню",
        MenuAction.Resume => "Продолжить",
        MenuAction.Restart => screen switch
        {
            GameScreen.Won => "Сыграть ещё раз",
            GameScreen.Lost => "Попробовать снова",
            _ => "Начать заново"
        },
        MenuAction.ShowHelp => "Как играть",
        MenuAction.Exit => "Выход",
        _ => action.ToString()
    };

    public static string ToolName(ToolKind tool) => tool == ToolKind.SpoofIp ? "Подмена IP" : "Сниффер";

    public static string ToolDescription(ToolKind tool, GameSession session) => tool == ToolKind.SpoofIp
        ? $"трассировка -{session.SpoofReduction:0}%"
        : $"шум +{session.SnifferNoise:0}%, ищет приманки";

    public static string Footer(GameController controller)
    {
        switch (controller.Screen)
        {
            case GameScreen.Playing when controller.Session.ActiveHack != null:
                return "[Стрелки] выбор слова   [Enter] ввести   [Backspace] отступить   [1] [2] инструменты   [Esc] пауза";
            case GameScreen.Playing:
                return "[Стрелки/Tab] выбор узла   [Enter] взломать   [1] подмена IP   [2] сниффер   [H] помощь   [Esc] пауза   [M] звук   [F2] настройки";
            case GameScreen.Paused:
                return "[Стрелки] выбор   [Enter] подтвердить   [Esc] продолжить";
            case GameScreen.Shop:
                return "[Стрелки] выбор   [Enter] купить   [Esc] назад";
            case GameScreen.MissionSelect:
                return "[Стрелки] выбор   [Enter] начать   [Esc] назад";
            default:
                return "[Стрелки] выбор   [Enter] подтвердить";
        }
    }

    public static IEnumerable<string> StartLines(Mission mission)
    {
        var target = mission.Network.Nodes.First(n => n.Type == NodeType.Target).Title;
        yield return $"Задача: добраться до узла «{target}».";
        yield return "Выбери соседний узел и нажми Enter.";
        yield return "На 100% трассировки тебя найдут.";
    }

    public static (string Text, JournalKind Kind)? Journal(Cue cue)
    {
        var title = cue.Node?.Title ?? string.Empty;
        switch (cue.Kind)
        {
            case CueKind.HackStarted:
                return ($"Подключаюсь: {title}. Шум +{cue.Amount:0}%.", JournalKind.Info);
            case CueKind.TrapTriggered:
                return ($"«{title}» - приманка! Тревога +{cue.Amount:0}%.", JournalKind.Bad);
            case CueKind.NodeCaptured:
                return ($"«{title}» взломан.", JournalKind.Good);
            case CueKind.GuessWrong:
                return ($"Неверный пароль. Шум +{cue.Amount:0}%.", JournalKind.Warn);
            case CueKind.GuessForgiven:
                return ("Неверный пароль, но система не заметила.", JournalKind.Info);
            case CueKind.PuzzleFailed:
                return ("Попытки кончились. Соединение сброшено.", JournalKind.Bad);
            case CueKind.PuzzleCancelled:
                return ("Соединение прервано. Шум уже не вернуть.", JournalKind.Warn);
            case CueKind.ToolSpoof:
                return ($"IP подменён: трассировка -{cue.Amount:0}%.", JournalKind.Good);
            case CueKind.ToolSniffer:
                return cue.Amount > 0
                    ? ($"Сниффер: найдено приманок - {cue.Amount:0}.", JournalKind.Warn)
                    : ("Сниффер: приманок рядом нет.", JournalKind.Info);
            case CueKind.ToolCooldown:
                return ("Инструмент ещё перезаряжается.", JournalKind.Warn);
            case CueKind.Won:
                return ("Данные скачаны.", JournalKind.Good);
            case CueKind.Lost:
                return ("Тебя вычислили.", JournalKind.Bad);
            default:
                return null;
        }
    }

    public static readonly (string Text, bool Header)[] HelpLines =
    {
        ("Цель", true),
        ("Проберись по сети до главного узла миссии и скачай данные.", false),
        ("Трассировка", true),
        ("Каждый взлом шумит и поднимает шкалу трассировки, она растёт и сама.", false),
        ("Когда шкала дойдёт до 100%, тебя найдут и миссия провалена.", false),
        ("Как взломать узел", true),
        ("Выбери соседний со взломанным узел и нажми Enter. Узел откроется мини-игрой.", false),
        ("Пароль: выбери слово. Число показывает, сколько букв стоит на своём месте. Ошибка шумит.", false),
        ("Порты (брандмауэры): нажатие переключает порт и двух соседей. Закрой все порты за ограниченное число ходов.", false),
        ("Инструменты и магазин", true),
        ("[1] Подмена IP снижает трассировку. [2] Сниффер показывает приманки: их взлом даёт тревогу +30%.", false),
        ("За первое прохождение миссии дают кредиты. Улучшения покупаются в магазине.", false),
        ("Управление", true),
        ("Стрелки или Tab выбор, Enter подтвердить, Backspace отступить от взлома.", false),
        ("Esc пауза, H справка, M звук. Мышь тоже работает: клик выбирает, второй клик подтверждает.", false)
    };
}
