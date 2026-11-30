using BasicItemSync.Modules.Network.Client;
using HarmonyLib;

namespace BasicItemSync.Modules.Hooks;

[HarmonyPatch(typeof(EnemyJournalManager))]
internal static class JournalHook
{
    [HarmonyPatch(nameof(EnemyJournalManager.RecordKill), typeof(EnemyJournalRecord), typeof(bool), typeof(bool))]
    [HarmonyPrefix]
    public static void RecordKill(EnemyJournalRecord journalRecord)
    {
        var name = journalRecord.name;
        if (ClientState.WasItemReceived(name)) return;

        NetworkSender.AddJournalEntry(name);
    }
}
