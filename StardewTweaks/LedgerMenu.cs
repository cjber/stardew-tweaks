using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewTweaks.Core;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Locations;
using StardewValley.Menus;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using StardewValley.TokenizableStrings;

namespace StardewTweaks;

/// <summary>Which page of the ledger is showing.</summary>
public enum LedgerPage
{
    Fish,
    Tea,
}

/// <summary>One fish line, ready to draw.</summary>
internal sealed record FishLine(Item Item, string Name, string Difficulty, string Level, bool CanBite, bool Caught, string CaughtText);

/// <summary>One tea bush line, ready to draw.</summary>
internal sealed record TeaLine(string Place, string Tile, string Status, TeaStage Stage);

/// <summary>A menu listing every fish with its difficulty and level requirement, and every tea bush with when it is ready.</summary>
public sealed class LedgerMenu : IClickableMenu
{
    private const int RowHeight = 84;
    private const int Margin = 48;
    private const int HeaderHeight = 168;

    private static readonly Color Ink = new Color(86, 22, 12);
    private static readonly Color Good = new Color(34, 120, 40);
    private static readonly Color Bad = new Color(170, 30, 30);
    private static readonly Color Faint = new Color(120, 90, 60);

    private readonly Func<string, string> text;
    private readonly string summary;
    private readonly List<FishLine> fish;
    private readonly List<TeaLine> tea;
    private readonly Item teaIcon = ItemRegistry.Create("(O)251");
    private readonly ClickableComponent fishTab = new ClickableComponent(Rectangle.Empty, "fish");
    private readonly ClickableComponent teaTab = new ClickableComponent(Rectangle.Empty, "tea");
    private readonly ClickableTextureComponent upArrow = new ClickableTextureComponent(Rectangle.Empty, Game1.mouseCursors, new Rectangle(421, 459, 11, 12), 4f);
    private readonly ClickableTextureComponent downArrow = new ClickableTextureComponent(Rectangle.Empty, Game1.mouseCursors, new Rectangle(421, 472, 11, 12), 4f);
    private LedgerPage page;
    private FishColumns fishColumns;
    private int scroll;
    private int visibleRows;

    internal LedgerMenu(Func<string, string> text, IReadOnlyList<FishRow> fishRows, double teaSpeed, LedgerPage page)
        : base(0, 0, 0, 0, showUpperRightCloseButton: true)
    {
        this.text = text;
        this.page = page;
        int level = Game1.player.FishingLevel;

        this.fish = fishRows
            .Where(row => ItemRegistry.Exists("(O)" + row.Id))
            .Select(row =>
            {
                Item item = ItemRegistry.Create("(O)" + row.Id);
                bool caught = Game1.player.fishCaught.ContainsKey("(O)" + row.Id);
                return new FishLine(
                    item,
                    item.DisplayName,
                    ModText.LedgerDifficulty(text, row),
                    ModText.LedgerLevel(text, row, level),
                    row.CanBite(level),
                    caught,
                    text(caught ? ModText.LedgerFishCaughtKey : ModText.LedgerFishNotCaughtKey));
            })
            .ToList();
        int harder = fishRows.Count(row => row.IsHarder && ItemRegistry.Exists("(O)" + row.Id));
        this.summary = ModText.LedgerFishSummary(text, harder, this.fish.Count, this.fish.Count(line => line.Caught));

        this.tea = FindTeaBushes(text, teaSpeed);
        this.Layout();
    }

    private static List<TeaLine> FindTeaBushes(Func<string, string> text, double speed)
    {
        var lines = new List<TeaLine>();
        Utility.ForEachLocation(location =>
        {
            bool canBloom = Ledger.CanBloom(location.GetSeason() == Season.Winter, location.IsGreenhouse || !location.IsOutdoors);
            var seen = new HashSet<Vector2>();
            var bushes = location.terrainFeatures.Pairs
                .Where(pair => pair.Value is Bush)
                .Select(pair => (Bush: (Bush)pair.Value, Tile: pair.Key))
                .Concat(location.largeTerrainFeatures.OfType<Bush>().Select(bush => (Bush: bush, Tile: bush.Tile)))
                .Concat(location.objects.Values.OfType<IndoorPot>().Select(pot => (Bush: pot.bush.Value, Tile: pot.TileLocation)));
            foreach ((Bush? bush, Vector2 bushTile) in bushes)
            {
                if (bush is null || bush.size.Value != Bush.greenTeaBush)
                    continue;
                if (!seen.Add(bushTile))
                    continue;
                int age = (int)(Game1.stats.DaysPlayed - (uint)bush.datePlanted.Value);
                TeaStage stage = Ledger.ClassifyTea(age, speed, bush.readyForHarvest(), canBloom);
                string status = ModText.LedgerTeaStatus(text, stage, Ledger.DaysToMature(age, speed), Ledger.DaysUntilLeaves(Game1.dayOfMonth));
                Point tile = bushTile.ToPoint();
                lines.Add(new TeaLine(PlaceName(text, location), ModText.LedgerTeaTile(text, tile.X, tile.Y), status, stage));
            }
            return true;
        });
        return lines;
    }

    // DisplayName falls back to the parent location, which calls every building interior the farm.
    private static string PlaceName(Func<string, string> text, GameLocation location)
    {
        GameLocation? parent = location.GetParentLocation();
        if (location.DisplayName != parent?.DisplayName)
            return location.DisplayName;
        if (location is Cabin { owner: { isUnclaimedFarmhand: false } owner })
            return ModText.LedgerTeaCabin(text, owner.Name);
        // The game's own building name for the farmhouse is never translated.
        if (location.Name == "FarmHouse")
            return text(ModText.LedgerTeaFarmhouseKey);
        // Looked up through the parent because the game does not sync GameLocation.ParentBuilding to co-op clients.
        Building? building = parent?.buildings.FirstOrDefault(candidate => candidate.GetIndoors() == location);
        string? buildingName = TokenParser.ParseText(building?.GetData()?.Name);
        return string.IsNullOrEmpty(buildingName) ? location.DisplayName : buildingName;
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => this.Layout();

    private void Layout()
    {
        this.width = Math.Min(LedgerLayout.MaxWidth, Game1.uiViewport.Width - 64);
        this.height = Math.Min(820, Game1.uiViewport.Height - 64);
        Vector2 origin = Utility.getTopLeftPositionForCenteringOnScreen(this.width, this.height);
        this.xPositionOnScreen = (int)origin.X;
        this.yPositionOnScreen = (int)origin.Y;
        this.initializeUpperRightCloseButton();

        int tabWidth = 190;
        int tabTop = this.yPositionOnScreen + Margin - 4;
        this.teaTab.bounds = new Rectangle(this.xPositionOnScreen + this.width - Margin - 56 - tabWidth, tabTop, tabWidth, 56);
        this.fishTab.bounds = new Rectangle(this.teaTab.bounds.X - tabWidth - 12, tabTop, tabWidth, 56);

        this.visibleRows = Math.Max(1, (this.height - HeaderHeight - Margin) / RowHeight);
        this.fishColumns = this.MeasureFishColumns();
        int arrowX = this.xPositionOnScreen + this.width - Margin - 44;
        this.upArrow.bounds = new Rectangle(arrowX, this.yPositionOnScreen + HeaderHeight, 44, 48);
        this.downArrow.bounds = new Rectangle(arrowX, this.yPositionOnScreen + this.height - Margin - 48, 44, 48);
        this.ClampScroll();
    }

    private int RowWidth => this.width - Margin * 2 - 56;

    private FishColumns MeasureFishColumns()
    {
        // All pages share the same widths so scrolling doesn't move the columns.
        static int Measure(SpriteFont font, string value) => (int)Math.Ceiling(font.MeasureString(value).X);
        int name = 0, difficulty = 0, level = 0;
        foreach (FishLine line in this.fish)
        {
            name = Math.Max(name, Measure(Game1.dialogueFont, line.Name));
            name = Math.Max(name, Measure(Game1.smallFont, line.CaughtText));
            difficulty = Math.Max(difficulty, Measure(Game1.smallFont, line.Difficulty));
            level = Math.Max(level, Measure(Game1.smallFont, line.Level));
        }
        return LedgerLayout.FitFish(this.RowWidth, name, difficulty, level);
    }

    private int RowCount => this.page == LedgerPage.Fish ? this.fish.Count : this.tea.Count;

    private void ClampScroll() => this.scroll = Math.Clamp(this.scroll, 0, Math.Max(0, this.RowCount - this.visibleRows));

    private void Show(LedgerPage next)
    {
        if (this.page == next)
            return;
        this.page = next;
        this.scroll = 0;
        Game1.playSound("smallSelect");
    }

    private void ScrollBy(int rows)
    {
        int before = this.scroll;
        this.scroll += rows;
        this.ClampScroll();
        if (this.scroll != before)
            Game1.playSound("shiny4");
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.upperRightCloseButton.containsPoint(x, y))
            this.exitThisMenu(playSound);
        else if (this.fishTab.containsPoint(x, y))
            this.Show(LedgerPage.Fish);
        else if (this.teaTab.containsPoint(x, y))
            this.Show(LedgerPage.Tea);
        else if (this.upArrow.containsPoint(x, y))
            this.ScrollBy(-1);
        else if (this.downArrow.containsPoint(x, y))
            this.ScrollBy(1);
    }

    public override void receiveScrollWheelAction(int direction) => this.ScrollBy(direction > 0 ? -1 : 1);

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Down)
            this.ScrollBy(1);
        else if (key == Keys.Up)
            this.ScrollBy(-1);
        else if (key == Keys.Left)
            this.Show(LedgerPage.Fish);
        else if (key == Keys.Right)
            this.Show(LedgerPage.Tea);
        else
            base.receiveKeyPress(key);
    }

    public override void draw(SpriteBatch b)
    {
        if (!Game1.options.showClearBackgrounds)
            b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.5f);
        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height, Color.White, 1f);

        int left = this.xPositionOnScreen + Margin;
        Utility.drawTextWithShadow(b, this.text(ModText.LedgerTitleKey), Game1.dialogueFont, new Vector2(left, this.yPositionOnScreen + Margin), Ink);
        string subtitle = this.page == LedgerPage.Fish
            ? this.summary
            : ModText.LedgerTeaSummary(this.text, this.tea.Count, this.tea.Count(line => line.Stage == TeaStage.ReadyToPick));
        Utility.drawTextWithShadow(b, subtitle, Game1.smallFont, new Vector2(left, this.yPositionOnScreen + Margin + 64), Faint);
        this.DrawTab(b, this.fishTab, ModText.LedgerTabFishKey, this.page == LedgerPage.Fish);
        this.DrawTab(b, this.teaTab, ModText.LedgerTabTeaKey, this.page == LedgerPage.Tea);

        if (this.page == LedgerPage.Fish)
            this.DrawFish(b);
        else
            this.DrawTea(b);

        if (this.scroll > 0)
            this.upArrow.draw(b);
        if (this.scroll < this.RowCount - this.visibleRows)
            this.downArrow.draw(b);

        this.upperRightCloseButton.draw(b);
        this.drawMouse(b);
    }

    private void DrawTab(SpriteBatch b, ClickableComponent tab, string key, bool selected)
    {
        Rectangle area = tab.bounds;
        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), area.X, area.Y, area.Width, area.Height, selected ? Color.White : Color.White * 0.55f, 0.75f, drawShadow: false);
        string label = this.text(key);
        Vector2 size = Game1.smallFont.MeasureString(label);
        Utility.drawTextWithShadow(b, label, Game1.smallFont, new Vector2(area.Center.X - size.X / 2f, area.Center.Y - size.Y / 2f), selected ? Ink : Faint);
    }

    private Rectangle RowArea(int index)
    {
        int left = this.xPositionOnScreen + Margin;
        return new Rectangle(left, this.yPositionOnScreen + HeaderHeight + index * RowHeight, this.RowWidth, RowHeight - 6);
    }

    private void DrawRowBackground(SpriteBatch b, Rectangle area, int index)
    {
        b.Draw(Game1.staminaRect, area, (index % 2 == 0 ? new Color(120, 70, 20) : new Color(160, 100, 40)) * 0.16f);
    }

    private void DrawFish(SpriteBatch b)
    {
        for (int i = 0; i < this.visibleRows && this.scroll + i < this.fish.Count; i++)
        {
            FishLine line = this.fish[this.scroll + i];
            Rectangle area = this.RowArea(i);
            this.DrawRowBackground(b, area, i);
            line.Item.drawInMenu(b, new Vector2(area.X + 8, area.Y + 4), 1f, 1f, 0.9f, StackDrawType.Hide);

            FishColumns columns = this.fishColumns;
            DrawCell(line.Name, Game1.dialogueFont, columns.Name, 6, Ink);
            DrawCell(line.CaughtText, Game1.smallFont, columns.Name, 44, line.Caught ? Good : Faint);
            DrawCell(line.Difficulty, Game1.smallFont, columns.Difficulty, columns.Stacked ? 6 : 24, Ink);
            DrawCell(line.Level, Game1.smallFont, columns.Level, columns.Stacked ? 44 : 24, line.CanBite ? Good : Bad);

            void DrawCell(string value, SpriteFont font, Column column, int y, Color color)
            {
                float scale = column.ScaleFor(font.MeasureString(value).X);
                Utility.drawTextWithShadow(b, value, font, new Vector2(area.X + column.X, area.Y + y), color, scale);
            }
        }
    }

    private void DrawTea(SpriteBatch b)
    {
        if (this.tea.Count == 0)
        {
            Utility.drawTextWithShadow(b, this.text(ModText.LedgerTeaEmptyKey), Game1.dialogueFont, new Vector2(this.xPositionOnScreen + Margin, this.yPositionOnScreen + HeaderHeight + 16), Faint);
            return;
        }

        for (int i = 0; i < this.visibleRows && this.scroll + i < this.tea.Count; i++)
        {
            TeaLine line = this.tea[this.scroll + i];
            Rectangle area = this.RowArea(i);
            this.DrawRowBackground(b, area, i);
            this.teaIcon.drawInMenu(b, new Vector2(area.X + 8, area.Y + 4), 1f, 1f, 0.9f, StackDrawType.Hide);
            Column[] columns = LedgerLayout.Split(area.Width, LedgerLayout.TeaWeights);
            Utility.drawTextWithShadow(b, Fit(line.Place, Game1.dialogueFont, columns[0].Width), Game1.dialogueFont, new Vector2(area.X + columns[0].X, area.Y + 6), Ink);
            Utility.drawTextWithShadow(b, Fit(line.Tile, Game1.smallFont, columns[0].Width), Game1.smallFont, new Vector2(area.X + columns[0].X, area.Y + 44), Faint);
            Color color = line.Stage switch
            {
                TeaStage.ReadyToPick => Good,
                TeaStage.Resting => Faint,
                _ => Ink,
            };
            Utility.drawTextWithShadow(b, Fit(line.Status, Game1.smallFont, columns[1].Width), Game1.smallFont, new Vector2(area.X + columns[1].X, area.Y + 24), color);
        }
    }

    private static string Fit(string value, SpriteFont font, int maxWidth)
    {
        if (font.MeasureString(value).X <= maxWidth)
            return value;
        string cut = value;
        while (cut.Length > 1 && font.MeasureString(cut + "...").X > maxWidth)
            cut = cut[..^1];
        return cut + "...";
    }
}
