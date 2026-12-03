namespace BasicItemSync;

internal class Common
{
    internal const string AddonName = "BasicItemSync";
    internal const string AddonVersion = "0.1.4";
    internal const int AddonApiVersion = 1;
}

internal enum FlagType
{
    Ability,
    Map,
    Pin,
    Bellshrine,
    BossState,
    BossComplete,
    EnemyState,
    ArenaComplete,
    Progression,
    Collectable,
    Bellway,
    Ventrica,
    Mask,
    Spool,
    Pouch,
    CraftingKit,
    SilkHeart,
    Needle,
    QuestStart,
    QuestProgress,
    QuestComplete,
    Tool,
    Crest,
    Currency,
    Shortcut,
    Bench,
    Flea,
    Dialogue,
    JournalEntry,
    DoNotSync
}

internal enum InternalCurrencyType
{
    Rosary,
    ShellShard,
}

internal enum Packets
{
    BoolPlayerData,
    IntPlayerData,
    FloatPlayerData,
    Collectable,
    Currency,
    Quest,
    Tool,
    Upgrade,
    Settings,
    PersistentBool,
    PersistentInt,
    Journal,
    SaveFile
}