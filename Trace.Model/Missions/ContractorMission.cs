namespace Trace.Model.Missions;

/// <summary>Миссия 2 «ИнфоЩит»: добыть договор, по которому фирма заметала следы утечки.</summary>
public static class ContractorMission
{
    public const string Id = "contractor";

    public static Mission Create()
    {
        var network = new Network();
        network.AddNode(new Node("you", NodeType.Entry, title: "Твой терминал"));
        network.AddNode(new Node("lib", NodeType.Proxy, 1, 25, "Прокси: библиотека"));
        network.AddNode(new Node("hotel", NodeType.Proxy, 2, 30, "Прокси: отель"));
        network.AddNode(new Node("gate", NodeType.Firewall, 2, 150, "Шлюз ИнфоЩита"));
        network.AddNode(new Node("mail", NodeType.Proxy, 2, 60, "Почтовый сервер"));
        network.AddNode(new Node("guard", NodeType.Ids, 3, 200, "Система защиты"));
        network.AddNode(new Node("inner", NodeType.Firewall, 3, 220, "Внутренний брандмауэр"));
        network.AddNode(new Node("backup", NodeType.Honeypot, 1, 0, "Архив бэкапов", NodeType.Proxy));
        network.AddNode(new Node("test", NodeType.Honeypot, 2, 0, "Тестовый стенд", NodeType.Firewall));
        network.AddNode(new Node("contracts", NodeType.Target, 3, 600, "Сервер договоров"));

        network.Connect("you", "lib");
        network.Connect("you", "hotel");
        network.Connect("lib", "gate");
        network.Connect("hotel", "mail");
        network.Connect("gate", "guard");
        network.Connect("gate", "backup");
        network.Connect("mail", "guard");
        network.Connect("mail", "inner");
        network.Connect("inner", "test");
        network.Connect("guard", "contracts");
        network.Connect("inner", "contracts");
        network.Connect("backup", "contracts");
        network.Connect("test", "contracts");

        var briefing = new[]
        {
            "В найденных письмах повторяется одно имя: фирма «ИнфоЩит».",
            "Банк платил ей, чтобы следы утечки исчезли.",
            "Договор и журналы лежат на сервере договоров. Добудь их.",
            "Здесь защита серьёзнее. Ошибки никто не простит."
        };

        return new Mission(
            Id,
            "ИнфоЩит",
            briefing,
            "Договор у тебя. Утечку скрывали намеренно, и теперь это можно доказать.",
            "Охрана «ИнфоЩита» засекла тебя. Попробуй тише: следи за ловушками.",
            network,
            new SessionSettings(TraceSpeed: 0.8));
    }
}
