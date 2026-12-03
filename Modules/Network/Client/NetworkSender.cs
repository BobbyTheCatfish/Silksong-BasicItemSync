using SSMP.Api.Client.Networking;
using System.Collections.Generic;
using System.Linq;

namespace BasicItemSync.Modules.Network.Client
{
    internal class NetworkSender
    {
        static IClientAddonNetworkSender<Packets>? Sender;
        static int RosariesToSend = 0;
        static int ShardsToSend = 0;
        static SendPersistentBoolsPacket PersistentBoolsToSend = new();
        static SendPersistentIntsPacket PersistentIntsToSend = new();
        static SendJournalPacket JournalsToSend = new();

        static uint TicketCount = 0;
        public static void Initialize()
        {
            Sender = ClientAddon.api.NetClient.GetNetworkSender<Packets>(ClientAddon.Instance);
        }
        
        public static void OnDisconnect()
        {
            TicketCount = 0;
        }

        static string GetTicket()
        {
            var ticket = TicketCount++;
            return ticket.ToString();
        }

        static void SendCollectionData(Packets type, Packet packet)
        {
            if (packet.IsReliable)
            {
                packet.Ticket = GetTicket();
            }

            if (!ClientAddon.api.NetClient.IsConnected || Sender == null)
            {
                Log.LogDebug("[CLI: Network Sender Collection] Not connected");
                return;
            }

            if (packet is SendFlagPacket flagPacket && !CanSync(flagPacket.FlagType))
            {
                return;
            }

            Log.LogDebug($"[CLI: Network Sender Collection] Sending {type}");
            Log.LogItemDebug(false, $"{packet} > SERVER [C]");
            Sender.SendCollectionData(type, packet);
        }

        static void SendSingleData(Packets type, Packet packet)
        {
            if (packet.IsReliable)
            {
                packet.Ticket = GetTicket();
            }

            if (!ClientAddon.api.NetClient.IsConnected || Sender == null)
            {
                Log.LogDebug("[CLI: Network Sender Single] Not connected");
                return;
            }

            if (packet is SendFlagPacket flagPacket && !CanSync(flagPacket.FlagType))
            {
                return;
            }

            Log.LogDebug($"[CLI: Network Sender Single] Sending {type}");
            Log.LogItemDebug(false, $"{packet} > SERVER [S]");

            Sender.SendSingleData(type, packet);
        }

        static void SendChunkData(Packets type, Packet packet)
        {
            if (packet.IsReliable)
            {
                packet.Ticket = GetTicket();
            }

            if (!ClientAddon.api.NetClient.IsConnected || Sender == null)
            {
                Log.LogDebug("[CLI: Network Sender Single] Not connected");
                return;
            }

            if (packet is SendFlagPacket flagPacket && !CanSync(flagPacket.FlagType))
            {
                return;
            }

            Log.LogDebug($"[CLI: Network Sender Single] Sending {type}");
            Log.LogItemDebug(false, $"{packet} > SERVER [Ch]");

            Sender.SendChunkData(type, packet);
        }

        static bool CanSync(FlagType flagType)
        {
            if (!ClientAddon.Settings.FlagAllowed(flagType))
            {
                Log.LogDebug($"[CLI] Syncing {flagType} is disabled.");
                return false;
            }

            return true;
        }

        public static void AddCurrency(InternalCurrencyType currencyType, int amount)
        {
            if (!CanSync(FlagType.Currency)) return;

            if (currencyType == InternalCurrencyType.Rosary) RosariesToSend += amount;
            else ShardsToSend += amount;

        }

        public static void AddJournalEntry(string entryName)
        {
            if (!CanSync(FlagType.JournalEntry)) return;

            if (JournalsToSend.JournalEntries.TryGetValue(entryName, out var entries)) entries++;
            else entries = 1;

            JournalsToSend.JournalEntries[entryName] = entries;
        }

        public static void SendPendingCurrency()
        {
            if (RosariesToSend == 0 && ShardsToSend == 0) return;

            SendCollectionData(Packets.Currency, new SendCurrencyPacket
            {
                Rosaries = (short)RosariesToSend,
                Shards = (short)ShardsToSend,
            });

            RosariesToSend = 0;
            ShardsToSend = 0;
        }

        public static void SendPendingJournals()
        {
            if (JournalsToSend.JournalEntries.Count > 0)
            {
                SendCollectionData(Packets.Journal, JournalsToSend);
                JournalsToSend = new();
            }
        }

        public static void SendPendingPersistents()
        {
            if (PersistentBoolsToSend.Values.Count > 0)
            {
                SendCollectionData(Packets.PersistentBool, PersistentBoolsToSend);
            }

            if (PersistentIntsToSend.Values.Count > 0)
            {
                SendCollectionData(Packets.PersistentInt, PersistentIntsToSend);
            }

            PersistentBoolsToSend = new();
            PersistentIntsToSend = new();
        }

        public static void SendFlag(string playerDataKey, FlagType flagType, string name, bool state = true)
        {
            SendCollectionData(Packets.BoolPlayerData, new SendBoolItemPacket
            {
                Key = playerDataKey,
                Name = name,
                FlagType = flagType,
                State = state
            });
        }

        public static void SendInt(string playerDataKey, FlagType flagType, string name, int state)
        {
            SendCollectionData(Packets.IntPlayerData, new SendIntItemPacket
            {
                Key = playerDataKey,
                Name = name,
                FlagType = flagType,
                Number = state
            });
        }

        public static void SendQuestState(string internalName, string displayName, FlagType state)
        {
            SendCollectionData(Packets.Quest, new SendBoolItemPacket
            {
                Key = internalName,
                Name = displayName,
                FlagType = state,
                State = true
            });
        }

        public static void SendTool(string toolName, string displayName, bool state, bool isCrest)
        {
            SendCollectionData(Packets.Tool, new SendBoolItemPacket
            {
                Key = toolName,
                Name = displayName,
                FlagType = isCrest ? FlagType.Crest : FlagType.Tool,
                State = state
            });
        }

        public static void SendUpgrade(string sceneName, FlagType upgradeType)
        {
            SendCollectionData(Packets.Upgrade, new SendFlagPacket
            {
                Key = sceneName,
                Name = "",
                FlagType = upgradeType
            });
        }

        public static void SendCollectable(string key, string itemName, int amount, FlagType flagType = FlagType.Collectable)
        {
            SendCollectionData(Packets.Collectable, new SendIntItemPacket
            {
                Key = key,
                Name = itemName,
                Number = amount,
                FlagType = flagType
            });
        }

        public static void AddPersistentIntData(string id, string scene, int value, FlagType flagType)
        {
            if (!CanSync(flagType)) return;

            var key = (scene, id);
            //if (PersistentIntsToSend.Values.ContainsKey(key)) return;

            PersistentIntsToSend.Values[key] = (value, flagType);

            if (PersistentIntsToSend.Values.Count == 1 && PersistentBoolsToSend.Values.Count == 0) SyncPlugin.AddNextFrameAction(SendPendingPersistents);
        }

        public static void AddPersistentBoolData(string id, string scene, bool value, FlagType flagType)
        {
            //if (PersistentBoolsToSend.Values.ContainsKey(key)) return;
            if (!CanSync(flagType)) return;

            var key = (scene, id);
            PersistentBoolsToSend.Values[key] = (value, flagType);

            if (PersistentBoolsToSend.Values.Count == 1 && PersistentIntsToSend.Values.Count == 0) SyncPlugin.AddNextFrameAction(SendPendingPersistents);
        }

        public static void SendSaveFile(byte[] saveFileBytes)
        {
            var packet = new SendSaveFilePacket
            {
                SaveFileBytes = saveFileBytes
            };

            SendChunkData(Packets.SaveFile, packet);
        }

        public static void SendSettings(Dictionary<string, bool> settings)
        {
            var packet = new SettingsUpdatePacket
            {
                Settings = Server.SyncServerSettings.PopulateFromValues(settings.Values.ToList())
            };

            SendSingleData(Packets.Settings, packet);
        }
    }
}
