using BasicItemSync.Modules;
using BasicItemSync.Modules.Mocks;
using SSMP.Logging;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

namespace BasicItemSync;

internal class FakeLogger : ILogger
{
    public void Debug(string message) { }
    public void Error(string message) { }
    public void Info(string message) { }
    public void Message(string message) { }
    public void Warn(string message) { }
}


internal static class Log
{
    static ILogger logger = new FakeLogger();
    static IModSettings settings = new MockModSettings();

    readonly static string ClientItemLog = GetLogFilepath("client");
    readonly static string ServerItemLog = GetLogFilepath("server");

    static string GetLogFilepath(string fileSuffix)
    {
        var cwd = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        var logDir = Path.Combine(cwd, "Logs");

        if (!Directory.Exists(logDir)) Directory.CreateDirectory(logDir);
        var now = DateTime.UtcNow.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);

        return Path.Combine(logDir, $"{now}-{fileSuffix}.txt");
    }

    public static void SetLogger(ILogger log)
    {
        logger = log;

        // Attempt to use the bepinex mod settings
        // If it fails (on standalone server), use the backup mock settings
        try
        {
            var modSettings = new ModSettings();
            var a = modSettings.InstanceDebugLogs;

            settings = modSettings;
        }
        catch
        {
            logger.Warn("Unable to load ModSettings. Likely using standalone server.");
        }

#if DEBUG
        //FilteredLogs.API.ApplyFilter(ShouldLog);
#endif
    }

#if DEBUG
    private static bool ShouldLog(BepInEx.Logging.LogEventArgs log)
    {
        //Debug.Log(log.Data);
        //return true;
        if (log.Source.SourceName == "SSMP" && log.Data is string data)
        {
            if (data.StartsWith("[BasicItemSync")) return true;
        }

        return false;
    }
#endif

    public static void LogInfo(params object[] data)
    {
        foreach (object obj in data)
            logger.Info(obj.ToString());
    }
    public static void LogWarning(params object[] data)
    {
        foreach (object obj in data)
            logger.Warn(obj.ToString());
    }
    public static void LogError(params object[] data)
    {
        foreach (object obj in data)
            logger.Error(obj.ToString());
    }
    public static void LogFatal(params object[] data)
    {
        foreach (object obj in data)
            logger.Error(obj.ToString());
    }
    public static void LogDebug(params object[] data)
    {
        if (settings.InstanceDebugLogs)
        {
            foreach (object obj in data)
                logger.Debug(obj.ToString());
        }
    }

    public static void LogItemDebug(bool server, params object[] data)
    {
        var time = DateTime.UtcNow.ToShortTimeString();

        var strings = string.Join('\n', data.Select(d => $"{time}: {d}"));
        var file = server ? ServerItemLog : ClientItemLog;
        try
        {
            File.AppendAllText(file, strings + "\n");
        }
        catch (Exception ex)
        {
            LogError(ex);
        }
    }

    public static void LogMessage(params object[] data)
    {
        foreach (object obj in data)
            logger.Message(obj.ToString());
    }
}
