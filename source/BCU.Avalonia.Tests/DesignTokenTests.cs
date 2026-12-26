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

        /// <summary>The colors of one theme of the palette, by key.</summary>
        internal static Dictionary<string, string> Theme(string name)
        {
            return ThemeElements(name)
                .Where(x => x.Name.LocalName == "SolidColorBrush")
                .ToDictionary(Key, x => (string)x.Attribute("Color")!, StringComparer.Ordinal);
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
            // theme reads keep the values of WinUI.
            var exempt = new[]
            {
                "Font", "LineHeight", "Stroke", "RowGap", "SystemControlFocusVisual", "TextControlPadding",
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
        public void Corner_radius_is_6_for_a_control_and_8_for_an_overlay()
        {
            var radii = TopLevel("CornerRadius").ToDictionary(Key, x => x.Value);

            Assert.AreEqual("6", radii["ControlCornerRadius"]);
            Assert.AreEqual("8", radii["OverlayCornerRadius"]);
            Assert.AreEqual("4", radii["SmallCornerRadius"]);
            Assert.AreEqual("4", radii["ToolTipCornerRadius"]);

            // A pill has half the height of its control
            var sizes = TopLevel("Double").ToDictionary(Key, x => double.Parse(x.Value, CultureInfo.InvariantCulture));
            Assert.AreEqual(sizes["BadgeHeight"] / 2, double.Parse(radii["BadgeCornerRadius"], CultureInfo.InvariantCulture));
            Assert.AreEqual(sizes["ControlHeight"] / 2, double.Parse(radii["ChipCornerRadius"], CultureInfo.InvariantCulture));
            Assert.AreEqual(6, radii.Count, "A new radius needs a rule in DESIGN.md");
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
            Assert.AreEqual(36d, sizes["ControlHeight"]);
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
        [DataRow("Light")]
        [DataRow("Dark")]
        public void Text_has_a_contrast_of_4_5_and_a_control_outline_of_3(string theme)
        {
            var colors = Theme(theme);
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
        [DataRow("Light")]
        [DataRow("Dark")]
        public void Accent_pressed_state_has_the_contrast_of_text_and_fill(string theme)
        {
            // The pressed accent button: white text on the pressed fill, over the window (open point O-32 of the skill).
            // The pressed fill is also the fill of a pressed check mark, switch, radio button and slider.
            var colors = Theme(theme);
            var window = colors["SolidBackgroundFillColorBaseBrush"];
            var fill = Contrast.Over(colors["AccentFillColorTertiaryBrush"], window);
            AssertRatio(4.5, Contrast.Over(colors["TextOnAccentFillColorSecondaryBrush"], fill), fill, theme + " text on the pressed accent fill");
            if (theme == "Light")
                AssertRatio(3, fill, window, theme + " pressed accent fill on the window");
        }

        [TestMethod]
        public void Accent_color_is_fixed_in_both_themes()
        {
            Assert.AreEqual("#0078D4", Theme("Light")["AccentFillColorDefaultBrush"]);
            Assert.AreEqual("#0078D4", Theme("Dark")["AccentFillColorDefaultBrush"]);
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

        private static void AssertRatio(double minimum, string foreground, string background, string what)
        {
            var ratio = Contrast.Ratio(foreground, background);
            Assert.IsTrue(ratio >= minimum,
                what + ": " + foreground + " on " + background + " is " + ratio.ToString("0.00", CultureInfo.InvariantCulture) +
                ", below " + minimum.ToString(CultureInfo.InvariantCulture));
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
