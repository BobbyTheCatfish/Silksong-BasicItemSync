using SSMP.Api.Command.Client;

namespace BasicItemSync.Modules.Network.Client;


internal class CopySaveFileCommand : IClientCommand
{
    public string Trigger => "/fullsync";
    public string[] Aliases => [];
    public void Execute(string[] arguments)
    {
        if (!GameManager.SilentInstance || !HeroController.instance)
        {
            ClientAddon.LocalChat("Cannot send a save file from the main menu.");
            return;
        }

        var saveData = new SaveGameData(PlayerData.instance, SceneData.instance);
        var result = SaveDataUtility.SerializeSaveData(saveData);

        var saveBytes = GameManager.instance.GetBytesForSaveJson(result);

        ClientAddon.LocalChat("Sending save file...");
        NetworkSender.SendSaveFile(saveBytes);


        //SaveDataUtility.AddTaskToAsyncQueue((ts) =>
        //{
        //    ts.SetResult(result);
        //}, (success, result) =>
        //{
        //    if (!success)
        //    {
        //        CoreLoop.InvokeNext(() => ClientAddon.LocalChat("Unable to sync. Ran into an error while serializing save data."));
        //        return;
        //    }

        //    try
        //    {
        //        GameManager.instance.GetBytesForSaveJsonAsync(result, (saveBytes) =>
        //        {
        //            CoreLoop.InvokeNext(() => ClientAddon.LocalChat("Sending save file..."));
        //            CoreLoop.InvokeNext(() => NetworkSender.SendSaveFile(saveBytes));
        //        });
        //    }
        //    catch
        //    {
        //        CoreLoop.InvokeNext(() => ClientAddon.LocalChat("Unable to sync. Ran into an error while encrypting save data."));
        //    }
        //});
    }

    public static void DeserializeAndApply(byte[] serializedData)
    {
        var dataJson = GameManager.instance.GetJsonForSaveBytes(serializedData);
        var saveData = SaveDataUtility.DeserializeSaveData<SaveGameData>(dataJson);

        GameManager.instance.SetLoadedGameData(saveData, GameManager.instance.profileID);
        GameManager.instance.SaveGame((a) => { });
    }
}
