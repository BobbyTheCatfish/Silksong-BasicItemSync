using BasicItemSync.Modules.Network.Server;
using SSMP.Networking.Packet;
using SSMP.Networking.Packet.Data;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BasicItemSync.Modules.Network;

internal class Packet : IPacketData
{
    public string Ticket = "";
    public virtual bool IsReliable => true;
    public virtual bool DropReliableDataIfNewerExists => false;
    public virtual void WriteData(IPacket packet)
    {
        packet.Write(Ticket);
    }

    public virtual void ReadData(IPacket packet)
    {
        Ticket = packet.ReadString();
    }
}

internal class SendFlagPacket : Packet
{
    public string Key = "";
    public string Name = "";
    public FlagType FlagType;

    public override void WriteData(IPacket packet)
    {
        base.WriteData(packet);
        packet.Write(Key);
        packet.Write(Name);
        packet.Write((int)FlagType);
    }

    public override void ReadData(IPacket packet)
    {
        base.ReadData(packet);
        Key = packet.ReadString();
        Name = packet.ReadString();
        FlagType = (FlagType)packet.ReadInt();
    }

    public override string ToString()
    {
        return $"{FlagType} :: {Name} ({Key})";
    }
}

internal class SendBoolItemPacket : SendFlagPacket
{
    public bool State = true;

    public override void WriteData(IPacket packet)
    {
        base.WriteData(packet);
        packet.Write(State);
    }

    public override void ReadData(IPacket packet)
    {
        base.ReadData(packet);
        State = packet.ReadBool();
    }
}

internal class SendUpgradeItemPacket : SendFlagPacket
{
    FlagType UpgradeType;

    public override void WriteData(IPacket packet)
    {
        base.WriteData(packet);
        packet.Write((int)UpgradeType);
    }

    public override void ReadData(IPacket packet)
    {
        base.ReadData(packet);
        UpgradeType = (FlagType)packet.ReadInt();
    }
}

internal class SendPersistentPacket : SendFlagPacket
{
    public string PersistentScene = "";
    public string PersistentObject = "";
    public override void WriteData(IPacket packet)
    {
        base.WriteData(packet);
        packet.Write(PersistentScene);
        packet.Write(PersistentObject);
    }
    public override void ReadData(IPacket packet)
    {
        base.ReadData(packet);
        PersistentScene = packet.ReadString();
        PersistentObject = packet.ReadString();
    }
}

internal class SendPersistentBoolsPacket : Packet
{
    public Dictionary<(string, string), (bool, FlagType)> Values = [];
    public override void WriteData(IPacket packet)
    {
        base.WriteData(packet);
        packet.Write(Values.Count);
        foreach (var val in Values)
        {
            var scene = val.Key.Item1;
            var id = val.Key.Item2;
            var value = val.Value.Item1;
            var type = val.Value.Item2;

            packet.Write(scene);
            packet.Write(id);
            packet.Write(value);
            packet.Write((byte)type);
        }
    }

    public override void ReadData(IPacket packet)
    {
        base.ReadData(packet);
        var len = packet.ReadInt();

        for (var i = 0; i < len; i++)
        {
            var scene = packet.ReadString();
            var id = packet.ReadString();
            var value = packet.ReadBool();
            var type = (FlagType)packet.ReadByte();

            Values.Add((scene, id), (value, type));
        }
    }
    public override string ToString()
    {
        return $"{Packets.PersistentBool} :: {string.Join(", ", Values)}";
    }
}

internal class SendPersistentIntsPacket : Packet
{
    public Dictionary<(string, string), (int, FlagType)> Values = [];
    public override void WriteData(IPacket packet)
    {
        base.WriteData(packet);
        packet.Write(Values.Count);
        foreach (var val in Values)
        {
            var scene = val.Key.Item1;
            var id = val.Key.Item2;
            var value = val.Value.Item1;
            var type = val.Value.Item2;

            packet.Write(scene);
            packet.Write(id);
            packet.Write(value);
            packet.Write((byte)type);
        }
    }

    public override void ReadData(IPacket packet)
    {
        base.ReadData(packet);
        var len = packet.ReadInt();

        for (var i = 0; i < len; i++)
        {
            var scene = packet.ReadString();
            var id = packet.ReadString();
            var value = packet.ReadInt(); 
            var type = (FlagType)packet.ReadByte();

            Values.Add((scene, id), (value, type));
        }
    }

    public override string ToString()
    {
        return $"{Packets.PersistentInt} :: {string.Join(", ", Values)}";
    }
}

internal class SendIntItemPacket : SendFlagPacket
{
    public int Number = 0;

    public override void WriteData(IPacket packet)
    {
        base.WriteData(packet);
        packet.Write(Number);
    }

    public override void ReadData(IPacket packet)
    {
        base.ReadData(packet);
        Number = packet.ReadInt();
    }
}

internal class SendFloatItemPacket : SendFlagPacket
{
    public float Number = 0;

    public override void WriteData(IPacket packet)
    {
        base.WriteData(packet);
        packet.Write(Number);
    }

    public override void ReadData(IPacket packet)
    {
        base.ReadData(packet);
        Number = packet.ReadFloat();
    }
}

internal class SendCurrencyPacket : Packet
{
    public short Rosaries;
    public short Shards;
    public override bool IsReliable => false;
    public override void WriteData(IPacket packet)
    {
        packet.Write(Rosaries);
        packet.Write(Shards);
    }

    public override void ReadData(IPacket packet)
    {
        Rosaries = packet.ReadShort();
        Shards = packet.ReadShort();
    }

    public override string ToString()
    {
        return $"{Packets.Currency} :: {Rosaries}r + {Shards}s";
    }
}

internal class SettingsUpdatePacket : Packet
{
    public override bool DropReliableDataIfNewerExists => true;

    public SyncServerSettings Settings = new();

    public override void WriteData(IPacket packet)
    {
        base.WriteData(packet);
        var values = Settings.ToValues();
        packet.Write(values.Count);
        foreach (var prop in values)
        {
            packet.Write(prop);
        }
    }

    public override void ReadData(IPacket packet)
    {
        base.ReadData(packet);
        List<bool> values = [];
        var len = packet.ReadInt();
        for (var i = 0; i < len; i++)
        {
            values.Add(packet.ReadBool());
        }

        Settings = SyncServerSettings.PopulateFromValues(values);
    }
}

internal class SendQuestItemPacket : SendBoolItemPacket;


internal class SendJournalPacket : SendFlagPacket
{
    public Dictionary<string, int> JournalEntries = [];

    public override void WriteData(IPacket packet)
    {
        base.WriteData(packet);
        packet.Write(JournalEntries.Count);
        foreach (var (name, count) in JournalEntries)
        {
            packet.Write(name);
            packet.Write(count);
        }
    }

    public override void ReadData(IPacket packet)
    {
        base.ReadData(packet);
        var length = packet.ReadInt();

        JournalEntries = [];

        for (var i = 0; i < length; i++)
        {
            var name = packet.ReadString();
            var count = packet.ReadInt();

            JournalEntries[name] = count;
        }
    }

    public override string ToString()
    {
        return $"{Packets.Journal} :: {string.Join(", ", JournalEntries.Select(j => $"{j.Key}: {j.Value}"))}";
    }
}

internal class SendSaveFilePacket : Packet
{
    public byte[] SaveFileBytes = [];
    public override void WriteData(IPacket packet)
    {
        base.WriteData(packet);
        packet.Write(SaveFileBytes.Length);
        foreach (var b in SaveFileBytes)
        {
            packet.Write(b);
        }
    }

    public override void ReadData(IPacket packet)
    {
        base.ReadData(packet);

        var length = packet.ReadInt();
        SaveFileBytes = new byte[length];

        for (var i = 0; i < length; i++)
        {
            var b = packet.ReadByte();
            SaveFileBytes[i] = b;
        }
    }
}


internal static class PacketInstantiate
{
    internal static IPacketData Instantiate(Packets packetID)
    {
        Log.LogDebug($"[PACKETS] Received {packetID}");
        return packetID switch
        {
            Packets.BoolPlayerData => new PacketDataCollection<SendBoolItemPacket>(),
            Packets.IntPlayerData => new PacketDataCollection<SendIntItemPacket>(),
            Packets.FloatPlayerData => new PacketDataCollection<SendFloatItemPacket>(),
            Packets.Currency => new PacketDataCollection<SendCurrencyPacket>(),
            Packets.Quest => new PacketDataCollection<SendBoolItemPacket>(),
            Packets.Tool => new PacketDataCollection<SendBoolItemPacket>(),
            Packets.Upgrade => new PacketDataCollection<SendFlagPacket>(),
            Packets.Collectable => new PacketDataCollection<SendIntItemPacket>(),
            Packets.PersistentBool => new PacketDataCollection<SendPersistentBoolsPacket>(),
            Packets.PersistentInt => new PacketDataCollection<SendPersistentIntsPacket>(),
            Packets.Journal => new PacketDataCollection<SendJournalPacket>(),
            Packets.Settings => new SettingsUpdatePacket(),
            Packets.SaveFile => new SendSaveFilePacket(),
            _ => new ErrorThrowingPacket(packetID, true)
        };
    }
}

internal class ErrorThrowingPacket : Packet
{
    public ErrorThrowingPacket(Packets id, bool server)
    {
        Log.LogError(id.ToString(), server);
        throw new NotImplementedException(id.ToString());
    }
}