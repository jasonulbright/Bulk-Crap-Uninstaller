using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using BCU.AvaloniaUI.Models;
using BCU.AvaloniaUI.Services;
using BCU.AvaloniaUI.ViewModels;
using BCU.AvaloniaUI.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BCU.AvaloniaUI.Tests
{
    /// <summary>
    ///     The rules of DESIGN.md that a test can check in the text of the token file and of the window: no fixed
    ///     value in the window, the 4 pixel grid, the smallest text and the contrast of each pair of colors.
    /// </summary>
    [TestClass]
    public class DesignTokenTests
    {
        private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

        private static string SourceFile(string relativePath, [CallerFilePath] string thisFile = "")
        {
            var path = Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "BCU.Avalonia", relativePath);
            Assert.IsTrue(File.Exists(path), "The source file is missing: " + path);
            return path;
        }

        /// <summary>The tokens of the application: tile colors, tracks and paddings of the window.</summary>
        private const string AppTokens = "DesignTokens.axaml";

        /// <summary>The sizes, radius and type of the Fluent 2 skill.</summary>
        private static readonly string Metrics = Path.Combine("Fluent2", "Metrics.axaml");

        /// <summary>The colors of the Fluent 2 skill for the light and the dark theme.</summary>
        private static readonly string Palette = Path.Combine("Fluent2", "Palette.axaml");

        private static XDocument Tokens(string file) => XDocument.Load(SourceFile(Path.Combine("Themes", file)));

        private static string Key(XElement element) => (string?)element.Attribute(Xaml + "Key") ?? string.Empty;

        private static IEnumerable<XElement> TopLevel(string file, string localName)
        {
            return Tokens(file).Root!.Elements().Where(x => x.Name.LocalName == localName);
        }

        /// <summary>The same kind of token of the application and of the skill.</summary>
        private static IEnumerable<XElement> TopLevel(string localName)
        {
            return TopLevel(AppTokens, localName).Concat(TopLevel(Metrics, localName));
        }

        private static List<XElement> ThemeElements(string name)
        {
            return Tokens(Palette).Root!.Descendants()
                .Single(x => x.Name.LocalName == "ResourceDictionary" && Key(x) == name)
                .Elements().ToList();
        }

        /// <summary>Each key of one theme of the palette: the colors and the outlines with two colors.</summary>
        internal static List<string> PaletteKeys(string name) => ThemeElements(name).Select(Key).ToList();

        /// <summary>
        ///     The colors of one theme of the palette, by key. The accent keys of Windows (<c>SystemAccentColor</c> and its
        ///     shades) are resolved with the given accent, by default the Windows default accent. The window reads
        ///     the real accent of Windows at run time; a test that needs a known accent names it.
        /// </summary>
        internal static Dictionary<string, string> Theme(string name, TestAccent? accent = null)
        {
            accent ??= TestAccent.WindowsDefault;
            return ThemeElements(name)
                .Where(x => x.Name.LocalName == "SolidColorBrush")
                .ToDictionary(Key, x => ResolveColor(x, accent), StringComparer.Ordinal);
        }

        private static string ResolveColor(XElement brush, TestAccent accent)
        {
            var color = (string)brush.Attribute("Color")!;
            var match = Regex.Match(color, "^\\{DynamicResource (SystemAccentColor[A-Za-z0-9]*)\\}$");
            if (!match.Success) return color;

            var resolved = accent.Shade(match.Groups[1].Value);
            var opacity = (string?)brush.Attribute("Opacity");
            if (opacity == null) return resolved;

            var alpha = (int)Math.Round(double.Parse(opacity, CultureInfo.InvariantCulture) * 255, MidpointRounding.AwayFromZero);
            return "#" + alpha.ToString("X2", CultureInfo.InvariantCulture) + resolved.TrimStart('#');
        }

        private static double[] Numbers(string text)
        {
            return text.Split(',').Select(x => double.Parse(x.Trim(), CultureInfo.InvariantCulture)).ToArray();
        }

        [DataTestMethod]
        [DataRow("Views", "MainWindow.axaml")]
        [DataRow("Views", "ColumnChooserView.axaml")]
        [DataRow("Views", "AdvancedFilterView.axaml")]
        [DataRow("Themes", "AppStyles.axaml")]
        public void Window_has_no_fixed_spacing_size_radius_font_size_or_color(string folder, string file)
        {
            var lines = File.ReadAllLines(SourceFile(Path.Combine(folder, file)));
            var fixedValue = new Regex(
                "\\b(Margin|Padding|Spacing|CornerRadius|FontSize|BorderThickness|StrokeThickness|Width|Height|MinWidth|MaxWidth|MinHeight|MaxHeight|" +
                "MinimumChildWidth|Value)=\"-?[0-9][0-9,. ]*\"");
            var color = new Regex("#[0-9A-Fa-f]{3,8}\\b");
            var problems = new List<string>();
            for (var i = 0; i < lines.Length; i++)
            {
                // The size of the designer preview is not part of the window
                var line = Regex.Replace(lines[i], "d:Design(Width|Height)=\"[0-9]+\"", string.Empty);
                // A character reference such as &#xE721; is a glyph of the icon font, not a color
                line = Regex.Replace(line, "&#x[0-9A-Fa-f]+;", string.Empty);
                if (fixedValue.IsMatch(line) || color.IsMatch(line))
                    problems.Add((i + 1).ToString(CultureInfo.InvariantCulture) + ": " + line.Trim());
            }

            Assert.AreEqual(0, problems.Count, "Take these values from Themes/Fluent2/Metrics.axaml, Themes/Fluent2/Palette.axaml or Themes/DesignTokens.axaml:\n" + string.Join("\n", problems));
        }

        [TestMethod]
        public void Window_grid_tracks_in_pixels_are_on_the_4_pixel_grid()
        {
            var text = File.ReadAllText(SourceFile(Path.Combine("Views", "MainWindow.axaml")));
            foreach (Match match in Regex.Matches(text, "(ColumnDefinitions|RowDefinitions)=\"([^\"]*)\""))
            {
                foreach (var track in match.Groups[2].Value.Split(','))
                {
                    if (double.TryParse(track.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var pixels))
                        Assert.AreEqual(0d, pixels % 4, "Track " + track + " of " + match.Value);
                }
            }
        }

        [TestMethod]
        public void Sizes_and_spacing_are_multiples_of_4()
        {
            // A font size and a line height follow the type ramp. A stroke is 1 or 2 pixels, and the gap between two
            // rows and the focus outline are strokes. The padding of a text box and the keys that only the Fluent
            // theme reads keep the values of WinUI. The margin of 1 above and below the icon of a row (PadRowIcon) is a stroke
            // too: it keeps the icon clear of the 2 pixel outline of the row, so the content of a row is the icon plus 4.
            var exempt = new[]
            {
                "Font", "LineHeight", "RowNameLineHeight", "Stroke", "RowGap", "PadRowIcon", "SystemControlFocusVisual", "TextControlPadding", "ItemPadding",
                "TextControlPlaceholderOpacity", "ControlContentThemeFontSize"
            };
            bool IsExempt(string key) => exempt.Any(x => key.StartsWith(x, StringComparison.Ordinal));

            var checkedCount = 0;
            foreach (var element in TopLevel("Double").Concat(TopLevel("GridLength")).Concat(TopLevel("Thickness")))
            {
                // A track that shares the free width has no size in pixels
                if (IsExempt(Key(element)) || element.Value.Contains('*')) continue;

                foreach (var number in Numbers(element.Value))
                    Assert.AreEqual(0d, Math.Abs(number) % 4, Key(element) + " = " + element.Value);
                checkedCount++;
            }

            Assert.IsTrue(checkedCount > 60, "The token files were not read: " + checkedCount);
        }

        [TestMethod]
        public void Corner_radius_is_4_for_a_control_and_8_for_an_overlay()
        {
            var radii = TopLevel("CornerRadius").ToDictionary(Key, x => x.Value);

            Assert.AreEqual("4", radii["ControlCornerRadius"]);
            Assert.AreEqual("8", radii["OverlayCornerRadius"]);
            Assert.AreEqual("4", radii["SmallCornerRadius"]);
            Assert.AreEqual("4", radii["ToolTipCornerRadius"]);

            // A pill has half the height of its control
            var sizes = TopLevel("Double").ToDictionary(Key, x => double.Parse(x.Value, CultureInfo.InvariantCulture));
            Assert.AreEqual(sizes["BadgeHeight"] / 2, double.Parse(radii["BadgeCornerRadius"], CultureInfo.InvariantCulture));
            Assert.AreEqual(sizes["ControlHeight"] / 2, double.Parse(radii["ChipCornerRadius"], CultureInfo.InvariantCulture));
            Assert.AreEqual(10, radii.Count, "A new radius needs a rule in DESIGN.md (the four focus outline radii follow the density level, section 10)");
            Assert.AreEqual(0, TopLevel(AppTokens, "CornerRadius").Count(), "The application takes each radius from the skill");
        }

        [TestMethod]
        public void Text_is_12_or_more_and_a_pointer_target_is_24_or_more()
        {
            var sizes = TopLevel("Double").ToDictionary(Key, x => double.Parse(x.Value, CultureInfo.InvariantCulture));

            var fonts = sizes.Where(x => x.Key.StartsWith("FontSize", StringComparison.Ordinal)).ToList();
            Assert.AreEqual(5, fonts.Count);
            foreach (var font in fonts)
                Assert.IsTrue(font.Value >= 12, font.Key);
            Assert.AreEqual(12d, sizes["FontSizeCaption"]);
            Assert.AreEqual(14d, sizes["FontSizeBody"]);
            Assert.AreEqual(14d, sizes["ControlContentThemeFontSize"]);
            Assert.AreEqual(20d, sizes["FontSizeSubtitle"]);

            Assert.IsTrue(sizes["TargetMin"] >= 24);
            Assert.AreEqual(32d, sizes["ControlHeight"]);
            Assert.AreEqual(40d, sizes["RowHeight"]);
        }

        [TestMethod]
        public void Semibold_text_of_the_window_is_never_caption_size()
        {
            // The smallest Semibold text of Windows 11 is 14. The caption class is 12. The classes of the skill set
            // the weight, so the window sets no weight of its own.
            var text = File.ReadAllText(SourceFile(Path.Combine("Views", "MainWindow.axaml")));
            var elements = Regex.Matches(text, "<(TextBlock|Run)\\b[^>]*>");
            Assert.IsTrue(elements.Count > 50, "The window was not read: " + elements.Count);
            foreach (Match element in elements)
            {
                var isCaption = Regex.IsMatch(element.Value, "Classes=\"[^\"]*\\b(caption|groupHeader)\\b");
                var isStrong = Regex.IsMatch(element.Value, "Classes=\"[^\"]*\\b(bodyStrong|subtitle|title)\\b");
                Assert.IsFalse(isCaption && isStrong, element.Value);
                Assert.IsFalse(element.Value.Contains("FontWeight=", StringComparison.Ordinal), element.Value);
                Assert.IsFalse(element.Value.Contains("FontWeight=\"Bold\"", StringComparison.Ordinal), element.Value);
                Assert.IsFalse(element.Value.Contains("FontStyle=\"Italic\"", StringComparison.Ordinal), element.Value);
            }
        }

        [DataTestMethod]
        [DataRow("Light", "Windows default")]
        [DataRow("Dark", "Windows default")]
        [DataRow("Light", "Violet")]
        [DataRow("Dark", "Violet")]
        public void Text_has_a_contrast_of_4_5_and_a_control_outline_of_3(string theme, string accent)
        {
            var colors = Theme(theme, TestAccent.Named(accent));
            theme += " " + accent;
            // The surfaces that text and controls are on. A translucent color is taken over the surface below it.
            // The base color of Mica is the color of the window, so the solid window stands for both.
            var window = colors["SolidBackgroundFillColorBaseBrush"];
            var card = Contrast.Over(colors["CardBackgroundFillColorDefaultBrush"], window);
            var surfaces = new Dictionary<string, string>
            {
                ["window"] = window,
                ["card"] = card,
                ["inner card"] = Contrast.Over(colors["CardBackgroundFillColorSecondaryBrush"], card),
                ["row with the pointer over it, selected row"] = Contrast.Over(colors["SubtleFillColorSecondaryBrush"], card),
                ["pressed row"] = Contrast.Over(colors["SubtleFillColorTertiaryBrush"], card),
                ["control"] = Contrast.Over(colors["ControlFillColorDefaultBrush"], card),
                ["flyout"] = colors["FlyoutSolidBackgroundFillColorBrush"]
            };

            foreach (var surface in surfaces)
            {
                foreach (var text in new[] { "TextFillColorPrimaryBrush", "TextFillColorSecondaryBrush", "AccentTextFillColorPrimaryBrush" })
                    AssertRatio(4.5, Contrast.Over(colors[text], surface.Value), surface.Value, theme + " " + text + " on " + surface.Key);
                // The outline of a check box, a radio button and a switch, and the focus outline
                foreach (var outline in new[] { "ControlStrongStrokeColorDefaultBrush", "FocusStrokeColorOuterBrush" })
                    AssertRatio(3, Contrast.Over(colors[outline], surface.Value), surface.Value, theme + " " + outline + " on " + surface.Key);
            }

            // The accent color is the outline of a selected row and the fill of the primary button. The surface
            // around them is the window or a card (open points O-01 and O-25 of the skill). The fill of a selected
            // row and the check mark of a checked box show the state inside the outline.
            foreach (var name in new[] { "window", "card" })
                AssertRatio(3, colors["AccentFillColorDefaultBrush"], surfaces[name], theme + " accent color on " + name);
            AssertRatio(4.5, colors["TextOnAccentFillColorPrimaryBrush"], colors["AccentFillColorDefaultBrush"], theme + " text on the accent color");

            // The selection indicator (the pill on the left edge of a selected item) is on the fill of the selected
            // row, on the card around it and on the flyout of a combo box
            foreach (var name in new[] { "row with the pointer over it, selected row", "card", "flyout" })
                AssertRatio(3, colors["AccentStrokeColorOnSelectionBrush"], surfaces[name], theme + " selection indicator on " + name);

            // A badge has the primary text on its state color. The state is the text, not the color.
            foreach (var state in new[] { "Success", "Caution", "Critical", "Attention", "Neutral" })
            {
                var fill = Contrast.Over(colors["SystemFillColor" + state + "BackgroundBrush"], card);
                AssertRatio(4.5, Contrast.Over(colors["TextFillColorPrimaryBrush"], fill), fill, theme + " badge " + state);
            }
        }

        [TestMethod]
        public void Both_themes_define_the_same_colors()
        {
            var light = ThemeElements("Light").Select(Key).ToList();
            Assert.IsTrue(light.Count > 60, "The palette was not read: " + light.Count);
            CollectionAssert.AreEquivalent(light, ThemeElements("Dark").Select(Key).ToList());
        }

        [DataTestMethod]
        [DataRow("Light", "#B3FFFFFF")]
        [DataRow("Dark", "#80000000")]
        public void Accent_pressed_state_is_the_stock_accent_with_the_stock_secondary_text(string theme, string secondaryText)
        {
            // Stock WinUI 3: the pressed accent fill is the accent at 80%, and the secondary text on the accent is
            // #B3FFFFFF in light and #80000000 in dark. The contrast that these values give is measured
            // and recorded in DESIGN.md (open observations), not changed here.
            var colors = Theme(theme);
            Assert.AreEqual(secondaryText, colors["TextOnAccentFillColorSecondaryBrush"]);
            Assert.AreEqual("#CC", colors["AccentFillColorTertiaryBrush"].Substring(0, 3));
            Assert.AreEqual("#E6", colors["AccentFillColorSecondaryBrush"].Substring(0, 3));
        }

        [DataTestMethod]
        [DataRow("Light", "Windows default")]
        [DataRow("Dark", "Windows default")]
        [DataRow("Light", "Violet")]
        [DataRow("Dark", "Violet")]
        public void Accent_hover_and_pressed_fill_keep_the_primary_text_readable_as_large_text(string theme, string accent)
        {
            // The primary text on the hover fill (accent at 90%) has 4.5:1. On the pressed fill (accent at 80%) the
            // stock values give less than 4.5:1; the measured value is in DESIGN.md. A floor of 3:1 (the contrast
            // of a control part) holds for each accent of the test.
            var colors = Theme(theme, TestAccent.Named(accent));
            var window = colors["SolidBackgroundFillColorBaseBrush"];
            var hover = Contrast.Over(colors["AccentFillColorSecondaryBrush"], window);
            var pressed = Contrast.Over(colors["AccentFillColorTertiaryBrush"], window);
            AssertRatio(4.5, colors["TextOnAccentFillColorPrimaryBrush"], hover, theme + " " + accent + " primary text on the hover accent fill");
            AssertRatio(3, colors["TextOnAccentFillColorPrimaryBrush"], pressed, theme + " " + accent + " primary text on the pressed accent fill");
        }

        [DataTestMethod]
        [DataRow("hc-aquatic")]
        [DataRow("hc-desert")]
        public void Contrast_theme_gives_text_on_the_accent_and_the_selection_indicator_enough_contrast(string theme)
        {
            // In a contrast theme the accent fill, the selected row and the pointer-over row are the Highlight color,
            // and the text and the selection indicator on them are HighlightText. The accent of Windows has no part.
            var palette = MainWindowHeadlessTests.ContrastPalette(theme);
            AssertRatio(4.5, Hex(palette.HighlightText), Hex(palette.Highlight), theme + " text on the accent fill and on a selected row");
            AssertRatio(3, Hex(palette.HighlightText), Hex(palette.Highlight), theme + " selection indicator on a selected row");
            AssertRatio(4.5, Hex(palette.WindowText), Hex(palette.Window), theme + " text on the window");
        }

        [TestMethod]
        public void Accent_follows_the_accent_of_Windows_in_both_themes()
        {
            // Each accent key of the palette is a reference to the accent of Windows, not a fixed color. The Windows
            // default accent (#0078D4) is the fallback of the test rig: it is the value of the keys when the rig
            // reads no accent, and it is not written in the palette.
            var palette = File.ReadAllText(SourceFile(Path.Combine("Themes", Palette)));
            Assert.IsFalse(Regex.IsMatch(palette, "0078D4", RegexOptions.IgnoreCase), "The palette has a fixed accent color");

            foreach (var (theme, shade) in new[] { ("Light", "SystemAccentColorDark1"), ("Dark", "SystemAccentColorLight2") })
            {
                var elements = ThemeElements(theme).Where(x => x.Name.LocalName == "SolidColorBrush").ToDictionary(Key, x => x);
                foreach (var key in new[] { "AccentFillColorDefaultBrush", "AccentFillColorSecondaryBrush", "AccentFillColorTertiaryBrush", "AccentStrokeColorOnSelectionBrush" })
                    Assert.AreEqual("{DynamicResource " + shade + "}", (string)elements[key].Attribute("Color")!, theme + " " + key);
                Assert.AreEqual("0.9", (string?)elements["AccentFillColorSecondaryBrush"].Attribute("Opacity"));
                Assert.AreEqual("0.8", (string?)elements["AccentFillColorTertiaryBrush"].Attribute("Opacity"));
            }

            Assert.AreEqual("{DynamicResource SystemAccentColor}", (string)ThemeElements("Light").Single(x => Key(x) == "SystemFillColorAttentionBrush").Attribute("Color")!);
            Assert.AreEqual("{DynamicResource SystemAccentColorLight2}", (string)ThemeElements("Dark").Single(x => Key(x) == "SystemFillColorAttentionBrush").Attribute("Color")!);
            Assert.AreEqual("#000000", Theme("Dark")["TextOnAccentFillColorPrimaryBrush"]);
            Assert.AreEqual("#FFFFFF", Theme("Light")["TextOnAccentFillColorPrimaryBrush"]);

            // A second accent gives other colors than the first one
            Assert.AreNotEqual(Theme("Light")["AccentFillColorDefaultBrush"], Theme("Light", TestAccent.Named("Violet"))["AccentFillColorDefaultBrush"]);
            Assert.AreNotEqual(Theme("Dark")["AccentFillColorDefaultBrush"], Theme("Dark", TestAccent.Named("Violet"))["AccentFillColorDefaultBrush"]);
        }

        [TestMethod]
        public void Focus_outlines_have_the_radius_of_the_control_plus_3_and_plus_1()
        {
            // Standard level, control radius 4: the default focus outline is 7 (outer) and 5 (inner). A chip (radius 16) has
            // 19 and 17, and a switch (height 32, pill) has 19 and 17. The default outline and the outline of a chip take
            // the radius from a key, so the density levels can change it (the headless density test checks each level).
            var radii = TopLevel("CornerRadius").ToDictionary(Key, x => x.Value);
            Assert.AreEqual("7", radii["FocusOuterRadius"]);
            Assert.AreEqual("5", radii["FocusInnerRadius"]);
            Assert.AreEqual("19", radii["ChipFocusOuterRadius"]);
            Assert.AreEqual("17", radii["ChipFocusInnerRadius"]);

            string Radii(string file)
            {
                var text = File.ReadAllText(SourceFile(Path.Combine("Themes", "Fluent2", file)));
                return string.Join(",", Regex.Matches(text, "FocusAdorner[\\s\\S]*?</FocusAdornerTemplate>").Cast<Match>()
                    .SelectMany(x => Regex.Matches(x.Value, "CornerRadius=\"([^\"]+)\"").Cast<Match>().Select(y => y.Groups[1].Value)));
            }

            Assert.AreEqual("{DynamicResource FocusOuterRadius},{DynamicResource FocusInnerRadius}", Radii(Path.Combine("Controls", "Base.axaml")));
            Assert.AreEqual("{DynamicResource ChipFocusOuterRadius},{DynamicResource ChipFocusInnerRadius}", Radii(Path.Combine("Controls", "ToggleButton.axaml")));
            Assert.AreEqual("19,17", Radii(Path.Combine("Controls", "ToggleSwitch.axaml")));
        }

        [TestMethod]
        public void Application_tokens_hold_no_theme_color()
        {
            // The colors of the tiles are the only colors of the application. Each other color is a key of the palette.
            var brushes = TopLevel(AppTokens, "SolidColorBrush").Select(Key).ToList();
            Assert.IsTrue(brushes.Count > 0);
            foreach (var key in brushes)
                Assert.IsTrue(Regex.IsMatch(key, "^Bcu(OnTile|Tile[0-9]+)Brush$"), key);
            Assert.IsFalse(Tokens(AppTokens).Root!.Descendants().Any(x => x.Name.LocalName == "ResourceDictionary" && Key(x).Length > 0),
                "The application tokens have a theme dictionary");
        }

        [TestMethod]
        public void Letter_on_each_tile_has_a_contrast_of_4_5()
        {
            var brushes = TopLevel(AppTokens, "SolidColorBrush").ToDictionary(Key, x => (string)x.Attribute("Color")!);

            for (var i = 0; i < ApplicationRowViewModel.TileCount; i++)
                AssertRatio(4.5, brushes["BcuOnTileBrush"], brushes[TileBrushConverter.ResourceKey(i)], "tile " + i);
            Assert.AreEqual(ApplicationRowViewModel.TileCount, TileBrushConverter.TileCount);
            Assert.AreEqual(ApplicationRowViewModel.TileCount, brushes.Keys.Count(x => Regex.IsMatch(x, "^BcuTile[0-9]+Brush$")));
            Assert.AreEqual("BcuTile7Brush", TileBrushConverter.ResourceKey(-1));
            Assert.AreEqual("BcuTile0Brush", TileBrushConverter.ResourceKey(8));
        }

        [TestMethod]
        public void Contrast_math_matches_the_known_values()
        {
            Assert.AreEqual(21d, Contrast.Ratio("#000000", "#FFFFFF"), 0.001);
            Assert.AreEqual(1d, Contrast.Ratio("#777777", "#777777"), 0.001);
            // #767676 on white is the darkest gray that passes 4.5:1
            Assert.IsTrue(Contrast.Ratio("#767676", "#FFFFFF") >= 4.5);
            Assert.IsTrue(Contrast.Ratio("#777777", "#FFFFFF") < 4.5);
            Assert.AreEqual("#808080", Contrast.Over("#80FFFFFF", "#000000"));
        }

        [DataTestMethod]
        [DataRow(432d, false, false, false)]
        [DataRow(607d, false, false, false)]
        [DataRow(608d, true, false, false)]
        [DataRow(703d, true, false, false)]
        [DataRow(704d, true, true, false)]
        [DataRow(799d, true, true, false)]
        [DataRow(800d, true, true, true)]
        [DataRow(2832d, true, true, true)]
        [DataRow(0d, true, true, true)]
        [DataRow(double.NaN, true, true, true)]
        public void A_narrow_list_card_hides_list_columns(double width, bool publisher, bool version, bool installed)
        {
            Assert.AreEqual(new ListColumnRules(publisher, version, installed), ListColumnRules.ForWidth(width));
        }

        [TestMethod]
        public void Demo_data_has_80_applications_of_every_kind()
        {
            var demo = FakeApplicationSource.CreateDemoData();

            Assert.AreEqual(80, demo.Count);
            Assert.AreEqual(80, demo.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count());
            foreach (CertificateState state in Enum.GetValues(typeof(CertificateState)))
                Assert.IsTrue(demo.Any(x => x.Certificate == state), state.ToString());
            Assert.IsTrue(demo.Any(x => x.IsProtected));
            Assert.IsTrue(demo.Any(x => x.IsSystemComponent));
            Assert.IsTrue(demo.Any(x => x.IsTweak));
            Assert.IsTrue(demo.Any(x => !x.HasValidUninstaller));
            Assert.IsTrue(demo.Any(x => x.UninstallerKind == FakeUninstallService.StoreKind));
            Assert.IsTrue(demo.Any(x => x.SizeBytes == 0) && demo.Any(x => x.SizeBytes > 1024L * 1024 * 1024));
            Assert.IsTrue(demo.Any(x => x.InstallDate == null));
            Assert.IsTrue(demo.Any(x => x.Publisher.Length == 0) && demo.Any(x => x.Name.Length > 80));
            // The same list on every call, so two captures of the window can be compared
            CollectionAssert.AreEqual(demo.ToList(), FakeApplicationSource.CreateDemoData().ToList());
        }

        [TestMethod]
        public void Demo_and_sample_switches_select_the_services_that_change_nothing()
        {
            try
            {
                Program.ReadSwitches(new[] { "--demo" });
                Assert.IsTrue(Program.UseDemoData && Program.UsesFakeServices && !Program.UseSampleData);

                Program.ReadSwitches(new[] { "--SAMPLE-DATA" });
                Assert.IsTrue(Program.UseSampleData && Program.UsesFakeServices && !Program.UseDemoData);

                // Only a whole argument is a switch
                Program.ReadSwitches(new[] { "--demo-mode", "demo", "x--demo" });
                Assert.IsFalse(Program.UseDemoData || Program.UseSampleData || Program.UsesFakeServices);
            }
            finally
            {
                Program.ReadSwitches(Array.Empty<string>());
            }
        }

        private static string Hex(Avalonia.Media.Color color) => "#" + color.R.ToString("X2", CultureInfo.InvariantCulture) + color.G.ToString("X2", CultureInfo.InvariantCulture) + color.B.ToString("X2", CultureInfo.InvariantCulture);

        private static void AssertRatio(double minimum, string foreground, string background, string what)
        {
            var ratio = Contrast.Ratio(foreground, background);
            Assert.IsTrue(ratio >= minimum,
                what + ": " + foreground + " on " + background + " is " + ratio.ToString("0.00", CultureInfo.InvariantCulture) +
                ", below " + minimum.ToString(CultureInfo.InvariantCulture));
        }
    }

    /// <summary>
    ///     A system accent for a test: the base color and the six shades that Windows gives it. The default accent of
    ///     Windows (#0078D4) has the shades of Windows 11. A second accent has shades that are made from its hue and
    ///     saturation with the same steps of lightness as the default accent: Windows makes its own shades, so the
    ///     numbers of a second accent show the trend, not the exact value of a given PC.
    /// </summary>
    internal sealed class TestAccent
    {
        private readonly Dictionary<string, string> _shades;

        private TestAccent(string name, Dictionary<string, string> shades)
        {
            Name = name;
            _shades = shades;
        }

        public string Name { get; }

        /// <summary>The fallback of the rig: the default accent of Windows 11.</summary>
        public static TestAccent WindowsDefault { get; } = new("Windows default", new Dictionary<string, string>
        {
            ["SystemAccentColor"] = "#0078D4",
            ["SystemAccentColorLight1"] = "#0091F8",
            ["SystemAccentColorLight2"] = "#4CC2FF",
            ["SystemAccentColorLight3"] = "#99EBFF",
            ["SystemAccentColorDark1"] = "#005FB8",
            ["SystemAccentColorDark2"] = "#003E92",
            ["SystemAccentColorDark3"] = "#001A68"
        });

        public static TestAccent Violet { get; } = FromBase("Violet", "#744DA9");

        public static TestAccent Gold { get; } = FromBase("Gold", "#FFB900");

        public static TestAccent Orange { get; } = FromBase("Orange", "#FF8C00");

        public static TestAccent Green { get; } = FromBase("Green", "#107C10");

        public static TestAccent Teal { get; } = FromBase("Teal", "#038387");

        public static TestAccent Red { get; } = FromBase("Red", "#E81123");

        public static IReadOnlyList<TestAccent> All { get; } = new[] { WindowsDefault, Violet, Gold, Orange, Green, Teal, Red };

        public static TestAccent Named(string name) => All.Single(x => x.Name == name);

        public string Shade(string key) => _shades[key];

        /// <summary>Shades with the steps of lightness of the default accent (HSL, saturation and hue kept).</summary>
        private static TestAccent FromBase(string name, string color)
        {
            var (h, s, l) = ToHsl(color);
            var steps = new (string Key, double Step)[]
            {
                ("SystemAccentColorLight1", 0.070), ("SystemAccentColorLight2", 0.234), ("SystemAccentColorLight3", 0.384),
                ("SystemAccentColorDark1", -0.056), ("SystemAccentColorDark2", -0.130), ("SystemAccentColorDark3", -0.216)
            };
            var shades = new Dictionary<string, string> { ["SystemAccentColor"] = color };
            foreach (var (key, step) in steps)
                shades[key] = FromHsl(h, s, Math.Clamp(l + step, 0, 1));
            return new TestAccent(name, shades);
        }

        private static (double H, double S, double L) ToHsl(string color)
        {
            var hex = color.TrimStart('#');
            double R(int i) => int.Parse(hex.Substring(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255d;
            double r = R(0), g = R(2), b = R(4);
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            var l = (max + min) / 2;
            if (max == min) return (0, 0, l);
            var d = max - min;
            var s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
            double h;
            if (max == r) h = (g - b) / d + (g < b ? 6 : 0);
            else if (max == g) h = (b - r) / d + 2;
            else h = (r - g) / d + 4;
            return (h / 6, s, l);
        }

        private static string FromHsl(double h, double s, double l)
        {
            double Hue(double p, double q, double t)
            {
                if (t < 0) t += 1;
                if (t > 1) t -= 1;
                if (t < 1d / 6) return p + (q - p) * 6 * t;
                if (t < 0.5) return q;
                if (t < 2d / 3) return p + (q - p) * (2d / 3 - t) * 6;
                return p;
            }

            double r, g, b;
            if (s == 0) r = g = b = l;
            else
            {
                var q = l < 0.5 ? l * (1 + s) : l + s - l * s;
                var p = 2 * l - q;
                r = Hue(p, q, h + 1d / 3);
                g = Hue(p, q, h);
                b = Hue(p, q, h - 1d / 3);
            }

            string Part(double v) => ((int)Math.Round(v * 255)).ToString("X2", CultureInfo.InvariantCulture);
            return "#" + Part(r) + Part(g) + Part(b);
        }
    }

    /// <summary>The contrast ratio of WCAG 2.2 for two colors as #RRGGBB or #AARRGGBB.</summary>
    internal static class Contrast
    {
        public static double Ratio(string first, string second)
        {
            var a = Luminance(first);
            var b = Luminance(second);
            return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
        }

        /// <summary>The color that a translucent color gives over an opaque background.</summary>
        public static string Over(string foreground, string background)
        {
            var (alpha, fr, fg, fb) = Parse(foreground);
            var (_, br, bg, bb) = Parse(background);
            int Mix(int f, int b) => (int)Math.Round(f * alpha + b * (1 - alpha), MidpointRounding.AwayFromZero);
            return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", Mix(fr, br), Mix(fg, bg), Mix(fb, bb));
        }

        private static double Luminance(string color)
        {
            var (alpha, r, g, b) = Parse(color);
            if (alpha < 1) throw new ArgumentException("Take a translucent color over its background first: " + color);

            static double Channel(int value)
            {
                var c = value / 255d;
                return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
            }

            return 0.2126 * Channel(r) + 0.7152 * Channel(g) + 0.0722 * Channel(b);
        }

        private static (double Alpha, int R, int G, int B) Parse(string color)
        {
            var hex = color.TrimStart('#');
            if (hex.Length == 6) hex = "FF" + hex;
            if (hex.Length != 8) throw new ArgumentException("Not a color: " + color);

            int Part(int index) => int.Parse(hex.Substring(index, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return (Part(0) / 255d, Part(2), Part(4), Part(6));
        }
    }
}
