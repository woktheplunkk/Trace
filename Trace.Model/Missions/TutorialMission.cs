namespace Trace.Model.Missions;

/// <summary>Миссия 1 «Северный банк». Позже её заменит загрузка из JSON.</summary>
public static class TutorialMission
{
    public const string Id = "tutorial";

    public static Mission Create()
    {
        var network = new Network();
        network.AddNode(new Node("you", NodeType.Entry, title: "Твой терминал"));
        network.AddNode(new Node("proxy-cafe", NodeType.Proxy, 1, 20, "Прокси: кафе"));
        network.AddNode(new Node("proxy-uni", NodeType.Proxy, 2, 30, "Прокси: вуз"));
        network.AddNode(new Node("firewall", NodeType.Firewall, 2, 180, "Брандмауэр"));
        network.AddNode(new Node("monitor", NodeType.Ids, 3, 220, "Мониторинг"));
        network.AddNode(new Node("backup", NodeType.Honeypot, 1, 0, "Резервный сервер", NodeType.Proxy));
        network.AddNode(new Node("archive", NodeType.Target, 3, 500, "Архив писем"));

        network.Connect("you", "proxy-cafe");
        network.Connect("you", "proxy-uni");
        network.Connect("proxy-cafe", "firewall");
        network.Connect("proxy-uni", "monitor");
        network.Connect("firewall", "backup");
        network.Connect("monitor", "backup");
        network.Connect("backup", "archive");
        network.Connect("firewall", "archive");
        network.Connect("monitor", "archive");

        var briefing = new[]
        {
            "Три недели назад «Северный банк» потерял данные 240 тысяч клиентов.",
            "Руководство молчит. Утечку замяли.",
            "Доказательства лежат в архиве служебных писем. Ты их достанешь.",
            "Но система следит за тобой: когда трассировка дойдёт до 100%, тебя найдут."
        };

        return new Mission(
            Id,
            "Северный банк",
            briefing,
            "Письма скачаны. Теперь об утечке узнают все.",
            "Тебя вычислили. Попробуй другой маршрут или действуй тише.",
            network,
            new SessionSettings(TraceSpeed: 0.6, ForgiveFirstMistake: true));
    }
}
