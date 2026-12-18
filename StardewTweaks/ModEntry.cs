using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewTweaks.Core;
using StardewTweaks.Integrations;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

namespace StardewTweaks;

/// <summary>Mod entry point: faster tea bush growth and harder fishing, each switchable in one config.</summary>
public sealed class ModEntry : Mod
{
    private const string GmcmModId = "spacechase0.GenericModConfigMenu";

    private static ModConfig Config = new ModConfig();
    private static IModHelper ModHelper = null!;
    private static readonly GrowthSettings Growth = new GrowthSettings();

    private static IReadOnlyList<FishRow> FishRows = Array.Empty<FishRow>();

    private bool _syncedFromHost;

    public override void Entry(IModHelper helper)
    {
        ModHelper = helper;
        LoadConfigFromDisk(helper);

        // SMAPI has no event for bush age or bite timing, and the catch summary needs the caught fish result.
        var harmony = new Harmony(this.ModManifest.UniqueID);
        harmony.Patch(
            original: AccessTools.Method(typeof(Bush), nameof(Bush.getAge)),
            postfix: new HarmonyMethod(typeof(ModEntry), nameof(ModEntry.AfterGetAge)));
        harmony.Patch(
            original: AccessTools.Method(typeof(FishingRod), "calculateTimeUntilFishingBite"),
            postfix: new HarmonyMethod(typeof(ModEntry), nameof(ModEntry.AfterCalculateBiteTime)));
        harmony.Patch(
            original: AccessTools.Method(typeof(FishingRod), nameof(FishingRod.pullFishFromWater)),
            postfix: new HarmonyMethod(typeof(ModEntry), nameof(ModEntry.AfterPullFishFromWater)));

        helper.ConsoleCommands.Add(
            "tea_growth_status",
            Text(helper, ModText.StatusDescriptionKey),
            (_, _) => LogTeaState(helper));
        helper.ConsoleCommands.Add(
            "tea_growth_reload",
            Text(helper, ModText.ReloadDescriptionKey),
            (_, _) => ReloadFromCommand(helper));
        helper.ConsoleCommands.Add(
            "tea_growth_set",
            Text(helper, ModText.SetDescriptionKey),
            (_, args) => SetFromCommand(helper, args));

        helper.ConsoleCommands.Add(
            "tweaks_ledger",
            Text(helper, ModText.CommandLedgerDescriptionKey),
            (_, args) => OpenLedgerFromCommand(args));

        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.Multiplayer.ModMessageReceived += this.OnModMessageReceived;
        helper.Events.Multiplayer.PeerContextReceived += this.OnPeerContextReceived;

        if (Growth.Enabled)
            Monitor.Log(ModText.Started(Translate(helper), Growth.Speed), LogLevel.Info);
        else
            Monitor.Log(Text(helper, ModText.TeaDisabledKey), LogLevel.Info);

        if (Config.Fishing.Enabled)
            Monitor.Log(ModText.FishingStarted(Translate(helper), Config.Fishing.BiteTimeMultiplier, Config.Fishing.DifficultyMultiplier), LogLevel.Info);
        else
            Monitor.Log(Text(helper, ModText.FishingDisabledKey), LogLevel.Info);
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        IGenericModConfigMenuApi? configMenu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>(GmcmModId);
        if (configMenu is not null)
            this.RegisterConfigMenu(configMenu);
    }

    private void RegisterConfigMenu(IGenericModConfigMenuApi configMenu)
    {
        configMenu.Register(
            mod: this.ModManifest,
            reset: () => this.ResetConfig(this.Helper),
            save: () => this.SaveConfig(this.Helper));

        configMenu.AddSectionTitle(this.ModManifest, () => Text(this.Helper, ModText.TeaSectionKey));
        configMenu.AddBoolOption(
            mod: this.ModManifest,
            getValue: () => Growth.Enabled,
            setValue: value =>
            {
                if (value != Growth.Enabled)
                    ApplyLocalTea(this.Helper, value, Growth.Speed, persist: false, announce: false);
            },
            name: () => Text(this.Helper, ModText.TeaEnabledNameKey),
            tooltip: () => Text(this.Helper, ModText.TeaEnabledTooltipKey),
            fieldId: "TeaGrowth.Enabled");
        configMenu.AddNumberOption(
            mod: this.ModManifest,
            getValue: () => (float)Growth.Speed,
            setValue: value =>
            {
                if (value != (float)Growth.Speed)
                    ApplyLocalTea(this.Helper, Growth.Enabled, value, persist: false, announce: false);
            },
            name: () => Text(this.Helper, ModText.ConfigSpeedNameKey),
            tooltip: () => Text(this.Helper, ModText.ConfigSpeedTooltipKey),
            min: 1f,
            max: (float)GrowthMath.MaxGrowthSpeed,
            interval: 0.5f,
            formatValue: value => GrowthMath.FormatSpeed(value) + "x",
            fieldId: "TeaGrowth.GrowthSpeed");

        configMenu.AddSectionTitle(this.ModManifest, () => Text(this.Helper, ModText.FishingSectionKey));
        configMenu.AddBoolOption(
            mod: this.ModManifest,
            getValue: () => Config.Fishing.Enabled,
            setValue: value => Config.Fishing.Enabled = value,
            name: () => Text(this.Helper, ModText.FishingEnabledNameKey),
            tooltip: () => Text(this.Helper, ModText.FishingEnabledTooltipKey),
            fieldId: "Fishing.Enabled");

        configMenu.AddSectionTitle(this.ModManifest, () => Text(this.Helper, ModText.TimingSectionKey));
        configMenu.AddNumberOption(
            mod: this.ModManifest,
            getValue: () => Config.Fishing.BiteTimeMultiplier,
            setValue: value => Config.Fishing.BiteTimeMultiplier = value,
            name: () => Text(this.Helper, ModText.BiteTimeNameKey),
            tooltip: () => Text(this.Helper, ModText.BiteTimeTooltipKey),
            min: 0.1f,
            max: 10f,
            interval: 0.05f,
            formatValue: value => value.ToString("0.##", CultureInfo.InvariantCulture) + "x",
            fieldId: "Fishing.BiteTimeMultiplier");

        configMenu.AddSectionTitle(this.ModManifest, () => Text(this.Helper, ModText.DifficultySectionKey));
        configMenu.AddNumberOption(
            mod: this.ModManifest,
            getValue: () => Config.Fishing.DifficultyMultiplier,
            setValue: value => Config.Fishing.DifficultyMultiplier = value,
            name: () => Text(this.Helper, ModText.DifficultyNameKey),
            tooltip: () => Text(this.Helper, ModText.DifficultyTooltipKey),
            min: 0f,
            max: 5f,
            interval: 0.05f,
            formatValue: value => value.ToString("0.##", CultureInfo.InvariantCulture) + "x",
            fieldId: "Fishing.DifficultyMultiplier");
        configMenu.AddNumberOption(
            mod: this.ModManifest,
            getValue: () => Config.Fishing.RareFishMinDifficulty,
            setValue: value => Config.Fishing.RareFishMinDifficulty = value,
            name: () => Text(this.Helper, ModText.RareThresholdNameKey),
            tooltip: () => Text(this.Helper, ModText.RareThresholdTooltipKey),
            min: 0,
            max: 200,
            interval: 5,
            fieldId: "Fishing.RareFishMinDifficulty");
        configMenu.AddNumberOption(
            mod: this.ModManifest,
            getValue: () => Config.Fishing.RareDifficultyMultiplier,
            setValue: value => Config.Fishing.RareDifficultyMultiplier = value,
            name: () => Text(this.Helper, ModText.RareMultiplierNameKey),
            tooltip: () => Text(this.Helper, ModText.RareMultiplierTooltipKey),
            min: 0f,
            max: 5f,
            interval: 0.05f,
            formatValue: value => value.ToString("0.##", CultureInfo.InvariantCulture) + "x",
            fieldId: "Fishing.RareDifficultyMultiplier");
        configMenu.AddNumberOption(
            mod: this.ModManifest,
            getValue: () => Config.Fishing.MaxDifficulty,
            setValue: value => Config.Fishing.MaxDifficulty = value,
            name: () => Text(this.Helper, ModText.MaxDifficultyNameKey),
            tooltip: () => Text(this.Helper, ModText.MaxDifficultyTooltipKey),
            min: 1,
            max: 500,
            interval: 5,
            fieldId: "Fishing.MaxDifficulty");

        configMenu.AddSectionTitle(this.ModManifest, () => Text(this.Helper, ModText.SkillSectionKey));
        configMenu.AddBoolOption(
            mod: this.ModManifest,
            getValue: () => Config.Fishing.RaiseSkillRequirements,
            setValue: value => Config.Fishing.RaiseSkillRequirements = value,
            name: () => Text(this.Helper, ModText.RaiseSkillNameKey),
            tooltip: () => Text(this.Helper, ModText.RaiseSkillTooltipKey),
            fieldId: "Fishing.RaiseSkillRequirements");
        configMenu.AddNumberOption(
            mod: this.ModManifest,
            getValue: () => Config.Fishing.SkillFreeDifficulty,
            setValue: value => Config.Fishing.SkillFreeDifficulty = value,
            name: () => Text(this.Helper, ModText.SkillFreeNameKey),
            tooltip: () => Text(this.Helper, ModText.SkillFreeTooltipKey),
            min: 0,
            max: 200,
            interval: 5,
            fieldId: "Fishing.SkillFreeDifficulty");
        configMenu.AddNumberOption(
            mod: this.ModManifest,
            getValue: () => Config.Fishing.DifficultyPerSkillLevel,
            setValue: value => Config.Fishing.DifficultyPerSkillLevel = value,
            name: () => Text(this.Helper, ModText.SkillStepNameKey),
            tooltip: () => Text(this.Helper, ModText.SkillStepTooltipKey),
            min: 0,
            max: 50,
            interval: 1,
            fieldId: "Fishing.DifficultyPerSkillLevel");

        configMenu.AddSectionTitle(this.ModManifest, () => Text(this.Helper, ModText.CompatibilitySectionKey));
        configMenu.AddTextOption(
            mod: this.ModManifest,
            getValue: () => FishingRules.FormatFishList(Config.Fishing.ExcludedFish),
            setValue: value => Config.Fishing.ExcludedFish = FishingRules.ParseFishList(value),
            name: () => Text(this.Helper, ModText.ExcludedFishNameKey),
            tooltip: () => Text(this.Helper, ModText.ExcludedFishTooltipKey),
            fieldId: "Fishing.ExcludedFish");

        configMenu.AddSectionTitle(this.ModManifest, () => Text(this.Helper, ModText.FeedbackSectionKey));
        configMenu.AddBoolOption(
            mod: this.ModManifest,
            getValue: () => Config.Fishing.ShowCatchSummary,
            setValue: value => Config.Fishing.ShowCatchSummary = value,
            name: () => Text(this.Helper, ModText.ShowCatchNameKey),
            tooltip: () => Text(this.Helper, ModText.ShowCatchTooltipKey),
            fieldId: "Fishing.ShowCatchSummary");

        configMenu.AddSectionTitle(this.ModManifest, () => Text(this.Helper, ModText.ConfigSectionLedgerKey));
        configMenu.AddKeybind(
            mod: this.ModManifest,
            getValue: () => SButton.TryParse(Config.LedgerKey, true, out SButton key) ? key : SButton.None,
            setValue: value => Config.LedgerKey = value == SButton.None ? string.Empty : value.ToString(),
            name: () => Text(this.Helper, ModText.ConfigLedgerKeyNameKey),
            tooltip: () => Text(this.Helper, ModText.ConfigLedgerKeyTooltipKey),
            fieldId: "LedgerKey");
    }

    private void ResetConfig(IModHelper helper)
    {
        ModConfig defaults = new ModConfig();
        defaults.Normalize();

        if (!SpeedSync.CanChangeSpeed(Context.IsMultiplayer, Context.IsMainPlayer))
        {
            Monitor.Log(Text(helper, ModText.HostOnlyKey), LogLevel.Warn);
        }
        else
        {
            Config.TeaGrowth.Enabled = defaults.TeaGrowth.Enabled;
            Config.TeaGrowth.GrowthSpeed = defaults.TeaGrowth.GrowthSpeed;
            Growth.SetEnabled(Config.TeaGrowth.Enabled);
            Growth.ApplyLocal(Config.TeaGrowth.GrowthSpeed);
            if (Context.IsMultiplayer && Context.IsMainPlayer)
                BroadcastSpeed(helper);
        }

        Config.Fishing = defaults.Fishing;
        Config.LedgerKey = defaults.LedgerKey;
        ApplyFishingConfig();
    }

    private void SaveConfig(IModHelper helper)
    {
        Config.Normalize();
        Config.TeaGrowth.GrowthSpeed = GrowthMath.NormalizeSpeed(Config.TeaGrowth.GrowthSpeed);
        helper.WriteConfig(Config);
        ApplyFishingConfig();
        LogTeaState(helper);
    }

    private void ApplyFishingConfig()
    {
        // Fish data is cached by SMAPI, so drop it after a config change or toggle.
        this.Helper.GameContent.InvalidateCache("Data/Fish");
    }

    private void LoadConfigFromDisk(IModHelper helper)
    {
        ModConfig loaded = helper.ReadConfig<ModConfig>();
        loaded.Normalize();
        double requested = loaded.TeaGrowth.GrowthSpeed;
        double normalized = GrowthMath.NormalizeSpeed(requested);
        if (!normalized.Equals(requested))
        {
            loaded.TeaGrowth.GrowthSpeed = normalized;
            helper.WriteConfig(loaded);
            Monitor.Log(ModText.ConfigNormalized(Translate(helper), requested, normalized), LogLevel.Warn);
        }

        Config = loaded;
        Growth.SetEnabled(Config.TeaGrowth.Enabled);
        Growth.ApplyLocal(Config.TeaGrowth.GrowthSpeed);
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        _syncedFromHost = false;
        LoadConfigFromDisk(this.Helper);
        if (!Context.IsMultiplayer)
            return;

        if (Context.IsMainPlayer)
        {
            BroadcastSpeed(this.Helper);
        }
        else
        {
            this.Helper.Multiplayer.SendMessage(
                new SpeedSyncMessage(Growth.Enabled, Growth.Speed),
                SpeedSync.RequestType,
                new[] { this.ModManifest.UniqueID });
        }
    }

    private void OnPeerContextReceived(object? sender, PeerContextReceivedEventArgs e)
    {
        if (!Context.IsMultiplayer || !Context.IsMainPlayer || e.Peer.IsHost)
            return;
        SendSpeedTo(this.Helper, new[] { e.Peer.PlayerID });
    }

    private void OnModMessageReceived(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID != this.ModManifest.UniqueID)
            return;

        if (e.Type == SpeedSync.RequestType)
        {
            if (Context.IsMultiplayer && Context.IsMainPlayer)
                SendSpeedTo(this.Helper, new[] { e.FromPlayerID });
            return;
        }

        if (e.Type != SpeedSync.MessageType || Context.IsMainPlayer)
            return;

        // Only the host decides tea growth; ignore the same message from another client.
        if (e.FromPlayerID != Game1.MasterPlayer.UniqueMultiplayerID)
            return;

        SpeedSyncMessage? message = e.ReadAs<SpeedSyncMessage>();
        double receivedSpeed = message?.Speed ?? double.NaN;
        double? hostSpeed = SpeedSync.ResolveIncoming(false, receivedSpeed);
        if (hostSpeed is null)
        {
            Monitor.Log(Text(this.Helper, ModText.HostInvalidKey), LogLevel.Warn);
            return;
        }

        bool hostEnabled = message!.Enabled;
        if (!_syncedFromHost && SpeedSync.ShouldWarnMismatch(Config.TeaGrowth.GrowthSpeed, hostSpeed.Value))
        {
            Monitor.Log(
                ModText.HostMismatch(Translate(this.Helper), hostSpeed.Value, Config.TeaGrowth.GrowthSpeed),
                LogLevel.Warn);
        }
        else if (Growth.Speed != hostSpeed.Value)
        {
            Monitor.Log(ModText.HostChanged(Translate(this.Helper), hostSpeed.Value), LogLevel.Info);
        }

        if (Growth.Enabled != hostEnabled)
        {
            Monitor.Log(
                Text(this.Helper, hostEnabled ? ModText.HostEnabledKey : ModText.HostDisabledKey),
                LogLevel.Info);
        }

        Growth.ApplyHost(hostEnabled, hostSpeed.Value);
        _syncedFromHost = true;
    }

    private void ReloadFromCommand(IModHelper helper)
    {
        if (!SpeedSync.CanChangeSpeed(Context.IsMultiplayer, Context.IsMainPlayer))
        {
            Monitor.Log(Text(helper, ModText.HostOnlyKey), LogLevel.Warn);
            return;
        }

        bool previousEnabled = Growth.Enabled;
        double previousSpeed = Growth.Speed;
        LoadConfigFromDisk(helper);
        ApplyFishingConfig();
        if ((Growth.Enabled != previousEnabled || Growth.Speed != previousSpeed) && Context.IsMultiplayer && Context.IsMainPlayer)
            BroadcastSpeed(helper);

        if (Growth.Enabled)
            Monitor.Log(ModText.ConfigReloaded(Translate(helper), Growth.Speed), LogLevel.Info);
        else
            Monitor.Log(Text(helper, ModText.TeaDisabledKey), LogLevel.Info);
    }

    private void SetFromCommand(IModHelper helper, string[] args)
    {
        if (args.Length != 1 || !GrowthMath.TryParseSpeed(args[0], out double requested))
        {
            Monitor.Log(Text(helper, ModText.SetUsageKey), LogLevel.Warn);
            return;
        }

        ApplyLocalTea(helper, Growth.Enabled, requested, persist: true, announce: true);
    }

    private bool ApplyLocalTea(IModHelper helper, bool enabled, double requestedSpeed, bool persist, bool announce)
    {
        if (!SpeedSync.CanChangeSpeed(Context.IsMultiplayer, Context.IsMainPlayer))
        {
            Monitor.Log(Text(helper, ModText.HostOnlyKey), LogLevel.Warn);
            return false;
        }

        bool enabledChanged = Growth.SetEnabled(enabled);
        SpeedChange change = Growth.ApplyLocal(requestedSpeed);
        if (change.WasNormalized)
        {
            Monitor.Log(
                ModText.ConfigNormalized(Translate(helper), requestedSpeed, change.Speed),
                LogLevel.Warn);
        }

        Config.TeaGrowth.Enabled = Growth.Enabled;
        Config.TeaGrowth.GrowthSpeed = change.Speed;
        if (persist)
            helper.WriteConfig(Config);
        if ((enabledChanged || change.Changed) && Context.IsMultiplayer && Context.IsMainPlayer)
            BroadcastSpeed(helper);
        if (announce)
            LogTeaState(helper);

        return true;
    }

    private void BroadcastSpeed(IModHelper helper)
    {
        helper.Multiplayer.SendMessage(
            new SpeedSyncMessage(Growth.Enabled, Growth.Speed),
            SpeedSync.MessageType,
            new[] { this.ModManifest.UniqueID });
    }

    private void SendSpeedTo(IModHelper helper, long[] playerIds)
    {
        helper.Multiplayer.SendMessage(
            new SpeedSyncMessage(Growth.Enabled, Growth.Speed),
            SpeedSync.MessageType,
            new[] { this.ModManifest.UniqueID },
            playerIds);
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Fish"))
            return;

        // Late priority so fish added by other mods are scaled too.
        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, string>().Data;
            var before = new Dictionary<string, string>(data);
            FishingRules.EditFishData(data, Config.Fishing);
            FishRows = Ledger.BuildFishRows(before, data);
        }, AssetEditPriority.Late);
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!SButton.TryParse(Config.LedgerKey, true, out SButton key) || e.Button != key)
            return;

        if (Game1.activeClickableMenu is LedgerMenu)
            Game1.exitActiveMenu();
        else if (Context.IsPlayerFree)
            OpenLedger(LedgerPage.Fish);
    }

    private void OpenLedgerFromCommand(string[] args)
    {
        string? page = args.Length > 0 ? args[0] : null;
        if (page is not null && !page.Equals("fish", StringComparison.OrdinalIgnoreCase) && !page.Equals("tea", StringComparison.OrdinalIgnoreCase))
        {
            Monitor.Log(Text(ModHelper, ModText.CommandLedgerDescriptionKey), LogLevel.Warn);
            return;
        }

        if (Context.IsWorldReady && !Context.IsPlayerFree && Game1.activeClickableMenu is not LedgerMenu)
        {
            Monitor.Log(Text(ModHelper, ModText.MessageLedgerUnavailableKey), LogLevel.Warn);
            return;
        }

        OpenLedger(page is not null && page.Equals("tea", StringComparison.OrdinalIgnoreCase) ? LedgerPage.Tea : LedgerPage.Fish);
    }

    private void OpenLedger(LedgerPage page)
    {
        if (!Context.IsWorldReady)
        {
            Monitor.Log(Text(this.Helper, ModText.MessageLedgerUnavailableKey), LogLevel.Warn);
            return;
        }

        // The fish rows are built when Data/Fish loads, so make sure it has.
        ModHelper.GameContent.Load<Dictionary<string, string>>("Data/Fish");
        Game1.activeClickableMenu = new LedgerMenu(Translate(ModHelper), FishRows, Growth.EffectiveSpeed, page);
    }

    private static void AfterGetAge(ref int __result)
    {
        __result = Growth.EffectiveAge(__result);
    }

    private static void AfterCalculateBiteTime(Vector2 bobberTile, ref float __result)
    {
        if (!Config.Fishing.Enabled)
            return;

        try
        {
            // Fish ponds use a fixed bite time; leave them alone.
            GameLocation location = Game1.currentLocation;
            if (location?.getBuildingAt(bobberTile) is FishPond)
                return;
            __result = FishingRules.ScaleBiteTime(__result, Config.Fishing);
        }
        catch (Exception)
        {
            // Never break fishing over a timing tweak; keep the vanilla value.
        }
    }

    private static void AfterPullFishFromWater(
        FishingRod __instance,
        [HarmonyArgument(0)] string fishId,
        [HarmonyArgument(6)] bool fromFishPond)
    {
        try
        {
            if (!Config.Fishing.Enabled || !Config.Fishing.ShowCatchSummary || fromFishPond || fishId is null || Game1.player.CurrentTool != __instance)
                return;
            if (!fishId.StartsWith("(O)", StringComparison.Ordinal))
                return;

            string fishKey = fishId[3..];
            Dictionary<string, string> fishData = ModHelper.GameContent.Load<Dictionary<string, string>>("Data/Fish");
            if (!fishData.TryGetValue(fishKey, out string? raw) || !FishingRules.TryReadFish(raw, out FishEntry fish))
                return;

            string name = ItemRegistry.Create(fishId).DisplayName;
            string message = ModText.CatchSummary(Translate(ModHelper), name, fish.Difficulty, fish.RequiredLevel);
            Game1.addHUDMessage(new HUDMessage(message) { noIcon = true });
        }
        catch (Exception)
        {
            // Never break fishing over a HUD message.
        }
    }

    private void LogTeaState(IModHelper helper)
    {
        if (Growth.Enabled)
            this.Monitor.Log(ModText.Status(Translate(helper), Growth.Speed), LogLevel.Info);
        else
            this.Monitor.Log(Text(helper, ModText.TeaDisabledKey), LogLevel.Info);
    }

    private static string Text(IModHelper helper, string key)
    {
        return helper.Translation.Get(key).ToString();
    }

    private static Func<string, string> Translate(IModHelper helper)
    {
        return key => helper.Translation.Get(key).ToString();
    }
}
