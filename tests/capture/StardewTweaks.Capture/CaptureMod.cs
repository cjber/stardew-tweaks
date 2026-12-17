using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

namespace StardewTweaks.Capture;

/// <summary>Test-only SMAPI mod that loads a fixed save, checks the mod in game and saves real screenshots on Xvfb.</summary>
public sealed class CaptureMod : Mod
{
    private const string ModId = "cjber.StardewTweaks";

    private readonly string? saveSlot = Environment.GetEnvironmentVariable("ST_CAPTURE_SAVE");
    private readonly string? outputDir = Environment.GetEnvironmentVariable("ST_CAPTURE_OUT");
    private readonly bool smokeMode = Environment.GetEnvironmentVariable("ST_SMOKE") == "1";

    private DateTime titleSeenAt;
    private bool loadRequested;
    private bool saveLoaded;
    private int step;
    private DateTime stepAt;
    private Point bushOrigin;
    private int bushRow;

    public override void Entry(IModHelper helper)
    {
        helper.Events.GameLoop.GameLaunched += (_, _) =>
            this.Monitor.Log($"harness started (mode={(this.smokeMode ? "smoke" : "capture")}, save={this.saveSlot ?? "none"})", LogLevel.Info);
        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            this.saveLoaded = true;
            this.step = 0;
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            this.Monitor.Log(
                $"save loaded; location={Game1.currentLocation?.NameOrUniqueName} tile={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} season={Game1.currentSeason} day={Game1.dayOfMonth}",
                LogLevel.Info);
        };
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.OnUpdateTicked();
    }

    private void OnUpdateTicked()
    {
        if (!this.loadRequested && this.saveSlot is not null && Game1.activeClickableMenu is TitleMenu)
        {
            if (this.titleSeenAt == default)
                this.titleSeenAt = DateTime.UtcNow;
            if (DateTime.UtcNow - this.titleSeenAt < TimeSpan.FromSeconds(2))
                return;
            this.loadRequested = true;
            this.Monitor.Log($"loading save {this.saveSlot}", LogLevel.Info);
            Game1.exitActiveMenu();
            SaveGame.Load(this.saveSlot);
            return;
        }

        if (!this.saveLoaded || DateTime.UtcNow < this.stepAt)
            return;

        try
        {
            if (this.smokeMode)
                this.RunSmokeStep();
            else
                this.RunCaptureStep();
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"harness step {this.step} failed: {ex}", LogLevel.Error);
            Environment.Exit(1);
        }
    }

    private void RunSmokeStep()
    {
        switch (this.step)
        {
            case 0:
                this.RunSmokeChecks();
                this.Monitor.Log("smoke passed", LogLevel.Info);
                this.step = 1;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 1:
                Environment.Exit(0);
                break;
        }
    }

    private void RunSmokeChecks()
    {
        Farm farm = Game1.getFarm();
        if (farm is null)
            throw new InvalidOperationException("farm location missing");

        int daysPlayed = (int)Game1.stats.DaysPlayed;
        var bush = new Bush(new Vector2(10, 10), Bush.greenTeaBush, farm, daysPlayed - 5);
        int age = bush.getAge();
        this.Monitor.Log($"smoke tea bush datePlanted={bush.datePlanted.Value} age={age}", LogLevel.Info);
        if (age != 20)
            throw new InvalidOperationException($"tea bush age was {age}, expected 20 at 4x growth");

        Dictionary<string, string> fishData = this.Helper.GameContent.Load<Dictionary<string, string>>("Data/Fish");
        bool foundCatfish = false;
        foreach (KeyValuePair<string, string> entry in fishData)
        {
            string[] fields = entry.Value.Split('/');
            if (fields.Length <= 12 || fields[0] != "Catfish")
                continue;
            foundCatfish = true;
            int difficulty = int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
            int minLevel = int.Parse(fields[12], System.Globalization.CultureInfo.InvariantCulture);
            this.Monitor.Log($"smoke catfish key={entry.Key} difficulty={difficulty} minLevel={minLevel}", LogLevel.Info);
            if (difficulty != 108 || minLevel != 4)
                throw new InvalidOperationException($"catfish was difficulty {difficulty} level {minLevel}, expected 108 and 4");
            break;
        }
        if (!foundCatfish)
            throw new InvalidOperationException("Catfish entry not found in Data/Fish");
    }

    private void RunCaptureStep()
    {
        switch (this.step)
        {
            case 0:
                this.PrepareTeaScene();
                this.step = 1;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 1:
                this.TakeScreenshot("tea-bush-growth");
                this.step = 2;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1.5);
                break;
            case 2:
                this.PrepareFishingScene();
                this.step = 3;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2.5);
                break;
            case 3:
                this.TriggerCatfishCatch();
                this.step = 4;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 4:
                this.TakeScreenshot("harder-fishing");
                this.step = 5;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1.5);
                break;
            case 5:
                this.PrepareMenuScene();
                this.OpenConfigMenu();
                this.step = 6;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 6:
                this.TakeScreenshot("gmcm-settings");
                Game1.activeClickableMenu?.receiveScrollWheelAction(-10000);
                this.step = 7;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 7:
                this.TakeScreenshot("gmcm-fishing");
                this.Monitor.Log("capture complete", LogLevel.Info);
                this.step = 8;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 8:
                Environment.Exit(0);
                break;
        }
    }

    private void PrepareWindowAndWeather()
    {
        Game1.options.showMenuBackground = false;
        Game1.options.showClearBackgrounds = true;
        Game1.options.snappyMenus = false;
        Game1.options.gamepadControls = false;
        Game1.timeOfDay = 1000;
        Game1.isRaining = false;
        Game1.isSnowing = false;
        Game1.isLightning = false;
        Game1.isDebrisWeather = false;
        Game1.hudMessages.Clear();
    }

    private void ArrangeInventory()
    {
        var items = new List<Item>();
        foreach (Item? item in Game1.player.Items)
        {
            if (item is not null)
                items.Add(item);
        }
        for (int i = 0; i < Game1.player.Items.Count; i++)
            Game1.player.Items[i] = i < items.Count ? items[i] : null!;
    }

    private void SelectTool<T>()
        where T : Tool
    {
        for (int i = 0; i < Game1.player.Items.Count; i++)
        {
            if (Game1.player.Items[i] is T)
            {
                Game1.player.CurrentToolIndex = i;
                return;
            }
        }
    }

    private void PrepareTeaScene()
    {
        this.PrepareWindowAndWeather();
        this.ArrangeInventory();
        Farm farm = Game1.getFarm();
        this.bushOrigin = this.FindOpenArea(farm, 6, 4);
        this.bushRow = this.bushOrigin.Y + 1;
        this.Monitor.Log($"open farm area at {this.bushOrigin.X},{this.bushOrigin.Y}", LogLevel.Info);

        int daysPlayed = (int)Game1.stats.DaysPlayed;
        int[] ages = { 0, 3, 5 };
        int[] columns = { this.bushOrigin.X + 1, this.bushOrigin.X + 3, this.bushOrigin.X + 5 };
        for (int i = 0; i < columns.Length; i++)
        {
            var tile = new Vector2(columns[i], this.bushRow);
            farm.objects.Remove(tile);
            farm.terrainFeatures.Remove(tile);
            farm.largeTerrainFeatures.Add(new Bush(tile, Bush.greenTeaBush, farm, daysPlayed - ages[i]));
            this.Monitor.Log($"staged tea bush {i} at {tile.X},{tile.Y} age={ages[i]}", LogLevel.Info);
        }

        Game1.warpFarmer("Farm", columns[1], this.bushRow + 2, 0);
        Game1.player.FacingDirection = 0;
        Game1.player.Halt();
        this.SelectTool<WateringCan>();
        this.Monitor.Log(
            $"prepared tea scene at Farm {columns[1]},{this.bushRow + 2} season={Game1.currentSeason} day={Game1.dayOfMonth} time={Game1.timeOfDay}",
            LogLevel.Info);
    }

    private Point FindOpenArea(GameLocation location, int width, int height)
    {
        for (int y = 24; y < 56; y++)
        {
            for (int x = 8; x < 68; x++)
            {
                bool open = true;
                for (int dy = 0; dy < height && open; dy++)
                {
                    for (int dx = 0; dx < width; dx++)
                    {
                        int tx = x + dx;
                        int ty = y + dy;
                        var tile = new Vector2(tx, ty);
                        if (
                            !location.isTileOnMap(tile)
                            || !location.isTilePassable(tile)
                            || location.isWaterTile(tx, ty)
                            || location.getBuildingAt(tile) is not null
                            || location.objects.ContainsKey(tile)
                            || location.terrainFeatures.ContainsKey(tile)
                            || location.largeTerrainFeatures.Any(feature => feature.Tile == tile)
                            || location.resourceClumps.Any(clump => clump.Tile == tile))
                        {
                            open = false;
                            break;
                        }
                    }
                }
                if (open)
                    return new Point(x, y);
            }
        }
        this.Monitor.Log("no open farm area found; falling back to 20,30", LogLevel.Warn);
        return new Point(20, 30);
    }

    private void PrepareFishingScene()
    {
        Game1.hudMessages.Clear();
        Game1.timeOfDay = 1000;
        this.ArrangeInventory();
        Game1.warpFarmer("Forest", 30, 17, 2);
        Game1.player.FacingDirection = 2;
        Game1.player.Halt();
        var weather = Game1.currentLocation.GetWeather();
        weather.IsRaining = true;
        Game1.isRaining = true;
        Game1.weatherIcon = 4;
        this.SelectTool<FishingRod>();
        this.Monitor.Log($"prepared fishing scene at Forest {Game1.player.TilePoint.X},{Game1.player.TilePoint.Y}", LogLevel.Info);
    }

    private void TriggerCatfishCatch()
    {
        if (Game1.player.CurrentTool is not FishingRod rod)
            throw new InvalidOperationException("no fishing rod selected");

        Dictionary<string, string> fishData = this.Helper.GameContent.Load<Dictionary<string, string>>("Data/Fish");
        string? key = null;
        string? raw = null;
        foreach (KeyValuePair<string, string> entry in fishData)
        {
            string[] entryFields = entry.Value.Split('/');
            if (entryFields.Length > 12 && entryFields[0] == "Catfish")
            {
                key = entry.Key;
                raw = entry.Value;
                break;
            }
        }
        if (key is null || raw is null)
            throw new InvalidOperationException("Catfish not found in Data/Fish");

        string[] fields = raw.Split('/');
        int difficulty = int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
        rod.pullFishFromWater("(O)" + key, 20, 0, difficulty, false, false, false, null, false, 1);
        this.Monitor.Log($"triggered catch of Catfish key={key} difficulty={difficulty}", LogLevel.Info);
    }

    private void PrepareMenuScene()
    {
        Game1.hudMessages.Clear();
        Game1.exitActiveMenu();
        Game1.warpFarmer("Farm", this.bushOrigin.X + 3, this.bushRow + 2, 0);
        Game1.player.FacingDirection = 0;
        Game1.player.Halt();
    }

    private void OpenConfigMenu()
    {
        IGenericModConfigMenuApi? configMenu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        IManifest? mod = this.Helper.ModRegistry.Get(ModId)?.Manifest;
        if (configMenu is null || mod is null)
            throw new InvalidOperationException($"cannot open config menu (gmcm={configMenu is not null}, mod={mod is not null})");
        configMenu.OpenModMenu(mod);
        this.Monitor.Log("opened config menu", LogLevel.Info);
    }

    private void TakeScreenshot(string name)
    {
        try
        {
            string dir = !string.IsNullOrEmpty(this.outputDir) ? this.outputDir : Path.Combine(Environment.CurrentDirectory, "docs", "screenshots");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name + ".png");
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "import",
                ArgumentList = { "-window", "root", path },
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            });
            if (process is null)
                throw new InvalidOperationException("failed to start import");
            process.WaitForExit(10000);
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"import failed: {process.StandardError.ReadToEnd()}");
            this.Monitor.Log($"saved screenshot {path} activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"screenshot failed: {ex}", LogLevel.Error);
            throw;
        }
    }
}
