namespace Trace.Controllers;

public enum GameScreen
{
    Title,
    MissionSelect,
    Shop,
    Intro,
    Help,
    Playing,
    Paused,
    Won,
    Lost
}

public enum MenuAction
{
    Play,
    SelectMission,
    OpenShop,
    Resume,
    Restart,
    NextMission,
    ShowHelp,
    ToTitle,
    Exit
}
