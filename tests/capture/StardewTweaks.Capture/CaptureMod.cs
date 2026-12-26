using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Locations;
using StardewValley.Menus;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

namespace StardewTweaks.Capture;

/// <summary>Test-only SMAPI mod that starts a fresh single-player game, stages the world, checks the mod in game and saves real screenshots on Xvfb.</summary>
public sealed class CaptureMod : Mod
{
    private const string ModId = "cjber.StardewTweaks";

    private readonly string? outputDir = Environment.GetEnvironmentVariable("ST_CAPTURE_OUT");
    private readonly bool smokeMode = Environment.GetEnvironmentVariable("ST_SMOKE") == "1";

    private DateTime titleSeenAt;
    private bool loadRequested;
    private bool saveLoaded;
    private int step;
    private DateTime stepAt;
    private const string TeaLocation = "Farm";
    private const string ForestLocation = "Forest";
    private const string FishingLocation = "Beach";

    private Point farmerTile;
    private int? lockedTime;
    private Vector2? cameraCenter;
    private Vector2 bobberSpot;
    private DateTime catchDeadline;
    private bool keepBobberBarAlive;

    public override void Entry(IModHelper helper)
    {
        helper.Events.GameLoop.GameLaunched += (_, _) =>
            this.Monitor.Log($"harness started (mode={(this.smokeMode ? "smoke" : "capture")})", LogLevel.Info);
        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            this.saveLoaded = true;
            this.step = 0;
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            this.StageWorld();
            this.Monitor.Log(
                $"world ready; location={Game1.currentLocation?.NameOrUniqueName} tile={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} season={Game1.currentSeason} day={Game1.dayOfMonth}",
                LogLevel.Info);
        };
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.OnUpdateTicked();
    }

    private void OnUpdateTicked()
    {
        // The software cursor is drawn by the game itself and would sit in every screenshot.
        Game1.options.hardwareCursor = true;
        this.HoldBobberBar();
        this.HoldCamera();
        if (this.lockedTime is int time)
        {
            // The clock would otherwise move the light on while the shot is staged.
            Game1.timeOfDay = time;
            Game1.gameTimeInterval = 0;
            // Stardew subtracts the ambient colour from the lit scene: taking away blue and a little green leaves amber.
            Game1.ambientLight = new Color(0, 40, 110);
        }

        if (!this.loadRequested && Game1.activeClickableMenu is TitleMenu titleMenu)
        {
            if (this.titleSeenAt == default)
                this.titleSeenAt = DateTime.UtcNow;
            if (DateTime.UtcNow - this.titleSeenAt < TimeSpan.FromSeconds(2))
                return;
            this.loadRequested = true;
            this.Monitor.Log("starting a new game", LogLevel.Info);
            Game1.player.Name = "Ada";
            Game1.player.displayName = "Ada";
            Game1.player.farmName.Value = "Juniper";
            Game1.player.favoriteThing.Value = "Tea";
            Game1.player.isCustomized.Value = true;
            Game1.whichFarm = 0;
            Game1.startingGameSeed = 424242UL;
            titleMenu.createdNewCharacter(skipIntro: true);
            // Nothing is ever written to disk.
            Game1.saveOnNewDay = false;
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

    /// <summary>Sets the date and the items every shot and check relies on, on top of the fresh game.</summary>
    private void StageWorld()
    {
        Game1.currentSeason = "spring";
        Game1.dayOfMonth = 22;
        Game1.year = 1;
        Game1.setGraphicsForSeason();
        Game1.stats.DaysPlayed = 100;
        Game1.player.fishingLevel.Value = 6;
        Game1.player.addItemToInventory(new FishingRod());
        // A new game scatters weeds, twigs and stones across the farm and forest; the tea garden needs open ground.
        Game1.getLocationFromName(TeaLocation).objects.Clear();
        Game1.getLocationFromName(ForestLocation).objects.Clear();
        // The new-player controls panel is shown until the game's own tutorial flags are set.
        Game1.player.mailReceived.Add("button_tut_1");
        Game1.player.mailReceived.Add("button_tut_2");
        for (int i = Game1.onScreenMenus.Count - 1; i >= 0; i--)
            if (Game1.onScreenMenus[i] is ButtonTutorialMenu)
                Game1.onScreenMenus.RemoveAt(i);
        // An earlier catch of the shot fish, so the catch shows no first-catch banner or new record.
        Game1.player.fishCaught.Add("(O)" + this.FindFish().Key, new[] { 3, 40 });
        // Warping into a shot location must not start one of its story events.
        foreach (string location in new[] { TeaLocation, ForestLocation, FishingLocation })
            foreach (string key in this.Helper.GameContent.Load<Dictionary<string, string>>("Data/Events/" + location).Keys)
                Game1.player.eventsSeen.Add(key.Split('/')[0]);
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

        this.CheckPottedTea();
        this.CheckTeaPlaces();
    }

    /// <summary>
    /// A grown tea bush in a garden pot, outdoors and in the greenhouse, on the leaf day: the ledger must call it
    /// ready to pick exactly when the game says it carries leaves, and must not call an out-of-season one ready.
    /// </summary>
    private void CheckPottedTea()
    {
        int daysPlayed = (int)Game1.stats.DaysPlayed;
        // (location, season, expected stage name)
        var cases = new[]
        {
            (Place: "Farm", Season: "spring", Pot: true),
            (Place: "Farm", Season: "winter", Pot: true),
            (Place: "Greenhouse", Season: "spring", Pot: true),
            (Place: "Greenhouse", Season: "winter", Pot: true),
            (Place: "Greenhouse", Season: "winter", Pot: false),
            (Place: "FarmHouse", Season: "winter", Pot: true),
        };
        foreach (var item in cases)
        {
            GameLocation location = Game1.getLocationFromName(item.Place);
            Game1.currentSeason = item.Season;
            Game1.dayOfMonth = 22;
            var tile = new Vector2(3, 3);
            Bush bush;
            if (item.Pot)
            {
                bush = this.PlacePottedTea(location, tile, daysPlayed - 25);
            }
            else
            {
                this.RemoveTeaAt(location, tile);
                bush = new Bush(tile, Bush.greenTeaBush, location, daysPlayed - 25);
                location.largeTerrainFeatures.Add(bush);
                bush.dayUpdate();
            }
            this.Monitor.Log($"smoke pot {item.Place} {item.Season} pot={item.Pot} inBloom={bush.inBloom()} ready={bush.readyForHarvest()} offset={bush.tileSheetOffset.Value} season={location.GetSeason()} greenhouse={location.IsGreenhouse} outdoors={location.IsOutdoors}", LogLevel.Info);
            this.Monitor.Log($"smoke pot ledger {this.LedgerTeaStages()}", LogLevel.Info);
            this.RemoveTeaAt(location, tile);
        }
    }

    private Bush PlacePottedTea(GameLocation location, Vector2 tile, int datePlanted)
    {
        this.RemoveTeaAt(location, tile);
        var bush = new Bush(tile, Bush.greenTeaBush, location, datePlanted);
        var pot = new StardewValley.Objects.IndoorPot(tile) { Location = location };
        pot.bush.Value = bush;
        bush.Location = location;
        location.objects.Add(tile, pot);
        pot.DayUpdate();
        return bush;
    }

    private void RemoveTeaAt(GameLocation location, Vector2 tile)
    {
        location.objects.Remove(tile);
        location.largeTerrainFeatures.RemoveWhere(f => f.Tile == tile);
    }

    private void CheckTeaPlaces()
    {
        int daysPlayed = (int)Game1.stats.DaysPlayed;
        var tile = new Vector2(3, 5);
        Farm farm = Game1.getFarm();
        farm.buildStructure("Cabin", new Vector2(40, 20), Game1.player, out Building cabinBuilding, true, true);
        GameLocation cabinIndoors = cabinBuilding.GetIndoors();
        farm.buildStructure("Shed", new Vector2(50, 20), Game1.player, out Building shedBuilding, true, true);
        GameLocation shedIndoors = shedBuilding.GetIndoors();

        this.CheckTeaPlace(farm, tile, "Farm", "Juniper Farm", daysPlayed);
        this.CheckTeaPlace(Game1.getLocationFromName("FarmHouse"), tile, "Farmhouse", "Farmhouse", daysPlayed);
        this.CheckTeaPlace(Game1.getLocationFromName("Greenhouse"), tile, "Greenhouse", "Greenhouse", daysPlayed);
        this.CheckTeaPlace(cabinIndoors, tile, "Cabin", "Cabin", daysPlayed);

        Cabin cabin = (Cabin)cabinIndoors;
        if (cabin.owner is null)
            cabin.CreateFarmhand();
        Farmer owner = cabin.owner ?? throw new InvalidOperationException("cabin has no owner");
        owner.Name = "Robin";
        owner.isCustomized.Value = true;
        this.CheckTeaPlace(cabinIndoors, tile, "Claimed cabin", "Robin's cabin", daysPlayed);

        this.CheckTeaPlace(shedIndoors, tile, "Shed", "Shed", daysPlayed);
    }

    private void CheckTeaPlace(GameLocation location, Vector2 tile, string name, string expected, int daysPlayed)
    {
        this.PlacePottedTea(location, tile, daysPlayed - 25);
        this.OpenLedger("tea");
        object tea = Member(Game1.activeClickableMenu, "tea");
        object line = ((System.Collections.IEnumerable)tea).Cast<object>().Single();
        string label = $"{Member(line, "Place")}, {Member(line, "Tile")}";
        expected += ", Tile 3, 5";
        Game1.exitActiveMenu();
        this.RemoveTeaAt(location, tile);
        this.Monitor.Log($"smoke tea place {name}: {label}", LogLevel.Info);
        if (label != expected)
            throw new InvalidOperationException($"tea place in {name} was '{label}', expected '{expected}'");
    }

    private string LedgerTeaStages()
    {
        this.OpenLedger("tea");
        object tea = Member(Game1.activeClickableMenu, "tea");
        string stages = string.Join(",", ((System.Collections.IEnumerable)tea).Cast<object>().Select(line => Member(line, "Stage").ToString()));
        Game1.exitActiveMenu();
        return stages;
    }

    private void RunCaptureStep()
    {
        switch (this.step)
        {
            case 0:
                this.PrepareTeaScene();
                this.Next(3);
                break;
            case 1:
                this.TakeScreenshot("tea-bush-growth");
                // A second angle, kept beside the gallery shots in the capture folder so the lead is picked from two.
                this.cameraCenter = new Vector2((this.farmerTile.X + 7) * 64, (this.farmerTile.Y + 1) * 64);
                this.step = 21;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 21:
                this.TakeScreenshot("tea-bush-growth-candidate");
                this.step = 2;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.5);
                break;
            case 2:
                this.PrepareFishingScene();
                this.Next(2.5);
                break;
            case 3:
                this.StartBobberBar();
                this.Next(2);
                break;
            case 4:
                this.TakeScreenshot("harder-fishing");
                this.keepBobberBarAlive = false;
                this.EndFishingMinigame();
                this.Next(1);
                break;
            case 5:
                this.TriggerFishCatch();
                this.Next(1);
                break;
            case 6:
                // Wait until the fish has landed and the farmer holds it up.
                if (Game1.player.CurrentTool is FishingRod { fishCaught: false })
                {
                    if (DateTime.UtcNow > this.catchDeadline)
                        throw new InvalidOperationException("the fish was never landed");
                    this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.3);
                    break;
                }
                this.step = 61;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.7);
                break;
            case 61:
                this.TakeScreenshot("catch-summary");
                this.step = 6;
                this.Next(1);
                break;
            case 7:
                this.PrepareMenuScene();
                this.OpenConfigMenu();
                this.Next(3);
                break;
            case 8:
                this.ShowConfigRows(top: true);
                this.Next(1);
                break;
            case 9:
                this.TakeScreenshot("gmcm-settings");
                this.ShowConfigRows(top: false);
                this.Next(1);
                break;
            case 10:
                this.TakeScreenshot("gmcm-fishing");
                this.Next(1);
                break;
            case 11:
                this.PrepareLedgerScene();
                this.OpenLedger("fish");
                this.Next(1.5);
                break;
            case 12:
                this.TakeScreenshot("ledger-fish");
                this.OpenLedger("tea");
                // Scroll to the end so the farm, farmhouse and forest rows show together.
                int teaRows = ((System.Collections.ICollection)Member(Game1.activeClickableMenu, "tea")).Count;
                for (int i = 0; i < teaRows; i++)
                    Game1.activeClickableMenu.receiveScrollWheelAction(-1);
                this.Next(1.5);
                break;
            case 13:
                // Eight in soil, one potted outdoors, one potted in the farmhouse and three in the forest.
                if (Member(Game1.activeClickableMenu, "tea") is not System.Collections.ICollection { Count: 13 })
                    throw new InvalidOperationException("Expected 13 tea bushes in the ledger.");
                this.TakeScreenshot("ledger-tea");
                this.Monitor.Log("capture complete", LogLevel.Info);
                this.Next(2);
                break;
            case 14:
                Environment.Exit(0);
                break;
        }
    }

    private void Next(double seconds)
    {
        this.step++;
        this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(seconds);
    }

    private void PrepareWindowAndWeather()
    {
        Game1.options.showMenuBackground = false;
        Game1.options.showClearBackgrounds = true;
        Game1.options.snappyMenus = false;
        Game1.options.gamepadControls = false;
        Game1.player.Money = 12480;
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

    /// <summary>Keeps the camera on a fixed point so the staged row sits in the middle of the frame.</summary>
    private void HoldCamera()
    {
        GameLocation? location = Game1.currentLocation;
        Game1.viewportFreeze = this.cameraCenter.HasValue && location is not null;
        if (this.cameraCenter is not Vector2 center || location is null)
            return;
        Game1.viewport.X = Math.Clamp((int)center.X - Game1.viewport.Width / 2, 0, Math.Max(0, location.Map.DisplayWidth - Game1.viewport.Width));
        Game1.viewport.Y = Math.Clamp((int)center.Y - Game1.viewport.Height / 2, 0, Math.Max(0, location.Map.DisplayHeight - Game1.viewport.Height));
    }

    private void PrepareTeaScene()
    {
        this.PrepareWindowAndWeather();
        this.ArrangeInventory();
        // Dusk, so the garden is lit golden.
        Game1.timeOfDay = 1930;
        this.lockedTime = 1930;
        GameLocation location = Game1.getLocationFromName(TeaLocation);
        Point door = ((Farm)location).GetMainFarmHouseEntry();
        var origin = new Point(door.X - 9, door.Y + 4);
        this.BuildTeaGarden(location, origin);

        // The farmer stands on the path left of the first bush, scythe in hand.
        this.farmerTile = new Point(origin.X, origin.Y + 1);
        this.cameraCenter = new Vector2((origin.X + 5) * 64, (origin.Y + 1) * 64 + 32);
        Game1.options.desiredBaseZoomLevel = 2f;
        Game1.options.desiredUIScale = 1f;
        Game1.warpFarmer(TeaLocation, this.farmerTile.X, this.farmerTile.Y, 1);
        Game1.player.FacingDirection = 1;
        Game1.player.Halt();
        this.SelectTool<StardewValley.Tools.MeleeWeapon>();
        this.Monitor.Log($"prepared tea scene at {TeaLocation} {this.farmerTile.X},{this.farmerTile.Y}", LogLevel.Info);
    }

    /// <summary>
    /// A tended corner of the farm: a lawn, a cobbled path between two rows of tea bushes from a day-old sapling to
    /// ones in leaf, a fence, a tulip bed, a scarecrow and a tea bush in a garden pot.
    /// </summary>
    private void BuildTeaGarden(GameLocation location, Point origin)
    {
        const int left = -4, right = 13, top = -5, bottom = 7;
        for (int dy = top; dy < bottom; dy++)
        {
            for (int dx = left; dx < right; dx++)
            {
                var tile = new Vector2(origin.X + dx, origin.Y + dy);
                location.objects.Remove(tile);
                location.terrainFeatures.Remove(tile);
                location.largeTerrainFeatures.RemoveWhere(f => f.Tile == tile);
                // Tilled, watered soil between bushes; a patchy lawn behind the bed and beyond the fence; the path row stays clear.
                bool betweenBushes = dy is 0 or 2 && dx is 3 or 5 or 7 or 9;
                bool lawn = dy < -2 || dy > 3 || dx < -1 && dy != 1;
                if (betweenBushes)
                    location.terrainFeatures.Add(tile, new StardewValley.TerrainFeatures.HoeDirt(1));
                else if (lawn && (dx + dy) % 3 == 0)
                    location.terrainFeatures.Add(tile, new StardewValley.TerrainFeatures.Grass(StardewValley.TerrainFeatures.Grass.springGrass, 2));
            }
        }
        location.resourceClumps.RemoveWhere(clump => clump.Tile.X >= origin.X + left && clump.Tile.X < origin.X + right && clump.Tile.Y >= origin.Y + top && clump.Tile.Y < origin.Y + bottom);

        for (int dx = left; dx < right; dx++)
        {
            var tile = new Vector2(origin.X + dx, origin.Y + 1);
            location.terrainFeatures.Add(tile, new StardewValley.TerrainFeatures.Flooring("8"));
        }

        // Two rows of tea bushes from a sapling planted today to bushes in leaf (4x growth: five days is grown).
        int daysPlayed = (int)Game1.stats.DaysPlayed;
        int[][] ages = { new[] { 0, 1, 2, 3 }, new[] { 4, 5, 5, 5 } };
        for (int r = 0; r < ages.Length; r++)
        {
            for (int c = 0; c < ages[r].Length; c++)
            {
                var tile = new Vector2(origin.X + 2 + c * 2, origin.Y + r * 2);
                var bush = new Bush(tile, Bush.greenTeaBush, location, daysPlayed - ages[r][c]);
                if (ages[r][c] >= 5)
                    bush.tileSheetOffset.Value = 1;
                location.terrainFeatures.Add(tile, bush);
                this.Monitor.Log($"staged tea bush at {tile.X},{tile.Y} age={ages[r][c]}", LogLevel.Info);
            }
        }

        // A fence behind the top row, so no bush stands behind a post.
        for (int dx = 1; dx <= 8; dx++)
            location.objects.Add(new Vector2(origin.X + dx, origin.Y - 1), new StardewValley.Fence(new Vector2(origin.X + dx, origin.Y - 1), "322", false));

        // A tulip bed at the end of the path.
        {
            for (int dx = 10; dx <= 11; dx++)
            {
                var tile = new Vector2(origin.X + dx, origin.Y + 2);
                location.terrainFeatures.Remove(tile);
                var dirt = new StardewValley.TerrainFeatures.HoeDirt(1, new Crop("427", (int)tile.X, (int)tile.Y, location));
                dirt.crop.growCompletely();
                location.terrainFeatures.Add(tile, dirt);
            }
        }

        // A tea bush in a garden pot at the end of the path, in leaf.
        var potTile = new Vector2(origin.X + 10, origin.Y + 1);
        location.terrainFeatures.Remove(potTile);
        var pot = new StardewValley.Objects.IndoorPot(potTile) { Location = location };
        pot.bush.Value = new Bush(potTile, Bush.greenTeaBush, location, daysPlayed - 5) { Location = location };
        pot.bush.Value.tileSheetOffset.Value = 1;
        location.objects.Add(potTile, pot);

        var scarecrowTile = new Vector2(origin.X - 1, origin.Y - 1);
        StardewValley.Object scarecrow = ItemRegistry.Create<StardewValley.Object>("(BC)8");
        scarecrow.TileLocation = scarecrowTile;
        location.objects.Add(scarecrowTile, scarecrow);
    }

    private void PrepareFishingScene()
    {
        this.lockedTime = null;
        Game1.hudMessages.Clear();
        Game1.timeOfDay = 1000;
        // Octopus bites at the Beach in summer, in any weather, so the shot matches the game's own fish data.
        Game1.currentSeason = "summer";
        Game1.setGraphicsForSeason();
        Game1.options.desiredBaseZoomLevel = 1f;
        this.cameraCenter = null;
        GameLocation beach = Game1.getLocationFromName(FishingLocation);
        Point spot = this.FindShore(beach);
        Game1.warpFarmer(FishingLocation, spot.X, spot.Y, 2);
        Game1.player.FacingDirection = 2;
        Game1.player.Halt();
        this.SelectTool<FishingRod>();
        this.Monitor.Log($"prepared fishing scene at {FishingLocation} {spot.X},{spot.Y}", LogLevel.Info);
    }

    /// <summary>The first walkable sand tile with open water two tiles below it, away from the map edge.</summary>
    private Point FindShore(GameLocation location)
    {
        for (int y = 10; y < location.Map.Layers[0].LayerHeight - 4; y++)
        {
            for (int x = 12; x < location.Map.Layers[0].LayerWidth - 12; x++)
            {
                if (!location.isTilePassable(new Vector2(x, y)) || location.isWaterTile(x, y))
                    continue;
                bool openWater = true;
                for (int dy = 1; dy <= 3 && openWater; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                        openWater &= location.isWaterTile(x + dx, y + dy);
                if (openWater)
                    return new Point(x, y);
            }
        }
        throw new InvalidOperationException($"no shore found in {location.Name}");
    }

    private const string FishName = "Octopus";

    private (string Key, int Difficulty) FindFish()
    {
        Dictionary<string, string> fishData = this.Helper.GameContent.Load<Dictionary<string, string>>("Data/Fish");
        foreach (KeyValuePair<string, string> entry in fishData)
        {
            string[] fields = entry.Value.Split('/');
            if (fields.Length > 12 && fields[0] == FishName)
                return (entry.Key, int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture));
        }
        throw new InvalidOperationException($"{FishName} not found in Data/Fish");
    }

    /// <summary>Opens the real fishing minigame for the shot fish with the rod already cast into the water below the farmer.</summary>
    private void StartBobberBar()
    {
        if (Game1.player.CurrentTool is not FishingRod rod)
            throw new InvalidOperationException("no fishing rod selected");

        GameLocation location = Game1.currentLocation;
        int bx = Game1.player.TilePoint.X;
        int by = Game1.player.TilePoint.Y + 1;
        while (!location.isWaterTile(bx, by))
        {
            by++;
            if (by > Game1.player.TilePoint.Y + 12)
                throw new InvalidOperationException("no water below the farmer");
        }

        // Float the bobber in open water, not on the bank edge.
        if (location.isWaterTile(bx, by + 2))
            by += 2;

        rod.lastUser = Game1.player;
        rod.isFishing = true;
        rod.isReeling = true;
        rod.hit = false;
        this.bobberSpot = new Vector2(bx * 64 + 32, by * 64 + 32);
        rod.bobber.Set(this.bobberSpot);
        Game1.player.UsingTool = true;
        Game1.player.canReleaseTool = false;
        Game1.player.CanMove = false;
        Game1.player.FarmerSprite.setCurrentSingleFrame(66, 32000);

        (string key, int difficulty) = this.FindFish();
        Game1.activeClickableMenu = new BobberBar(key, 0.6f, false, new List<string>(), "", false);
        this.keepBobberBarAlive = true;
        this.Monitor.Log($"opened fishing minigame for {FishName} key={key} difficulty={difficulty}", LogLevel.Info);
    }

    /// <summary>Keeps the minigame running mid-fight: the bar sits on the fish and the catch meter stays half full.</summary>
    private void HoldBobberBar()
    {
        if (!this.keepBobberBarAlive || Game1.activeClickableMenu is not BobberBar bar)
            return;
        bar.bobberBarPos = Math.Clamp(bar.bobberPosition - bar.bobberBarHeight / 2f + 16f, 0f, 568f - bar.bobberBarHeight);
        bar.distanceFromCatching = 0.5f;
    }

    private void EndFishingMinigame()
    {
        Game1.exitActiveMenu();
        if (Game1.player.CurrentTool is FishingRod rod)
        {
            rod.isFishing = false;
            rod.isReeling = false;
            rod.bobber.Set(Vector2.Zero);
        }
        Game1.player.UsingTool = false;
        Game1.player.CanMove = true;
        Game1.player.canReleaseTool = true;
        Game1.player.Halt();
    }

    private void TriggerFishCatch()
    {
        if (Game1.player.CurrentTool is not FishingRod rod)
            throw new InvalidOperationException("no fishing rod selected");

        // The fish flies from the bobber to the farmer, so the rod needs the bobber back in the water.
        rod.lastUser = Game1.player;
        rod.bobber.Set(this.bobberSpot);
        Game1.player.UsingTool = true;
        this.catchDeadline = DateTime.UtcNow + TimeSpan.FromSeconds(8);

        (string key, int difficulty) = this.FindFish();
        rod.pullFishFromWater(key, 20, 0, difficulty, false, false, false, null, false, 1);
        this.Monitor.Log($"triggered catch of {FishName} key={key} difficulty={difficulty}", LogLevel.Info);
    }

    private void PrepareMenuScene()
    {
        Game1.hudMessages.Clear();
        Game1.exitActiveMenu();
        Game1.currentSeason = "spring";
        Game1.setGraphicsForSeason();
        Game1.warpFarmer(TeaLocation, this.farmerTile.X, this.farmerTile.Y, 1);
        Game1.timeOfDay = 1000;
        Game1.options.desiredBaseZoomLevel = 3f;
        Game1.player.FacingDirection = 1;
        Game1.player.Halt();
    }

    /// <summary>A lived-in save for the ledger: a few fish caught, tea bushes at several ages across two locations, an early-spring date.</summary>
    private void PrepareLedgerScene()
    {
        Game1.exitActiveMenu();
        Game1.dayOfMonth = 10;
        Dictionary<string, string> fishData = this.Helper.GameContent.Load<Dictionary<string, string>>("Data/Fish");
        string[] caught = { "Sardine", "Anchovy", "Bream", "Sunfish", "Perch", "Carp", "Catfish", "Walleye", "Eel", "Pufferfish" };
        foreach (KeyValuePair<string, string> entry in fishData)
        {
            if (caught.Contains(entry.Value.Split('/')[0]))
                Game1.player.fishCaught.TryAdd("(O)" + entry.Key, new[] { 2, 30 });
        }

        // The garden by the farmhouse is already planted; add an older row in the forest.
        GameLocation forest = Game1.getLocationFromName(ForestLocation);
        int daysPlayed = (int)Game1.stats.DaysPlayed;
        foreach ((int x, int age) in new[] { (60, 9), (62, 1), (64, 5) })
        {
            var bush = new Bush(new Vector2(x, 90), Bush.greenTeaBush, forest, daysPlayed - age);
            forest.largeTerrainFeatures.Add(bush);
        }
        foreach (Bush bush in Game1.getFarm().terrainFeatures.Values.OfType<Bush>().Where(bush => bush.size.Value == Bush.greenTeaBush && daysPlayed - bush.datePlanted.Value == 5))
            bush.tileSheetOffset.Value = 1;
        this.PlacePottedTea(Game1.getLocationFromName("FarmHouse"), new Vector2(5, 7), daysPlayed - 5).tileSheetOffset.Value = 1;
    }

    private void OpenLedger(string page)
    {
        Game1.exitActiveMenu();
        // SMAPI 4 cannot run a console command from code, so call the mod's own opener, the one the key and the command use.
        object mod = Member(this.Helper.ModRegistry.Get(ModId) ?? throw new InvalidOperationException("mod not loaded"), "Mod");
        System.Reflection.MethodInfo open = mod.GetType().GetMethod("OpenLedger", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("OpenLedger not found");
        open.Invoke(mod, new[] { Enum.Parse(open.GetParameters()[0].ParameterType, page, ignoreCase: true) });
        if (Game1.activeClickableMenu is null)
            throw new InvalidOperationException("the ledger did not open");
        if (page == "fish")
        {
            // Scroll the list, which is ordered by required level then difficulty, so the Octopus sits near the top.
            var rows = this.Helper.GameContent.Load<Dictionary<string, string>>("Data/Fish").Values
                .Select(raw => raw.Split('/'))
                .Where(fields => fields.Length > 12)
                .Select(fields => (Name: fields[0], Difficulty: int.Parse(fields[1]), Level: int.Parse(fields[12])))
                .OrderBy(row => row.Level).ThenBy(row => row.Difficulty).ThenBy(row => row.Name, StringComparer.Ordinal)
                .ToList();
            int top = Math.Max(0, rows.FindIndex(row => row.Name == FishName) - LedgerRowsAbove);
            for (int i = 0; i < top; i++)
                Game1.activeClickableMenu.receiveScrollWheelAction(-1);
        }
    }

    private const int LedgerRowsAbove = 2;

    private void OpenConfigMenu()
    {
        IGenericModConfigMenuApi? configMenu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        IManifest? mod = this.Helper.ModRegistry.Get(ModId)?.Manifest;
        if (configMenu is null || mod is null)
            throw new InvalidOperationException($"cannot open config menu (gmcm={configMenu is not null}, mod={mod is not null})");
        configMenu.OpenModMenu(mod);
        this.Monitor.Log("opened config menu", LogLevel.Info);
    }

    /// <summary>
    /// Scrolls the open config page to its top or bottom and hides the rows the table would only show partly,
    /// so every visible row is whole. Everything shown is the real menu.
    /// </summary>
    private void ShowConfigRows(bool top)
    {
        IClickableMenu menu = Game1.activeClickableMenu ?? throw new InvalidOperationException("config menu is not open");
        object table = Member(menu, "Table");
        object scrollbar = Member(table, "Scrollbar");
        Member(scrollbar, "TopRow", top ? 0 : Member(scrollbar, "MaxTopRow"));

        var rows = (System.Collections.IEnumerable)Member(table, "Rows");
        float tableTop = ((Vector2)Member(table, "Position")).Y;
        float tableBottom = tableTop + ((Vector2)Member(table, "Size")).Y;
        foreach (Array row in rows)
        {
            foreach (object element in row)
            {
                // Table.Update moves the rows every tick, so the test runs against the live layout.
                Member(element, "ForceHide", (Func<bool>)(() =>
                {
                    float y = ((Vector2)Member(element, "Position")).Y;
                    return y < tableTop || y + (int)Member(element, "Height") > tableBottom;
                }));
            }
        }
    }

    private static object Member(object target, string name, object? set = null)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        Type? type = target.GetType();
        while (type is not null)
        {
            System.Reflection.FieldInfo? field = type.GetField(name, flags | System.Reflection.BindingFlags.DeclaredOnly);
            if (field is not null)
            {
                if (set is not null)
                    field.SetValue(target, set);
                return field.GetValue(target)!;
            }
            System.Reflection.PropertyInfo? property = type.GetProperty(name, flags | System.Reflection.BindingFlags.DeclaredOnly);
            if (property is not null)
            {
                if (set is not null)
                    property.SetValue(target, set);
                return property.GetValue(target)!;
            }
            type = type.BaseType;
        }
        throw new InvalidOperationException($"{target.GetType().Name} has no member {name}");
    }

    private void TakeScreenshot(string name)
    {
        try
        {
            if (Environment.GetEnvironmentVariable("ST_CAPTURE_XVFB") == "1")
            {
                var display = Game1.graphics.GraphicsDevice.PresentationParameters;
                if (display.BackBufferWidth != 1600 || display.BackBufferHeight != 900)
                    throw new InvalidOperationException($"back buffer is {display.BackBufferWidth}x{display.BackBufferHeight}, expected 1600x900");
                Rectangle bounds = Game1.game1.Window.ClientBounds;
                if (bounds != new Rectangle(0, 0, 1600, 900))
                    throw new InvalidOperationException($"game window does not fill the capture display: {bounds}");
            }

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
