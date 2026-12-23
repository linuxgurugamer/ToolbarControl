using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using KSP.UI.Screens;
using KSP.IO;

namespace ToolbarControl_NS
{
    [KSPAddon(KSPAddon.Startup.Instantly, true)]
    public class ConfigInfo : MonoBehaviour
    {
        public static ConfigInfo Instance;
        const string SETTINGSNAME = "ToolbarController";
        static string PLUGINDATA;

        static public bool debugMode = false;

        private void Awake()
        {
            Instance = this;
            PLUGINDATA = KSPUtil.ApplicationRootPath + "GameData/001_ToolbarControl/PluginData/Debug.cfg";
            DontDestroyOnLoad(this);
        }

        private void Start()
        {
            LoadData();
        }

        /// <summary>
        /// Saves the debug mode and applies it immediately.
        /// The value is passed in, because while a new game is being set up there is no
        /// HighLogic.CurrentGame to read it from.
        /// </summary>
        public void SaveData(bool newDebugMode)
        {
            debugMode = newDebugMode;

            ConfigNode settingsFile = new ConfigNode();
            ConfigNode settings = new ConfigNode();

            settingsFile.SetNode(SETTINGSNAME, settings, true);
            settings.AddValue("debugMode", newDebugMode);
            settingsFile.Save(PLUGINDATA);
        }

        public void LoadData()
        {
            // No file yet: keep the default, it is written when the setting is changed
            if (!System.IO.File.Exists(PLUGINDATA))
                return;

            ConfigNode settingsFile = ConfigNode.Load(PLUGINDATA);
            ConfigNode node = settingsFile != null ? settingsFile.GetNode(SETTINGSNAME) : null;
            bool value;
            if (node != null && node.HasValue("debugMode") && bool.TryParse(node.GetValue("debugMode"), out value))
            {
                debugMode = value;
                return;
            }

            // The file exists but cannot be read: replace it with the current value,
            // like ToolbarControl.cfg is rewritten when it is damaged
            Log.Error("Debug.cfg is empty or damaged, rewriting it with debugMode = " + debugMode + ": " + PLUGINDATA);
            SaveData(debugMode);
        }
    }
}
