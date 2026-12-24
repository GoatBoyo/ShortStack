using System;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace ShortStack
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.goatboy.shortstack";
        public const string PluginName = "ShortStack";
        public const string PluginVersion = "1.0.0";

        internal static CurrencyPreferences Settings { get; private set; }
        internal static ManualLogSource Log { get; private set; }
        internal static event Action DisplaySettingsChanged;
        private int _refreshPending;

        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;

            Settings = new CurrencyPreferences(Config);
            Config.SettingChanged += OnSettingChanged;

            if (GetComponent<CurrencyIconCache>() == null)
            {
                gameObject.AddComponent<CurrencyIconCache>();
            }

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll(typeof(Plugin).Assembly);

            Logger.LogInfo($"{PluginName} {PluginVersion} loaded.");
        }

        private void OnSettingChanged(object sender, SettingChangedEventArgs args)
        {
            Interlocked.Exchange(ref _refreshPending, 1);
        }

        private void LateUpdate()
        {
            if (Interlocked.Exchange(ref _refreshPending, 0) != 0)
            {
                DisplaySettingsChanged?.Invoke();
            }
        }

        private void OnDestroy()
        {
            Config.SettingChanged -= OnSettingChanged;
            DisplaySettingsChanged = null;
            _harmony?.UnpatchSelf();
            Log = null;
        }
    }
}
