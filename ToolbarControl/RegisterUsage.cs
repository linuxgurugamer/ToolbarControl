using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using KSP.UI.Screens;

namespace ToolbarControl_NS
{
    public partial class ToolbarControl
    {
        internal class Mod
        {
            public string modId;
            public string displayName;
            public bool useBlizzy;
            public bool useStock;
            public bool noneAllowed = true;
            // Every live ToolbarControl in this namespace; a mod may have more than one button
            public List<ToolbarControl> modToolbarControls = new List<ToolbarControl>();
            public bool registered = false;

            public Mod(string ModId, string DisplayName, bool UseBlizzy, bool UseStock, bool NoneAllowed = true)
            {
                modId = ModId;
                displayName = DisplayName;
                useBlizzy = UseBlizzy;
                useStock = UseStock;

                noneAllowed = NoneAllowed;
            }
        }

        internal static Dictionary<string, Mod> registeredMods = new Dictionary<string, Mod>();
        internal static List<Mod> sortedModList = new List<Mod>();

        static string ConfigFile;
        const string TOOLBARCONTROL = "ToolbarControl";
        const string TOOLBARCONTROLDATA = "ToolbarControlData";
        const string DATA = "DATA";

        static bool initted = false;
        static bool saveNeeded = false;

        private void Awake()
        {
            SetConfigFilePath();
        }

        private static void SetConfigFilePath()
        {
            ConfigFile = KSPUtil.ApplicationRootPath + "GameData/001_ToolbarControl/PluginData/ToolbarControl.cfg";
        }

        internal static void SaveData()
        {
            if (ConfigFile == null)
                SetConfigFilePath();

            saveNeeded = false;
            ConfigNode node = new ConfigNode(TOOLBARCONTROL);
            ConfigNode data = new ConfigNode(TOOLBARCONTROLDATA);
            data.AddValue("showWindowAtStartup", IntroWindowClass.showIntroAtStartup);
            foreach (var s in registeredMods)
            {
                ConfigNode nodeData = new ConfigNode();
                nodeData.AddValue("name", s.Key);
                nodeData.AddValue("displayName", s.Value.displayName);
                nodeData.AddValue("useBlizzy", s.Value.useBlizzy);
                nodeData.AddValue("useStock", s.Value.useStock);
                nodeData.AddValue("noneAllowed", s.Value.noneAllowed);
                data.AddNode(DATA, nodeData);
            }
            node.AddNode(data);
            node.Save(ConfigFile);
        }

        /// <summary>
        /// While the game is starting, every mod registers itself. Write the file once,
        /// when startup is complete, instead of once per mod.
        /// </summary>
        static void SaveOrDefer()
        {
            if (BlizzyOptions.startupCompleted)
                SaveData();
            else
                saveNeeded = true;
        }

        internal static void SaveDeferredData()
        {
            if (saveNeeded)
                SaveData();
        }

        static bool ToBool(string aText)
        {
            if (aText == null)
                return false;
            return aText.ToLower() == "true" || aText.ToLower() == "on" || aText.ToLower() == "yes";
        }

        internal static void LoadData()
        {
            if (initted)
                return;
            // Set before anything else: also when there is no file yet. Otherwise the next call,
            // after the first SaveData created the file, reloads it and replaces the Mod objects
            // that sortedModList and the buttons already refer to.
            initted = true;

            if (ConfigFile == null)
                SetConfigFilePath();

            if (!File.Exists(ConfigFile))
                return;

            ConfigNode tempNode = ConfigNode.Load(ConfigFile);
            ConfigNode data = tempNode != null ? tempNode.GetNode(TOOLBARCONTROLDATA) : null;
            if (data == null)
            {
                Log.Error("Config file is empty or damaged, using defaults: " + ConfigFile);
                return;
            }

            registeredMods.Clear();
            if (data.HasValue("showWindowAtStartup"))
            {
                IntroWindowClass.showIntroAtStartup = ToBool(data.GetValue("showWindowAtStartup"));
            }

            foreach (var node in data.GetNodes())
            {
                if (node.HasValue("name") && node.HasValue("useBlizzy"))
                {
                    string modName = node.GetValue("name");
                    if (string.IsNullOrEmpty(modName) || registeredMods.ContainsKey(modName))
                        continue;

                    string displayName = node.GetValue("displayName");
                    if (string.IsNullOrEmpty(displayName))
                        displayName = modName;

                    bool useBlizzy = ToBool(node.GetValue("useBlizzy"));
                    bool useStock = true;
                    if (node.HasValue("useStock"))
                        useStock = ToBool(node.GetValue("useStock"));

                    bool noneAllowed = true;
                    if (node.HasValue("noneAllowed"))
                        noneAllowed = ToBool(node.GetValue("noneAllowed"));

                    Mod mod = new Mod(modName, displayName, useBlizzy, useStock, noneAllowed);
                    registeredMods.Add(modName, mod);
                }
            }
        }

        public static bool RegisterMod(string NameSpace, string DisplayName = "", bool useBlizzy = false, bool useStock = true, bool NoneAllowed = true)
        {
            if (BlizzyOptions.startupCompleted && ConfigInfo.debugMode)
            {
                Log.Error("WARNING: RegisterMod, LoadedScene: " + HighLogic.LoadedScene + ", called too late for: " + NameSpace + ", " + DisplayName + ", button may not be registered properly");
            }
            if (string.IsNullOrEmpty(NameSpace))
            {
                Log.Error("RegisterMod called without a namespace");
                return false;
            }
            if (DisplayName == null)
                DisplayName = "";

            LoadData();

            Mod mod;
            if (registeredMods.TryGetValue(NameSpace, out mod))
            {
                bool changed = false;
                if (DisplayName != "" && mod.displayName != DisplayName)
                {
                    mod.displayName = DisplayName;
                    changed = true;
                }
                if (mod.noneAllowed != NoneAllowed)
                {
                    mod.noneAllowed = NoneAllowed;
                    changed = true;
                }
                if (changed)
                    SaveOrDefer();
            }
            else
            {
                if (DisplayName == "")
                    DisplayName = NameSpace;
                mod = new Mod(NameSpace, DisplayName, useBlizzy, useStock, NoneAllowed);
                registeredMods.Add(NameSpace, mod);
                SaveOrDefer();
            }
            mod.registered = true;

            // A mod can register more than once (for example from an addon that starts in every scene)
            if (!sortedModList.Contains(mod))
                sortedModList.Add(mod);
            sortedModList.Sort((x, y) => string.Compare(x.displayName, y.displayName));

            return true;
        }


        public static bool BlizzyActive(string NameSpace, bool? useBlizzy = null)
        {
            LoadData();

            Mod mod;
            if (NameSpace == null || !registeredMods.TryGetValue(NameSpace, out mod))
            {
                if (useBlizzy != null)
                    Log.Error("BlizzyActive, namespace is not registered: " + NameSpace);
                return false;
            }
            if (useBlizzy == null)
                return mod.useBlizzy;

            mod.useBlizzy = useBlizzy.Value;
            SaveOrDefer();
            return useBlizzy.Value;
        }

        public static bool StockActive(string NameSpace, bool? useStock = null)
        {
            LoadData();

            Mod mod;
            if (NameSpace == null || !registeredMods.TryGetValue(NameSpace, out mod))
            {
                if (useStock != null)
                    Log.Error("StockActive, namespace is not registered: " + NameSpace);
                return false;
            }
            if (useStock == null)
                return mod.useStock;

            mod.useStock = useStock.Value;
            SaveOrDefer();
            return useStock.Value;
        }

        /// <summary>
        /// Sets which toolbars the namespace uses. A null value leaves that toolbar unchanged.
        /// </summary>
        public static void ButtonsActive(string NameSpace, bool? useStock, bool? useBlizzy)
        {
            LoadData();

            Mod mod;
            if (NameSpace == null || !registeredMods.TryGetValue(NameSpace, out mod))
            {
                Log.Error("ButtonsActive, namespace is not registered: " + NameSpace);
                return;
            }
            if (useStock != null)
                mod.useStock = useStock.Value;
            if (useBlizzy != null)
                mod.useBlizzy = useBlizzy.Value;
            SaveOrDefer();
        }
    }
}
