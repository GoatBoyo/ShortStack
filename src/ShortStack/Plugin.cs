using System;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;

namespace ShortStack
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BasePlugin
    {
        public const string PluginGuid = "com.goatboy.shortstack";
        public const string PluginName = "ShortStack";
        public const string PluginVersion = "2.0.0";

        internal static CurrencyPreferences Settings { get; private set; }
        internal static ManualLogSource Logger { get; private set; }
        internal static event Action DisplaySettingsChanged;
        private static int _refreshPending;

        public override void Load()
        {
            Logger = Log;
            Settings = new CurrencyPreferences(Config);
            ClassInjector.RegisterTypeInIl2Cpp<CharacterMoneyPanelAdapter>();
            ClassInjector.RegisterTypeInIl2Cpp<CurrencyValueToggle>();
            ClassInjector.RegisterTypeInIl2Cpp<CurrencyRowDisplay>();
            ClassInjector.RegisterTypeInIl2Cpp<MoneyPanelRefresh>();
            var harmony = new Harmony(PluginGuid);
            try
            {
                harmony.PatchAll(typeof(Plugin).Assembly);
                AddComponent<CurrencyIconCache>();
                Config.SettingChanged += OnSettingChanged;
            }
            catch
            {
                harmony.UnpatchSelf();
                throw;
            }
            Log.LogInfo($"{PluginName} {PluginVersion} loaded.");
        }

        private static void OnSettingChanged(object sender, SettingChangedEventArgs args) =>
            Interlocked.Exchange(ref _refreshPending, 1);

        internal static void FlushSettings()
        {
            if (Interlocked.Exchange(ref _refreshPending, 0) != 0)
                DisplaySettingsChanged?.Invoke();
        }
    }
}
