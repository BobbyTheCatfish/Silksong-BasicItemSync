namespace BasicItemSync.Modules;

internal class QuestHandler
{
    public static void StartQuest(string name)
    {
        var quest = QuestManager.GetQuest(name);
        if (!quest) return;

        quest.BeginQuest(null, false);
    }

    public static void EndQuest(string name)
    {
        var quest = QuestManager.GetQuest(name);
        if (!quest) return;

        var completion = quest.Completion;
        if (!completion.IsCompleted)
        {
            completion.IsAccepted = true;
            completion.SetCompleted();
            quest.Completion = completion;
        }

        if (!quest.IsDonateType) quest.ConsumeTarget();

        if (quest.QuestType)
        {
            quest.QuestType.OnQuestCompleted(quest);
        }

#if DEBUG
        var soulSnare = QuestManager.GetQuest("Soul Snare Pre");
        Log.LogInfo($"[CLI: QuestHook S&S] {soulSnare.requiredCompleteTotalGroups[0].IsFulfilled}");
#endif
        UI.ShowPopup(new PopupItem(quest));
    }
    public static void EndQuestSilent(string name)
    {
        var quest = QuestManager.GetQuest(name);
        if (!quest) return;

        quest.SilentlyComplete();
        quest.ConsumeTarget();
    }
}
