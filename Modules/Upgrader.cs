using BasicItemSync.Data;
using Silksong.AssetHelper.ManagedAssets;
using System.Collections;
using UnityEngine;

namespace BasicItemSync.Modules
{
    internal class Upgrader
    {
        static FakeCollectable? MaskCollectable;
        static FakeCollectable? SpoolCollectable;
        static FakeCollectable? PouchCollectable;
        static FakeCollectable? CraftingKitCollectable;
        static FakeCollectable? SilkHeartCollectable;
        static FakeCollectable? NeedleUpgrade;
        public static bool UpgradeMask(string sceneName)
        {
            var objName = "Heart Piece";
            if (sceneName == "Bone_East_LavaChallenge") objName += " (1)";

            PersistentHandler.SetPersistentBoolData(sceneName, objName, true, true);
            PlayerData.instance.heartPieces++;

            if (PlayerData.instance.heartPieces >= 4)
            {
                PlayerData.instance.heartPieces = 0;
                HeroController.instance.AddToMaxHealth(1);
                HeroController.instance.MaxHealth();
                EventRegister.SendEvent("MAX HP UP");
            }

            LoadAndDisplay(ref MaskCollectable, "Mask", "UI", "SHOP_SHELLFRAG_NAME");

            return Save();
        }

        public static bool UpgradeSpool(string sceneName) 
        {
            if (SceneData.instance.PersistentBools.TryGetValue(sceneName, "Silk Spool", out var persistent))
            {
                if (persistent.Value)
                {
                    Log.LogWarning($"[CLI: Upgrade Spool] Spool Fragment in {sceneName} already obtained. Not giving.");
                    return false;
                }
            }

            PersistentHandler.SetPersistentBoolData(sceneName, "Silk Spool", true, true);
            PlayerData.instance.silkSpoolParts++;

            if (PlayerData.instance.silkSpoolParts >= 2)
            {
                PlayerData.instance.silkSpoolParts = 0;
                HeroController.instance.AddToMaxSilk(1);
                EventRegister.SendEvent("SPOOL MAX UP");
            }

            LoadAndDisplay(ref SpoolCollectable, "Spool", "UI", "SHOP_SPOOL_SEGMENT_NAME");

            return Save();
        }

        public static bool GiveCollectable(string itemKey, int amount, bool isQuest)
        {
            var collected = false;
            if (isQuest)
            {
                var quest = QuestManager.GetQuest(itemKey);
                if (quest)
                {
                    quest.Get(amount);
                    collected = true;
                }
            }
            if (!collected)
            {
                var collectable = CollectableItemManager.GetItemByName(itemKey);
                if (!collectable)
                {
                    var relic = CollectableRelicManager.GetRelic(itemKey);
                    if (!relic)
                    {
                        Log.LogError($"Unknown collectable {itemKey}");
                        return false;
                    }

                    relic.Get(false);
                    return Save();
                }

                collectable.AddAmount(amount);
                UI.ShowPopup(collectable);
            }

            return Save();
        }

        public static bool UpgradePouch() 
        {
            PlayerData.instance.ToolPouchUpgrades++;

            LoadAndDisplay(ref PouchCollectable, "Pouch", "UI", "INV_NAME_TOOLPOUCH");

            return Save();
        }
        public static bool UpgradeCraftingKit() 
        {
            PlayerData.instance.ToolKitUpgrades++;

            LoadAndDisplay(ref CraftingKitCollectable, "CraftKit", "UI", "INV_MSG_TOOLKIT");

            return Save();
        }
        public static bool UpgradeSilkHeart(string scene)
        {
            if (SceneData.instance.PersistentBools.TryGetValue(scene, ItemNames.SilkHeart, out var persistent))
            {
                if (persistent.Value)
                {
                    Log.LogDebug($"[CLI: Upgrade Silk Heart] Already collected silk heart for {scene}");
                    return false;
                }
            }

            //if (HeroControllerHook.LastCollectedScene == scene) return false;
            //HeroControllerHook.LastCollectedScene = scene;

            PlayerData.instance.silkRegenMax++;

            Log.LogDebug($"[CLI: Upgrade Silk Heart] Collecting silk heart for {scene}");
            SceneData.instance.PersistentBools.SetValue(new PersistentItemData<bool>
            {
                ID = ItemNames.SilkHeart,
                SceneName = scene,
                IsSemiPersistent = false,
                Value = true,
                Mutator = SceneData.PersistentMutatorTypes.None
            });

            LoadAndDisplay(ref SilkHeartCollectable, "SilkHeart", "UI", "INV_DESC_SPOOL_SILKHEARTS");

            return Save();
        }

        public static bool UpgradeNeedle()
        {
            PlayerData.instance.nailUpgrades++;

            LoadAndDisplay(ref NeedleUpgrade, "Needle", "UI", "INV_MSG_NEEDLE_UPGRADE");

            return Save();
        }

        static void LoadAndDisplay(ref FakeCollectable? assetRef, string dictKey, string langSheet, string langKey)
        {
            if (assetRef == null)
            {
                IEnumerator Coroutine(ManagedAsset<FakeCollectable> asset)
                {
                    if (asset == null) yield break;

                    asset.Load();
                    yield return asset.Handle;

                    if (asset.Handle.OperationException != null)
                    {
                        Debug.LogError($"Error loading asset: {asset.Handle.OperationException}");
                        yield break;
                    }

                    var result = asset.Handle.Result;

                    result.uiMsgName = new TeamCherry.Localization.LocalisedString
                    {
                        Sheet = langSheet,
                        Key = langKey
                    };

                    UI.ShowPopup(result);
                }

                if (!SyncPlugin.Collectables.TryGetValue(dictKey, out var loader)) return;
                
                if (!loader.IsLoaded)
                {
                    SyncPlugin.Instance.StartCoroutine(Coroutine(loader));
                    return;
                }
                else
                {
                    assetRef = loader.Handle.Result;                
                }
            }

            UI.ShowPopup(assetRef);
        }

        public static bool Save()
        {
            if (!HeroController.SilentInstance)
            {
                Log.LogError($"[CLI: SAVE] Not in save file. Cannot save data.");
                return false;
            }

            GameManager.instance.SaveGame((a) => { });
            return true;
        }

        public static bool NoOp()
        {
            Log.LogItemDebug(false, $"(no-op)");
            return false;
        }
    }
}
