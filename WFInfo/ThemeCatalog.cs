using System;
using System.Drawing;

namespace WFInfo
{
    // Nonnegative values correspond to ThemeCatalog entries; add new themes before the sentinels.
    public enum WFtheme : int
    {
        VITRUVIAN,
        STALKER,
        BARUUK,
        CORPUS,
        FORTUNA,
        GRINEER,
        LOTUS,
        NIDUS,
        OROKIN,
        TENNO,
        HIGH_CONTRAST,
        LEGACY,
        EQUINOX,
        DARK_LOTUS,
        ZEPHYR,
        CONQUERA,
        DEADLOCK,
        LUNAR_RENEWAL,
        POM_2,
        DRIPPY,
        AUTO = -2,
        CUSTOM = -3
    }

    internal struct SignatureColor
    {
        public Color Color { get; }
        public double Weight { get; }

        public SignatureColor(Color color, double weight)
        {
            Color = color;
            Weight = weight;
        }
    }

    internal sealed class ThemeDefinition
    {
        private readonly Func<Color, Color, Color, bool> _isThemeText;

        public WFtheme Theme { get; }
        public Color Primary { get; }
        public Color Secondary { get; }
        public SignatureColor[] SignatureColors { get; }

        public ThemeDefinition(WFtheme theme, Color primary, Color secondary, SignatureColor[] signatureColors, Func<Color, Color, Color, bool> isThemeText)
        {
            Theme = theme;
            Primary = primary;
            Secondary = secondary;
            SignatureColors = signatureColors;
            _isThemeText = isThemeText;
        }

        public bool IsThemeText(Color color) => _isThemeText(color, Primary, Secondary);
    }

    /// <summary>Single source for theme palettes, detection signatures, and OCR filters.</summary>
    internal static class ThemeCatalog
    {
        // Keep one definition per nonnegative WFtheme value, in enum order.
        private static readonly ThemeDefinition[] Definitions = new ThemeDefinition[]
        {
            // VITRUVIAN
            new ThemeDefinition(WFtheme.VITRUVIAN, Color.FromArgb(190, 169, 102), Color.FromArgb(245, 227, 173),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(16, 0, 16), 0.049f), new SignatureColor(Color.FromArgb(16, 16, 0), 0.575f), new SignatureColor(Color.FromArgb(16, 16, 16), 0.263f),
                    new SignatureColor(Color.FromArgb(32, 16, 16), 0.224f), new SignatureColor(Color.FromArgb(64, 48, 32), 0.012f), new SignatureColor(Color.FromArgb(128, 112, 64), 0.052f),
                    new SignatureColor(Color.FromArgb(144, 128, 80), 0.367f), new SignatureColor(Color.FromArgb(160, 144, 80), 0.066f), new SignatureColor(Color.FromArgb(176, 160, 96), 0.637f),
                },
                (test, primary, secondary) => Math.Abs(test.GetHue() - primary.GetHue()) < 4 && test.GetSaturation() >= 0.25 && test.GetBrightness() >= 0.42),
            // STALKER
            new ThemeDefinition(WFtheme.STALKER, Color.FromArgb(153, 31, 35), Color.FromArgb(255, 61, 51),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(0, 0, 0), 0.021f), new SignatureColor(Color.FromArgb(16, 0, 0), 0.162f), new SignatureColor(Color.FromArgb(32, 0, 0), 0.527f),
                    new SignatureColor(Color.FromArgb(48, 0, 0), 0.289f), new SignatureColor(Color.FromArgb(64, 0, 16), 0.373f), new SignatureColor(Color.FromArgb(64, 16, 16), 0.072f),
                    new SignatureColor(Color.FromArgb(144, 16, 32), 0.535f), new SignatureColor(Color.FromArgb(240, 48, 48), 0.427f),
                },
                (test, primary, secondary) => ((Math.Abs(test.GetHue() - primary.GetHue()) < 4 && test.GetSaturation() >= 0.55) || (Math.Abs(test.GetHue() - secondary.GetHue()) < 4 && test.GetSaturation() >= 0.66)) && test.GetBrightness() >= 0.25),
            // BARUUK
            new ThemeDefinition(WFtheme.BARUUK, Color.FromArgb(238, 193, 105), Color.FromArgb(236, 211, 162),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(32, 32, 32), 0.181f), new SignatureColor(Color.FromArgb(48, 32, 32), 0.185f), new SignatureColor(Color.FromArgb(48, 48, 32), 0.234f),
                    new SignatureColor(Color.FromArgb(48, 48, 48), 0.274f), new SignatureColor(Color.FromArgb(64, 48, 48), 0.251f), new SignatureColor(Color.FromArgb(64, 64, 48), 0.235f),
                    new SignatureColor(Color.FromArgb(80, 64, 64), 0.398f), new SignatureColor(Color.FromArgb(80, 80, 64), 0.147f), new SignatureColor(Color.FromArgb(128, 96, 64), 0.316f),
                    new SignatureColor(Color.FromArgb(144, 128, 64), 0.292f), new SignatureColor(Color.FromArgb(160, 128, 80), 0.128f), new SignatureColor(Color.FromArgb(176, 144, 80), 0.092f),
                    new SignatureColor(Color.FromArgb(192, 160, 80), 0.186f), new SignatureColor(Color.FromArgb(224, 176, 96), 0.135f), new SignatureColor(Color.FromArgb(224, 192, 96), 0.462f),
                    new SignatureColor(Color.FromArgb(224, 208, 160), 0.170f),
                },
                (test, primary, secondary) => Math.Abs(test.GetHue() - primary.GetHue()) < 2 && test.GetSaturation() > 0.25 && test.GetBrightness() > 0.5),
            // CORPUS
            new ThemeDefinition(WFtheme.CORPUS, Color.FromArgb(35, 201, 245), Color.FromArgb(111, 229, 253),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(0, 32, 80), 0.255f), new SignatureColor(Color.FromArgb(0, 48, 80), 0.255f), new SignatureColor(Color.FromArgb(0, 48, 96), 0.203f),
                    new SignatureColor(Color.FromArgb(16, 64, 80), 0.219f), new SignatureColor(Color.FromArgb(16, 64, 96), 0.323f), new SignatureColor(Color.FromArgb(16, 64, 112), 0.339f),
                    new SignatureColor(Color.FromArgb(16, 80, 128), 0.241f), new SignatureColor(Color.FromArgb(16, 96, 112), 0.191f), new SignatureColor(Color.FromArgb(16, 112, 144), 0.217f),
                    new SignatureColor(Color.FromArgb(16, 128, 160), 0.217f), new SignatureColor(Color.FromArgb(16, 144, 176), 0.216f), new SignatureColor(Color.FromArgb(16, 144, 192), 0.191f),
                    new SignatureColor(Color.FromArgb(16, 160, 192), 0.274f), new SignatureColor(Color.FromArgb(32, 192, 224), 0.191f), new SignatureColor(Color.FromArgb(32, 192, 240), 0.329f),
                    new SignatureColor(Color.FromArgb(96, 224, 240), 0.263f),
                },
                (test, primary, secondary) => Math.Abs(test.GetHue() - primary.GetHue()) < 3 && test.GetBrightness() >= 0.42 && test.GetSaturation() >= 0.35),
            // FORTUNA
            new ThemeDefinition(WFtheme.FORTUNA, Color.FromArgb(57, 105, 192), Color.FromArgb(255, 115, 230),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(0, 0, 16), 0.051f), new SignatureColor(Color.FromArgb(0, 0, 32), 0.100f), new SignatureColor(Color.FromArgb(16, 0, 32), 0.309f),
                    new SignatureColor(Color.FromArgb(16, 0, 48), 0.222f), new SignatureColor(Color.FromArgb(16, 16, 64), 0.372f), new SignatureColor(Color.FromArgb(32, 48, 112), 0.128f),
                    new SignatureColor(Color.FromArgb(32, 64, 128), 0.142f), new SignatureColor(Color.FromArgb(32, 80, 144), 0.381f), new SignatureColor(Color.FromArgb(48, 80, 160), 0.274f),
                    new SignatureColor(Color.FromArgb(48, 96, 176), 0.327f), new SignatureColor(Color.FromArgb(48, 96, 192), 0.455f), new SignatureColor(Color.FromArgb(240, 112, 224), 0.365f),
                },
                (test, primary, secondary) => ((Math.Abs(test.GetHue() - primary.GetHue()) < 3 && test.GetBrightness() >= 0.35) || (Math.Abs(test.GetHue() - secondary.GetHue()) < 4 && test.GetBrightness() >= 0.15)) && test.GetSaturation() >= 0.20),
            // GRINEER
            new ThemeDefinition(WFtheme.GRINEER, Color.FromArgb(255, 189, 102), Color.FromArgb(255, 224, 153),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(0, 16, 0), 0.281f), new SignatureColor(Color.FromArgb(0, 32, 0), 0.357f), new SignatureColor(Color.FromArgb(32, 32, 16), 0.034f),
                    new SignatureColor(Color.FromArgb(32, 48, 16), 0.346f), new SignatureColor(Color.FromArgb(32, 48, 32), 0.030f), new SignatureColor(Color.FromArgb(48, 48, 16), 0.352f),
                    new SignatureColor(Color.FromArgb(64, 64, 32), 0.074f), new SignatureColor(Color.FromArgb(80, 64, 32), 0.185f), new SignatureColor(Color.FromArgb(96, 80, 32), 0.322f),
                    new SignatureColor(Color.FromArgb(112, 96, 48), 0.055f), new SignatureColor(Color.FromArgb(144, 112, 64), 0.017f), new SignatureColor(Color.FromArgb(160, 128, 64), 0.121f),
                    new SignatureColor(Color.FromArgb(176, 128, 64), 0.163f), new SignatureColor(Color.FromArgb(192, 144, 80), 0.160f), new SignatureColor(Color.FromArgb(240, 176, 96), 0.453f),
                    new SignatureColor(Color.FromArgb(240, 224, 144), 0.360f),
                },
                (test, primary, secondary) => (Math.Abs(test.GetHue() - primary.GetHue()) < 5 && test.GetBrightness() > 0.5) || (Math.Abs(test.GetHue() - secondary.GetHue()) < 6 && test.GetBrightness() > 0.55)),
            // LOTUS
            new ThemeDefinition(WFtheme.LOTUS, Color.FromArgb(36, 184, 242), Color.FromArgb(255, 241, 191),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(32, 32, 80), 0.316f), new SignatureColor(Color.FromArgb(32, 48, 80), 0.148f), new SignatureColor(Color.FromArgb(32, 96, 144), 0.257f),
                    new SignatureColor(Color.FromArgb(32, 112, 160), 0.215f), new SignatureColor(Color.FromArgb(32, 128, 176), 0.215f), new SignatureColor(Color.FromArgb(32, 128, 192), 0.186f),
                    new SignatureColor(Color.FromArgb(32, 144, 192), 0.204f), new SignatureColor(Color.FromArgb(32, 144, 208), 0.253f), new SignatureColor(Color.FromArgb(32, 176, 240), 0.305f),
                    new SignatureColor(Color.FromArgb(48, 32, 80), 0.277f), new SignatureColor(Color.FromArgb(48, 48, 80), 0.131f), new SignatureColor(Color.FromArgb(48, 48, 96), 0.393f),
                    new SignatureColor(Color.FromArgb(48, 64, 112), 0.226f), new SignatureColor(Color.FromArgb(64, 32, 80), 0.191f), new SignatureColor(Color.FromArgb(64, 48, 80), 0.302f),
                    new SignatureColor(Color.FromArgb(240, 240, 176), 0.243f),
                },
                (test, primary, secondary) => (Math.Abs(test.GetHue() - primary.GetHue()) < 5 && test.GetSaturation() >= 0.65 && Math.Abs(test.GetBrightness() - primary.GetBrightness()) <= 0.1) || (Math.Abs(test.GetHue() - secondary.GetHue()) < 15 && test.GetBrightness() >= 0.65)),
            // NIDUS
            new ThemeDefinition(WFtheme.NIDUS, Color.FromArgb(140, 38, 92), Color.FromArgb(245, 73, 93),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(128, 32, 80), 0.296f), new SignatureColor(Color.FromArgb(144, 48, 96), 0.181f), new SignatureColor(Color.FromArgb(160, 80, 112), 0.250f),
                    new SignatureColor(Color.FromArgb(160, 96, 128), 0.197f), new SignatureColor(Color.FromArgb(176, 112, 128), 0.195f), new SignatureColor(Color.FromArgb(192, 144, 160), 0.203f),
                    new SignatureColor(Color.FromArgb(192, 192, 176), 0.172f), new SignatureColor(Color.FromArgb(208, 192, 176), 0.282f), new SignatureColor(Color.FromArgb(208, 208, 192), 0.231f),
                    new SignatureColor(Color.FromArgb(224, 192, 176), 0.186f), new SignatureColor(Color.FromArgb(224, 208, 192), 0.281f), new SignatureColor(Color.FromArgb(224, 224, 192), 0.285f),
                    new SignatureColor(Color.FromArgb(224, 224, 208), 0.347f), new SignatureColor(Color.FromArgb(240, 64, 80), 0.236f), new SignatureColor(Color.FromArgb(240, 224, 208), 0.204f),
                    new SignatureColor(Color.FromArgb(240, 240, 208), 0.351f),
                },
                (test, primary, secondary) => (Math.Abs(test.GetHue() - (primary.GetHue() + 6)) < 8 && test.GetSaturation() >= 0.30) || (Math.Abs(test.GetHue() - secondary.GetHue()) < 15 && test.GetSaturation() >= 0.55)),
            // OROKIN
            new ThemeDefinition(WFtheme.OROKIN, Color.FromArgb(20, 41, 29), Color.FromArgb(178, 125, 5),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(16, 32, 16), 0.130f), new SignatureColor(Color.FromArgb(64, 80, 64), 0.170f), new SignatureColor(Color.FromArgb(128, 144, 128), 0.271f),
                    new SignatureColor(Color.FromArgb(160, 160, 160), 0.143f), new SignatureColor(Color.FromArgb(160, 176, 160), 0.346f), new SignatureColor(Color.FromArgb(160, 176, 176), 0.108f),
                    new SignatureColor(Color.FromArgb(176, 112, 0), 0.407f), new SignatureColor(Color.FromArgb(176, 192, 176), 0.394f), new SignatureColor(Color.FromArgb(192, 192, 192), 0.222f),
                    new SignatureColor(Color.FromArgb(192, 208, 192), 0.167f), new SignatureColor(Color.FromArgb(208, 208, 208), 0.134f), new SignatureColor(Color.FromArgb(208, 224, 224), 0.109f),
                    new SignatureColor(Color.FromArgb(224, 224, 224), 0.241f), new SignatureColor(Color.FromArgb(224, 224, 240), 0.150f), new SignatureColor(Color.FromArgb(224, 240, 224), 0.308f),
                    new SignatureColor(Color.FromArgb(224, 240, 240), 0.354f),
                },
                (test, primary, secondary) => (Math.Abs(test.GetHue() - primary.GetHue()) < 5 && test.GetBrightness() <= 0.42 && test.GetSaturation() >= 0.1) || (Math.Abs(test.GetHue() - secondary.GetHue()) < 5 && test.GetBrightness() <= 0.5 && test.GetBrightness() >= 0.25 && test.GetSaturation() >= 0.25)),
            // TENNO
            new ThemeDefinition(WFtheme.TENNO, Color.FromArgb(9, 78, 106), Color.FromArgb(6, 106, 74),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(0, 96, 64), 0.253f), new SignatureColor(Color.FromArgb(48, 96, 128), 0.263f), new SignatureColor(Color.FromArgb(64, 112, 144), 0.193f),
                    new SignatureColor(Color.FromArgb(64, 128, 144), 0.186f), new SignatureColor(Color.FromArgb(80, 128, 144), 0.216f), new SignatureColor(Color.FromArgb(112, 160, 160), 0.213f),
                    new SignatureColor(Color.FromArgb(128, 176, 176), 0.216f), new SignatureColor(Color.FromArgb(144, 176, 176), 0.260f), new SignatureColor(Color.FromArgb(144, 176, 192), 0.187f),
                    new SignatureColor(Color.FromArgb(144, 192, 192), 0.187f), new SignatureColor(Color.FromArgb(160, 192, 192), 0.282f), new SignatureColor(Color.FromArgb(176, 192, 208), 0.243f),
                    new SignatureColor(Color.FromArgb(176, 208, 208), 0.376f), new SignatureColor(Color.FromArgb(192, 208, 224), 0.330f), new SignatureColor(Color.FromArgb(192, 224, 208), 0.212f),
                    new SignatureColor(Color.FromArgb(192, 224, 224), 0.292f),
                },
                (test, primary, secondary) => (Math.Abs(test.GetHue() - primary.GetHue()) < 3 || Math.Abs(test.GetHue() - secondary.GetHue()) < 2) && test.GetSaturation() >= 0.38 && test.GetBrightness() <= 0.55),
            // HIGH_CONTRAST, including the alternate dark-blue background variant.
            new ThemeDefinition(WFtheme.HIGH_CONTRAST, Color.FromArgb(102, 176, 255), Color.FromArgb(255, 255, 0),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(0, 16, 32), 0.006f), new SignatureColor(Color.FromArgb(16, 32, 48), 0.400f), new SignatureColor(Color.FromArgb(32, 80, 128), 0.006f),
                    new SignatureColor(Color.FromArgb(48, 80, 128), 0.049f), new SignatureColor(Color.FromArgb(48, 96, 144), 0.282f), new SignatureColor(Color.FromArgb(48, 96, 160), 0.268f),
                    new SignatureColor(Color.FromArgb(64, 112, 176), 0.299f), new SignatureColor(Color.FromArgb(64, 128, 192), 0.280f), new SignatureColor(Color.FromArgb(80, 144, 208), 0.357f),
                    new SignatureColor(Color.FromArgb(96, 160, 240), 0.297f), new SignatureColor(Color.FromArgb(96, 176, 240), 0.430f), new SignatureColor(Color.FromArgb(240, 240, 0), 0.343f),
                },
                (test, primary, secondary) => (Math.Abs(test.GetHue() - primary.GetHue()) < 3 || Math.Abs(test.GetHue() - secondary.GetHue()) < 2) && test.GetSaturation() >= 0.49 && test.GetBrightness() >= 0.35),
            // LEGACY
            new ThemeDefinition(WFtheme.LEGACY, Color.FromArgb(255, 255, 255), Color.FromArgb(232, 213, 93),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(16, 48, 48), 0.174f), new SignatureColor(Color.FromArgb(16, 48, 64), 0.160f), new SignatureColor(Color.FromArgb(32, 48, 64), 0.250f),
                    new SignatureColor(Color.FromArgb(32, 64, 64), 0.418f), new SignatureColor(Color.FromArgb(32, 64, 80), 0.450f), new SignatureColor(Color.FromArgb(48, 64, 80), 0.068f),
                    new SignatureColor(Color.FromArgb(48, 80, 80), 0.435f), new SignatureColor(Color.FromArgb(48, 80, 96), 0.252f), new SignatureColor(Color.FromArgb(64, 80, 96), 0.015f),
                    new SignatureColor(Color.FromArgb(64, 96, 96), 0.221f), new SignatureColor(Color.FromArgb(80, 96, 96), 0.046f), new SignatureColor(Color.FromArgb(80, 96, 112), 0.086f),
                    new SignatureColor(Color.FromArgb(80, 112, 112), 0.260f), new SignatureColor(Color.FromArgb(96, 112, 112), 0.015f), new SignatureColor(Color.FromArgb(112, 128, 144), 0.131f),
                    new SignatureColor(Color.FromArgb(224, 208, 80), 0.322f),
                },
                (test, primary, secondary) => test.GetBrightness() >= 0.65 || (Math.Abs(test.GetHue() - secondary.GetHue()) < 6 && test.GetBrightness() >= 0.5 && test.GetSaturation() >= 0.5)),
            // EQUINOX, including the dark alternate background variant.
            new ThemeDefinition(WFtheme.EQUINOX, Color.FromArgb(158, 159, 167), Color.FromArgb(232, 227, 227),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(32, 16, 32), 0.345f), new SignatureColor(Color.FromArgb(16, 16, 16), 0.180f), new SignatureColor(Color.FromArgb(80, 64, 80), 0.632f),
                    new SignatureColor(Color.FromArgb(80, 80, 80), 0.233f), new SignatureColor(Color.FromArgb(96, 80, 96), 0.217f), new SignatureColor(Color.FromArgb(96, 96, 96), 0.179f),
                    new SignatureColor(Color.FromArgb(96, 96, 112), 0.116f), new SignatureColor(Color.FromArgb(112, 112, 112), 0.207f), new SignatureColor(Color.FromArgb(128, 112, 128), 0.330f),
                    new SignatureColor(Color.FromArgb(128, 128, 128), 0.008f), new SignatureColor(Color.FromArgb(144, 144, 160), 0.390f),
                },
                (test, primary, secondary) => test.GetSaturation() <= 0.2 && test.GetBrightness() >= 0.55),
            // DARK_LOTUS
            new ThemeDefinition(WFtheme.DARK_LOTUS, Color.FromArgb(140, 119, 147), Color.FromArgb(200, 169, 237),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(16, 0, 64), 0.285f), new SignatureColor(Color.FromArgb(32, 0, 64), 0.307f), new SignatureColor(Color.FromArgb(32, 0, 80), 0.377f),
                    new SignatureColor(Color.FromArgb(32, 0, 96), 0.294f), new SignatureColor(Color.FromArgb(48, 0, 80), 0.239f), new SignatureColor(Color.FromArgb(48, 0, 96), 0.328f),
                    new SignatureColor(Color.FromArgb(48, 0, 112), 0.217f), new SignatureColor(Color.FromArgb(48, 16, 80), 0.235f), new SignatureColor(Color.FromArgb(48, 16, 96), 0.230f),
                    new SignatureColor(Color.FromArgb(64, 0, 112), 0.246f), new SignatureColor(Color.FromArgb(64, 16, 96), 0.173f), new SignatureColor(Color.FromArgb(96, 64, 112), 0.176f),
                    new SignatureColor(Color.FromArgb(112, 80, 128), 0.173f), new SignatureColor(Color.FromArgb(112, 96, 128), 0.214f), new SignatureColor(Color.FromArgb(128, 112, 144), 0.190f),
                    new SignatureColor(Color.FromArgb(192, 160, 224), 0.206f),
                },
                (test, primary, secondary) => (Math.Abs(test.GetHue() - primary.GetHue()) < 15 && test.GetBrightness() >= 0.35 && test.GetBrightness() <= 0.55 && test.GetBrightness() >= 0.40 && test.GetSaturation() <= 0.20 && test.GetSaturation() >= 0.05) || (Math.Abs(test.GetHue() - secondary.GetHue()) < 4 && test.GetBrightness() >= 0.60 && test.GetSaturation() >= 0.30 && test.GetSaturation() <= 0.70)),
            // ZEPHYR
            new ThemeDefinition(WFtheme.ZEPHYR, Color.FromArgb(253, 132, 2), Color.FromArgb(255, 53, 0),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(16, 16, 32), 0.108f), new SignatureColor(Color.FromArgb(48, 32, 16), 0.175f), new SignatureColor(Color.FromArgb(64, 32, 16), 0.296f),
                    new SignatureColor(Color.FromArgb(64, 48, 16), 0.175f), new SignatureColor(Color.FromArgb(80, 48, 16), 0.268f), new SignatureColor(Color.FromArgb(96, 48, 16), 0.264f),
                    new SignatureColor(Color.FromArgb(96, 64, 16), 0.277f), new SignatureColor(Color.FromArgb(112, 64, 16), 0.230f), new SignatureColor(Color.FromArgb(128, 64, 16), 0.227f),
                    new SignatureColor(Color.FromArgb(144, 80, 16), 0.222f), new SignatureColor(Color.FromArgb(160, 80, 0), 0.238f), new SignatureColor(Color.FromArgb(176, 96, 0), 0.240f),
                    new SignatureColor(Color.FromArgb(192, 96, 0), 0.304f), new SignatureColor(Color.FromArgb(208, 112, 0), 0.212f), new SignatureColor(Color.FromArgb(240, 48, 0), 0.290f),
                    new SignatureColor(Color.FromArgb(240, 128, 0), 0.363f),
                },
                (test, primary, secondary) => ((Math.Abs(test.GetHue() - primary.GetHue()) < 4 && test.GetSaturation() >= 0.55) || (Math.Abs(test.GetHue() - secondary.GetHue()) < 4 && test.GetSaturation() >= 0.66)) && test.GetBrightness() >= 0.25),
            // CONQUERA
            new ThemeDefinition(WFtheme.CONQUERA, Color.FromArgb(200, 100, 200), Color.FromArgb(255, 215, 0),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(160, 32, 160), 0.258f), new SignatureColor(Color.FromArgb(160, 48, 160), 0.314f), new SignatureColor(Color.FromArgb(160, 48, 176), 0.339f),
                    new SignatureColor(Color.FromArgb(160, 64, 176), 0.188f), new SignatureColor(Color.FromArgb(176, 48, 176), 0.362f), new SignatureColor(Color.FromArgb(176, 48, 192), 0.269f),
                    new SignatureColor(Color.FromArgb(176, 64, 176), 0.275f), new SignatureColor(Color.FromArgb(176, 64, 192), 0.284f), new SignatureColor(Color.FromArgb(176, 80, 176), 0.208f),
                    new SignatureColor(Color.FromArgb(176, 80, 192), 0.219f), new SignatureColor(Color.FromArgb(176, 96, 192), 0.199f), new SignatureColor(Color.FromArgb(192, 96, 192), 0.216f),
                    new SignatureColor(Color.FromArgb(192, 112, 192), 0.186f), new SignatureColor(Color.FromArgb(192, 128, 208), 0.200f), new SignatureColor(Color.FromArgb(224, 208, 240), 0.187f),
                    new SignatureColor(Color.FromArgb(240, 208, 240), 0.196f),
                },
                (test, primary, secondary) => (Math.Abs(test.GetHue() - primary.GetHue()) < 25 && test.GetSaturation() >= 0.20 && test.GetBrightness() >= 0.15 && test.GetBrightness() <= 0.65) || (test.GetSaturation() <= 0.25 && test.GetBrightness() >= 0.55)),
            // DEADLOCK
            new ThemeDefinition(WFtheme.DEADLOCK, Color.FromArgb(25, 35, 60), Color.FromArgb(255, 255, 255),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(16, 16, 48), 0.247f), new SignatureColor(Color.FromArgb(16, 32, 48), 0.346f), new SignatureColor(Color.FromArgb(48, 64, 64), 0.107f),
                    new SignatureColor(Color.FromArgb(64, 64, 80), 0.261f), new SignatureColor(Color.FromArgb(64, 64, 96), 0.211f), new SignatureColor(Color.FromArgb(80, 80, 96), 0.047f),
                    new SignatureColor(Color.FromArgb(96, 112, 128), 0.058f), new SignatureColor(Color.FromArgb(112, 112, 128), 0.105f), new SignatureColor(Color.FromArgb(128, 128, 144), 0.073f),
                    new SignatureColor(Color.FromArgb(176, 176, 192), 0.069f), new SignatureColor(Color.FromArgb(224, 208, 96), 0.818f),
                },
                (test, primary, secondary) => test.GetSaturation() <= 0.08 && test.GetBrightness() >= 0.80),
            // LUNAR_RENEWAL
            new ThemeDefinition(WFtheme.LUNAR_RENEWAL, Color.FromArgb(160, 40, 40), Color.FromArgb(255, 200, 100),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(80, 0, 0), 0.396f), new SignatureColor(Color.FromArgb(80, 0, 16), 0.314f), new SignatureColor(Color.FromArgb(96, 0, 0), 0.378f),
                    new SignatureColor(Color.FromArgb(96, 0, 16), 0.339f), new SignatureColor(Color.FromArgb(96, 16, 0), 0.284f), new SignatureColor(Color.FromArgb(96, 16, 16), 0.173f),
                    new SignatureColor(Color.FromArgb(96, 32, 32), 0.206f), new SignatureColor(Color.FromArgb(112, 16, 0), 0.177f), new SignatureColor(Color.FromArgb(112, 32, 32), 0.203f),
                    new SignatureColor(Color.FromArgb(112, 48, 48), 0.256f), new SignatureColor(Color.FromArgb(128, 48, 48), 0.192f), new SignatureColor(Color.FromArgb(128, 80, 80), 0.202f),
                    new SignatureColor(Color.FromArgb(144, 80, 80), 0.173f), new SignatureColor(Color.FromArgb(160, 112, 112), 0.180f), new SignatureColor(Color.FromArgb(160, 128, 128), 0.181f),
                    new SignatureColor(Color.FromArgb(192, 176, 80), 0.152f),
                },
                (test, primary, secondary) => test.GetSaturation() <= 0.15 && test.GetBrightness() >= 0.85),
            // POM_2
            new ThemeDefinition(WFtheme.POM_2, Color.FromArgb(105, 185, 140), Color.FromArgb(100, 255, 100),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(0, 32, 32), 0.252f), new SignatureColor(Color.FromArgb(0, 48, 16), 0.336f), new SignatureColor(Color.FromArgb(0, 48, 32), 0.365f),
                    new SignatureColor(Color.FromArgb(0, 64, 32), 0.219f), new SignatureColor(Color.FromArgb(0, 192, 32), 0.227f), new SignatureColor(Color.FromArgb(16, 64, 32), 0.305f),
                    new SignatureColor(Color.FromArgb(16, 64, 48), 0.266f), new SignatureColor(Color.FromArgb(16, 80, 48), 0.203f), new SignatureColor(Color.FromArgb(32, 80, 48), 0.238f),
                    new SignatureColor(Color.FromArgb(32, 96, 64), 0.184f), new SignatureColor(Color.FromArgb(48, 96, 64), 0.228f), new SignatureColor(Color.FromArgb(48, 112, 64), 0.199f),
                    new SignatureColor(Color.FromArgb(64, 128, 80), 0.185f), new SignatureColor(Color.FromArgb(80, 160, 96), 0.182f), new SignatureColor(Color.FromArgb(96, 176, 112), 0.237f),
                    new SignatureColor(Color.FromArgb(128, 224, 144), 0.283f),
                },
                (test, primary, secondary) => Math.Abs(test.GetHue() - secondary.GetHue()) < 30 && test.GetSaturation() >= 0.25 && test.GetBrightness() >= 0.55),
            // DRIPPY
            new ThemeDefinition(WFtheme.DRIPPY, Color.FromArgb(224, 80, 80), Color.FromArgb(240, 144, 144),
                new SignatureColor[]
                {
                    new SignatureColor(Color.FromArgb(0, 16, 64), 0.236f), new SignatureColor(Color.FromArgb(16, 32, 80), 0.104f), new SignatureColor(Color.FromArgb(48, 32, 48), 0.041f),
                    new SignatureColor(Color.FromArgb(48, 32, 64), 0.251f), new SignatureColor(Color.FromArgb(48, 48, 64), 0.017f), new SignatureColor(Color.FromArgb(64, 32, 64), 0.316f),
                    new SignatureColor(Color.FromArgb(64, 48, 64), 0.057f), new SignatureColor(Color.FromArgb(80, 48, 64), 0.279f), new SignatureColor(Color.FromArgb(96, 48, 64), 0.343f),
                    new SignatureColor(Color.FromArgb(144, 64, 80), 0.259f), new SignatureColor(Color.FromArgb(160, 64, 80), 0.284f), new SignatureColor(Color.FromArgb(176, 80, 80), 0.340f),
                    new SignatureColor(Color.FromArgb(192, 80, 80), 0.254f), new SignatureColor(Color.FromArgb(208, 80, 80), 0.254f), new SignatureColor(Color.FromArgb(224, 80, 80), 0.410f),
                    new SignatureColor(Color.FromArgb(240, 144, 144), 0.099f),
                },
                (test, primary, secondary) => HueDistance(test, primary) < 8 && test.GetSaturation() >= 0.35 && test.GetBrightness() >= 0.35),
        };

        public static int Count => Definitions.Length;

        static ThemeCatalog()
        {
            int themeCount = 0;
            foreach (WFtheme theme in Enum.GetValues(typeof(WFtheme)))
            {
                if ((int)theme >= 0)
                    themeCount++;
            }

            if (themeCount != Definitions.Length)
                throw new InvalidOperationException("Theme catalog does not cover every WFtheme value.");

            for (int i = 0; i < Definitions.Length; i++)
            {
                if ((int)Definitions[i].Theme != i)
                    throw new InvalidOperationException($"Theme catalog order mismatch at index {i}: {Definitions[i].Theme}.");
            }
        }

        public static ThemeDefinition GetAt(int index) => Definitions[index];

        private static double HueDistance(Color left, Color right)
        {
            double distance = Math.Abs(left.GetHue() - right.GetHue());
            return Math.Min(distance, 360 - distance);
        }
    }
}
