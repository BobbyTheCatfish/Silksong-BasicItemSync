using SSMP.Api.Server;
using SSMP.Api.Server.Networking;
using System.Collections.Generic;

namespace BasicItemSync.Modules.Network.Server;

internal class NetworkForwarder
{
    static IServerAddonNetworkReceiver<Packets> Receiver;
    static IServerAddonNetworkSender<Packets> Sender;
    static readonly Dictionary<ushort, HashSet<string>> Tickets = [];

    public static void Initialize()
    {
        Sender = ServerAddon.api.NetServer.GetNetworkSender<Packets>(ServerAddon.Instance);
        Receiver = ServerAddon.api.NetServer.GetNetworkReceiver<Packets>(ServerAddon.Instance, PacketInstantiate.Instantiate);

        Receiver.RegisterPacketHandler<SendBoolItemPacket>(Packets.BoolPlayerData, OnBool);
        Receiver.RegisterPacketHandler<SendIntItemPacket>(Packets.IntPlayerData, OnInt);
        Receiver.RegisterPacketHandler<SendFloatItemPacket>(Packets.FloatPlayerData, OnFloat);

        Receiver.RegisterPacketHandler<SendCurrencyPacket>(Packets.Currency, OnCurrency);
        Receiver.RegisterPacketHandler<SendBoolItemPacket>(Packets.Quest, OnQuest);
        Receiver.RegisterPacketHandler<SendBoolItemPacket>(Packets.Tool, OnTool);
        Receiver.RegisterPacketHandler<SendFlagPacket>(Packets.Upgrade, OnUpgrade);
        Receiver.RegisterPacketHandler<SendIntItemPacket>(Packets.Collectable, OnCollectable);
        Receiver.RegisterPacketHandler<SendPersistentBoolsPacket>(Packets.PersistentBool, OnPersistentBool);
        Receiver.RegisterPacketHandler<SendPersistentIntsPacket>(Packets.PersistentInt, OnPersistentInt);
        Receiver.RegisterPacketHandler<SendJournalPacket>(Packets.Journal, OnJournal);
        Receiver.RegisterPacketHandler<SettingsUpdatePacket>(Packets.Settings, OnSettings);
        Receiver.RegisterPacketHandler<SendSaveFilePacket>(Packets.SaveFile, OnSaveFile);
    }

    public static void OnPlayerLeave(IServerPlayer player)
    {
        if (Tickets.ContainsKey(player.Id))
        {
            Tickets.Remove(player.Id);
        }
    }

    static string ModifyTicket(string ticket, ushort senderId)
    {
        return $"{senderId}-{ticket}";
    }

    static bool PrepareMessageForBroadcast(ushort senderId, Packet packet)
    {
        if (Sender == null) return false;

        if (packet.IsReliable)
        {
            if (!Tickets.TryGetValue(senderId, out var playerTickets))
            {
                playerTickets = [];
                Tickets[senderId] = playerTickets;
            }

            if (playerTickets.Contains(packet.Ticket)) return false;
            playerTickets.Add(packet.Ticket);

            packet.Ticket = ModifyTicket(packet.Ticket, senderId);
        }

        return true;
    }

    static void BroadcastChunk(ushort senderId, Packets type, Packet packet)
    {
        if (!PrepareMessageForBroadcast(senderId, packet)) return;

        var senderTeam = ServerAddon.api.ServerManager.GetPlayer(senderId)?.Team ?? SSMP.Game.Team.None;
        Log.LogInfo($"[SERVER: BROADCAST] {packet}");
        foreach (var player in ServerAddon.api.ServerManager.Players)
        {
            if (player.Id == senderId) continue;

            if (ServerAddon.Settings.TeamOnly)
            {
                if (player.Team != senderTeam) continue;
                if (ServerAddon.Settings.NoTeamIsNoSync && player.Team == SSMP.Game.Team.None) continue;
            }

            Log.LogItemDebug(true, $"{packet} > {player.Id}");
            Sender.SendChunkData(type, packet, player.Id);
        }
    }

    static void BroadcastSingle(ushort senderId, Packets type, Packet packet)
    {
        if (!PrepareMessageForBroadcast(senderId, packet)) return;

        var senderTeam = ServerAddon.api.ServerManager.GetPlayer(senderId)?.Team ?? SSMP.Game.Team.None;
        Log.LogInfo($"[SERVER: BROADCAST] {packet}");
        foreach (var player in ServerAddon.api.ServerManager.Players)
        {
            if (player.Id == senderId) continue;

            if (ServerAddon.Settings.TeamOnly)
            {
                if (player.Team != senderTeam) continue;
                if (ServerAddon.Settings.NoTeamIsNoSync && player.Team == SSMP.Game.Team.None) continue;
            }

            Log.LogItemDebug(true, $"{packet} > {player.Id}");
            Sender.SendSingleData(type, packet, player.Id);
        }
    }

    static void BroadcastCollection(ushort senderId, Packets type, Packet packet)
    {
        if (!PrepareMessageForBroadcast(senderId, packet)) return;

        var senderTeam = ServerAddon.api.ServerManager.GetPlayer(senderId)?.Team ?? SSMP.Game.Team.None;
        Log.LogInfo($"[SERVER: BROADCAST] {packet}");
        foreach (var player in ServerAddon.api.ServerManager.Players)
        {
            if (player.Id == senderId) continue;

            if (ServerAddon.Settings.TeamOnly)
            {
                if (player.Team != senderTeam) continue;
                if (ServerAddon.Settings.NoTeamIsNoSync && player.Team == SSMP.Game.Team.None) continue;
            }

            Log.LogItemDebug(true, $"{packet} > {player.Id}");
            Sender.SendCollectionData(type, packet, player.Id);
        }
    }

    static void BroadcastMessage(IServerPlayer sender, string message)
    {
        if (!ServerAddon.Settings.TeamOnly)
        {
            ServerAddon.api.ServerManager.BroadcastMessage(message);
            return;
        }
        
        var senderTeam = sender.Team;
        if (ServerAddon.Settings.NoTeamIsNoSync && senderTeam == SSMP.Game.Team.None) return;

        foreach (var player in ServerAddon.api.ServerManager.Players)
        {
            if (player.Team == senderTeam) ServerAddon.api.ServerManager.SendMessage(player, message);
        }
    }

    public static void SendSettingsUpdate()
    {
        var packet = new SettingsUpdatePacket { Settings = ServerAddon.Settings };

        ServerAddon.api.ServerManager.BroadcastMessage("Sync settings have been updated");
        Sender.BroadcastSingleData(Packets.Settings, packet);
    }

    public static void SendSettingsUpdate(ushort id)
    {
        var packet = new SettingsUpdatePacket { Settings = ServerAddon.Settings };
        Log.LogDebug($"[SERVER: Network Sender Single] Sending settings to {id}");
        Sender.SendSingleData(Packets.Settings, packet, id);
    }

    static void OnCurrency(ushort id, SendCurrencyPacket packet)
    {
        if (!ServerAddon.Settings.FlagAllowed(FlagType.Currency)) return;

        Log.LogItemDebug(true, $"{id} > {packet}");
        BroadcastCollection(id, Packets.Currency, packet);
    }

    static void OnBool(ushort id, SendBoolItemPacket packet) => OnFlag(id, packet, Packets.BoolPlayerData, true);
    static void OnInt(ushort id, SendIntItemPacket packet) => OnFlag(id, packet, Packets.IntPlayerData, true);
    static void OnFloat(ushort id, SendFloatItemPacket packet) => OnFlag(id, packet, Packets.FloatPlayerData, true);
    static void OnJournal(ushort id, SendJournalPacket packet) => OnFlag(id, packet, Packets.Journal, true);
    static void OnQuest(ushort id, SendBoolItemPacket packet) => OnFlag(id, packet, Packets.Quest, false);
    static void OnTool(ushort id, SendBoolItemPacket packet) => OnFlag(id, packet, Packets.Tool, false);
    static void OnUpgrade(ushort id, SendFlagPacket packet) => OnFlag(id, packet, Packets.Upgrade, false);
    static void OnCollectable(ushort id, SendIntItemPacket packet) => OnFlag(id, packet, Packets.Collectable, false);
    static void OnPersistentBool(ushort id, SendPersistentBoolsPacket packet)
    {
        var newPacket = new SendPersistentBoolsPacket
        {
            Ticket = packet.Ticket
        };

        foreach (var item in packet.Values)
        {
            if (!ServerAddon.Settings.FlagAllowed(item.Value.Item2)) continue;
            newPacket.Values.Add(item.Key, item.Value);
        }

        if (newPacket.Values.Count == 0) return;

        Log.LogItemDebug(true, $"{id} > {packet}");
        BroadcastCollection(id, Packets.PersistentBool, newPacket);
    }
    static void OnPersistentInt(ushort id, SendPersistentIntsPacket packet)
    {
        var newPacket = new SendPersistentIntsPacket
        {
            Ticket = packet.Ticket
        };

        foreach (var item in packet.Values)
        {
            if (!ServerAddon.Settings.FlagAllowed(item.Value.Item2)) continue;
            newPacket.Values.Add(item.Key, item.Value);
        }

        if (newPacket.Values.Count == 0) return;

        Log.LogItemDebug(true, $"{id} > {packet}");
        BroadcastCollection(id, Packets.PersistentInt, newPacket);
    }
    static void Announce(ushort id, SendFlagPacket packet, bool isPossiblySilent)
    {
        var type = packet.FlagType;
        if (isPossiblySilent && string.IsNullOrEmpty(packet.Name)) return;

        Log.LogDebug($"[SERVER: Network Forwarder Announce] Received {type}");

        string template = type switch
        {
            FlagType.Ability => "obtained $",
            FlagType.Map => "obtained $ Map",
            FlagType.Pin => "obtained $",
            FlagType.Bellshrine => "activated the $ Bellshrine",
            FlagType.BossState => " ",
            FlagType.BossComplete => "defeated $",
            FlagType.EnemyState => " ",
            FlagType.ArenaComplete => "defeated the $ arena",
            FlagType.Progression => "obtained the $",
            FlagType.Collectable => "collected a $",
            FlagType.Bellway => "unlocked the $ Bellway Station",
            FlagType.Ventrica => "unlocked the $ Ventrica",
            FlagType.Mask => "obtained the Mask Shard in $",
            FlagType.Spool => "obtained the Spool Fragment in $",
            FlagType.Pouch => "obtained a Tool Pouch from $",
            FlagType.CraftingKit => "obtained a Crafting Kit from $",
            FlagType.SilkHeart => "obtained a Silk Heart",
            FlagType.Needle => "upgraded their needle",
            FlagType.QuestStart => "started the $ wish",
            FlagType.QuestComplete => "finished the $ wish",
            FlagType.Tool => "obtained $",
            FlagType.Crest => "obtained $ Crest",
            FlagType.Bench => "unlocked a bench",
            FlagType.Flea => "saved a flea from $",
            _ => "",
        };

        if (string.IsNullOrEmpty(template)) return;

        var player = ServerAddon.api.ServerManager.GetPlayer(id);

        var name = string.IsNullOrEmpty(packet.Name) ? packet.Key : packet.Name;
        var message = $"{player?.Username ?? "Unknown Player"} {template.Replace("$", name)}";

        BroadcastMessage(player, message);
    }

    static void OnFlag(ushort id, SendFlagPacket packet, Packets type, bool isPossiblySilent)
    {
        if (!ServerAddon.Settings.FlagAllowed(packet.FlagType))
        {
            Log.LogItemDebug(true, $"{packet} > NOT SENDING (flag)");
            return;
        }

        Log.LogItemDebug(true, $"{id} > {packet}");

        Announce(id, packet, isPossiblySilent);
        BroadcastCollection(id, type, packet);
    }

    static void OnSettings(ushort id, SettingsUpdatePacket packet)
    {
        if (!ServerAddon.api.ServerManager.TryGetPlayer(id, out var player))
        {
            return;
        }
        if (!player.IsAuthorized) {
            ServerAddon.api.ServerManager.SendMessage(player, "You aren't authorized to change settings.");
            return;
        }

        ServerAddon.Settings.CopyFrom(packet.Settings);
        ServerAddon.Settings.SaveToFile();
        SendSettingsUpdate();
    }

    static void OnSaveFile(ushort id, SendSaveFilePacket packet)
    {
        BroadcastChunk(id, Packets.SaveFile, packet);
    }
}
