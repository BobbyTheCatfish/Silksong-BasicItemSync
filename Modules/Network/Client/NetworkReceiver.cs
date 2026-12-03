using SSMP.Api.Client;
using SSMP.Api.Client.Networking;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BasicItemSync.Modules.Network.Client;

internal class NetworkReceiver
{
    static IClientAddonNetworkReceiver<Packets> Receiver;
    static readonly Dictionary<ushort, HashSet<string>> Tickets = [];

    public static void Initialize()
    {
        Receiver = ClientAddon.api.NetClient.GetNetworkReceiver<Packets>(ClientAddon.Instance, PacketInstantiate.Instantiate);
        Receiver.RegisterPacketHandler<SettingsUpdatePacket>(Packets.Settings, OnSettingsUpdate);

        Receiver.RegisterPacketHandler<SendBoolItemPacket>(Packets.BoolPlayerData, OnBoolFlag);
        Receiver.RegisterPacketHandler<SendIntItemPacket>(Packets.IntPlayerData, OnIntFlag);
        Receiver.RegisterPacketHandler<SendFloatItemPacket>(Packets.FloatPlayerData, OnFloatFlag);
        
        Receiver.RegisterPacketHandler<SendCurrencyPacket>(Packets.Currency, OnCurrency);
        Receiver.RegisterPacketHandler<SendBoolItemPacket>(Packets.Quest, OnQuestState);
        Receiver.RegisterPacketHandler<SendBoolItemPacket>(Packets.Tool, OnTool);
        Receiver.RegisterPacketHandler<SendFlagPacket>(Packets.Upgrade, OnUpgrade);
        Receiver.RegisterPacketHandler<SendIntItemPacket>(Packets.Collectable, OnCollectable);
        Receiver.RegisterPacketHandler<SendPersistentBoolsPacket>(Packets.PersistentBool, OnPersistentBools);
        Receiver.RegisterPacketHandler<SendPersistentIntsPacket>(Packets.PersistentInt, OnPersistentInt);
        Receiver.RegisterPacketHandler<SendJournalPacket>(Packets.Journal, OnJournal);
        Receiver.RegisterPacketHandler<SendSaveFilePacket>(Packets.SaveFile, OnSaveFile);
    }

    public static void OnDisconnect()
    {
        Tickets.Clear();
    }

    public static void OnPlayerLeave(IClientPlayer player)
    {
        if (Tickets.ContainsKey(player.Id))
        {
            Tickets.Remove(player.Id);
        }
    }

    static bool HasBeenHandled(Packet packet)
    {
        var ticket = packet.Ticket;

        var playerId = Convert.ToUInt16(packet.Ticket.Split("-")[0]);
        if (!Tickets.TryGetValue(playerId, out var playerTickets)) {
            playerTickets = [];
            Tickets.Add(playerId, playerTickets);
        }

        if (playerTickets.Contains(ticket))
        {
            Log.LogItemDebug(false, $"SERVER > {packet} > NOT SENDING (dupe ticket)");
            return true;
        }

        playerTickets.Add(ticket);
        return false;
    }

    static bool HandleSpecialData(SendFlagPacket packet)
    {
        if (HasBeenHandled(packet)) return true;
        UI.ShowPopup(packet.FlagType, packet.Key, packet.Name);

        return false;
    }

    static void OnIntFlag(SendIntItemPacket packet)
    {
        SyncPlugin.AddNextFrameAction(() =>
        {
            if (HandleSpecialData(packet)) return;
            ClientState.LastItem = packet.Key;
            
            Log.LogItemDebug(false, $"SERVER > {packet}");
            var field = typeof(PlayerData).GetField(packet.Key);
            if (field != null && field.FieldType.IsEnum) field.SetValue(PlayerData.instance, Enum.ToObject(field.FieldType, packet.Number));
            //if (packet.Key == nameof(PlayerData.CaravanTroupeLocation)) PlayerData.instance.CaravanTroupeLocation = (GlobalEnums.CaravanTroupeLocations)packet.Number;
            else PlayerData.instance.SetInt(packet.Key, packet.Number);
            
            ClientState.LastItem = "";
        });
    }

    static void OnFloatFlag(SendFloatItemPacket packet)
    {
        SyncPlugin.AddNextFrameAction(() =>
        {
            if (HandleSpecialData(packet)) return;
            
            ClientState.LastItem = packet.Key;
            
            Log.LogItemDebug(false, $"SERVER > {packet}");
            PlayerData.instance.SetFloat(packet.Key, packet.Number);
            
            ClientState.LastItem = "";
        });
    }

    static void OnBoolFlag(SendBoolItemPacket packet)
    {
        SyncPlugin.AddNextFrameAction(() =>
        {
            if (HandleSpecialData(packet)) return;
            
            ClientState.LastItem = packet.Key;
            Log.LogItemDebug(false, $"SERVER > {packet}");
            PlayerData.instance.SetBool(packet.Key, packet.State);
            if (packet.FlagType == FlagType.Tool) ToolHelper.GiveSilkSkill(packet.Key);

            ClientState.LastItem = "";

            if (packet.FlagType == FlagType.BossComplete || packet.FlagType == FlagType.ArenaComplete)
            {
                Log.LogItemDebug(false, $"(ending boss fight {packet.Key})");
                BattleManager.DefeatBattleScene(packet.Key);
            }
        });
    }

    static void OnCurrency(SendCurrencyPacket packet)
    {
        SyncPlugin.AddNextFrameAction(() =>
        {
            Log.LogItemDebug(false, $"SERVER > {packet}");
            ClientState.LastCurrency = packet.Rosaries;
            if (packet.Rosaries != 0) CurrencyManager.AddGeo(packet.Rosaries);

            ClientState.LastCurrency = packet.Shards;
            if (packet.Shards != 0) CurrencyManager.AddShards(packet.Shards);
            
            ClientState.LastCurrency = 0;
        });
    }

    static void OnJournal(SendJournalPacket packet)
    {
        SyncPlugin.AddNextFrameAction(() =>
        {
            var enemies = EnemyJournalManager.Instance.recordList.dictionary;
            Log.LogDebug($"[CLI: Journal] Received {packet.JournalEntries.Count} journal entries");
            Log.LogItemDebug(false, $"SERVER > {packet}");

            foreach (var (name, count) in packet.JournalEntries)
            {
                if (enemies.TryGetValue(name, out var record))
                {
                    Log.LogDebug($"[CLI: Journal] Found record for {name} ({count})");
                    ClientState.LastItem = name;
                    for (var i = 0; i < count; i++)
                    {
                        EnemyJournalManager.RecordKillToJournalData(name, PlayerData.instance.EnemyJournalKillData, out _, out _);
                        record.Increment();
                    }
                }
                else
                {
                    Log.LogWarning($"[CLI: Journal] No record for {name} ({count}");
                }
            }

            ClientState.LastItem = "";
        });
    }

    static void OnQuestState(SendBoolItemPacket packet)
    {
        SyncPlugin.AddNextFrameAction(() =>
        {
            ClientState.LastItem = packet.Key;
            if (!HandleSpecialData(packet))
            {
                Log.LogItemDebug(false, $"SERVER > {packet}");
                if (packet.FlagType == FlagType.QuestStart) QuestHandler.StartQuest(packet.Key);
                else QuestHandler.EndQuest(packet.Key);
            }
            ClientState.LastItem = "";
        });
    }

    static void OnTool(SendBoolItemPacket packet)
    {
        SyncPlugin.AddNextFrameAction(() =>
        {
            ClientState.LastItem = packet.Key;

            if (!HandleSpecialData(packet))
            {
                Log.LogItemDebug(false, $"SERVER > {packet}");
                ToolHelper.GiveTool(packet.Key, packet.State, packet.FlagType == FlagType.Crest);
            }

            ClientState.LastItem = "";
        });
    }

    static void OnUpgrade(SendFlagPacket packet)
    {
        // quest to handle
        if (!string.IsNullOrEmpty(packet.Name))
        {
            SyncPlugin.AddNextFrameAction(() =>
            {
                ClientState.LastItem = packet.Name;
                if (!HandleSpecialData(packet))
                {
                    Log.LogItemDebug(false, $"SERVER > {packet}");
                    QuestHandler.EndQuestSilent(packet.Name);
                }
                ClientState.LastItem = "";
            });
        }

        SyncPlugin.AddNextFrameAction(() =>
        {
            ClientState.LastUpgrade = packet.FlagType;
            if (!HandleSpecialData(packet))
            {
                Log.LogItemDebug(false, $"SERVER > {packet}");
                _ = packet.FlagType switch
                {
                    FlagType.Mask => Upgrader.UpgradeMask(packet.Key),
                    FlagType.Spool => Upgrader.UpgradeSpool(packet.Key),
                    FlagType.Pouch => Upgrader.UpgradePouch(),
                    FlagType.CraftingKit => Upgrader.UpgradeCraftingKit(),
                    FlagType.SilkHeart => Upgrader.UpgradeSilkHeart(packet.Key),
                    FlagType.Needle => Upgrader.UpgradeNeedle(),
                    _ => Upgrader.NoOp()
                };
            }
            ClientState.LastUpgrade = FlagType.DoNotSync;
        });
    }

    static void OnCollectable(SendIntItemPacket packet)
    {
        SyncPlugin.AddNextFrameAction(() =>
        {
            ClientState.LastItem = packet.Key;
            if (!HandleSpecialData(packet))
            {
                Log.LogItemDebug(false, $"SERVER > {packet}");
                Upgrader.GiveCollectable(packet.Key, packet.Number, packet.FlagType == FlagType.QuestProgress);
            }
            ClientState.LastItem = "";
        });
    }

    static void OnPersistentBools(SendPersistentBoolsPacket packet)
    {
        if (HasBeenHandled(packet)) return;

        Log.LogItemDebug(false, $"SERVER > {packet}");
        foreach (var item in packet.Values)
        {
            var scene = item.Key.Item1;
            var id = item.Key.Item2;
            var value = item.Value.Item1;

            PersistentHandler.SetPersistentBoolData(scene, id, value);
        }
    }

    static void OnPersistentInt(SendPersistentIntsPacket packet)
    {
        if (HasBeenHandled(packet)) return;
        Log.LogItemDebug(false, $"SERVER > {packet}");

        foreach (var item in packet.Values)
        {
            var scene = item.Key.Item1;
            var id = item.Key.Item2;
            var value = item.Value.Item1;
            var flagType = item.Value.Item2;

            PersistentHandler.SetPersistentIntData(scene, id, value, flagType);
        }
    }

    static void OnSaveFile(SendSaveFilePacket packet)
    {
        if (HasBeenHandled(packet)) return;

        CopySaveFileCommand.DeserializeAndApply(packet.SaveFileBytes);
    }

    static void OnSettingsUpdate(SettingsUpdatePacket packet)
    {
        ClientAddon.Settings.CopyFrom(packet.Settings);
        Log.LogInfo("[CLI] Received new settings");
    }
}
