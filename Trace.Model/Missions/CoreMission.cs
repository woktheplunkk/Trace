namespace Trace.Model.Missions;

/// <summary>Миссия 3 «Ядро банка»: забрать список пострадавших клиентов и предупредить их.</summary>
public static class CoreMission
{
    public const string Id = "core";

    public static Mission Create()
    {
        var network = new Network();
        network.AddNode(new Node("you", NodeType.Entry, title: "Твой терминал"));
        network.AddNode(new Node("post", NodeType.Proxy, 1, 30, "Прокси: почта"));
        network.AddNode(new Node("station", NodeType.Proxy, 2, 40, "Прокси: вокзал"));
        network.AddNode(new Node("school", NodeType.Proxy, 1, 30, "Прокси: школа"));
        network.AddNode(new Node("outer", NodeType.Firewall, 3, 250, "Внешний брандмауэр"));
        network.AddNode(new Node("sensorA", NodeType.Ids, 3, 260, "Датчик А"));
        network.AddNode(new Node("sensorB", NodeType.Ids, 4, 300, "Датчик Б"));
        network.AddNode(new Node("inner", NodeType.Firewall, 4, 350, "Брандмауэр ядра"));
        network.AddNode(new Node("decoyA", NodeType.Honeypot, 2, 0, "Сервер отчётов", NodeType.Firewall));
        network.AddNode(new Node("decoyB", NodeType.Honeypot, 1, 0, "Резервный шлюз", NodeType.Proxy));
        network.AddNode(new Node("vault", NodeType.Target, 4, 800, "Хранилище клиентов"));

        network.Connect("you", "post");
        network.Connect("you", "station");
        network.Connect("you", "school");
        network.Connect("post", "outer");
        network.Connect("station", "sensorA");
        network.Connect("school", "sensorB");
        network.Connect("outer", "inner");
        network.Connect("outer", "decoyA");
        network.Connect("sensorA", "inner");
        network.Connect("sensorA", "decoyB");
        network.Connect("sensorB", "decoyB");
        network.Connect("inner", "vault");
        network.Connect("decoyA", "vault");
        network.Connect("decoyB", "vault");

        var briefing = new[]
        {
            "Банк по-прежнему молчит. А клиентам нужно знать, что их данные утекли.",
            "Единственная чистая копия списка пострадавших лежит в хранилище ядра банка.",
            "Забери её, и каждый получит предупреждение.",
            "Это последняя защита банка. Второго шанса не будет."
        };

        return new Mission(
            Id,
            "Ядро банка",
            briefing,
            "Список у тебя. Каждый клиент узнает правду, и утечку больше не скрыть.",
            "Ядро банка отследило тебя. Начни заново: путь через приманки слишком шумный.",
            network,
            new SessionSettings(TraceSpeed: 0.9));
    }
}
