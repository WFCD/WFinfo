using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Tesseract;
using WFInfo.Services.HDRDetection;
using WFInfo.Services.Screenshot;
using WFInfo.Services.WindowInfo;
using WFInfo.Services.WarframeProcess;
using WFInfo.Settings;
using WFInfo.LanguageProcessing;
using Brushes = System.Drawing.Brushes;
using Clipboard = System.Windows.Forms.Clipboard;
using Color = System.Drawing.Color;
using Pen = System.Drawing.Pen;
using Point = System.Drawing.Point;
using Rect = Tesseract.Rect;

namespace WFInfo
{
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
        AUTO = -2,
        CUSTOM = -3

    }

    class OCR
    {
        private static readonly string applicationDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\WFInfo";

        #region variabels and sizzle

        private struct ThemeInfo
        {
            public Color Primary;
            public Color Secondary;
            public Color ProbeTop;
            public Color ProbeBot;
        }

        private struct SignatureColor
        {
            public Color Color;
            public double Weight;

            public SignatureColor(Color color, double weight)
            {
                Color = color;
                Weight = weight;
            }
        }

        private struct ThemeSignature
        {
            public SignatureColor[] Colors;

            public ThemeSignature(SignatureColor[] colors)
            {
                Colors = colors;
            }
        }

        private static readonly ThemeInfo[] AllThemes = new ThemeInfo[]
        {
            new ThemeInfo { Primary = Color.FromArgb(190, 169, 102), Secondary = Color.FromArgb(245, 227, 173), ProbeTop = Color.FromArgb(189, 168, 101), ProbeBot = Color.FromArgb( 26,  22,  24) },
            new ThemeInfo { Primary = Color.FromArgb(153,  31,  35), Secondary = Color.FromArgb(255,  61,  51), ProbeTop = Color.FromArgb(152,  31,  35), ProbeBot = Color.FromArgb( 17,   4,   4) },
            new ThemeInfo { Primary = Color.FromArgb(238, 193, 105), Secondary = Color.FromArgb(236, 211, 162), ProbeTop = Color.FromArgb(237, 192, 104), ProbeBot = Color.FromArgb( 60,  55,  43) },
            new ThemeInfo { Primary = Color.FromArgb( 35, 201, 245), Secondary = Color.FromArgb(111, 229, 253), ProbeTop = Color.FromArgb( 35, 200, 244), ProbeBot = Color.FromArgb(  7,  39,  63) },
            new ThemeInfo { Primary = Color.FromArgb( 57, 105, 192), Secondary = Color.FromArgb(255, 115, 230), ProbeTop = Color.FromArgb( 57, 105, 191), ProbeBot = Color.FromArgb(  7,   9,  34) },
            new ThemeInfo { Primary = Color.FromArgb(255, 189, 102), Secondary = Color.FromArgb(255, 224, 153), ProbeTop = Color.FromArgb(254, 188, 101), ProbeBot = Color.FromArgb( 18,  27,  16) },
            new ThemeInfo { Primary = Color.FromArgb( 36, 184, 242), Secondary = Color.FromArgb(255, 241, 191), ProbeTop = Color.FromArgb( 36, 183, 241), ProbeBot = Color.FromArgb( 39,  53,  96) },
            new ThemeInfo { Primary = Color.FromArgb(140,  38,  92), Secondary = Color.FromArgb(245,  73,  93), ProbeTop = Color.FromArgb(139,  38,  91), ProbeBot = Color.FromArgb(220, 211, 197) },
            new ThemeInfo { Primary = Color.FromArgb( 20,  41,  29), Secondary = Color.FromArgb(178, 125,   5), ProbeTop = Color.FromArgb( 20,  41,  29), ProbeBot = Color.FromArgb(203, 209, 208) },
            new ThemeInfo { Primary = Color.FromArgb(  9,  78, 106), Secondary = Color.FromArgb(  6, 106,  74), ProbeTop = Color.FromArgb(  9,  78, 105), ProbeBot = Color.FromArgb(183, 204, 207) },
            new ThemeInfo { Primary = Color.FromArgb(102, 176, 255), Secondary = Color.FromArgb(255, 255,   0), ProbeTop = Color.FromArgb(101, 175, 254), ProbeBot = Color.FromArgb( 15,  31,  61) },
            new ThemeInfo { Primary = Color.FromArgb(255, 255, 255), Secondary = Color.FromArgb(232, 213,  93), ProbeTop = Color.FromArgb(254, 254, 254), ProbeBot = Color.FromArgb( 35,  60,  70) },
            new ThemeInfo { Primary = Color.FromArgb(158, 159, 167), Secondary = Color.FromArgb(232, 227, 227), ProbeTop = Color.FromArgb(157, 159, 166), ProbeBot = Color.FromArgb( 19,  12,  21) },
            new ThemeInfo { Primary = Color.FromArgb(140, 119, 147), Secondary = Color.FromArgb(200, 169, 237), ProbeTop = Color.FromArgb(139, 119, 146), ProbeBot = Color.FromArgb( 41,  11,  85) },
            new ThemeInfo { Primary = Color.FromArgb(253, 132,   2), Secondary = Color.FromArgb(255,  53,   0), ProbeTop = Color.FromArgb(252, 132,   2), ProbeBot = Color.FromArgb( 27,  26,  27) },
            new ThemeInfo { Primary = Color.FromArgb(200, 100, 200), Secondary = Color.FromArgb(255, 215,   0), ProbeTop = Color.FromArgb(254, 254, 254), ProbeBot = Color.FromArgb(177,  66, 182) },
            new ThemeInfo { Primary = Color.FromArgb( 25,  35,  60), Secondary = Color.FromArgb(255, 255, 255), ProbeTop = Color.FromArgb(254, 254, 254), ProbeBot = Color.FromArgb( 30,  40,  62) },
            new ThemeInfo { Primary = Color.FromArgb(160,  40,  40), Secondary = Color.FromArgb(255, 200, 100), ProbeTop = Color.FromArgb(254, 254, 254), ProbeBot = Color.FromArgb(101,  28,  29) },
            new ThemeInfo { Primary = Color.FromArgb(105, 185, 140), Secondary = Color.FromArgb(100, 255, 100), ProbeTop = Color.FromArgb(129, 223, 150), ProbeBot = Color.FromArgb( 11,  47,  31) },
        };

        public static readonly Color[] ThemePrimary = AllThemes.Select(t => t.Primary).ToArray();
        public static readonly Color[] ThemeSecondary = AllThemes.Select(t => t.Secondary).ToArray();

        // Per-theme colour signatures measured from reference screenshots (top 3840x400 @ 4K).
        // Each entry is a quantised (4 bits/channel) colour and its L2-normalised TF-IDF weight.
        // Detection scores an image by sum(weight * sqrt(frequency)). Presence-based scoring is
        // deliberately insensitive to how much of the screen a colour covers, so a shared
        // background cannot drown out the theme accents.
        private static readonly ThemeSignature[] ThemeSignatures = new ThemeSignature[]
        {
            // VITRUVIAN
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(16, 0, 16), 0.049f), new SignatureColor(Color.FromArgb(16, 16, 0), 0.575f), new SignatureColor(Color.FromArgb(16, 16, 16), 0.263f),
                new SignatureColor(Color.FromArgb(32, 16, 16), 0.224f), new SignatureColor(Color.FromArgb(64, 48, 32), 0.012f), new SignatureColor(Color.FromArgb(128, 112, 64), 0.052f),
                new SignatureColor(Color.FromArgb(144, 128, 80), 0.367f), new SignatureColor(Color.FromArgb(160, 144, 80), 0.066f), new SignatureColor(Color.FromArgb(176, 160, 96), 0.637f),
            }),
            // STALKER
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(0, 0, 0), 0.021f), new SignatureColor(Color.FromArgb(16, 0, 0), 0.162f), new SignatureColor(Color.FromArgb(32, 0, 0), 0.527f),
                new SignatureColor(Color.FromArgb(48, 0, 0), 0.289f), new SignatureColor(Color.FromArgb(64, 0, 16), 0.373f), new SignatureColor(Color.FromArgb(64, 16, 16), 0.072f),
                new SignatureColor(Color.FromArgb(144, 16, 32), 0.535f), new SignatureColor(Color.FromArgb(240, 48, 48), 0.427f),
            }),
            // BARUUK
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(32, 32, 32), 0.181f), new SignatureColor(Color.FromArgb(48, 32, 32), 0.185f), new SignatureColor(Color.FromArgb(48, 48, 32), 0.234f),
                new SignatureColor(Color.FromArgb(48, 48, 48), 0.274f), new SignatureColor(Color.FromArgb(64, 48, 48), 0.251f), new SignatureColor(Color.FromArgb(64, 64, 48), 0.235f),
                new SignatureColor(Color.FromArgb(80, 64, 64), 0.398f), new SignatureColor(Color.FromArgb(80, 80, 64), 0.147f), new SignatureColor(Color.FromArgb(128, 96, 64), 0.316f),
                new SignatureColor(Color.FromArgb(144, 128, 64), 0.292f), new SignatureColor(Color.FromArgb(160, 128, 80), 0.127f), new SignatureColor(Color.FromArgb(176, 144, 80), 0.092f),
                new SignatureColor(Color.FromArgb(192, 160, 80), 0.186f), new SignatureColor(Color.FromArgb(224, 176, 96), 0.135f), new SignatureColor(Color.FromArgb(224, 192, 96), 0.462f),
                new SignatureColor(Color.FromArgb(224, 208, 160), 0.170f),
            }),
            // CORPUS
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(0, 32, 48), 0.279f), new SignatureColor(Color.FromArgb(0, 32, 64), 0.284f), new SignatureColor(Color.FromArgb(0, 32, 80), 0.347f),
                new SignatureColor(Color.FromArgb(0, 48, 80), 0.233f), new SignatureColor(Color.FromArgb(0, 48, 96), 0.186f), new SignatureColor(Color.FromArgb(16, 64, 80), 0.200f),
                new SignatureColor(Color.FromArgb(16, 64, 96), 0.296f), new SignatureColor(Color.FromArgb(16, 64, 112), 0.310f), new SignatureColor(Color.FromArgb(16, 80, 128), 0.221f),
                new SignatureColor(Color.FromArgb(16, 112, 144), 0.199f), new SignatureColor(Color.FromArgb(16, 128, 160), 0.198f), new SignatureColor(Color.FromArgb(16, 144, 176), 0.197f),
                new SignatureColor(Color.FromArgb(16, 144, 192), 0.175f), new SignatureColor(Color.FromArgb(16, 160, 192), 0.251f), new SignatureColor(Color.FromArgb(32, 192, 240), 0.301f),
                new SignatureColor(Color.FromArgb(96, 224, 240), 0.240f),
            }),
            // FORTUNA
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(0, 0, 16), 0.051f), new SignatureColor(Color.FromArgb(0, 0, 32), 0.100f), new SignatureColor(Color.FromArgb(16, 0, 32), 0.309f),
                new SignatureColor(Color.FromArgb(16, 0, 48), 0.222f), new SignatureColor(Color.FromArgb(16, 16, 64), 0.372f), new SignatureColor(Color.FromArgb(16, 32, 80), 0.023f),
                new SignatureColor(Color.FromArgb(32, 48, 112), 0.128f), new SignatureColor(Color.FromArgb(32, 64, 128), 0.142f), new SignatureColor(Color.FromArgb(32, 80, 144), 0.381f),
                new SignatureColor(Color.FromArgb(48, 80, 160), 0.274f), new SignatureColor(Color.FromArgb(48, 96, 176), 0.327f), new SignatureColor(Color.FromArgb(48, 96, 192), 0.455f),
                new SignatureColor(Color.FromArgb(240, 112, 224), 0.365f),
            }),
            // GRINEER
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(0, 16, 0), 0.281f), new SignatureColor(Color.FromArgb(0, 32, 0), 0.357f), new SignatureColor(Color.FromArgb(32, 32, 16), 0.034f),
                new SignatureColor(Color.FromArgb(32, 48, 16), 0.346f), new SignatureColor(Color.FromArgb(32, 48, 32), 0.030f), new SignatureColor(Color.FromArgb(48, 48, 16), 0.352f),
                new SignatureColor(Color.FromArgb(64, 64, 32), 0.074f), new SignatureColor(Color.FromArgb(80, 64, 32), 0.185f), new SignatureColor(Color.FromArgb(96, 80, 32), 0.322f),
                new SignatureColor(Color.FromArgb(112, 96, 48), 0.055f), new SignatureColor(Color.FromArgb(144, 112, 64), 0.017f), new SignatureColor(Color.FromArgb(160, 128, 64), 0.121f),
                new SignatureColor(Color.FromArgb(176, 128, 64), 0.163f), new SignatureColor(Color.FromArgb(192, 144, 80), 0.160f), new SignatureColor(Color.FromArgb(240, 176, 96), 0.453f),
                new SignatureColor(Color.FromArgb(240, 224, 144), 0.360f),
            }),
            // LOTUS
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(32, 32, 80), 0.316f), new SignatureColor(Color.FromArgb(32, 48, 80), 0.148f), new SignatureColor(Color.FromArgb(32, 96, 144), 0.257f),
                new SignatureColor(Color.FromArgb(32, 112, 160), 0.215f), new SignatureColor(Color.FromArgb(32, 128, 176), 0.215f), new SignatureColor(Color.FromArgb(32, 128, 192), 0.186f),
                new SignatureColor(Color.FromArgb(32, 144, 192), 0.204f), new SignatureColor(Color.FromArgb(32, 144, 208), 0.253f), new SignatureColor(Color.FromArgb(32, 176, 240), 0.305f),
                new SignatureColor(Color.FromArgb(48, 32, 80), 0.277f), new SignatureColor(Color.FromArgb(48, 48, 80), 0.131f), new SignatureColor(Color.FromArgb(48, 48, 96), 0.393f),
                new SignatureColor(Color.FromArgb(48, 64, 112), 0.226f), new SignatureColor(Color.FromArgb(64, 32, 80), 0.191f), new SignatureColor(Color.FromArgb(64, 48, 80), 0.302f),
                new SignatureColor(Color.FromArgb(240, 240, 176), 0.243f),
            }),
            // NIDUS
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(128, 32, 80), 0.296f), new SignatureColor(Color.FromArgb(144, 48, 96), 0.181f), new SignatureColor(Color.FromArgb(160, 80, 112), 0.250f),
                new SignatureColor(Color.FromArgb(160, 96, 128), 0.197f), new SignatureColor(Color.FromArgb(176, 112, 128), 0.195f), new SignatureColor(Color.FromArgb(192, 144, 160), 0.203f),
                new SignatureColor(Color.FromArgb(192, 192, 176), 0.172f), new SignatureColor(Color.FromArgb(208, 192, 176), 0.282f), new SignatureColor(Color.FromArgb(208, 208, 192), 0.231f),
                new SignatureColor(Color.FromArgb(224, 192, 176), 0.186f), new SignatureColor(Color.FromArgb(224, 208, 192), 0.281f), new SignatureColor(Color.FromArgb(224, 224, 192), 0.285f),
                new SignatureColor(Color.FromArgb(224, 224, 208), 0.347f), new SignatureColor(Color.FromArgb(240, 64, 80), 0.236f), new SignatureColor(Color.FromArgb(240, 224, 208), 0.204f),
                new SignatureColor(Color.FromArgb(240, 240, 208), 0.351f),
            }),
            // OROKIN
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(16, 32, 16), 0.130f), new SignatureColor(Color.FromArgb(64, 80, 64), 0.170f), new SignatureColor(Color.FromArgb(128, 144, 128), 0.271f),
                new SignatureColor(Color.FromArgb(160, 160, 160), 0.143f), new SignatureColor(Color.FromArgb(160, 176, 160), 0.346f), new SignatureColor(Color.FromArgb(160, 176, 176), 0.108f),
                new SignatureColor(Color.FromArgb(176, 112, 0), 0.407f), new SignatureColor(Color.FromArgb(176, 192, 176), 0.394f), new SignatureColor(Color.FromArgb(192, 192, 192), 0.222f),
                new SignatureColor(Color.FromArgb(192, 208, 192), 0.167f), new SignatureColor(Color.FromArgb(208, 208, 208), 0.134f), new SignatureColor(Color.FromArgb(208, 224, 224), 0.109f),
                new SignatureColor(Color.FromArgb(224, 224, 224), 0.241f), new SignatureColor(Color.FromArgb(224, 224, 240), 0.150f), new SignatureColor(Color.FromArgb(224, 240, 224), 0.308f),
                new SignatureColor(Color.FromArgb(224, 240, 240), 0.354f),
            }),
            // TENNO
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(0, 96, 64), 0.253f), new SignatureColor(Color.FromArgb(48, 96, 128), 0.263f), new SignatureColor(Color.FromArgb(64, 112, 144), 0.193f),
                new SignatureColor(Color.FromArgb(64, 128, 144), 0.186f), new SignatureColor(Color.FromArgb(80, 128, 144), 0.216f), new SignatureColor(Color.FromArgb(112, 160, 160), 0.213f),
                new SignatureColor(Color.FromArgb(128, 176, 176), 0.216f), new SignatureColor(Color.FromArgb(144, 176, 176), 0.260f), new SignatureColor(Color.FromArgb(144, 176, 192), 0.187f),
                new SignatureColor(Color.FromArgb(144, 192, 192), 0.187f), new SignatureColor(Color.FromArgb(160, 192, 192), 0.282f), new SignatureColor(Color.FromArgb(176, 192, 208), 0.243f),
                new SignatureColor(Color.FromArgb(176, 208, 208), 0.376f), new SignatureColor(Color.FromArgb(192, 208, 224), 0.330f), new SignatureColor(Color.FromArgb(192, 224, 208), 0.212f),
                new SignatureColor(Color.FromArgb(192, 224, 224), 0.292f),
            }),
            // HIGH_CONTRAST
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(0, 16, 32), 0.007f), new SignatureColor(Color.FromArgb(0, 16, 48), 0.018f), new SignatureColor(Color.FromArgb(32, 80, 128), 0.007f),
                new SignatureColor(Color.FromArgb(48, 80, 128), 0.054f), new SignatureColor(Color.FromArgb(48, 96, 144), 0.308f), new SignatureColor(Color.FromArgb(48, 96, 160), 0.292f),
                new SignatureColor(Color.FromArgb(64, 112, 176), 0.326f), new SignatureColor(Color.FromArgb(64, 128, 192), 0.305f), new SignatureColor(Color.FromArgb(80, 144, 208), 0.390f),
                new SignatureColor(Color.FromArgb(96, 160, 240), 0.324f), new SignatureColor(Color.FromArgb(96, 176, 240), 0.468f), new SignatureColor(Color.FromArgb(240, 240, 0), 0.374f),
            }),
            // LEGACY
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(16, 48, 48), 0.174f), new SignatureColor(Color.FromArgb(16, 48, 64), 0.160f), new SignatureColor(Color.FromArgb(32, 48, 64), 0.250f),
                new SignatureColor(Color.FromArgb(32, 64, 64), 0.418f), new SignatureColor(Color.FromArgb(32, 64, 80), 0.450f), new SignatureColor(Color.FromArgb(48, 64, 80), 0.068f),
                new SignatureColor(Color.FromArgb(48, 80, 80), 0.435f), new SignatureColor(Color.FromArgb(48, 80, 96), 0.252f), new SignatureColor(Color.FromArgb(64, 80, 96), 0.015f),
                new SignatureColor(Color.FromArgb(64, 96, 96), 0.221f), new SignatureColor(Color.FromArgb(80, 96, 96), 0.046f), new SignatureColor(Color.FromArgb(80, 96, 112), 0.087f),
                new SignatureColor(Color.FromArgb(80, 112, 112), 0.260f), new SignatureColor(Color.FromArgb(96, 112, 112), 0.015f), new SignatureColor(Color.FromArgb(112, 128, 144), 0.131f),
                new SignatureColor(Color.FromArgb(224, 208, 80), 0.322f),
            }),
            // EQUINOX
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(32, 16, 32), 0.269f), new SignatureColor(Color.FromArgb(32, 32, 48), 0.308f), new SignatureColor(Color.FromArgb(48, 32, 48), 0.344f),
                new SignatureColor(Color.FromArgb(48, 48, 64), 0.030f), new SignatureColor(Color.FromArgb(80, 64, 80), 0.492f), new SignatureColor(Color.FromArgb(80, 80, 80), 0.182f),
                new SignatureColor(Color.FromArgb(96, 80, 96), 0.477f), new SignatureColor(Color.FromArgb(96, 96, 96), 0.139f), new SignatureColor(Color.FromArgb(96, 96, 112), 0.090f),
                new SignatureColor(Color.FromArgb(112, 112, 112), 0.161f), new SignatureColor(Color.FromArgb(128, 112, 128), 0.257f), new SignatureColor(Color.FromArgb(128, 128, 128), 0.006f),
                new SignatureColor(Color.FromArgb(144, 144, 160), 0.303f),
            }),
            // DARK_LOTUS
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(16, 0, 64), 0.285f), new SignatureColor(Color.FromArgb(32, 0, 64), 0.307f), new SignatureColor(Color.FromArgb(32, 0, 80), 0.377f),
                new SignatureColor(Color.FromArgb(32, 0, 96), 0.294f), new SignatureColor(Color.FromArgb(48, 0, 80), 0.239f), new SignatureColor(Color.FromArgb(48, 0, 96), 0.328f),
                new SignatureColor(Color.FromArgb(48, 0, 112), 0.217f), new SignatureColor(Color.FromArgb(48, 16, 80), 0.235f), new SignatureColor(Color.FromArgb(48, 16, 96), 0.230f),
                new SignatureColor(Color.FromArgb(64, 0, 112), 0.246f), new SignatureColor(Color.FromArgb(64, 16, 96), 0.173f), new SignatureColor(Color.FromArgb(96, 64, 112), 0.176f),
                new SignatureColor(Color.FromArgb(112, 80, 128), 0.173f), new SignatureColor(Color.FromArgb(112, 96, 128), 0.214f), new SignatureColor(Color.FromArgb(128, 112, 144), 0.190f),
                new SignatureColor(Color.FromArgb(192, 160, 224), 0.206f),
            }),
            // ZEPHYR
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(16, 16, 32), 0.108f), new SignatureColor(Color.FromArgb(48, 32, 16), 0.175f), new SignatureColor(Color.FromArgb(64, 32, 16), 0.296f),
                new SignatureColor(Color.FromArgb(64, 48, 16), 0.175f), new SignatureColor(Color.FromArgb(80, 48, 16), 0.268f), new SignatureColor(Color.FromArgb(96, 48, 16), 0.264f),
                new SignatureColor(Color.FromArgb(96, 64, 16), 0.277f), new SignatureColor(Color.FromArgb(112, 64, 16), 0.230f), new SignatureColor(Color.FromArgb(128, 64, 16), 0.227f),
                new SignatureColor(Color.FromArgb(144, 80, 16), 0.222f), new SignatureColor(Color.FromArgb(160, 80, 0), 0.238f), new SignatureColor(Color.FromArgb(176, 96, 0), 0.240f),
                new SignatureColor(Color.FromArgb(192, 96, 0), 0.304f), new SignatureColor(Color.FromArgb(208, 112, 0), 0.212f), new SignatureColor(Color.FromArgb(240, 48, 0), 0.290f),
                new SignatureColor(Color.FromArgb(240, 128, 0), 0.363f),
            }),
            // CONQUERA
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(160, 32, 160), 0.258f), new SignatureColor(Color.FromArgb(160, 48, 160), 0.314f), new SignatureColor(Color.FromArgb(160, 48, 176), 0.339f),
                new SignatureColor(Color.FromArgb(160, 64, 176), 0.188f), new SignatureColor(Color.FromArgb(176, 48, 176), 0.362f), new SignatureColor(Color.FromArgb(176, 48, 192), 0.269f),
                new SignatureColor(Color.FromArgb(176, 64, 176), 0.275f), new SignatureColor(Color.FromArgb(176, 64, 192), 0.284f), new SignatureColor(Color.FromArgb(176, 80, 176), 0.208f),
                new SignatureColor(Color.FromArgb(176, 80, 192), 0.218f), new SignatureColor(Color.FromArgb(176, 96, 192), 0.199f), new SignatureColor(Color.FromArgb(192, 96, 192), 0.216f),
                new SignatureColor(Color.FromArgb(192, 112, 192), 0.186f), new SignatureColor(Color.FromArgb(192, 128, 208), 0.200f), new SignatureColor(Color.FromArgb(224, 208, 240), 0.187f),
                new SignatureColor(Color.FromArgb(240, 208, 240), 0.196f),
            }),
            // DEADLOCK
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(16, 16, 48), 0.211f), new SignatureColor(Color.FromArgb(16, 32, 48), 0.479f), new SignatureColor(Color.FromArgb(16, 32, 64), 0.352f),
                new SignatureColor(Color.FromArgb(48, 64, 64), 0.091f), new SignatureColor(Color.FromArgb(64, 64, 80), 0.224f), new SignatureColor(Color.FromArgb(64, 64, 96), 0.181f),
                new SignatureColor(Color.FromArgb(80, 80, 96), 0.041f), new SignatureColor(Color.FromArgb(96, 112, 128), 0.049f), new SignatureColor(Color.FromArgb(112, 112, 128), 0.090f),
                new SignatureColor(Color.FromArgb(128, 128, 144), 0.063f), new SignatureColor(Color.FromArgb(176, 176, 192), 0.059f), new SignatureColor(Color.FromArgb(224, 208, 96), 0.701f),
            }),
            // LUNAR_RENEWAL
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(80, 0, 0), 0.379f), new SignatureColor(Color.FromArgb(80, 0, 16), 0.300f), new SignatureColor(Color.FromArgb(96, 0, 0), 0.362f),
                new SignatureColor(Color.FromArgb(96, 0, 16), 0.325f), new SignatureColor(Color.FromArgb(96, 16, 0), 0.272f), new SignatureColor(Color.FromArgb(96, 32, 32), 0.198f),
                new SignatureColor(Color.FromArgb(112, 32, 32), 0.195f), new SignatureColor(Color.FromArgb(112, 48, 48), 0.245f), new SignatureColor(Color.FromArgb(112, 48, 64), 0.199f),
                new SignatureColor(Color.FromArgb(112, 64, 64), 0.209f), new SignatureColor(Color.FromArgb(128, 48, 48), 0.184f), new SignatureColor(Color.FromArgb(128, 64, 64), 0.234f),
                new SignatureColor(Color.FromArgb(128, 80, 80), 0.193f), new SignatureColor(Color.FromArgb(144, 96, 96), 0.223f), new SignatureColor(Color.FromArgb(160, 112, 112), 0.172f),
                new SignatureColor(Color.FromArgb(160, 128, 128), 0.173f),
            }),
            // POM_2
            new ThemeSignature(new[]
            {
                new SignatureColor(Color.FromArgb(0, 32, 32), 0.252f), new SignatureColor(Color.FromArgb(0, 48, 16), 0.336f), new SignatureColor(Color.FromArgb(0, 48, 32), 0.365f),
                new SignatureColor(Color.FromArgb(0, 64, 32), 0.219f), new SignatureColor(Color.FromArgb(0, 192, 32), 0.227f), new SignatureColor(Color.FromArgb(16, 64, 32), 0.305f),
                new SignatureColor(Color.FromArgb(16, 64, 48), 0.266f), new SignatureColor(Color.FromArgb(16, 80, 48), 0.203f), new SignatureColor(Color.FromArgb(32, 80, 48), 0.238f),
                new SignatureColor(Color.FromArgb(32, 96, 64), 0.184f), new SignatureColor(Color.FromArgb(48, 96, 64), 0.228f), new SignatureColor(Color.FromArgb(48, 112, 64), 0.199f),
                new SignatureColor(Color.FromArgb(64, 128, 80), 0.185f), new SignatureColor(Color.FromArgb(80, 160, 96), 0.182f), new SignatureColor(Color.FromArgb(96, 176, 112), 0.237f),
                new SignatureColor(Color.FromArgb(128, 224, 144), 0.283f),
            }),
        };


    private static int numberOfRewardsDisplayed;

        private const NumberStyles styles = NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands | NumberStyles.AllowExponent;

        // UI - Scaling used in Warframe
        public static double uiScaling;

        // Language-specific regex patterns are now handled by CharacterWhitelist in Tesseract
        // No post-processing filtering needed since Tesseract handles character filtering at source

        // Pixel measurements for reward screen @ 1920 x 1080 with 100% scale https://docs.google.com/drawings/d/1Qgs7FU2w1qzezMK-G1u9gMTsQZnDKYTEU36UPakNRJQ/edit
        public const int pixleRewardWidth = 968;
        public const int pixleRewardHeight = 235;
        public const int pixleRewardYDisplay = 316;
        public const int pixelRewardLineHeight = 48;
        
        // CJK language detection helper - Korean, Simplified Chinese, Traditional Chinese share similar OCR needs
        private static bool IsCJKLocale()
        {
            var locale = _settings?.Locale;
            if (string.IsNullOrEmpty(locale)) return false;
            return locale == "ko" || locale == "zh-hans" || locale == "zh-hant" || locale == "ja";
        }
        
        // CJK-specific adjustments for multi-line text
        private static int GetAdjustedLineHeight()
        {
            // CJK text needs slightly more vertical space for multi-line wrapping
            return IsCJKLocale() ? 58 : pixelRewardLineHeight;
        }

        /// <summary>
        /// Safe call helper to execute functions with consistent error handling and logging
        /// </summary>
        /// <typeparam name="T">Return type of the function</typeparam>
        /// <param name="func">Function to execute</param>
        /// <param name="defaultValue">Default value to return on error</param>
        /// <param name="operationName">Name of the operation for logging</param>
        /// <param name="itemName">Name of the item being processed</param>
        /// <returns>Result of the function or default value on error</returns>
        private static T SafeCall<T>(Func<T> func, T defaultValue, string operationName, string itemName)
        {
            try
            {
                return func();
            }
            catch (Exception ex)
            {
                Main.AddLog($"ERROR: {operationName} failed for '{itemName}': {ex.Message}");
                return defaultValue;
            }
        }

        public const int SCALING_LIMIT = 100;
        public static bool processingActive = false;

        private static Bitmap bigScreenshot;
        private static Bitmap partialScreenshot;
        private static Bitmap partialScreenshotExpanded;

        private static string[] firstChecks;
#pragma warning disable IDE0044 // Add readonly modifier
        private static int[] firstProximity = { -1, -1, -1, -1 };
#pragma warning restore IDE0044 // Add readonly modifier
        private static string timestamp;

        private static string clipboard;
        #endregion

        private static readonly char[] WordSplitChars = { ' ' };
        private static readonly string[] PrimeSplitChars = { "Prime" };
        private static readonly char[] NewlineSplitChars = { '\r', '\n' };
        private static readonly System.Threading.SemaphoreSlim ReloadSemaphore = new System.Threading.SemaphoreSlim(1, 1);
        private static ITesseractService _tesseractService;
        private static bool _tesseractInitFailed;
        private static ISoundPlayer _soundPlayer;
        private static IReadOnlyApplicationSettings _settings;
        private static IWindowInfoService _window;
        private static IHDRDetectorService _hdrDetector;
        private static IProcessFinder _process;

        private static IScreenshotService _gdiScreenshot;
        private static IScreenshotService _windowsScreenshot;

        // You might be asking yourself "Why are you injecting specific services? That's not good practice at all!"
        // Now I can either do this and switch between these two based on settings
        // Or I can make this a scoped service, with each scope being a new screenshot request and dynamically choose the right service using a IScreenshotServiceFactory
        // Unfortunately option 2 means rewriting like half of this thing so I'm sticking with a hack
        public static void Init(ITesseractService tesseractService, ISoundPlayer soundPlayer, IReadOnlyApplicationSettings settings,
            IWindowInfoService window, IHDRDetectorService hdrDetector, GdiScreenshotService gdiScreenshot, WindowsCaptureScreenshotService windowsScreenshot = null,
            IProcessFinder process = null)
        {
            Directory.CreateDirectory(Main.AppPath + @"\Debug");
            _tesseractService = tesseractService;
            _soundPlayer = soundPlayer;
            _settings = settings;
            _window = window;
            _gdiScreenshot = gdiScreenshot;
            _process = process;
            _windowsScreenshot = windowsScreenshot;
            _hdrDetector = hdrDetector;
            uiScaling = 1.0;

            // Initialize the language processor factory before tesseract service
            LanguageProcessorFactory.Initialize(settings);

            _tesseractInitFailed = false;
            try
            {
                _tesseractService.Init();
            }
            catch (Exception ex)
            {
                Main.AddLog($"ERROR: Failed to initialize TesseractService: {ex.Message}");
                _tesseractInitFailed = true;
            }
        }

        internal static void ProcessRewardScreen(Bitmap file = null)
        {
            #region initializers
            if (_tesseractInitFailed || _tesseractService == null)
            {
                Main.AddLog("ERROR: Cannot process reward screen - TesseractService is null or failed to initialize");
                return;
            }
            
            if (processingActive)
            {
                Main.StatusUpdate("Still Processing Reward Screen", 2);
                return;
            }

            var primeRewards = new List<string>();

            processingActive = true;
            Main.StatusUpdate("Processing...", 0);
            Main.AddLog("----  Triggered Reward Screen Processing  ------------------------------------------------------------------");

            // Read UI scale from Warframe EE.cfg (native process only, not GFN).
            if (_settings.UserUiScaling > 0)
            {
                uiScaling = _settings.UserUiScaling / 100.0;
                Main.AddLog($"Using user-specified UI scaling: {uiScaling:P0}");
            }
            else if (!_settings.ForceLegacyDetection)
            {
                double configScale = ReadUiScaleFromConfig();
                if (configScale > 0)
                {
                    uiScaling = configScale;
                }
            }

            DateTime time = DateTime.UtcNow;
            timestamp = time.ToString("yyyy-MM-dd HH-mm-ssffffff", Main.culture);
            var watch = new Stopwatch();
            watch.Start();
            long start = watch.ElapsedMilliseconds;

            List<Bitmap> parts;

            if (file != null)
            {
                bigScreenshot = file;
            } else
            {
                var screenshot = CaptureScreenshot();
                if (screenshot == null)
                {
                    Main.AddLog("Processing failed: Screenshot failed");
                    return;
                }
                bigScreenshot = screenshot;
            }

            try
            {
                if (_settings.UserUiScaling > 0)
                {
                    // User override: let method use uiScaling for internal crops, but discard auto-detected result
                    parts = ExtractPartBoxAutomatically(out _, out _, bigScreenshot);
                }
                else
                {
                    parts = ExtractPartBoxAutomatically(out uiScaling, out _, bigScreenshot);
                }
            }
            catch (Exception e)
            {
                processingActive = false;
                Debug.WriteLine(e);
                return;
            }


            int engineCount = Math.Min(parts.Count, _tesseractService.Engines.Length);
            firstChecks = new string[parts.Count];
            Task[] tasks = new Task[engineCount];
            for (int i = 0; i < engineCount; i++)
            {
                int tempI = i;
                tasks[i] = Task.Run(() => { firstChecks[tempI] = OCR.GetTextFromImage(parts[tempI], _tesseractService.Engines[tempI]);});
            }
            Task.WaitAll(tasks);
            // Process remaining parts sequentially if more parts than engines
            for (int i = engineCount; i < parts.Count; i++)
            {
                firstChecks[i] = OCR.GetTextFromImage(parts[i], _tesseractService.FirstEngine);
            }

            // Remove any empty (or suspiciously short) items from the array
            firstChecks = firstChecks.Where(s => !string.IsNullOrEmpty(s) && PartNameValid(s)).ToArray();
            if (firstChecks == null || firstChecks.Length == 0)
            {
                processingActive = false;
                Main.AddLog(("----  Partial Processing Time, couldn't find rewards " + (watch.ElapsedMilliseconds - start) + " ms  ------------------------------------------------------------------------------------------").Substring(0, 108));
                Main.StatusUpdate("Couldn't find any rewards to display", 2);
                if (firstChecks == null)
                {
                    Main.RunOnUIThread(() =>
                    {
                        Main.SpawnErrorPopup(time);
                    });
                }
                return;
            }
            double bestPlat = 0;
            int bestDucat = 0;
            int bestPlatItem = 0;
            int bestDucatItem = 0;
            List<int> unownedItems = new List<int>();

            #endregion

            try
            {
            #region processing data
            if (firstChecks.Length > 0)
            {
                numberOfRewardsDisplayed = firstChecks.Length;
                clipboard = string.Empty;
                int width = (int)(pixleRewardWidth * _window.ScreenScaling * uiScaling) + 10;
                int startX = _window.Center.X - width / 2 + (int)(width * 0.004);
                if (firstChecks.Length % 2 == 1) { startX += width / 8; }
                if (firstChecks.Length <= 2) { startX += 2 * (width / 8); }
                int overWid = (int)(width / (4.1 * _window.DpiScaling));
                int startY = (int)(_window.Center.Y / _window.DpiScaling - 20 * _window.ScreenScaling * uiScaling);
                int partNumber = 0;
                bool hideRewardInfo = false;
                for (int i = 0; i < firstChecks.Length; i++)
                {
                    string part = firstChecks[i];
                    #region found a part
                    string correctName = Main.dataBase.GetPartName(part, out firstProximity[i], false, out _);
                    
                    // Filter out results with excessively high Levenshtein distances (indicating no valid match)
                    // 9999 is the default value when no match was found, and anything above 50% of string length is likely invalid
                    if (firstProximity[i] == 9999 || firstProximity[i] > GetMaxAllowedLevenshteinDistance(part.Length) || string.IsNullOrEmpty(correctName))
                    {
                        Main.AddLog($"Rejected junk match: '{part}' with distance {firstProximity[i]}");
                        continue; // Skip this part entirely
                    }
                    
                    string primeSetName = Data.GetSetName(correctName);
                    JObject job = (JObject)Main.dataBase.marketData.GetValue(correctName);
                    JObject primeSet = (JObject)Main.dataBase.marketData.GetValue(primeSetName);
                    
                    // Guard against null market data
                    if (job == null || job["ducats"] == null)
                    {
                        Main.AddLog($"MARKET DATA: No market data or ducats found for '{correctName}', skipping");
                        continue;
                    }
                    
                    string ducats = job["ducats"].ToObject<string>();
                    if (!int.TryParse(ducats, System.Globalization.NumberStyles.Integer, Main.culture, out int ducatValue) || ducatValue == 0)
                    {
                        hideRewardInfo = true;
                    }

                    // Check if this is an ignored item using both English name AND raw OCR text (localized)
                    // This catches items even if GetPartName() fails to convert properly
                    if (Main.dataBase.IsIgnoredItem(correctName) || Main.dataBase.IsIgnoredItem(part))
                    {
                        hideRewardInfo = true;
                    }

                    primeRewards.Add(correctName);
                    string plat = job["plat"].ToObject<string>();
                    string primeSetPlat = null;
                    if (primeSet != null)
                    {
                        primeSetPlat = (string)primeSet["plat"];
                    }
                    double platinum = double.Parse(plat, styles, Main.culture);
                    string volume = job["volume"].ToObject<string>();
                    bool vaulted = SafeCall(() => Main.dataBase.IsPartVaulted(correctName), false, "IsPartVaulted", correctName);
                    bool mastered = SafeCall(() => Main.dataBase.IsPartMastered(correctName), false, "IsPartMastered", correctName);
                    string partsOwned = SafeCall(() => Main.dataBase.PartsOwned(correctName), "0", "PartsOwned", correctName);
                    string partsCount = SafeCall(() => Main.dataBase.PartsCount(correctName), "0", "PartsCount", correctName);
                    int duc = ducatValue;
                    #endregion

                    #region highlighting
                    if (platinum >= bestPlat)
                    {
                        bestPlat = platinum; bestPlatItem = i;
                        if (duc >= bestDucat)
                        {
                            bestDucat = duc; bestDucatItem = i;
                        }
                    }
                    if (duc > bestDucat)
                    {
                        bestDucat = duc; bestDucatItem = i;
                    }
                    if (duc > 0)
                    {
                        if (!mastered && int.Parse(partsOwned, Main.culture) < int.Parse(partsCount, Main.culture))
                        {
                            unownedItems.Add(i);
                        }
                    }
                    #endregion

                    #region clipboard
                    if (platinum > 0)
                    {
                        if (!string.IsNullOrEmpty(clipboard)) { clipboard += "-  "; }

                        // Get localized name for clipboard (uses current WFInfo locale)
                        string localizedName = Main.dataBase.GetLocalizedNameForClipboard(correctName);
                        // Remove blueprint terms for the current language
                        localizedName = Main.dataBase.RemoveBlueprintTerms(localizedName);

                        clipboard += "[" + localizedName + "]: " + plat + ":platinum: ";

                        if (primeSetPlat != null)
                        {
                            clipboard += "Set: " + primeSetPlat + ":platinum: ";
                        }

                        if (_settings.ClipboardVaulted)
                        {
                            clipboard += ducats + ":ducats:";
                            if (vaulted)
                                clipboard += "(V)";
                        }
                    }

                    if ((partNumber == firstChecks.Length - 1) && (!string.IsNullOrEmpty(clipboard)))
                    {
                        clipboard += _settings.ClipboardTemplate;
                    }
                    #endregion

                    #region display part
                    Main.RunOnUIThread(() =>
                    {
                        Overlay.rewardsDisplaying = true;

                        if (_settings.IsOverlaySelected)
                        {
                            Main.overlays[partNumber].LoadTextData(correctName, plat, primeSetPlat, ducats, volume, vaulted, mastered, $"{partsOwned} / {partsCount}", "", hideRewardInfo, false);
                            Main.overlays[partNumber].Resize(overWid);
                            Main.overlays[partNumber].Display((int)((startX + width / 4 * partNumber + _settings.OverlayXOffsetValue) / _window.DpiScaling), startY + (int)(_settings.OverlayYOffsetValue / _window.DpiScaling), _settings.Delay);
                        }
                        else if (!_settings.IsLightSelected)
                        {
                            Main.window.loadTextData(correctName, plat, primeSetPlat, ducats, volume, vaulted, mastered, $"{partsOwned} / {partsCount}", partNumber, true, hideRewardInfo);
                        }
                        //else
                        //Main.window.loadTextData(correctName, plat, ducats, volume, vaulted, $"{partsOwned} / {partsCount}", partNumber, false, hideRewardInfo);

                        if (_settings.Clipboard && !string.IsNullOrEmpty(clipboard))
                            Clipboard.SetText(clipboard);

                    });
                    partNumber++;
                    hideRewardInfo = false;
                    #endregion
                }
                var end = watch.ElapsedMilliseconds;
                Main.StatusUpdate("Completed processing (" + (end - start) + "ms)", 0);

                if (Main.listingHelper.PrimeRewards.Count == 0 || Main.listingHelper.PrimeRewards.Last().Except(primeRewards).ToList().Count != 0)
                {
                    Main.listingHelper.PrimeRewards.Add(primeRewards);
                }

                if (_settings.HighlightRewards)
                {
                    Main.RunOnUIThread(() =>
                    {
                        foreach (int item in unownedItems)
                        {
                            Main.overlays[item].BestOwnedChoice();
                        }
                        Main.overlays[bestDucatItem].BestDucatChoice();
                        Main.overlays[bestPlatItem].BestPlatChoice();
                    });
                }
                Main.AddLog(("----  Total Processing Time " + (end - start) + " ms  ------------------------------------------------------------------------------------------").Substring(0, 108));
                watch.Stop();
            }
            #endregion 

            if (_settings.IsLightSelected && clipboard.Length > 3) //light mode doesn't have any visual confirmation that the ocr has finished, thus we use a sound to indicate this.
            {
                _soundPlayer.Play();
            }


            (new DirectoryInfo(Main.AppPath + @"\Debug\")).GetFiles()
                .Where(f => f.CreationTime < DateTime.Now.AddHours(-1 * _settings.ImageRetentionTime))
                .ToList().ForEach(f => f.Delete());

            if (partialScreenshot != null)
            {
                partialScreenshot.Save(Main.AppPath + @"\Debug\PartBox_" + timestamp + ".png");
                partialScreenshot.Dispose();
                partialScreenshot = null;
            }
            } // end try
            finally
            {
                processingActive = false;
            }

        }

        internal static int GetSelectedReward(Point lastClick)
        {
            Debug.WriteLine(lastClick.ToString());
            var primeRewardIndex = 0;
            lastClick.Offset(-_window.Window.X, -_window.Window.Y);
            var width = _window.Window.Width;
            var height = _window.Window.Height;
            var mostWidth = (int)(pixleRewardWidth * _window.ScreenScaling * uiScaling);
            var mostLeft = (width / 2) - (mostWidth / 2);
            var bottom = height / 2 - (int)((pixleRewardYDisplay - pixleRewardHeight) * _window.ScreenScaling * 0.5 * uiScaling);
            var top = height / 2 - (int)((pixleRewardYDisplay) * _window.ScreenScaling * uiScaling);
            var selectionRectangle = new Rectangle(mostLeft, top, mostWidth, bottom / 2);
            if (numberOfRewardsDisplayed == 3)
            {
                var offset = selectionRectangle.Width / 8;
                selectionRectangle = new Rectangle(selectionRectangle.X + offset, selectionRectangle.Y, selectionRectangle.Width - offset * 2, selectionRectangle.Height);
            }

            if (!selectionRectangle.Contains(lastClick))
                return -1;
            var middelHeight = top + bottom / 4;
            var length = mostWidth / 8;


            var RewardPoints4 = new List<Point>() {
            new Point(mostLeft + length, middelHeight),
            new Point(mostLeft + 3 * length, middelHeight),
            new Point(mostLeft + 5 * length, middelHeight),
            new Point(mostLeft + 7 * length, middelHeight)};

            var RewardPoints3 = new List<Point>() {
            new Point(mostLeft + 2 * length, middelHeight),
            new Point(mostLeft + 4 * length, middelHeight),
            new Point(mostLeft + 6 * length, middelHeight)};

            var lowestDistance = int.MaxValue;
            Point lowestDistancePoint;
            if (numberOfRewardsDisplayed == 1) //rare, but can happen if others don't get enough traces
            {
                primeRewardIndex = 0;
            }
            else if (numberOfRewardsDisplayed != 3)
            {
                foreach (var pnt in RewardPoints4)
                {
                    var distanceToLastClick = ((lastClick.X - pnt.X) * (lastClick.X - pnt.X) + (lastClick.Y - pnt.Y) * (lastClick.Y - pnt.Y));
                    Debug.WriteLine($"current point: {pnt}, with distance: {distanceToLastClick}");

                    if (distanceToLastClick >= lowestDistance) continue;
                    lowestDistance = distanceToLastClick;
                    lowestDistancePoint = pnt;
                    primeRewardIndex = RewardPoints4.IndexOf(pnt);
                }

                if (numberOfRewardsDisplayed == 2)
                {
                    if (primeRewardIndex == 1)
                        primeRewardIndex = 0;
                    if (primeRewardIndex >= 2)
                        primeRewardIndex = 1;
                }
            }
            else
            {
                foreach (var pnt in RewardPoints3)
                {
                    var distanceToLastClick = ((lastClick.X - pnt.X) * (lastClick.X - pnt.X) + (lastClick.Y - pnt.Y) * (lastClick.Y - pnt.Y));
                    Debug.WriteLine($"current point: {pnt}, with distance: {distanceToLastClick}");

                    if (distanceToLastClick >= lowestDistance) continue;
                    lowestDistance = distanceToLastClick;
                    lowestDistancePoint = pnt;
                    primeRewardIndex = RewardPoints3.IndexOf(pnt);
                }
            }

            #region  debuging image
            /*Debug.WriteLine($"Closest point: {lowestDistancePoint}, with distance: {lowestDistance}");

            timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH-mm-ssffffff", Main.culture);
            var img = CaptureScreenshot();
            var pinkP = new Pen(Brushes.Pink);
            var blackP = new Pen(Brushes.Black);
            using (Graphics g = Graphics.FromImage(img))
            {
                g.DrawRectangle(blackP, selectionRectangle);
                if (numberOfRewardsDisplayed != 3)
                {
                    foreach (var pnt in RewardPoints4)
                    {
                        pnt.Offset(-5, -5);
                        g.DrawEllipse(blackP, new Rectangle(pnt, new Size(10, 10)));
                    }
                }
                else
                {
                    foreach (var pnt in RewardPoints3)
                    {
                        pnt.Offset(-5, -5);
                        g.DrawEllipse(blackP, new Rectangle(pnt, new Size(10, 10)));
                    }
                }

                g.DrawString($"User selected reward nr{primeRewardIndex}", new Font(FontFamily.GenericMonospace, 16), Brushes.Chartreuse, lastClick);
                g.DrawLine(pinkP, lastClick, lowestDistancePoint);
                lastClick.Offset(-5, -5);

                g.DrawEllipse(pinkP, new Rectangle(lastClick, new Size(10, 10)));
            }
            img.Save(Main.AppPath + @"\Debug\GetSelectedReward_" + timestamp + ".png");
            pinkP.Dispose();
            blackP.Dispose();
            img.Dispose();*/
            #endregion
            return primeRewardIndex;
        }

        private const double ERROR_DETECTION_THRESH = 0.25;
        private static bool CheckIfError()
        {
            if (firstChecks == null || firstProximity == null)
                return false;

            int max = Math.Min(firstChecks.Length, firstProximity.Length);
            for (int i = 0; i < max; i++)
                if (firstProximity[i] > ERROR_DETECTION_THRESH * firstChecks[i].Length)
                    return true;

            return false;

        }

        /// <summary>
        /// Processes the theme, parse image to detect the theme in the image. Parse null to detect the theme from the screen.
        /// closeestThresh is used for getting the most "Accuracte" result, anything over 100 is sure to be correct.
        /// </summary>
        /// <param name="closestThresh"></param>
        /// <param name="image"></param>
        /// <returns></returns>
        public static WFtheme GetThemeWeighted(out double closestThresh, Bitmap image = null)
        {
            if (_settings.ForceLegacyDetection)
            {
                // Skip scan if user manually picked a theme
                if (_settings.ThemeSelection != WFtheme.AUTO)
                {
                    Main.AddLog("Theme overwrite present (legacy), setting to: " + _settings.ThemeSelection.ToString());
                    closestThresh = 999;
                    return _settings.ThemeSelection;
                }

                // Legacy: use full screenshot + trapezoid scan
                if (image == null)
                {
                    image = CaptureScreenshot();
                    if (image == null)
                    {
                        closestThresh = 0;
                        return WFtheme.AUTO;
                    }
                }

                if (image.Height == 0)
                {
                    throw new Exception("Image height was 0");
                }

                int lineHeight = (int)(pixelRewardLineHeight / 2 * _window.ScreenScaling);
                int mostWidth = (int)(pixleRewardWidth * _window.ScreenScaling);
                int minWidth = mostWidth / 4;

                double[] weights = new double[Enum.GetValues(typeof(WFtheme)).Cast<int>().Max() + 1];

                // Use LockBits for fast pixel access
                BitmapData imgData = image.LockBits(new Rectangle(0, 0, image.Width, image.Height), ImageLockMode.ReadOnly, image.PixelFormat);
                int imgStride = Math.Abs(imgData.Stride);
                byte[] imgBytes = new byte[imgStride * image.Height];
                Marshal.Copy(imgData.Scan0, imgBytes, 0, imgBytes.Length);
                image.UnlockBits(imgData);
                int imgPixelSize = 4; // BGRA

                for (int y = lineHeight; y < image.Height; y++)
                {
                    double perc = (y - lineHeight) / (double)(image.Height - lineHeight);
                    int totWidth = (int)(minWidth * perc + minWidth);
                    int startX = (mostWidth - totWidth) / 2;
                    for (int x = 0; x < totWidth; x++)
                    {
                        int px = startX + x;
                        if (px >= image.Width) break;
                        int idx = y * imgStride + px * imgPixelSize;
                        Color clr = Color.FromArgb(imgBytes[idx + 3], imgBytes[idx + 2], imgBytes[idx + 1], imgBytes[idx]);
                        int match = (int)GetClosestTheme(clr, out int thresh);
                        weights[match] += 1.0 / Math.Pow(thresh + 1, 4);
                    }
                }

                double max = 0;
                WFtheme active = WFtheme.AUTO;
                for (int i = 0; i < weights.Length; i++)
                {
                    Debug.Write(weights[i].ToString("F2", Main.culture) + " ");
                    if (weights[i] > max)
                    {
                        max = weights[i];
                        active = (WFtheme)i;
                    }
                }
                Main.AddLog("CLOSEST THEME(" + max.ToString("F2", Main.culture) + "): " + active.ToString());
                closestThresh = max;

                if (_settings.Debug)
                {
                    try
                    {
                        string ts = DateTime.UtcNow.ToString("yyyy-MM-dd HH-mm-ssffffff", Main.culture);
                        string dir = Main.AppPath + @"\Debug";
                        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                        string fname = $"ThemeScanArea_{ts}.png";
                        using (Bitmap dbg = image.Clone(new Rectangle(0, 0, image.Width, image.Height), image.PixelFormat))
                        {
                            using (Graphics g = Graphics.FromImage(dbg))
                            {
                                using (var pen = new Pen(Color.Red, 2f))
                                {
                                    int leftTop = (mostWidth - minWidth) / 2;
                                    int rightTop = leftTop + minWidth;
                                    int leftBot = 0;
                                    int rightBot = mostWidth;
                                    g.DrawLine(pen, leftTop, lineHeight, rightTop, lineHeight);
                                    g.DrawLine(pen, leftBot, dbg.Height - 1, rightBot, dbg.Height - 1);
                                    g.DrawLine(pen, leftTop, lineHeight, leftBot, dbg.Height - 1);
                                    g.DrawLine(pen, rightTop, lineHeight, rightBot, dbg.Height - 1);
                                }
                                g.DrawString($"Legacy Trapezoid  theme={active}  score={max:F2}",
                                    new Font(FontFamily.GenericMonospace, 10), Brushes.Chartreuse, 10, 10);
                            }
                            dbg.Save(dir + @"\" + fname);
                        }
                        Main.AddLog($"ThemeScanArea (legacy trapezoid): {fname}");
                    }
                    catch (Exception ex)
                    {
                        Main.AddLog("ThemeScanArea legacy debug draw failed: " + ex.Message);
                    }
                }

                return active;
            }

            // Current: screenshot-signature theme detection
            int originX = 0, originY = 0;
            bool capturedImage = image == null;
            try
            {
                if (capturedImage)
                {
                    var (crop, ox, oy) = CaptureThemeRegion();
                    image = crop;
                    originX = ox;
                    originY = oy;

                    if (image == null || image.Height == 0)
                    {
                        closestThresh = 0;
                        return WFtheme.AUTO;
                    }
                }

                if (image == null || image.Height == 0)
                {
                    throw new Exception("Image height was 0");
                }

                double[] themeWeights = ComputeThemeWeights(image, originX, originY);

                double maxWeight = 0;
                WFtheme activeTheme = WFtheme.AUTO;
                for (int i = 0; i < themeWeights.Length; i++)
                {
                    Debug.Write(themeWeights[i].ToString("F2", Main.culture) + " ");
                    if (themeWeights[i] > maxWeight)
                    {
                        maxWeight = themeWeights[i];
                        activeTheme = (WFtheme)i;
                    }
                }
                Main.AddLog("CLOSEST THEME(" + maxWeight.ToString("F2", Main.culture) + "): " + activeTheme.ToString());
                closestThresh = maxWeight;
                if (_settings.ThemeSelection != WFtheme.AUTO)
                {
                    Main.AddLog("Theme overwrite present, setting to: " + _settings.ThemeSelection.ToString());
                    return _settings.ThemeSelection;
                }
                return activeTheme;
            }
            finally
            {
                if (capturedImage)
                    image?.Dispose();
            }
        }

        private static double[] ComputeThemeWeights(Bitmap image, int originX = 0, int originY = 0)
        {
            int nThemes = Enum.GetValues(typeof(WFtheme)).Cast<int>().Max() + 1;
            double[] weights = new double[nThemes];
            if (image == null || image.Height == 0) return weights;

            // Sample the same region the signatures were measured from: full width,
            // 200 px tall at 1080p (400 px at 4K).
            double sc = _window.ScreenScaling;
            int availableW = image.Width - originX;
            int availableH = image.Height - originY;
            if (availableW <= 0 || availableH <= 0) return weights;

            int regionW = availableW;
            int regionH = Math.Min(Math.Max(1, (int)Math.Round(200 * sc)), availableH);

            const int step = 4;
            int[] histogram = new int[4096];
            int sampled = 0;

            BitmapData data = image.LockBits(new Rectangle(originX, originY, regionW, regionH),
                ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = Math.Abs(data.Stride);
                byte[] pixels = new byte[stride * regionH];
                Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);

                for (int y = 0; y < regionH; y += step)
                {
                    int row = y * stride;
                    for (int x = 0; x < regionW; x += step)
                    {
                        int idx = row + x * 4;
                        int b = pixels[idx];
                        int g = pixels[idx + 1];
                        int r = pixels[idx + 2];
                        histogram[((r >> 4) << 8) | ((g >> 4) << 4) | (b >> 4)]++;
                        sampled++;
                    }
                }
            }
            finally
            {
                image.UnlockBits(data);
            }

            if (sampled == 0) return weights;

            // Score = sum(weight * sqrt(frequency)). The square root keeps large flat
            // areas (shared backgrounds) from dominating over small accent details.
            double invSamples = 1.0 / sampled;
            for (int i = 0; i < nThemes && i < ThemeSignatures.Length; i++)
            {
                double score = 0;
                foreach (SignatureColor signature in ThemeSignatures[i].Colors)
                {
                    int q = ((signature.Color.R >> 4) << 8)
                          | ((signature.Color.G >> 4) << 4)
                          | (signature.Color.B >> 4);
                    int count = histogram[q];
                    if (count > 0)
                        score += signature.Weight * Math.Sqrt(count * invSamples);
                }
                weights[i] = score;
            }

            if (_settings != null && _settings.Debug)
            {
                try
                {
                    int bestIndex = 0;
                    double bestScore = 0;
                    for (int i = 0; i < nThemes; i++)
                    {
                        if (weights[i] > bestScore)
                        {
                            bestScore = weights[i];
                            bestIndex = i;
                        }
                    }

                    string ts = DateTime.UtcNow.ToString("yyyy-MM-dd HH-mm-ssffffff", Main.culture);
                    string dir = Main.AppPath + @"\Debug";
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    string fname = $"ThemeScanArea_{ts}.png";
                    using (Bitmap dbg = image.Clone(new Rectangle(originX, originY, regionW, regionH), PixelFormat.Format32bppArgb))
                    using (Graphics g = Graphics.FromImage(dbg))
                    {
                        using (var pen = new Pen(Color.Red, 2f))
                        {
                            g.DrawRectangle(pen, 0, 0, dbg.Width - 1, dbg.Height - 1);
                        }
                        g.DrawString($"Theme signature scan theme={(WFtheme)bestIndex} score={bestScore:F3}",
                            new Font(FontFamily.GenericMonospace, 10), Brushes.Chartreuse, 10, 10);
                        dbg.Save(dir + @"\" + fname);
                    }
                    Main.AddLog($"ThemeScanArea (signature): {fname} region={regionW}x{regionH} at ({originX},{originY}) " +
                        $"samples={sampled} scale={sc:F2} ui={uiScaling:F2} dpi={_window.ScreenScaling:F2}");
                }
                catch (Exception ex)
                {
                    Main.AddLog("ThemeScanArea debug draw failed: " + ex.Message);
                }
            }
            return weights;
        }

        internal static double[] GetThemeWeightBreakdown(Bitmap image)
        {
            if (image == null || image.Height == 0)
                return Array.Empty<double>();
            return ComputeThemeWeights(image);
        }

        internal static (Color top, Color bot, int x, int y1, int y2) GetProbeColors(Bitmap image)
        {
            double sc = _window.ScreenScaling * Math.Max(uiScaling, 0.5);
            int probeX = (int)Math.Round(150 * sc);
            int probeY1 = (int)Math.Round(85 * sc);
            int probeY2 = (int)Math.Round(93 * sc);
            if (probeX >= image.Width || probeY1 >= image.Height)
                return (Color.Black, Color.Black, probeX, probeY1, probeY2);

            probeY2 = Math.Min(probeY2, image.Height - 1);
            int midY = (probeY1 + probeY2) / 2;
            int lineH = probeY2 - probeY1 + 1;

            BitmapData data = image.LockBits(new Rectangle(probeX, probeY1, 1, lineH),
                ImageLockMode.ReadOnly, image.PixelFormat);
            int stride = Math.Abs(data.Stride);
            byte[] pixels = new byte[stride * lineH];
            Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
            image.UnlockBits(data);

            long tR = 0, tG = 0, tB = 0, tCnt = 0, bR = 0, bG = 0, bB = 0, bCnt = 0;
            for (int row = 0; row < lineH; row++)
            {
                int idx = row * stride;
                int r = pixels[idx + 2], g = pixels[idx + 1], b = pixels[idx];
                if (probeY1 + row < midY) { tR += r; tG += g; tB += b; tCnt++; }
                else                      { bR += r; bG += g; bB += b; bCnt++; }
            }

            var top = Color.FromArgb((int)(tR / tCnt), (int)(tG / tCnt), (int)(tB / tCnt));
            var bot = Color.FromArgb((int)(bR / bCnt), (int)(bG / bCnt), (int)(bB / bCnt));
            return (top, bot, probeX, probeY1, probeY2);
        }
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, (int theme, int threshold)> _themeCache =
            new System.Collections.Concurrent.ConcurrentDictionary<int, (int theme, int threshold)>();

        private static WFtheme GetClosestTheme(Color clr, out int threshold)
        {
            int key = (clr.R << 16) | (clr.G << 8) | clr.B;
            if (_themeCache.TryGetValue(key, out var cached))
            {
                threshold = cached.threshold;
                return (WFtheme)cached.theme;
            }

            threshold = 999;
            WFtheme minTheme = WFtheme.CORPUS;
            foreach (WFtheme theme in (WFtheme[])Enum.GetValues(typeof(WFtheme)))
            {
                if ((int)theme >= 0) //ignore special theme values
                {
                    Color themeColor = ThemePrimary[(int)theme];
                    int tempThresh = ColorDifference(clr, themeColor);
                    if (tempThresh < threshold)
                    {
                        threshold = tempThresh;
                        minTheme = theme;
                    }
                }
            }
            _themeCache[key] = ((int)minTheme, threshold);
            return minTheme;
        }

        /// <summary>
        /// Checks if partName is close enough to valid to actually process
        /// </summary>
        /// <param name="partName">Scanned part name</param>
        /// <returns>If part name is close enough to valid to actually process</returns>
        internal static bool PartNameValid(string partName)
        {
            var processor = LanguageProcessorFactory.GetCurrentProcessor();
            return processor?.IsPartNameValid(partName) ?? false;
        }

        /// <summary>
        /// Gets the maximum allowed Levenshtein distance threshold for part name matching.
        /// Uses the current language processor's DistanceThresholdRatio for locale-aware thresholds.
        /// </summary>
        /// <param name="partNameLength">Length of the part name</param>
        /// <returns>Maximum allowed Levenshtein distance</returns>
        private static int GetMaxAllowedLevenshteinDistance(int partNameLength)
        {
            var processor = LanguageProcessorFactory.GetCurrentProcessor();
            double ratio = processor?.DistanceThresholdRatio ?? 0.5;
            return Math.Max((int)Math.Ceiling(partNameLength * ratio), 3);
        }

        /// <summary>
        /// Processes the image the user cropped in the selection
        /// </summary>
        /// <param name="snapItImage"></param>
        internal static void ProcessSnapIt(Bitmap snapItImage, Bitmap fullShot, Point snapItOrigin)
        {
            var watch = new Stopwatch();
            watch.Start();
            long start = watch.ElapsedMilliseconds;

            //timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH-mm-ssffffff", Main.culture);
            string timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH-mm-ssffffff", Main.culture);

            // Read UI scale from Warframe EE.cfg (native process only, not GFN).
            // Line: Flash.FlashDrawScale=VALUE  (missing = 100%, float rounding → nearest 5%)
            double configScale = -1;
            if (_settings.UserUiScaling > 0)
            {
                uiScaling = _settings.UserUiScaling / 100.0;
                Main.AddLog($"SnapIt: Using user-specified UI scaling: {uiScaling:P0}");
            }
            else if (!_settings.ForceLegacyDetection)
            {
                configScale = ReadUiScaleFromConfig();
                if (configScale > 0)
                {
                    uiScaling = configScale;
                    Main.AddLog($"SnapIt: Read UI scaling {configScale:P0} from EE.cfg");
                }
            }

            // Theme detection with correct uiScaling for accurate probe coords
            WFtheme theme = GetThemeWeighted(out _, fullShot);
            if ((int)theme < 0)
            {
                Main.AddLog("SnapIt: Theme detection failed");
                return;
            }

            if (_settings.Debug)
                snapItImage.Save(Main.AppPath + @"\Debug\SnapItImage_" + timestamp + ".png");
            Bitmap snapItImageFiltered = ScaleUpAndFilter(snapItImage, theme, out int[] rowHits, out int[] colHits);
            snapItImageFiltered.Save(Main.AppPath + @"\Debug\SnapItImageFiltered_" + timestamp + ".png");
            double imageScale = (double)snapItImageFiltered.Height / snapItImage.Height;
            // Fallback: detect UI scale from row analysis when config couldn't be read (e.g. GFN)
            // or when ForceLegacyDetection is enabled.
            // Skip when user has specified a custom UI scaling.
            if (_settings.UserUiScaling <= 0 && (configScale <= 0 || _settings.ForceLegacyDetection))
            {
                double detectedScale = DetectUiScale(rowHits, snapItImageFiltered.Width, snapItImageFiltered.Height, fullShot.Height);
                if (detectedScale > 0)
                {
                    uiScaling = detectedScale;
                    Main.AddLog($"SnapIt: Detected UI scaling {detectedScale:P0} from row analysis (fallback)");
                }
            }
            List<InventoryItem> foundParts = FindAllParts(snapItImageFiltered, snapItImage, rowHits, colHits); 
            long end = watch.ElapsedMilliseconds;
            Main.StatusUpdate("Completed snapit Processing(" + (end - start) + "ms)", 0);
            string csv = string.Empty;
            snapItImage.Dispose();
            snapItImageFiltered.Dispose();
            if (!File.Exists(applicationDirectory + @"\export " + DateTime.UtcNow.ToString("yyyy-MM-dd", Main.culture) + ".csv") && _settings.SnapitExport)
                csv += "ItemName,Plat,Ducats,Volume,Vaulted,Owned,partsDetected" + DateTime.UtcNow.ToString("yyyy-MM-dd", Main.culture) + Environment.NewLine;
            int resultCount = foundParts.Count;
            for (int i = 0; i < foundParts.Count; i++)
            {
                var part = foundParts[i];
                if (!PartNameValid(part.Name))
                {
                    if (_settings.Debug)
                        Main.AddLog($"SnapIt: Rejected invalid part name: \"{part.Name}\" (length after trim: {part.Name?.Replace(" ", "").Length ?? 0})");
                    foundParts.RemoveAt(i); //remove invalid part from list to not clog VerifyCount
                    i--; // Adjust index since we removed an item
                    resultCount--;
                    continue;
                }
                Debug.WriteLine($"Part  {i} out of {foundParts.Count}");
                string name = Main.dataBase.GetPartName(part.Name, out int levenDist, false, out bool multipleLowest);
                
                // Filter out results with excessively high Levenshtein distances (indicating no valid match)
                // 9999 is the default value when no match was found, and anything above 50% of string length is likely invalid
                // Also check for null names (can happen with non-English languages when no match was found)
                if (levenDist == 9999 || levenDist > GetMaxAllowedLevenshteinDistance(part.Name.Length) || string.IsNullOrEmpty(name))
                {
                    foundParts.RemoveAt(i); // remove invalid part from list
                    i--; // Adjust index since we removed an item
                    resultCount--;
                    continue;
                }
                
                string primeSetName = Data.GetSetName(name);
                if (levenDist > Math.Min(part.Name.Length, name.Length) / 3 || multipleLowest)
                {
                    //show warning triangle if the result is of questionable accuracy. The limit is basically arbitrary
                    part.Warning = true;
                }
                bool doWarn = part.Warning;
                part.Name = name;
                foundParts[i] = part;
                
                // Safely get market data with null checking
                if (!(Main.dataBase.marketData.GetValue(name) is JObject job))
                {
                    Main.AddLog($"MARKET DATA: No market data found for '{name}', skipping item");
                    foundParts.RemoveAt(i); // remove item with no market data
                    i--; // Adjust index since we removed an item
                    resultCount--;
                    continue;
                }
                
                string plat = job["plat"].ToObject<string>();
                string primeSetPlat = null;
                if (Main.dataBase.marketData.GetValue(primeSetName) is JObject primeSet)
                {
                    primeSetPlat = (string)primeSet["plat"];
                }
                string ducats = job["ducats"].ToObject<string>();
                string volume = job["volume"].ToObject<string>();
                
                bool vaulted = SafeCall(() => Main.dataBase.IsPartVaulted(name), false, "IsPartVaulted", name);
                bool mastered = SafeCall(() => Main.dataBase.IsPartMastered(name), false, "IsPartMastered", name);
                string partsOwned = SafeCall(() => Main.dataBase.PartsOwned(name), "0", "PartsOwned", name);
                
                string partsDetected = ""+part.Count;

                if (_settings.SnapitExport)
                {
                    var owned = string.IsNullOrEmpty(partsOwned) ? "0" : partsOwned;
                    csv += name + "," + plat + "," + ducats + "," + volume + "," + vaulted.ToString(Main.culture) + "," + owned + "," + partsDetected + ", \"\"" + Environment.NewLine;
                }

                int origX = (int)(part.Bounding.X / imageScale);
                int origY = (int)(part.Bounding.Y / imageScale);
                int origW = (int)(part.Bounding.Width / imageScale);

                int width = (int)(origW * _window.ScreenScaling);
                if (width < _settings.MinOverlayWidth)
                {
                    //if (width < 50)
                    //    continue;
                    width = _settings.MinOverlayWidth;
                }
                else if (width > _settings.MaxOverlayWidth)
                {
                    width = _settings.MaxOverlayWidth;
                }


                Main.RunOnUIThread(() =>
                {
                    Overlay itemOverlay = new Overlay();
                    itemOverlay.LoadTextData(name, plat, primeSetPlat, ducats, volume, vaulted, mastered, partsOwned, partsDetected, false, doWarn);
                    itemOverlay.toSnapit();
                    itemOverlay.Resize(width);
                    itemOverlay.Display((int)((_window.Window.X + snapItOrigin.X * _window.DpiScaling + origX) / _window.DpiScaling - width / 8.0), (int)((_window.Window.Y + snapItOrigin.Y * _window.DpiScaling + origY - itemOverlay.Height * _window.DpiScaling) / _window.DpiScaling), _settings.SnapItDelay);
                });
            }

            if (_settings.DoSnapItCount && resultCount > 0)
                Main.RunOnUIThread(() =>
                {
                    VerifyCount.ShowVerifyCount(foundParts);
                 });

            if (Main.snapItOverlayWindow.tempImage is object)
                Main.snapItOverlayWindow.tempImage.Dispose();
            end = watch.ElapsedMilliseconds;
            if (resultCount == 0)
            {
                Main.StatusUpdate("Couldn't find any items to display (took " + (end - start) + "ms) ", 1);
                Main.RunOnUIThread(() =>
                {
                    Main.SpawnErrorPopup(DateTime.UtcNow);
                });

            } 
            else
            {
                Main.StatusUpdate("Completed snapit Displaying(" + (end - start) + "ms)", 0);
            }
            watch.Stop();
            Main.AddLog("Snap-it finished, displayed reward count:" + resultCount + ", time: " + (end - start) + "ms");
            if (_settings.SnapitExport)
            {
                File.AppendAllText(applicationDirectory + @"\export " + DateTime.UtcNow.ToString("yyyy-MM-dd", Main.culture) + ".csv", csv);
            }
        }

        private static List<Tuple<Bitmap, Rectangle>> DivideSnapZones (Bitmap filteredImage, Bitmap filteredImageClean, int[] rowHits, int[] colHits) 
        {
            List<Tuple<Bitmap, Rectangle>> zones = new List<Tuple<Bitmap, Rectangle>>();
            Pen brown = new Pen(Brushes.Brown);
            Pen white = new Pen(Brushes.White);

            //find rows
            List<Tuple<int, int>> rows = new List<Tuple<int, int>>(); //item1 = row top, item2 = row height
            int i = 0;
            int rowHeight = 0;
            while (i < filteredImage.Height)
            {
                if ( (double)(rowHits[i]) / filteredImage.Width > _settings.SnapRowTextDensity) {
                    int j = 0;
                    while ( i+j < filteredImage.Height && (double)(rowHits[i+j]) / filteredImage.Width > _settings.SnapRowEmptyDensity)
                    {
                        j++;
                    }
                    if (j > 3) //only add "rows" of reasonable height
                    {
                        rows.Add(Tuple.Create(i, j));
                        rowHeight += j;
                    }

                    i += j;
                } else
                {
                    i++;
                }
            }
            rowHeight /= Math.Max(rows.Count, 1);

            //combine adjacent rows into one block of text
            i = 0;

            using (Graphics g = Graphics.FromImage(filteredImage))
            {
                using (Graphics gClean = Graphics.FromImage(filteredImageClean))
                {
                    while (i + 1 < rows.Count)
                    {

                        g.DrawLine(brown, 0, rows[i].Item1 + rows[i].Item2, 10000, rows[i].Item1 + rows[i].Item2);
                        gClean.DrawLine(white, 0, rows[i].Item1 + rows[i].Item2, 10000, rows[i].Item1 + rows[i].Item2);
                        if (rows[i].Item1 + rows[i].Item2 + rowHeight > rows[i + 1].Item1)
                        {
                            rows[i + 1] = Tuple.Create(rows[i].Item1, rows[i + 1].Item1 - rows[i].Item1 + rows[i + 1].Item2);
                            rows.RemoveAt(i);
                        }
                        else
                        {
                            i++;
                        }
                    }
                }
            }

            //find columns
            List<Tuple<int, int>> cols = new List<Tuple<int, int>>(); //item1 = col start, item2 = col width

            int colStart = 0;
            i = 0;
            while (i + 1< filteredImage.Width)
            {
                if ((double)(colHits[i]) / filteredImage.Height < _settings.SnapColEmptyDensity)
                {
                    int j = 0;
                    while (i + j + 1< filteredImage.Width && (double)(colHits[i + j]) / filteredImage.Width < _settings.SnapColEmptyDensity)
                    {
                        j++;
                    }
                    if (j > rowHeight / 2)
                    {
                        if (i != 0)
                        {
                            cols.Add(Tuple.Create(colStart, i - colStart));
                        }
                        colStart = i + j + 1;
                    }
                    i += j;
                }
                i += 1;
            }
            if (i != colStart)
            {
                cols.Add(Tuple.Create(colStart, i - colStart));
            }

            //divide image into text blocks
            for (i = 0; i < rows.Count; i++)
            {
                for ( int j = 0; j < cols.Count; j++)
                {
                    int top = Math.Max(rows[i].Item1 - (rowHeight / 2), 0);
                    int height = Math.Min(rows[i].Item2 + rowHeight, filteredImageClean.Height - top - 1);
                    int left = Math.Max(cols[j].Item1 - (rowHeight / 4), 0);
                    int width = Math.Min(cols[j].Item2 + (rowHeight / 2), filteredImageClean.Width - left - 1);
                    Rectangle cloneRect = new Rectangle(left, top, width, height);
                    Tuple<Bitmap, Rectangle> temp = Tuple.Create(filteredImageClean.Clone(cloneRect, filteredImageClean.PixelFormat), cloneRect);
                    zones.Add(temp);
                }
            }

            using (Graphics g = Graphics.FromImage(filteredImage))
            {
                foreach (Tuple<Bitmap, Rectangle> tup in zones)
                {
                    g.DrawRectangle(brown, tup.Item2);
                }
                g.DrawRectangle(brown, 0, 0, rowHeight / 2, rowHeight);
            }

            brown.Dispose();
            white.Dispose();
            return zones;
        }

        private static List<Tuple<String, Rectangle>> GetTextWithBoundsFromImage(TesseractEngine engine, Bitmap image, int rectXOffset, int rectYOffset)
        {
            // Use single PSM mode for deterministic results
            // SparseText is best for SnapIt: finds text anywhere in the image regardless of layout
            var results = new List<Tuple<String, Rectangle>>();

            // Upscale small zones before OCR so Tesseract sees adequately-sized text.
            // At 4K 100% menu scale, zone text can be ~12-14px — too small for reliable
            // character segmentation (e.g. "Link" loses strokes → "in"). Target ≥80px height.
            double scale = 1.0;
            Bitmap scaledImage = null;
            if (image.Height < 80)
            {
                scale = Math.Max(2.0, Math.Ceiling(80.0 / image.Height));
                int sw = (int)(image.Width * scale);
                int sh = (int)(image.Height * scale);
                scaledImage = new Bitmap(sw, sh);
                scaledImage.SetResolution(image.HorizontalResolution, image.VerticalResolution);
                using (var g = Graphics.FromImage(scaledImage))
                {
                    g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                    g.DrawImage(image, 0, 0, sw, sh);
                }
            }

            try
            {
                using (var page = engine.Process(scaledImage ?? image, PageSegMode.SparseText))
                {
                    using (var iterator = page.GetIterator())
                    {
                        iterator.Begin();
                        do
                        {
                            string currentWord = iterator.GetText(PageIteratorLevel.TextLine);
                            iterator.TryGetBoundingBox(PageIteratorLevel.TextLine, out Rect tempbounds);
                            // Scale bounds back to original coordinate space when upscaled
                            Rectangle bounds = new Rectangle(
                                (int)(tempbounds.X1 / scale) + rectXOffset,
                                (int)(tempbounds.Y1 / scale) + rectYOffset,
                                (int)(tempbounds.Width / scale),
                                (int)(tempbounds.Height / scale));
                            if (currentWord != null)
                            {
                                currentWord = currentWord.Trim();
                                if (currentWord.Length > 0)
                                {
                                    results.Add(Tuple.Create(currentWord, bounds));
                                }
                            }
                        }
                        while (iterator.Next(PageIteratorLevel.TextLine));
                    }
                }
            }
            catch (Exception ex)
            {
                // Log OCR extraction failure for debugging
                Main.AddLog($"OCR extraction failed in GetTextWithBoundsFromImage: {ex.Message}\n{ex}");
            }
            finally
            {
                scaledImage?.Dispose();
            }
            return results;
        }

        
        /// <summary>
        /// Filters out any group of words and addes them all into a single InventoryItem, containing the found words as well as the bounds within they reside.
        /// </summary>
        /// <returns>List of found items</returns>
        private static List<InventoryItem> FindAllParts(Bitmap filteredImage, Bitmap unfilteredImage, int[] rowHits, int[] colHits)
        {
            Bitmap filteredImageClean = new Bitmap(filteredImage);
            DateTime time = DateTime.UtcNow;
            string timestamp = time.ToString("yyyy-MM-dd HH-mm-ssffffff", Main.culture);
            List<Tuple<List<InventoryItem>, Rectangle>> foundItems = new List<Tuple<List<InventoryItem>, Rectangle>>(); //List containing Tuples of overlapping InventoryItems and their combined bounds
            int numberTooLarge = 0;
            int numberTooFewCharacters = 0;
            int numberTooLargeButEnoughCharacters = 0;
            var orange = new Pen(Brushes.Orange);
            var red = new SolidBrush(Color.FromArgb(100, 139, 0, 0));
            var green = new SolidBrush(Color.FromArgb(100, 255, 165, 0));
            var greenp = new Pen(green);
            var pinkP = new Pen(Brushes.Pink);
            var font = new Font("Arial", 16);
            List<Tuple<Bitmap, Rectangle>> zones;
            int snapThreads;
            if ( _settings.SnapMultiThreaded)
            {
                zones = DivideSnapZones(filteredImage, filteredImageClean, rowHits, colHits);
                // Fallback to single-threaded for large layouts to avoid threading issues
                if (zones.Count > 12) // Too many zones means fragmentation is occurring
                {
                    // Dispose existing Bitmaps before replacing zones
                    foreach (var zone in zones)
                    {
                        try
                        {
                            zone.Item1?.Dispose();
                        }
                        catch
                        {
                            // Ignore disposal errors
                        }
                    }
                    
                    // Fallback to single-threaded for large layouts to avoid threading issues
                    zones = new List<Tuple<Bitmap, Rectangle>> { Tuple.Create(filteredImageClean, new Rectangle(0, 0, filteredImageClean.Width, filteredImageClean.Height)) };
                    snapThreads = 1;
                    // Keep the zones but process them single-threaded
                }
                else if (zones.Count > 8) // Large but reasonable number of zones
                {
                    // Large but reasonable number of zones
                    snapThreads = 1;
                }
                else
                {
                    snapThreads = 4;
                }
            } else
            {
                zones = new List<Tuple<Bitmap, Rectangle>> { Tuple.Create(filteredImageClean, new Rectangle(0, 0, filteredImageClean.Width, filteredImageClean.Height)) };
                snapThreads = 1;
            }

            // Initialize results list early for single zone mode
            List<InventoryItem> results = new List<InventoryItem>();
            Task < List<Tuple<String, Rectangle>>>[] snapTasks = new Task<List<Tuple<String, Rectangle>>>[snapThreads];
            for (int i = 0; i < snapThreads; i++)
            {
                int tempI = i;
                snapTasks[i] = Task.Run(() =>
                {
                    List<Tuple<String, Rectangle>> taskResults = new List<Tuple<String, Rectangle>>();
                    int zonesProcessed = 0;
                    for (int j = tempI; j < zones.Count; j += snapThreads)
                    {
                        //process images
                        List<Tuple<String, Rectangle>> currentResult = GetTextWithBoundsFromImage(_tesseractService.Engines[tempI], zones[j].Item1, zones[j].Item2.X, zones[j].Item2.Y);
                        taskResults.AddRange(currentResult);
                        zonesProcessed++;
                    }
                    // Thread processing complete
                    return taskResults;
                });
            }
            Task.WaitAll(snapTasks);

            // Dispose all zone bitmaps after processing is complete (except filteredImageClean which is disposed later)
            foreach (var zone in zones)
            {
                try
                {
                    // Skip disposing filteredImageClean as it's needed by GetItemCounts() and disposed later
                    if (!ReferenceEquals(zone.Item1, filteredImageClean))
                    {
                        zone.Item1?.Dispose();
                    }
                }
                catch
                {
                    // Ignore disposal errors
                }
            }

            // Get processor once outside loops for performance
            var processor = LanguageProcessorFactory.GetCurrentProcessor();

            for (int threadNum = 0; threadNum < snapThreads; threadNum++)
            {
                foreach (Tuple<String,Rectangle> wordResult in snapTasks[threadNum].Result)
                {
                    string currentLine = wordResult.Item1;
                    Rectangle bounds = wordResult.Item2;
                    
                    // Split line into individual words for proper filtering
                    var words = currentLine.Split(WordSplitChars, StringSplitOptions.RemoveEmptyEntries);
                    var filteredWords = new List<string>();
                    
                    // Filter individual words as intended
                    foreach (var word in words)
                    {
                        if (processor == null || !processor.ShouldFilterWord(word))
                        {
                            filteredWords.Add(word);
                        }
                        else if (word.Length <= 3)
                        {
                            numberTooFewCharacters++;
                        }
                    }
                    
                    // If all words were filtered, skip this line
                    if (filteredWords.Count == 0)
                    {
                        if (_settings.Debug)
                            Main.AddLog($"SnapIt: All words filtered from line: \"{currentLine}\"");
                        continue;
                    }
                    
                    // Reconstruct the filtered line
                    string currentWord = string.Join(" ", filteredWords);
                    //word is valid start comparing to others
                    // CJK text wraps across multiple lines more often, so increase vertical padding
                    // to ensure multi-line item names get grouped into a single item
                    int VerticalPad = IsCJKLocale() 
                        ? bounds.Height * 3 / 4  // Moderate padding for CJK multi-line grouping (not full height to avoid cross-item merging)
                        : bounds.Height / 2;
                    // Reduce horizontal padding for CJK to prevent cross-item horizontal merging
                    // CJK item tiles in the SnapIt grid are close together, so large horizontal padding
                    // causes padded bounds to overlap with adjacent items
                    double hMargin = IsCJKLocale() 
                        ? Math.Min(_settings.SnapItHorizontalNameMargin, 0.3)  // Cap at 0.3 for CJK
                        : Math.Max(_settings.SnapItHorizontalNameMargin, 0.2);  // Min 0.2 for Latin to bridge horizontal text splits
                    int HorizontalPad = (int)(bounds.Height * hMargin);
                    
                                        
                    var paddedBounds = new Rectangle(bounds.X - HorizontalPad, bounds.Y - VerticalPad, bounds.Width + HorizontalPad * 2, bounds.Height + VerticalPad * 2);
                    //var paddedBounds = new Rectangle(bounds.X - bounds.Height / 3, bounds.Y - bounds.Height / 3, bounds.Width + bounds.Height, bounds.Height + bounds.Height / 2);

                    using (Graphics g = Graphics.FromImage(filteredImage))
                    {
                        // CJK characters are inherently larger than Latin, so use higher thresholds
                        // Also CJK 3-char words like 리시버/설계도/槍機/藍圖 are valid item name fragments
                        bool isCJK = IsCJKLocale();
                        double sizeScale = _window.ScreenScaling * Math.Min(uiScaling, 1.0);
                        int sizeThresholdH = isCJK ? (int)(80 * sizeScale) : (int)(50 * sizeScale);
                        int sizeThresholdW = isCJK ? (int)(120 * sizeScale) : (int)(84 * sizeScale);
                        int minCharLength = isCJK ? 2 : 3; // CJK packs more info per character
                        
                        if (paddedBounds.Height > sizeThresholdH || paddedBounds.Width > sizeThresholdW)
                        { //Determine whether or not the box is too large, false positives in OCR can scan items (such as neuroptics, chassis or systems) as a character(s).
                            if (currentWord.Length > minCharLength)
                            { // enough characters in a box too large is likely going to be good, pass it but mark as potentially bad
                                g.DrawRectangle(orange, paddedBounds);
                                numberTooLargeButEnoughCharacters++;
                            }
                            else
                            {
                                Main.AddLog($"SnapIt: Rejected oversized box with short text: \"{currentWord}\" (bounds: {paddedBounds.Width}x{paddedBounds.Height})");
                                g.FillRectangle(red, paddedBounds);
                                numberTooLarge++;
                                continue;
                            }
                        }
                        else
                        {
                            // Words already filtered at individual level above
                            g.DrawRectangle(pinkP, paddedBounds);
                        }
                        g.DrawRectangle(greenp, bounds);
                        g.DrawString(currentWord, font, Brushes.Pink, new Point(paddedBounds.X, paddedBounds.Y));

                    }
                    int i = foundItems.Count - 1;
                    
                    // Max combined width to prevent merging text from different items in the grid
                    // Each item tile is roughly 130-140px wide at 1080p; cap at 160px to allow
                    // multi-line wrapping within one item but prevent cross-item cascading merges
                    int maxGroupWidth = (int)(180 * _window.ScreenScaling * Math.Min(uiScaling, 1.0));

                    for (; i >= 0; i--)
                    {
                        if (foundItems[i].Item2.IntersectsWith(paddedBounds))
                        {
                            // Check if merging would create an unreasonably wide group
                            int combinedLeft = Math.Min(foundItems[i].Item2.Left, paddedBounds.Left);
                            int combinedRight = Math.Max(foundItems[i].Item2.Right, paddedBounds.Right);
                            int combinedWidth = combinedRight - combinedLeft;
                            if (combinedWidth <= maxGroupWidth)
                                break; // OK to merge
                            // else: skip this group, too wide — would merge across items
                        }
                    }

                    // Fallback: if no intersecting group found, try proximity-based merge
                    // for Tesseract line-split fragments. Only merge with single-fragment
                    // groups to prevent cascade, and skip very short text (OCR noise).
                    // CJK/Japanese/Korean tokens are meaningful at shorter lengths, so use
                    // locale-aware threshold (3 for CJK, 5 for Latin).
                    if (i == -1 && foundItems.Count > 0)
                    {
                        int bestIdx = -1;
                        int bestGap = int.MaxValue;
                        int minMergeLen = IsCJKLocale() ? 3 : 5;
                        for (int p = foundItems.Count - 1; p >= 0; p--)
                        {
                            if (foundItems[p].Item1.Count != 1) continue;
                            if (foundItems[p].Item1[0].Name.Length < minMergeLen) continue;
                            if (currentWord.Length < minMergeLen) continue;
                            var groupBounds = foundItems[p].Item2;
                            int vertGap = Math.Max(0, Math.Max(paddedBounds.Top - groupBounds.Bottom, groupBounds.Top - paddedBounds.Bottom));
                            int avgHeight = (paddedBounds.Height + groupBounds.Height) / 2;
                            if (vertGap <= avgHeight && vertGap < bestGap)
                            {
                                int overlapLeft = Math.Max(paddedBounds.Left, groupBounds.Left);
                                int overlapRight = Math.Min(paddedBounds.Right, groupBounds.Right);
                                if (overlapRight > overlapLeft)
                                {
                                    int combinedLeft = Math.Min(groupBounds.Left, paddedBounds.Left);
                                    int combinedRight = Math.Max(groupBounds.Right, paddedBounds.Right);
                                    if (combinedRight - combinedLeft <= maxGroupWidth)
                                    {
                                        bestIdx = p;
                                        bestGap = vertGap;
                                    }
                                }
                            }
                        }
                        if (bestIdx >= 0)
                        {
                            if (_settings.Debug)
                                Main.AddLog($"SnapIt: Proximity merging \"{currentWord}\" with existing group (gap={bestGap}, avgH={((paddedBounds.Height + foundItems[bestIdx].Item2.Height) / 2)})");
                            i = bestIdx;
                        }
                    }

                    if (i == -1)
                    {
                        //New entry added by creating a tuple. Item1 in tuple is list with just the newly found item, Item2 is its bounds
                        foundItems.Add(Tuple.Create(new List<InventoryItem> { new InventoryItem(currentWord, paddedBounds) }, paddedBounds )); 
                    }
                    else
                    {
                        int left = Math.Min(foundItems[i].Item2.Left, paddedBounds.Left);
                        int top = Math.Min(foundItems[i].Item2.Top, paddedBounds.Top);
                        int right = Math.Max(foundItems[i].Item2.Right, paddedBounds.Right);
                        int bot = Math.Max(foundItems[i].Item2.Bottom, paddedBounds.Bottom);

                        Rectangle combinedBounds = new Rectangle(left, top, right - left, bot - top);
                                    
                        List<InventoryItem> tempList = new List<InventoryItem>(foundItems[i].Item1) { new InventoryItem(currentWord, paddedBounds) };
                        foundItems.RemoveAt(i);
                        foundItems.Add(Tuple.Create(tempList, combinedBounds));
                    }
                }
            }

            // Process item groups
            foreach( Tuple<List<InventoryItem>, Rectangle> itemGroup in foundItems)
            {
                //Sort order for component words to appear in. If large height difference, sort vertically. If small height difference, sort horizontally
                itemGroup.Item1.Sort( (i1, i2) => Math.Abs(i1.Bounding.Top - i2.Bounding.Top) > i1.Bounding.Height/8
                    ? i1.Bounding.Top - i2.Bounding.Top
                    : i1.Bounding.Left - i2.Bounding.Left);

                //Combine into item name
                String name = "";
                foreach(InventoryItem i1 in itemGroup.Item1)
                {
                    name += (i1.Name + " ");
                }
                name = name.Trim();
                results.Add(new InventoryItem(name, itemGroup.Item2));
            }

            // Final results processed

            if ( _settings.DoSnapItCount)
            {
                GetItemCounts(filteredImage, filteredImageClean, unfilteredImage, results, font);
            }

            filteredImageClean.Dispose();
            red.Dispose();
            green.Dispose();
            orange.Dispose();
            pinkP.Dispose();
            greenp.Dispose();
            font.Dispose();
            if (numberTooLarge > .3 * foundItems.Count || numberTooFewCharacters > .4 * foundItems.Count)
            {
                //Log old noise level heuristics
                Main.AddLog("numberTooLarge: " + numberTooLarge + ", numberTooFewCharacters: " + numberTooFewCharacters + ", numberTooLargeButEnoughCharacters: " + numberTooLargeButEnoughCharacters + ", foundItems.Count: " + foundItems.Count);
            }

            if (_settings.Debug)
                filteredImage.Save(Main.AppPath + @"\Debug\SnapItImageBounds_" + timestamp + ".png");
            return results;
        }

        /// <summary>
        /// Gets the item count of an item by estimating what regions should contain item counts. Filters out noise in the image, aggressiveness based on <c>threshold</c>
        /// </summary>
        /// <param name="filteredImage">Image to draw debug markings on</param>
        /// <param name="filteredImageClean">Image to use for scan</param>
        /// <param name="foundItems">Item list, used to deduce grid system. Modified to add Count for items</param>
        /// <param name="threshold">If the amount of adjacent black pixels (including itself) is below this number, it will be converted to white before the number scanning</param>
        /// <param name="font">Font used for debug marking</param>
        /// <returns>Nothing, but if successful <c>foundItems</c> will be modified</returns>
        private static void GetItemCounts(Bitmap filteredImage, Bitmap filteredImageClean, Bitmap unfilteredImage, List<InventoryItem> foundItems, Font font)
        {
            Main.AddLog("Starting Item Counting");
            Pen darkCyan = new Pen(Brushes.DarkCyan);
            Pen red = new Pen(Brushes.Red);
            Pen cyan = new Pen(Brushes.Cyan);
            using (Graphics g = Graphics.FromImage(filteredImage))
            {

                //features of grid system
                List<Rectangle> Columns = new List<Rectangle>();
                List<Rectangle> Rows = new List<Rectangle>();

                //sort for easier processing in loop below
                List<InventoryItem> foundItemsBottom = foundItems.OrderBy(o => o.Bounding.Bottom).ToList();
                //filter out bad parts for more accurate grid
                bool itemRemoved = false;
                for (int i = 0; i < foundItemsBottom.Count; i+=(itemRemoved ? 0 : 1))
                {
                    itemRemoved = false;
                    if (!PartNameValid(foundItemsBottom[i].Name))
                    {
                        foundItemsBottom.RemoveAt(i);
                        itemRemoved = true;
                    }
                }
                List<InventoryItem> foundItemsLeft = foundItemsBottom.OrderBy(o => o.Bounding.Left).ToList();


                for (int i = 0; i < foundItemsBottom.Count; i++)
                {
                    Rectangle currRow = new Rectangle(0, foundItemsBottom[i].Bounding.Y, 10000, foundItemsBottom[i].Bounding.Height);
                    Rectangle currColumn = new Rectangle(foundItemsLeft[i].Bounding.X, 0, foundItemsLeft[i].Bounding.Width, 10000);

                    //find or improve latest ColumnsRight
                    if (Rows.Count == 0 || !currRow.IntersectsWith(Rows.Last()))
                    {
                        Rows.Add(currRow);
                    }
                    else
                    {
                        if (currRow.Bottom < Rows.Last().Bottom)
                        {
                            Rows[Rows.Count - 1] = new Rectangle(0, Rows.Last().Y, 10000, currRow.Bottom - Rows.Last().Top);
                        }
                        if (Rows.Count != 1 && currColumn.Top > Columns.Last().Top)
                        {
                            Rows[Rows.Count - 1] = new Rectangle(0, currRow.Y, 10000, Rows.Last().Bottom - currRow.Top);
                        }
                    }

                    //find or improve latest ColumnsRight
                    if (Columns.Count == 0 || !currColumn.IntersectsWith(Columns.Last()))
                    {
                        Columns.Add(currColumn);
                    }
                    else
                    {
                        if (currColumn.Right < Columns.Last().Right)
                        {
                            Columns[Columns.Count - 1] = new Rectangle(Columns.Last().X, 0, currColumn.Right - Columns.Last().X, 10000);
                        }
                        if (Columns.Count != 1 && currColumn.Left > Columns.Last().Left)
                        {
                            Columns[Columns.Count - 1] = new Rectangle(currColumn.X, 0, Columns.Last().Right - currColumn.X, 10000);
                        }
                    }

                }

                //draw debug markings for grid system
                for (int i = 0; i < Columns.Count; i++)
                {
                    g.DrawLine(darkCyan, Columns[i].Right, 0, Columns[i].Right, 10000);
                    g.DrawLine(darkCyan, Columns[i].X, 0, Columns[i].X, 10000);
                }
                for (int i = 0; i < Rows.Count; i++)
                {
                    g.DrawLine(darkCyan, 0, Rows[i].Bottom, 10000, Rows[i].Bottom);
                }



                double widthMultiplier = (_settings.DoCustomNumberBoxWidth ? _settings.SnapItNumberBoxWidth : 0.4);
                //Process grid system
                for (int i = 0; i < Rows.Count; i++)
                {
                    for (int j = 0; j < Columns.Count; j++)
                    {
                        //edges of current area to scan
                        int Left = (j == 0 ? 0 : (Columns[j - 1].Right + Columns[j].X) / 2);
                        int Top = (i == 0 ? 0 : Rows[i - 1].Bottom);
                        int Width = Math.Min((int)((Columns[j].Right - Left) * widthMultiplier), filteredImage.Size.Width - Left);
                        int Height = Math.Min((Rows[i].Bottom - Top) / 3, filteredImage.Size.Height - Top);

                        Rectangle cloneRect = new Rectangle(Left, Top, Width, Height);
                        g.DrawRectangle(cyan, cloneRect);
                        Bitmap cloneBitmap = filteredImageClean.Clone(cloneRect, filteredImageClean.PixelFormat);
                        Bitmap cloneBitmapColoured = unfilteredImage.Clone(cloneRect, filteredImageClean.PixelFormat);



                        //get cloneBitmap as array for fast access
                        int imgWidth = cloneBitmap.Width;
                        int imgHeight = cloneBitmap.Height;
                        BitmapData lockedBitmapData = cloneBitmap.LockBits(new Rectangle(0, 0, imgWidth, cloneBitmap.Height), ImageLockMode.WriteOnly, cloneBitmap.PixelFormat);
                        int numbytes = Math.Abs(lockedBitmapData.Stride) * lockedBitmapData.Height;
                        byte[] LockedBitmapBytes = new byte[numbytes]; //Format is ARGB, in order BGRA
                        Marshal.Copy(lockedBitmapData.Scan0, LockedBitmapBytes, 0, numbytes);
                        cloneBitmap.UnlockBits(lockedBitmapData);

                        //find "center of mass" for black pixels in the area
                        int x = 0;
                        int y = 0;
                        int index;
                        int xCenter = 0;
                        int yCenter = 0;
                        int sumBlack = 1;
                        for(index = 0; index < numbytes; index += 4)
                        {
                            if(LockedBitmapBytes[index] == 0 &&  LockedBitmapBytes[index + 1] == 0 && LockedBitmapBytes[index + 2] == 0 && LockedBitmapBytes[index + 3] == 255)
                            {
                                y = (index / 4) / imgWidth;
                                x = (index / 4) % imgWidth;
                                yCenter += y;
                                xCenter += x;
                                sumBlack++;
                            }
                        }
                        xCenter /= sumBlack;
                        yCenter /= sumBlack;


                        if (sumBlack < Height ) continue; //not enough black = ignore and move on

                        //mark first-pass center
                        filteredImage.SetPixel(Left + xCenter, Top + yCenter, Color.Red);

                        
                        int minToEdge = Math.Min( Math.Min(xCenter, imgWidth - xCenter), Math.Min(yCenter, imgHeight - yCenter)); //get the distance to closest edge of image
                        //we're expected to be within the checkmark + circle, find closest black pixel to find some part of it to start at
                        for (int dist = 0; dist < minToEdge; dist++)
                        {
                            x = xCenter + dist;
                            y = yCenter;
                            index = 4 * (x + y * imgWidth);
                            if (LockedBitmapBytes[index] == 0 && LockedBitmapBytes[index + 1] == 0 && LockedBitmapBytes[index + 2] == 0 && LockedBitmapBytes[index + 3] == 255)
                            {
                                break;
                            }

                            x = xCenter - dist;
                            y = yCenter;
                            index = 4 * (x + y * imgWidth);
                            if (LockedBitmapBytes[index] == 0 && LockedBitmapBytes[index + 1] == 0 && LockedBitmapBytes[index + 2] == 0 && LockedBitmapBytes[index + 3] == 255)
                            {
                                break;
                            }

                            x = xCenter;
                            y = yCenter + dist;
                            index = 4 * (x + y * imgWidth);
                            if (LockedBitmapBytes[index] == 0 && LockedBitmapBytes[index + 1] == 0 && LockedBitmapBytes[index + 2] == 0 && LockedBitmapBytes[index + 3] == 255)
                            {
                                break;
                            }

                            x = xCenter;
                            y = yCenter - dist;
                            index = 4 * (x + y * imgWidth);
                            if (LockedBitmapBytes[index] == 0 && LockedBitmapBytes[index + 1] == 0 && LockedBitmapBytes[index + 2] == 0 && LockedBitmapBytes[index + 3] == 255)
                            {
                                break;
                            }
                        }

                        //find "center of mass" for just the circle+checkmark icon
                        int xCenterNew = x;
                        int yCenterNew = y;
                        int rightmost = 0; //rightmost edge of circle+checkmark icon
                        sumBlack = 1;
                        //use "flood search" approach from the pixel found above to find the whole checkmark+circle icon
                        Stack<Point> searchSpace = new Stack<Point>();
                        HashSet<Point> pixelChecked = new HashSet<Point>();
                        searchSpace.Push(new Point(x, y));
                        while(searchSpace.Count > 0)
                        {
                            Point p = searchSpace.Pop();
                            if (pixelChecked.Add(p))
                            {
                                for (int xOff = -2; xOff <= 2; xOff++)
                                {
                                    for (int yOff = -2; yOff <= 2; yOff++)
                                    {
                                        if (p.X + xOff > 0 && p.X + xOff < imgWidth && p.Y + yOff > 0 && p.Y + yOff < imgHeight)
                                        {
                                            index = 4 * (p.X + xOff + (p.Y + yOff) * imgWidth);
                                            if (LockedBitmapBytes[index] == 0 && LockedBitmapBytes[index + 1] == 0 && LockedBitmapBytes[index + 2] == 0 && LockedBitmapBytes[index + 3] == 255)
                                            {
                                                searchSpace.Push(new Point(p.X + xOff, p.Y + yOff));
                                                //cloneBitmap.SetPixel(p.X + xOff, p.Y + yOff, Color.Green); //debugging markings, uncomment as needed
                                                xCenterNew += p.X + xOff;
                                                yCenterNew += p.Y + yOff;
                                                sumBlack++;
                                                if (p.X + xOff > rightmost)
                                                    rightmost = p.X + xOff;
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        if (sumBlack < Height) continue; //not enough black = ignore and move on

                        xCenterNew /= sumBlack;
                        yCenterNew /= sumBlack;

                        //Search slight bit up and down to get well within the long line of the checkmark
                        int lowest = yCenterNew + 1000;
                        int highest = yCenterNew - 1000;
                        for (int yOff = -5; yOff < 5; yOff++)
                        {
                            int checkY = yCenterNew + yOff;
                            if (checkY > 0 && checkY < imgHeight)
                            {
                                index = 4 * (xCenterNew + (checkY) * imgWidth);
                                if (LockedBitmapBytes[index] == 0 && LockedBitmapBytes[index + 1] == 0 && LockedBitmapBytes[index + 2] == 0 && LockedBitmapBytes[index + 3] == 255)
                                {
                                    if (checkY > highest)
                                        highest = checkY;

                                    if (checkY < lowest)
                                        lowest = checkY;
                                }
                            }
                        }
                        yCenterNew = (highest + lowest) / 2;


                        //mark second-pass center
                        filteredImage.SetPixel(Left + xCenterNew, Top + yCenterNew, Color.Magenta);

                        //debugging markings and save, uncomment as needed
                        //cloneBitmap.SetPixel(xCenter, yCenter, Color.Red);
                        //cloneBitmap.SetPixel(xCenterNew, yCenterNew, Color.Magenta);
                        //cloneBitmap.Save(Main.AppPath + @"\Debug\NumberCenter_" + i + "_" + j + "_" + sumBlack + "_" + timestamp + ".png");
                        //cloneBitmapColoured.Save(Main.AppPath + @"\Debug\ColoredNumberCenter_" + i + "_" + j + "_" + sumBlack + "_" + timestamp + ".png");

                        //get cloneBitmapColoured as array for fast access
                        imgHeight = cloneBitmapColoured.Height;
                        imgWidth = cloneBitmapColoured.Width;
                        lockedBitmapData = cloneBitmapColoured.LockBits(new Rectangle(0, 0, imgWidth, cloneBitmapColoured.Height), ImageLockMode.WriteOnly, cloneBitmapColoured.PixelFormat);
                        numbytes = Math.Abs(lockedBitmapData.Stride) * lockedBitmapData.Height;
                        LockedBitmapBytes = new byte[numbytes]; //Format is ARGB, in order BGRA
                        Marshal.Copy(lockedBitmapData.Scan0, LockedBitmapBytes, 0, numbytes);
                        cloneBitmapColoured.UnlockBits(lockedBitmapData);

                        //search diagonally from second-pass center for colours frequently occuring 3 pixels in a row horizontally. Most common one of these should be the "amount label background colour"
                        Queue<Point> pointsToCheck = new Queue<Point>();
                        Dictionary<Color, int> colorHits = new Dictionary<Color, int>();
                        pointsToCheck.Enqueue(new Point(xCenterNew, yCenterNew + 1));
                        pointsToCheck.Enqueue(new Point(xCenterNew, yCenterNew - 1));
                        bool stop = false;
                        while(pointsToCheck.Count > 0)
                        {
                            Point p = pointsToCheck.Dequeue();
                            int offset = (p.Y > yCenter ? 1 : -1);
                            if (p.X + 3 > Width || p.X - 3 < 0 || p.Y + 3 > imgHeight || p.Y - 3 < 0)
                            {
                                stop = true; //keep going until we almost hit the edge of the image
                            } 
                            if(!stop)
                            {
                                pointsToCheck.Enqueue(new Point(p.X + offset, p.Y + offset));
                            }
                            index = 4 * (p.X + p.Y * imgWidth);
                            if (LockedBitmapBytes[index] == LockedBitmapBytes[index - 4] && LockedBitmapBytes[index] == LockedBitmapBytes[index + 4]
                                && LockedBitmapBytes[index + 1] == LockedBitmapBytes[index + 1 - 4] && LockedBitmapBytes[index + 1] == LockedBitmapBytes[index + 1 + 4]
                                && LockedBitmapBytes[index + 2] == LockedBitmapBytes[index + 2 - 4] && LockedBitmapBytes[index + 2] == LockedBitmapBytes[index + 2 + 4]
                                && LockedBitmapBytes[index + 3] == LockedBitmapBytes[index + 3 - 4] && LockedBitmapBytes[index + 3] == LockedBitmapBytes[index + 3 + 4]) 
                            {
                                Color color = Color.FromArgb(LockedBitmapBytes[index + 3], LockedBitmapBytes[index + 2], LockedBitmapBytes[index + 1], LockedBitmapBytes[index]);
                                if (colorHits.TryGetValue(color, out int count))
                                {
                                    colorHits[color] = count + 1;
                                } else
                                {
                                    colorHits[color] = 1;
                                }
                            }
                        }

                        Color topColor = Color.FromArgb(255, 255, 255, 255);
                        int topColorScore = 0;
                        foreach (Color key in colorHits.Keys)
                        {
                            if (colorHits[key] > topColorScore)
                            {
                                topColor = key;
                                topColorScore = colorHits[key];
                            }
                            //Debug.WriteLine("Color: " + key.ToString() + ", Value: " + colorHits[key]);
                        }
                        Debug.WriteLine("Top Color: " + topColor.ToString() + ", Value: " + topColorScore);

                        if (topColor == Color.FromArgb(255, 255, 255, 255)) continue; //if most common colour is our default value, ignore and move on

                        //get unfilteredImage as array for fast access
                        imgWidth = unfilteredImage.Width;
                        lockedBitmapData = unfilteredImage.LockBits(new Rectangle(0, 0, imgWidth, unfilteredImage.Height), ImageLockMode.WriteOnly, unfilteredImage.PixelFormat);
                        numbytes = Math.Abs(lockedBitmapData.Stride) * lockedBitmapData.Height;
                        LockedBitmapBytes = new byte[numbytes]; //Format is ARGB, in order BGRA
                        Marshal.Copy(lockedBitmapData.Scan0, LockedBitmapBytes, 0, numbytes);
                        unfilteredImage.UnlockBits(lockedBitmapData);

                        //recalculate centers to be relative to whole image
                        rightmost = rightmost + Left + 1;
                        xCenter += Left;
                        yCenter += Top;
                        xCenterNew += Left;
                        yCenterNew += Top;
                        Debug.WriteLine("Old Center" + xCenter + ", " + yCenter);
                        Debug.WriteLine("New Center" + xCenterNew + ", " + yCenterNew);
                        
                        //search diagonally (toward top-right) from second-pass center until we find the "amount label" colour
                        x = xCenterNew;
                        y = yCenterNew;
                        index = 4 * (x + y * imgWidth);
                        Color currColor = Color.FromArgb(LockedBitmapBytes[index + 3], LockedBitmapBytes[index + 2], LockedBitmapBytes[index + 1], LockedBitmapBytes[index]);
                        while ( x < imgWidth && y > 0 && topColor != currColor )
                        {
                            x++;
                            y--;
                            index = 4 * (x + y * imgWidth);
                            currColor = Color.FromArgb(LockedBitmapBytes[index + 3], LockedBitmapBytes[index + 2], LockedBitmapBytes[index + 1], LockedBitmapBytes[index]);
                        }

                        //then search for top edge
                        Top = y;
                        while (topColor == Color.FromArgb(LockedBitmapBytes[index + 3], LockedBitmapBytes[index + 2], LockedBitmapBytes[index + 1], LockedBitmapBytes[index]))
                        {
                            Top--;
                            index = 4 * (x + Top * imgWidth);
                        }
                        Top+= 2;
                        index = 4 * (x + Top * imgWidth);

                        //search for left edge
                        Left = x;
                        while (topColor == Color.FromArgb(LockedBitmapBytes[index + 3], LockedBitmapBytes[index + 2], LockedBitmapBytes[index + 1], LockedBitmapBytes[index]))
                        {
                            Left--;
                            index = 4 * (Left + Top * imgWidth);
                        }
                        Left+= 2;
                        index = 4 * (Left + Top * imgWidth);

                        //search for height (bottom edge)
                        Height = 0;
                        while (topColor == Color.FromArgb(LockedBitmapBytes[index + 3], LockedBitmapBytes[index + 2], LockedBitmapBytes[index + 1], LockedBitmapBytes[index]))
                        {
                            Height++;
                            index = 4 * (Left + (Top + Height) * imgWidth);
                        }
                        Height-= 2;

                        Left = rightmost; // cut out checkmark+circle icon
                        index = 4 * (Left + (Top + Height) * imgWidth);

                        //search for width
                        Width = 0;
                        while (topColor == Color.FromArgb(LockedBitmapBytes[index + 3], LockedBitmapBytes[index + 2], LockedBitmapBytes[index + 1], LockedBitmapBytes[index]))
                        {
                            Width++;
                            index = 4 * (Left + Width + Top * imgWidth);
                        }
                        Width-= 2;

                        if (Width < 5 || Height < 5) continue; //if extremely low width or height, ignore

                        cloneRect = new Rectangle(Left, Top, Width, Height);

                        cloneBitmap.Dispose();
                        //load up "amount label" image and draw debug markings for the area
                        cloneBitmap = filteredImageClean.Clone(cloneRect, filteredImageClean.PixelFormat);
                        g.DrawRectangle(cyan, cloneRect);

                        //do OCR
                        using (var page = _tesseractService.NumbersOnlyEngine.Process(cloneBitmap, PageSegMode.SingleLine))
                        {
                            using (var iterator = page.GetIterator())
                            {
                                iterator.Begin();
                                string rawText = iterator.GetText(PageIteratorLevel.TextLine);
                                if (rawText != null) 
                                    rawText = rawText.Replace(" ", "");
                                //if no number found, 1 of item
                                if (!Int32.TryParse(rawText, out int itemCount))
                                {
                                    itemCount = 1;
                                }
                                g.DrawString(rawText, font, Brushes.Cyan, new Point(cloneRect.X, cloneRect.Y));

                                //find what item the item belongs to
                                Rectangle itemLabel = new Rectangle( Columns[j].X, Rows[i].Top, Columns[j].Width , Rows[i].Height);
                                g.DrawRectangle(cyan, itemLabel);
                                for (int k = 0; k < foundItems.Count; k++)
                                {
                                    var item = foundItems[k];
                                    if (item.Bounding.IntersectsWith(itemLabel))
                                    {
                                        item.Count = itemCount;
                                        foundItems[k] = item;
                                    }
                                }
                            }

                        }

                        //mark first-pass and second-pass center of checkmark (in case they've been drawn over)
                        filteredImage.SetPixel(xCenter, yCenter, Color.Red);
                        filteredImage.SetPixel(xCenterNew, yCenterNew, Color.Magenta);

                        cloneBitmapColoured.Dispose();
                        cloneBitmap.Dispose();
                    }
                }
            }
            darkCyan.Dispose();
            red.Dispose();
            cyan.Dispose();
        }

        /// <summary>
        /// Process the profile screen to find owned items
        /// </summary>
        /// <param name="fullShot">Image to scan</param>
        internal static void ProcessProfileScreen(Bitmap fullShot)
        {
            System.Diagnostics.Stopwatch watch = new Stopwatch();
            watch.Start();
            long start = watch.ElapsedMilliseconds;

            string timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH-mm-ssffffff", Main.culture);
            if (_settings.Debug)
                fullShot.Save(Main.AppPath + @"\Debug\ProfileImage_" + timestamp + ".png");
            List<InventoryItem> foundParts = FindOwnedItems(fullShot, timestamp, start, watch);
            for (int i = 0; i < foundParts.Count; i++)
            {
                InventoryItem part = foundParts[i];
                if (!PartNameValid(part.Name + " Blueprint"))
                    continue;
                string name = Main.dataBase.GetPartName(part.Name+" Blueprint", out int proximity, true, out _); //add blueprint to name to check against prime drop table
                string checkName = Main.dataBase.GetPartName(part.Name + " prime Blueprint", out int primeProximity, true, out _); //also add prime to check if that gives better match. If so, this is a non-prime
                Main.AddLog("Checking \"" + part.Name.Trim() +"\", (" + proximity +")\"" + name + "\", +prime (" + primeProximity + ")\"" + checkName + "\"");

                //Decide if item is an actual prime, if so mark as mastered
                if (proximity < 3 && proximity < primeProximity && part.Name.Length > 6 && name.Contains("Prime"))
                {
                    //mark as mastered
                    string[] nameParts = name.Split(PrimeSplitChars, 2, StringSplitOptions.None);
                    string primeName = nameParts[0] + "Prime";

                    if (Main.dataBase.equipmentData[primeName].ToObject<JObject>().TryGetValue("mastered", out _))
                    {
                        Main.dataBase.equipmentData[primeName]["mastered"] = true;

                        Main.AddLog("Marked \"" + primeName + "\" as mastered");
                    } else
                    {
                        Main.AddLog("Failed to mark \"" + primeName + "\" as mastered");
                    }
                }
            }
            Main.dataBase.SaveAllJSONs();
            Main.RunOnUIThread(() =>
            {
                EquipmentWindow.INSTANCE.reloadItems();
            });

            long end = watch.ElapsedMilliseconds;
            if (end - start < 10000)
            {
                Main.StatusUpdate("Completed Profile Scanning(" + (end - start) + "ms)", 0);
            } else
            {
                Main.StatusUpdate("Lower brightness may increase speed(" + (end - start) + "ms)", 1);
            }
            watch.Stop();

        }

        /// <summary>
        /// Probe pixel color to see if it's white enough for FindOwnedItems
        /// </summary>
        /// <param name="byteArr">Byte Array of image (ARGB)</param>
        /// <param name="width">Width of image</param>
        /// <param name="x">Pixel X coordiante</param>
        /// <param name="y">Pixel Y coordinate</param>
        /// <param name="lowSensitivity">Use lower threshold, mainly for finding black pixels instead</param>
        /// <returns>if pixel is above threshold for "white"</returns>
        private static bool ProbeProfilePixel(byte[] byteArr, int width, int x, int y, bool lowSensitivity)
        {
            int A = byteArr[(x + y * width) * 4 + 3]; //4 bytes for ARGB, in order BGRA in the array
            int R = byteArr[(x + y * width) * 4 + 2];
            int G = byteArr[(x + y * width) * 4 + 1];
            int B = byteArr[(x + y * width) * 4];
            if (lowSensitivity)
            {
                return A > 80 && R > 80 && G > 80 && B > 80;
            }
            return A > 240 && R > 200 && G > 200 && B > 200;
        }

        /// <summary>
        /// Get owned items from profile screen
        /// </summary>
        /// <param name="ProfileImage">Image of profile screen to scan, debug markings will be drawn on this</param>
        /// <param name="timestamp">Time started at, used for file name</param>
        /// <returns>List of found items</returns>
        private static List<InventoryItem> FindOwnedItems(Bitmap ProfileImage, string timestamp, long start, System.Diagnostics.Stopwatch watch)
        {
            Pen orange = new Pen(Brushes.Orange);
            Pen red = new Pen(Brushes.Red);
            Pen cyan = new Pen(Brushes.Cyan);
            Pen pink = new Pen(Brushes.Pink);
            Pen darkCyan = new Pen(Brushes.DarkCyan);
            var font = new Font("Arial", 16);
            List<InventoryItem> foundItems = new List<InventoryItem>();
            Bitmap ProfileImageClean = new Bitmap(ProfileImage);
            int probe_interval = ProfileImage.Width / 120;
            Main.AddLog("Using probe interval: " + probe_interval);

            int imgWidth = ProfileImageClean.Width;
            BitmapData lockedBitmapData = ProfileImageClean.LockBits(new Rectangle(0, 0, imgWidth, ProfileImageClean.Height), ImageLockMode.WriteOnly, ProfileImageClean.PixelFormat);
            int numbytes = Math.Abs(lockedBitmapData.Stride) * lockedBitmapData.Height;
            byte[] LockedBitmapBytes = new byte[numbytes]; //Format is ARGB, in order BGRA
            Marshal.Copy(lockedBitmapData.Scan0, LockedBitmapBytes, 0, numbytes);

            using (Graphics g = Graphics.FromImage(ProfileImage))
            {
                int nextY = 0;
                int nextYCounter = -1;
                List<Tuple<int, int, int>> skipZones = new List<Tuple<int, int, int>>(); //left edge, right edge, bottom edge
                for (int y = 0; y < ProfileImageClean.Height-1; y = (nextYCounter == 0 ? nextY : y+1 ))
                {
                    for (int x = 0; x < imgWidth; x+= probe_interval) //probe every few pixels for performance
                    {
                        if (ProbeProfilePixel(LockedBitmapBytes, imgWidth, x, y, false) )
                        {
                            //find left edge and check that the coloured area is at least as big as probe_interval
                            int leftEdge = -1;
                            int hits = 0;
                            int areaWidth = 0;
                            double hitRatio = 0;
                            for (int tempX = Math.Max(x - probe_interval, 0); tempX < Math.Min(x + probe_interval, imgWidth) ; tempX++)
                            {
                                areaWidth++;
                                if ( ProbeProfilePixel(LockedBitmapBytes, imgWidth, tempX, y, false))
                                {
                                    hits++;
                                    leftEdge = (leftEdge == -1 ? tempX : leftEdge);
                                }
                            }
                            hitRatio = (double)(hits) / areaWidth;
                            if ( hitRatio < 0.5) //skip if too low hit ratio
                            {
                                g.DrawLine(orange, x - probe_interval, y, x + probe_interval, y);
                                continue;
                            }

                            //find where the line ends
                            int rightEdge = leftEdge;
                            while (rightEdge+2 < imgWidth && 
                                ( ProbeProfilePixel(LockedBitmapBytes, imgWidth, rightEdge+1, y, false) 
                                || ProbeProfilePixel(LockedBitmapBytes, imgWidth, rightEdge + 2, y, false)))
                            {
                                rightEdge++;
                            }

                            //check that it isn't in an area already thoroughly searched
                            bool failed = false;
                            foreach (Tuple<int,int,int> skipZone in skipZones)
                            {
                                if ( y < skipZone.Item3 && ( (leftEdge <= skipZone.Item1 && rightEdge >= skipZone.Item1) || (leftEdge >= skipZone.Item1 && leftEdge <= skipZone.Item2) || (rightEdge >= skipZone.Item1 && rightEdge <= skipZone.Item2)))
                                {
                                    g.DrawLine(darkCyan, leftEdge, y, rightEdge, y);
                                    x = Math.Max(x, skipZone.Item2);
                                    failed = true;
                                    break;
                                }
                            }
                             if (failed)
                            {
                                continue;
                            }
                            

                            //find bottom edge and hit ratio of all rows
                            int topEdge = y;
                            int bottomEdge = y;
                            List<double> hitRatios = new List<double> { 1 };
                            do
                            {
                                int rightMostHit = 0;
                                int leftMostHit = -1;
                                hits = 0;
                                bottomEdge++;
                                for (int i = leftEdge; i < rightEdge; i++)
                                {
                                    if (ProbeProfilePixel(LockedBitmapBytes, imgWidth, i, bottomEdge, false))
                                    {
                                        hits++;
                                        rightMostHit = i;
                                        if (leftMostHit == -1)
                                        {
                                            leftMostHit = i;
                                        }
                                    }
                                }
                                hitRatio = hits / (double)(rightEdge - leftEdge );
                                hitRatios.Add(hitRatio);

                                if (hitRatio > 0.2 && rightMostHit+1 < rightEdge && rightEdge - leftEdge > 100) //make sure the innermost right edge is used (avoid bright part of frame overlapping with edge)
                                {
                                    g.DrawLine(red, rightEdge, bottomEdge, rightMostHit, bottomEdge);
                                    rightEdge = rightMostHit;
                                    bottomEdge = y;
                                    hitRatios.Clear();
                                    hitRatios.Add(1);
                                }
                                if (hitRatio > 0.2 && leftMostHit > leftEdge && rightEdge - leftEdge > 100) //make sure the innermost left edge is used (avoid bright part of frame overlapping with edge)
                                {
                                    g.DrawLine(red, leftEdge, bottomEdge, leftMostHit, bottomEdge);
                                    leftEdge = leftMostHit;
                                    bottomEdge = y;
                                    hitRatios.Clear();
                                    hitRatios.Add(1);
                                }
                            } while (bottomEdge+2 < ProfileImageClean.Height && hitRatios.Last() > 0.2);
                            hitRatios.RemoveAt(hitRatios.Count - 1);
                            //find if/where it transitions from text (some misses) to no text (basically no misses) then back to text (some misses). This is proof it's an owned item and marks the bottom edge of the text
                            int ratioChanges = 0;
                            bool prevMostlyHits = true;
                            int lineBreak = -1;
                            for (int i = 0; i < hitRatios.Count; i++)
                            {
                                if ( (hitRatios[i] > 0.99) != prevMostlyHits)
                                {
                                    if (ratioChanges == 1)
                                    {
                                        lineBreak = i+1;
                                        g.DrawLine(cyan, rightEdge, topEdge+lineBreak, leftEdge, topEdge + lineBreak);
                                    }
                                    prevMostlyHits = !prevMostlyHits;
                                    ratioChanges++;
                                }
                            }

                            int width = rightEdge - leftEdge;
                            int height = bottomEdge - topEdge;

                            if (ratioChanges != 4 || width < 2.4 * height || width > 4 * height)
                            {
                                g.DrawRectangle(pink, leftEdge, topEdge, width, height);
                                x = Math.Max(rightEdge, x);
                                if (watch.ElapsedMilliseconds - start > 10000)
                                {
                                    Main.StatusUpdate("High noise, this might be slow", 3);
                                }
                                continue;
                            }

                            g.DrawRectangle(red, leftEdge, topEdge, width, height);
                            skipZones.Add(new Tuple<int, int, int>(leftEdge, rightEdge, bottomEdge));
                            x = rightEdge;
                            nextY = bottomEdge + 1;
                            nextYCounter = Math.Max(height/8, 3);

                            height = lineBreak;

                            Rectangle cloneRect = new Rectangle(leftEdge, topEdge, width, height);
                            Bitmap cloneBitmap = new Bitmap(cloneRect.Width * 3, cloneRect.Height);
                            using (Graphics g2 = Graphics.FromImage(cloneBitmap))
                            {
                                g2.FillRectangle(Brushes.White, 0, 0, cloneBitmap.Width, cloneBitmap.Height);
                            }
                            int offset = 0;
                            bool prevHit = false;
                            for (int i = 0; i < cloneRect.Width; i++)
                            {
                                bool hitSomething = false;
                                for (int j = 0; j < cloneRect.Height; j++)
                                {
                                    if (!ProbeProfilePixel(LockedBitmapBytes, imgWidth, cloneRect.X + i, cloneRect.Y + j, true))
                                    {
                                        cloneBitmap.SetPixel(i + offset, j, Color.Black);
                                        ProfileImage.SetPixel(cloneRect.X + i, cloneRect.Y + j , Color.Red);
                                        hitSomething = true;
                                    }
                                }
                                if (!hitSomething && prevHit)
                                {
                                    //add empty columns between letters for better OCR accuracy
                                    offset+= 2;
                                    g.FillRectangle(Brushes.Gray, cloneRect.X + i, cloneRect.Y, 1, cloneRect.Height);
                                }
                                prevHit = hitSomething;
                            }

                            //cloneBitmap.Save(Main.AppPath + @"\Debug\ProfileImageClone_" + foundItems.Count + "_" + timestamp + ".png");


                            //do OCR
                            // Using default language-specific whitelist
                            using (var page = _tesseractService.FirstEngine.Process(cloneBitmap, PageSegMode.SingleLine))
                            {
                                using (var iterator = page.GetIterator())
                                {
                                    iterator.Begin();
                                    string rawText = iterator.GetText(PageIteratorLevel.TextLine);
                                    rawText = Regex.Replace(rawText, @"\s", "");
                                    foundItems.Add(new InventoryItem(rawText, cloneRect));

                                    g.FillRectangle(Brushes.LightGray, cloneRect.X, cloneRect.Y + cloneRect.Height, cloneRect.Width, cloneRect.Height);
                                    g.DrawString(rawText, font, Brushes.DarkBlue, new Point(cloneRect.X, cloneRect.Y + cloneRect.Height));

                                }
                            }
                        }
                    }
                    if (nextYCounter >= 0)
                    {
                        nextYCounter--;
                    }
                }
            }

            ProfileImageClean.Dispose();
            if (_settings.Debug)
                ProfileImage.Save(Main.AppPath + @"\Debug\ProfileImageBounds_" + timestamp + ".png");
            darkCyan.Dispose();
            pink.Dispose();
            cyan.Dispose();
            red.Dispose();
            orange.Dispose();
            return foundItems;
        }

        private static int ColorDifference(Color test, Color thresh)
        {
            return Math.Abs(test.R - thresh.R) + Math.Abs(test.G - thresh.G) + Math.Abs(test.B - thresh.B);
        }

        public static bool CustomThresholdFilter(Color test)
        {
            if (_settings.CF_usePrimaryHSL)
            {
                if (_settings.CF_pHueMax >= test.GetHue() && test.GetHue() >= _settings.CF_pHueMin &&
                    _settings.CF_pSatMax >= test.GetSaturation() && test.GetSaturation() >= _settings.CF_pSatMin &&
                    _settings.CF_pBrightMax >= test.GetBrightness() && test.GetBrightness() >= _settings.CF_pBrightMin)
                    return true;
            }

            if (_settings.CF_usePrimaryRGB)
            {
                if (_settings.CF_pRMax >= test.R && test.R >= _settings.CF_pRMin &&
                    _settings.CF_pGMax >= test.G && test.G >= _settings.CF_pGMin &&
                    _settings.CF_pBMax >= test.B && test.B >= _settings.CF_pBMin)
                    return true;
            }

            if (_settings.CF_useSecondaryHSL)
            {
                if (_settings.CF_sHueMax >= test.GetHue() && test.GetHue() >= _settings.CF_sHueMin &&
                    _settings.CF_sSatMax >= test.GetSaturation() && test.GetSaturation() >= _settings.CF_sSatMin &&
                    _settings.CF_sBrightMax >= test.GetBrightness() && test.GetBrightness() >= _settings.CF_sBrightMin)
                    return true;
            }

            if (_settings.CF_useSecondaryRGB)
            {
                if (_settings.CF_sRMax >= test.R && test.R >= _settings.CF_sRMin &&
                    _settings.CF_sGMax >= test.G && test.G >= _settings.CF_sGMin &&
                    _settings.CF_sBMax >= test.B && test.B >= _settings.CF_sBMin)
                    return true;
            }


            return false;
        }

        public static bool ThemeThresholdFilter(Color test, WFtheme theme)
        {
            if ((int)theme < 0) //treat sentinel themes as custom, for safety
                return CustomThresholdFilter(test);
            Color primary = ThemePrimary[(int)theme];
            Color secondary = ThemeSecondary[(int)theme];

            switch (theme)
            {
                case WFtheme.VITRUVIAN:     // TO CHECK
                    return Math.Abs(test.GetHue() - primary.GetHue()) < 4 && test.GetSaturation() >= 0.25 && test.GetBrightness() >= 0.42;
                case WFtheme.LOTUS:
                    return Math.Abs(test.GetHue() - primary.GetHue()) < 5 && test.GetSaturation() >= 0.65 && Math.Abs(test.GetBrightness() - primary.GetBrightness()) <= 0.1
                        || (Math.Abs(test.GetHue() - secondary.GetHue()) < 15 && test.GetBrightness() >= 0.65);
                case WFtheme.OROKIN:        // TO CHECK
                    return (Math.Abs(test.GetHue() - primary.GetHue()) < 5 && test.GetBrightness() <= 0.42 && test.GetSaturation() >= 0.1)
                        || (Math.Abs(test.GetHue() - secondary.GetHue()) < 5 && test.GetBrightness() <= 0.5 && test.GetBrightness() >= 0.25 && test.GetSaturation() >= 0.25);
                case WFtheme.STALKER:
                    return ((Math.Abs(test.GetHue() - primary.GetHue()) < 4 && test.GetSaturation() >= 0.55)
                    || (Math.Abs(test.GetHue() - secondary.GetHue()) < 4 && test.GetSaturation() >= 0.66)) && test.GetBrightness() >= 0.25;
                case WFtheme.CORPUS:
                    return Math.Abs(test.GetHue() - primary.GetHue()) < 3 && test.GetBrightness() >= 0.42 && test.GetSaturation() >= 0.35;
                case WFtheme.EQUINOX:
                    return test.GetSaturation() <= 0.2 && test.GetBrightness() >= 0.55;
                case WFtheme.DARK_LOTUS:
                    return (Math.Abs(test.GetHue() - primary.GetHue()) < 15 && test.GetBrightness() >= 0.35 && test.GetBrightness() <= 0.55 && test.GetBrightness() >= 0.40 && test.GetSaturation() <= 0.20 && test.GetSaturation() >= 0.05)
                        || (Math.Abs(test.GetHue() - secondary.GetHue()) < 4 && test.GetBrightness() >= 0.60 && test.GetSaturation() >= 0.30 && test.GetSaturation() <= 0.70);
                case WFtheme.FORTUNA:
                    return ((Math.Abs(test.GetHue() - primary.GetHue()) < 3 && test.GetBrightness() >= 0.35) || (Math.Abs(test.GetHue() - secondary.GetHue()) < 4 && test.GetBrightness() >= 0.15)) && test.GetSaturation() >= 0.20;
                case WFtheme.HIGH_CONTRAST:
                    return (Math.Abs(test.GetHue() - primary.GetHue()) < 3 || Math.Abs(test.GetHue() - secondary.GetHue()) < 2) && test.GetSaturation() >= 0.49 && test.GetBrightness() >= 0.35; // || Math.Abs(test.GetHue() - secondary.GetHue()) < 2;
                case WFtheme.LEGACY:    // TO CHECK
                    return (test.GetBrightness() >= 0.65)
                        || (Math.Abs(test.GetHue() - secondary.GetHue()) < 6 && test.GetBrightness() >= 0.5 && test.GetSaturation() >= 0.5);
                case WFtheme.NIDUS:
                    return (Math.Abs(test.GetHue() - (primary.GetHue() + 6)) < 8 && test.GetSaturation() >= 0.30)
                    || (Math.Abs(test.GetHue() - secondary.GetHue()) < 15 && test.GetSaturation() >= 0.55);
                case WFtheme.TENNO:
                    return (Math.Abs(test.GetHue() - primary.GetHue()) < 3 || Math.Abs(test.GetHue() - secondary.GetHue()) < 2) && test.GetSaturation() >= 0.38 && test.GetBrightness() <= 0.55;
                case WFtheme.BARUUK:
                    return (Math.Abs(test.GetHue() - primary.GetHue()) < 2) && test.GetSaturation() > 0.25 && test.GetBrightness() > 0.5;
                case WFtheme.GRINEER:
                    return (Math.Abs(test.GetHue() - primary.GetHue()) < 5 && test.GetBrightness() > 0.5)
                    || (Math.Abs(test.GetHue() - secondary.GetHue()) < 6 && test.GetBrightness() > 0.55);
                case WFtheme.ZEPHYR:
                return ((Math.Abs(test.GetHue() - primary.GetHue()) < 4 && test.GetSaturation() >= 0.55)
                    || (Math.Abs(test.GetHue() - secondary.GetHue()) < 4 && test.GetSaturation() >= 0.66)) && test.GetBrightness() >= 0.25;
                case WFtheme.CONQUERA:
                return (Math.Abs(test.GetHue() - primary.GetHue()) < 25 && test.GetSaturation() >= 0.20 && test.GetBrightness() >= 0.15 && test.GetBrightness() <= 0.65)
                    || (test.GetSaturation() <= 0.25 && test.GetBrightness() >= 0.55);
                case WFtheme.DEADLOCK:
                return test.GetSaturation() <= 0.08 && test.GetBrightness() >= 0.80;
                case WFtheme.LUNAR_RENEWAL:
                return test.GetSaturation() <= 0.15 && test.GetBrightness() >= 0.85;
                case WFtheme.POM_2:
                return Math.Abs(test.GetHue() - secondary.GetHue()) < 30 && test.GetSaturation() >= 0.25 && test.GetBrightness() >= 0.55;
                default:
                    // This shouldn't be ran
                    //   Only for initial testing
                    return Math.Abs(test.GetHue() - primary.GetHue()) < 2 || Math.Abs(test.GetHue() - secondary.GetHue()) < 2;
            }
        }

        public static Bitmap ScaleUpAndFilter(Bitmap image, WFtheme active, out int[] rowHits, out int[] colHits)
        {
            Bitmap filtered;
            if (image.Height <= SCALING_LIMIT)
            {
                partialScreenshotExpanded = new Bitmap(image.Width * SCALING_LIMIT / image.Height, SCALING_LIMIT);
                partialScreenshotExpanded.SetResolution(image.HorizontalResolution, image.VerticalResolution);

                using (Graphics graphics = Graphics.FromImage(partialScreenshotExpanded))
                {
                    graphics.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                    graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;

                    graphics.DrawImage(image, 0, 0, partialScreenshotExpanded.Width, partialScreenshotExpanded.Height);
                }

                image = partialScreenshotExpanded;
            }
            filtered = new Bitmap(image);

            rowHits = new int[filtered.Height];
            colHits = new int[filtered.Width];
            Color clr;
            BitmapData lockedBitmapData = filtered.LockBits(new Rectangle(0, 0, filtered.Width, filtered.Height), ImageLockMode.ReadWrite, filtered.PixelFormat);
            int numbytes = Math.Abs(lockedBitmapData.Stride) * lockedBitmapData.Height;
            byte[] LockedBitmapBytes = new byte[numbytes];
            Marshal.Copy(lockedBitmapData.Scan0, LockedBitmapBytes, 0, numbytes);
            int PixelSize = 4; //ARGB, order in array is BGRA
            for (int i = 0; i < numbytes; i+=PixelSize)
            {
                clr = Color.FromArgb(LockedBitmapBytes[i + 3], LockedBitmapBytes[i + 2], LockedBitmapBytes[i + 1], LockedBitmapBytes[i]);
                if (ThemeThresholdFilter(clr, active)) 
                {
                    LockedBitmapBytes[i] = 0;
                    LockedBitmapBytes[i + 1] = 0;
                    LockedBitmapBytes[i + 2] = 0;
                    LockedBitmapBytes[i + 3] = 255;
                    //Black
                    int x = (i / PixelSize) % filtered.Width;
                    int y = (i / PixelSize - x) / filtered.Width;
                    rowHits[y]++;
                    colHits[x]++;
                } else
                {
                    LockedBitmapBytes[i] = 255;
                    LockedBitmapBytes[i + 1] = 255;
                    LockedBitmapBytes[i + 2] = 255;
                    LockedBitmapBytes[i + 3] = 255;
                    //White
                }
            }
            Marshal.Copy(LockedBitmapBytes, 0, lockedBitmapData.Scan0, numbytes);
            filtered.UnlockBits(lockedBitmapData);
            return filtered;
        }

        // The parts of text
        // The top bit (upper case and dots/strings, bdfhijklt) > the juicy bit (lower case, acemnorsuvwxz) > the tails (gjpqy)
        // we ignore the "tippy top" because it has a lot of variance, so we just look at the "bottom half of the top"
        private static readonly int[] TextSegments = new int[] { 2, 4, 16, 21 };
        private static List<Bitmap> ExtractPartBoxAutomatically(out double scaling, out WFtheme active, Bitmap fullScreen, bool suppressDebug = false)
        {
            var watch = new Stopwatch();
            watch.Start();
            long start = watch.ElapsedMilliseconds;
            long beginning = start;

            int lineHeight = (int)(GetAdjustedLineHeight() / 2 * _window.ScreenScaling);

            Color clr;
            int width, height;
            int mostWidth = (int)(pixleRewardWidth * _window.ScreenScaling);
            int mostLeft, mostTop, mostBot;

            if (_settings.ForceLegacyDetection)
            {
                // Legacy: use window dimensions for oversized initial crop
                width = _window.Window.Width;
                height = _window.Window.Height;
                mostLeft = (width / 2) - (mostWidth / 2);
                mostTop = height / 2 - (int)((pixleRewardYDisplay - pixleRewardHeight + pixelRewardLineHeight) * _window.ScreenScaling);
                mostBot = height / 2 - (int)((pixleRewardYDisplay - pixleRewardHeight) * _window.ScreenScaling * 0.5);
                // Clamp to bitmap bounds to prevent clone overflow
                mostLeft = Math.Max(0, mostLeft);
                mostTop = Math.Max(0, mostTop);
                mostBot = Math.Min(fullScreen.Height, mostBot);
                mostWidth = Math.Min(mostWidth, fullScreen.Width - mostLeft);
            }
            else
            {
                // Current: use bitmap dimensions with clamping
                width = fullScreen.Width;
                height = fullScreen.Height;
                mostLeft = Math.Max(0, (width / 2) - (mostWidth / 2));
                mostTop = Math.Max(0, height / 2 - (int)((pixleRewardYDisplay - pixleRewardHeight + GetAdjustedLineHeight()) * _window.ScreenScaling));
                mostBot = Math.Min(height, height / 2 - (int)((pixleRewardYDisplay - pixleRewardHeight) * _window.ScreenScaling * 0.5));
                mostWidth = Math.Min(mostWidth, width - mostLeft);
            }
            //Bitmap postFilter = new Bitmap(mostWidth, mostBot - mostTop);
            var rectangle = new Rectangle((int)(mostLeft), (int)(mostTop), mostWidth, mostBot - mostTop);
            Bitmap preFilter;

            try
            {
                Main.AddLog($"Fullscreen is {fullScreen.Size}:, trying to clone: {rectangle.Size} at {rectangle.Location}");
                preFilter = fullScreen.Clone(new Rectangle(mostLeft, mostTop, mostWidth, mostBot - mostTop), fullScreen.PixelFormat);
            }
            catch (Exception ex)
            {
                Main.AddLog("Something went wrong with getting the starting image: " + ex.ToString());
                throw;
            }


            long end = watch.ElapsedMilliseconds;
            Main.AddLog("Grabbed images " + (end - start) + "ms");
            start = watch.ElapsedMilliseconds;
            
            active = GetThemeWeighted(out var _, fullScreen);

            end = watch.ElapsedMilliseconds;
            Main.AddLog("Got theme " + (end - start) + "ms");
            start = watch.ElapsedMilliseconds;

            int[] rows = new int[preFilter.Height];
            // 0 => 50   27 => 77   50 => 100

            // Use LockBits for fast pixel access instead of GetPixel
            BitmapData preFilterData = preFilter.LockBits(new Rectangle(0, 0, preFilter.Width, preFilter.Height), ImageLockMode.ReadOnly, preFilter.PixelFormat);
            int pfStride = Math.Abs(preFilterData.Stride);
            byte[] pfBytes = new byte[pfStride * preFilter.Height];
            Marshal.Copy(preFilterData.Scan0, pfBytes, 0, pfBytes.Length);
            preFilter.UnlockBits(preFilterData);

            int pfPixelSize = 4; // BGRA
            for (int y = 0; y < preFilter.Height; y++)
            {
                rows[y] = 0;
                for (int x = 0; x < preFilter.Width; x++)
                {
                    int idx = y * pfStride + x * pfPixelSize;
                    clr = Color.FromArgb(pfBytes[idx + 3], pfBytes[idx + 2], pfBytes[idx + 1], pfBytes[idx]);
                    if (ThemeThresholdFilter(clr, active))
                        rows[y]++;
                }
            }

            //postFilter.Save(Main.AppPath + @"\Debug\PostFilter_" + timestamp + ".png");

            end = watch.ElapsedMilliseconds;
            Main.AddLog("Filtered Image " + (end - start) + "ms");
            start = watch.ElapsedMilliseconds;

            double[] percWeights = new double[51];
            double[] topWeights = new double[51];
            double[] midWeights = new double[51];
            double[] botWeights = new double[51];

            int topLine_100 = preFilter.Height - lineHeight;
            int topLine_50 = lineHeight / 2;

            scaling = -1;
            double lowestWeight = 0;
            Rectangle uidebug = new Rectangle((topLine_100 - topLine_50) / 50 + topLine_50, (int)(preFilter.Height/_window.ScreenScaling), preFilter.Width, 50);
            for (int i = 0; i <= 50; i++)
            {
                int yFromTop = preFilter.Height - (i * (topLine_100 - topLine_50) / 50 + topLine_50);

                int scale = (50 + i);
                int scaleWidth = preFilter.Width * scale / 100;

                int textTop = (int)(_window.ScreenScaling * TextSegments[0] * scale / 100);
                int textTopBot = (int)(_window.ScreenScaling * TextSegments[1] * scale / 100);
                int textBothBot = (int)(_window.ScreenScaling * TextSegments[2] * scale / 100);
                int textTailBot = (int)(_window.ScreenScaling * TextSegments[3] * scale / 100);

                int loc = textTop;
                for (; loc <= textTopBot; loc++)
                    topWeights[i] += Math.Abs(scaleWidth * 0.06 - rows[yFromTop + loc]);

                loc++;
                for (; loc < textBothBot; loc++)
                {
                    if (rows[yFromTop + loc] < scaleWidth / 15)
                        midWeights[i] += (scaleWidth * 0.26 - rows[yFromTop + loc]) * 5;
                    else
                        midWeights[i] += Math.Abs(scaleWidth * 0.24 - rows[yFromTop + loc]);
                }

                loc++;
                for (; loc < textTailBot; loc++)
                    botWeights[i] += 10 * Math.Abs(scaleWidth * 0.007 - rows[yFromTop + loc]);

                topWeights[i] /= textTopBot - textTop + 1;
                midWeights[i] /= textBothBot - textTopBot - 2;
                botWeights[i] /= textTailBot - textBothBot - 1;
                percWeights[i] = topWeights[i] + midWeights[i] + botWeights[i];

                if (scaling == -1 || lowestWeight > percWeights[i])
                {
                    scaling = scale;
                    lowestWeight = percWeights[i];
                }
            }

            end = watch.ElapsedMilliseconds;

            Main.AddLog("Got scaling " + (end - start) + "ms");

            int[] topFive = new int[] { -1, -1, -1, -1, -1 };

            for (int i = 0; i <= 50; i++)
            {
                int match = 4;
                while (match != -1 && topFive[match] != -1 && percWeights[i] > percWeights[topFive[match]])
                    match--;

                if (match != -1)
                {
                    for (int move = 0; move < match; move++)
                        topFive[move] = topFive[move + 1];
                    topFive[match] = i;
                }
            }

            for (int i = 0; i < 5; i++)
            {
                Main.AddLog("RANK " + (5 - i) + " SCALE: " + (topFive[i] + 50) + "%\t\t" + percWeights[topFive[i]].ToString("F2", Main.culture) + " -- " + topWeights[topFive[i]].ToString("F2", Main.culture) + ", " + midWeights[topFive[i]].ToString("F2", Main.culture) + ", " + botWeights[topFive[i]].ToString("F2", Main.culture));
            }

            using (Graphics g = Graphics.FromImage(fullScreen))
            {
                g.DrawRectangle(Pens.Red, rectangle);
                g.DrawRectangle(Pens.Chartreuse, uidebug);
            }
            if (_settings.Debug && !suppressDebug)
                fullScreen.Save(Main.AppPath + @"\Debug\BorderScreenshot_" + timestamp + ".png");


            //postFilter.Save(Main.appPath + @"\Debug\DebugBox1_" + timestamp + ".png");
            if (_settings.Debug && !suppressDebug)
                preFilter.Save(Main.AppPath + @"\Debug\FullPartArea_" + timestamp + ".png");
            scaling = topFive[4] + 50; //scaling was sometimes going to 50 despite being set to 100, so taking the value from above that seems to be accurate.

            scaling /= 100;
            double highScaling = scaling < 1.0 ? scaling + 0.01 : scaling;
            double lowScaling = scaling > 0.5 ? scaling - 0.01 : scaling;

            int cropWidth = Math.Min((int)(pixleRewardWidth * _window.ScreenScaling * highScaling), preFilter.Width);
            int cropLeft = Math.Max(0, (preFilter.Width / 2) - (cropWidth / 2));
            int cropTop = height / 2 - (int)((pixleRewardYDisplay - pixleRewardHeight + GetAdjustedLineHeight()) * _window.ScreenScaling * highScaling);
            int cropBot = height / 2 - (int)((pixleRewardYDisplay - pixleRewardHeight) * _window.ScreenScaling * lowScaling);
            int cropHei = cropBot - cropTop;
            cropTop = Math.Max(0, cropTop - mostTop);
            try
            {
                Rectangle rect = new Rectangle(cropLeft, cropTop, cropWidth, cropHei);
                partialScreenshot = preFilter.Clone(rect, System.Drawing.Imaging.PixelFormat.DontCare);
                if (partialScreenshot.Height == 0 || partialScreenshot.Width == 0)
                    throw new ArithmeticException("New image was null");
            }
            catch (Exception ex)
            {
                Main.AddLog("Something went wrong while trying to copy the right part of the screen into partial screenshot: " + ex.ToString());
                throw;
            }

            preFilter.Dispose();

            end = watch.ElapsedMilliseconds;
            Main.AddLog("Finished function " + (end - beginning) + "ms");
            if (!suppressDebug)
                partialScreenshot.Save(Main.AppPath + @"\Debug\PartialScreenshot_" + timestamp + ".png");
            return FilterAndSeparatePartsFromPartBox(partialScreenshot, active);
        }

        private static List<Bitmap> FilterAndSeparatePartsFromPartBox(Bitmap partBox, WFtheme active)
        {
            Color clr;
            double weight = 0;
            double totalEven = 0;
            double totalOdd = 0;

            int width = partBox.Width;
            int height = partBox.Height;
            int[] counts = new int[height];
            Bitmap filtered = new Bitmap(width, height);

            // Read source pixels via LockBits for fast access
            BitmapData srcData = partBox.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, partBox.PixelFormat);
            int srcStride = Math.Abs(srcData.Stride);
            byte[] srcBytes = new byte[srcStride * height];
            Marshal.Copy(srcData.Scan0, srcBytes, 0, srcBytes.Length);
            partBox.UnlockBits(srcData);

            // Prepare destination pixel buffer
            BitmapData dstData = filtered.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, filtered.PixelFormat);
            int dstStride = Math.Abs(dstData.Stride);
            byte[] dstBytes = new byte[dstStride * height];

            int pixelSize = 4; // ARGB, stored as BGRA
            for (int x = 0; x < width; x++)
            {
                int count = 0;
                for (int y = 0; y < height; y++)
                {
                    int srcIdx = y * srcStride + x * pixelSize;
                    clr = Color.FromArgb(srcBytes[srcIdx + 3], srcBytes[srcIdx + 2], srcBytes[srcIdx + 1], srcBytes[srcIdx]);
                    int dstIdx = y * dstStride + x * pixelSize;
                    if (ThemeThresholdFilter(clr, active))
                    {
                        dstBytes[dstIdx] = 0; dstBytes[dstIdx + 1] = 0; dstBytes[dstIdx + 2] = 0; dstBytes[dstIdx + 3] = 255; // Black
                        counts[y]++;
                        count++;
                    }
                    else
                    {
                        dstBytes[dstIdx] = 255; dstBytes[dstIdx + 1] = 255; dstBytes[dstIdx + 2] = 255; dstBytes[dstIdx + 3] = 255; // White
                    }
                }

                count = Math.Min(count, partBox.Height / 3);
                double sinVal = Math.Cos(8 * x * Math.PI / partBox.Width);
                sinVal = sinVal * sinVal * sinVal;
                weight += sinVal * count;

                if (sinVal < 0)
                    totalEven -= sinVal * count;
                else if (sinVal > 0)
                    totalOdd += sinVal * count;
            }

            Marshal.Copy(dstBytes, 0, dstData.Scan0, dstBytes.Length);
            filtered.UnlockBits(dstData);

            // Rarely, the selection box on certain themes can get included in the detected reward area.
            // Therefore, we check the bottom 10% of the image for this potential issue
            for (int y = height - 1; y > height * 0.9; --y)
            {
                // Assumed to be this issue if both the following criteria are met:
                // 1. A lot more black pixels than the next line up, going with 5x for the moment. The issue is almost entirely on a single line in the cases I've seen so far
                // 2. The problematic line should have a meaningful amount of black pixels. At least twice the height should be pretty good. (We don't yet know the number of players, so can't directly base it on width)
                if (counts[y] > 5 * counts[y-1] && counts[y] > height * 2)
                {
                    Bitmap tmp = filtered.Clone(new Rectangle(0, 0, width, y), filtered.PixelFormat);
                    Main.AddLog("Possible selection border in image, cropping height to: " + y + " (was " + height + ")");
                    filtered.Dispose();
                    filtered = tmp;
                }
            }

            if (totalEven == 0 || totalOdd == 0)
            {
                Main.RunOnUIThread(() =>
                {
                    Main.StatusUpdate("Unable to detect reward from selection screen\nScanning inventory? Hold down snap-it modifier", 1);
                });
                processingActive = false;
                throw new Exception("Unable to find any parts");
            }

            double total = totalEven + totalOdd;
            Main.AddLog("EVEN DISTRIBUTION: " + (totalEven / total * 100).ToString("F2", Main.culture) + "%");
            Main.AddLog("ODD DISTRIBUTION: " + (totalOdd / total * 100).ToString("F2", Main.culture) + "%");

            int boxWidth = partBox.Width / 4;
            int boxHeight = filtered.Height;
            Rectangle destRegion = new Rectangle(0, 0, boxWidth, boxHeight);

            int currLeft = 0;
            int playerCount = 4;

            if (totalOdd > totalEven)
            {
                currLeft = boxWidth / 2;
                playerCount = 3;
            }

            List<Bitmap> ret = new List<Bitmap>(playerCount);
            for (int i = 0; i < playerCount; i++)
            {
                Rectangle srcRegion = new Rectangle(currLeft + i * boxWidth, 0, boxWidth, boxHeight);
                Bitmap newBox = new Bitmap(boxWidth, boxHeight);
                using (Graphics grD = Graphics.FromImage(newBox))
                    grD.DrawImage(filtered, destRegion, srcRegion, GraphicsUnit.Pixel);
                ret.Add(newBox);
                if (_settings.Debug)
                    newBox.Save(Main.AppPath + @"\Debug\PartBox(" + i + ")_" + timestamp + ".png");
            }
            filtered.Dispose();
            return ret;
        }

        //private static List<Bitmap> FilterAndSeparateParts(Bitmap image, WFtheme active)
        //{
        //    int width = (int)(pixleRewardWidth * _window.ScreenScaling * uiScaling);
        //    int lineHeight = (int)(GetAdjustedLineHeight() * _window.ScreenScaling * uiScaling);
        //    int left = (image.Width / 2) - (width / 2);
        //    int top = (image.Height / 2) - (int)(pixleRewardYDisplay * _window.ScreenScaling * uiScaling) + (int)(pixleRewardHeight * _window.ScreenScaling * uiScaling) - lineHeight;

        //    partialScreenshot = new Bitmap(width, lineHeight);

        //    Color clr;
        //    for (int x = 0; x < width; x++)
        //    {
        //        for (int y = 0; y < partialScreenshot.Height; y++)
        //        {
        //            clr = image.GetPixel(left + x, top + y);
        //            partialScreenshot.SetPixel(x, y, clr);
        //        }
        //    }
        //    return FilterAndSeparatePartsFromPartBox(partialScreenshot, active);
        //}

        public static string GetTextFromImage(Bitmap image, TesseractEngine engine)
        {
            string ret = "";
            
            // For CJK locales, try multiple PSM modes and pick the best result.
            // For Latin-based locales, SingleBlock is sufficient — skip the second pass for performance.
            PageSegMode[] preferredModes = IsCJKLocale()
                ? new[] { PageSegMode.SingleBlock, PageSegMode.SingleColumn }
                : new[] { PageSegMode.SingleBlock };

            Dictionary<PageSegMode, string> modeResults = new Dictionary<PageSegMode, string>();
            Dictionary<PageSegMode, double> modeScores = new Dictionary<PageSegMode, double>();

            foreach (var mode in preferredModes)
            {
                try
                {
                    using (Page page = engine.Process(image, mode))
                    {
                        string text = page.GetText().Trim();
                        modeResults[mode] = text;
                        
                        // Score the result
                        double score = ScoreTextResult(text, mode);
                        modeScores[mode] = score;
                        
                        // Early exit if we got a very good result (has CJK chars and reasonable length)
                        if (score > 50 && text.Length > 6 && text.Any(c => 
                            (c >= 0xAC00 && c <= 0xD7AF) ||  // Korean Hangul
                            (c >= 0x4E00 && c <= 0x9FFF) ||  // CJK Unified Ideographs
                            (c >= 0x3400 && c <= 0x4DBF)))   // CJK Extension A
                        {
                            ret = text;
                            break; // Exit early for performance
                        }
                    }
                }
                catch (Exception e)
                {
                    Main.AddLog($"OCR extraction failed in GetTextFromImage: {e.Message}\n{e}");
                    modeResults[mode] = "";
                    modeScores[mode] = 0;
                }
            }

            // If we didn't exit early, select the best result
            if (string.IsNullOrEmpty(ret))
            {
                var bestMode = modeScores.OrderByDescending(kvp => kvp.Value).First().Key;
                ret = modeResults[bestMode] ?? "";
            }
            
            // Tesseract now handles character filtering via CharacterWhitelist
            return ret.Trim();
        }
        /// <summary>
        /// Scores OCR text results for quality assessment
        /// </summary>
        private static double ScoreTextResult(string text, PageSegMode mode)
        {
            if (string.IsNullOrEmpty(text))
                return 0;

            double score = 0;
            
            // Base score for text length
            score += Math.Min(text.Length, 100);
            
            // Korean character detection bonus
            int koreanChars = text.Count(c => c >= 0xAC00 && c <= 0xD7AF);
            // CJK character detection bonus (Chinese Simplified/Traditional)
            int cjkChars = text.Count(c => (c >= 0x4E00 && c <= 0x9FFF) || (c >= 0x3400 && c <= 0x4DBF));
            int nonLatinChars = koreanChars + cjkChars;
            if (nonLatinChars > 0)
            {
                score += 20; // Bonus for CJK text
                score += Math.Min(nonLatinChars * 2, 30); // Additional bonus per CJK character
            }
            
            // Line count analysis
            string[] lines = text.Split(NewlineSplitChars, StringSplitOptions.RemoveEmptyEntries);
            score += Math.Min(lines.Length * 5, 25);
            
            // Mode-specific scoring
            if (mode == PageSegMode.SingleBlock)
            {
                // SingleBlock should work well for single items (up to 3 lines with word wrapping)
                if (lines.Length >= 1 && lines.Length <= 3)
                    score += 20; // Higher bonus for optimal single item blocks
                if (nonLatinChars > 0 && lines.Length >= 2)
                    score += 15; // Extra bonus for multi-line CJK text (wrapped item names)
            }
            else if (mode == PageSegMode.SingleColumn)
            {
                // SingleColumn should handle stacked lines well in reward slots
                if (lines.Length >= 1 && lines.Length <= 4)
                    score += 15; // Good for vertically stacked reward text
                if (nonLatinChars > 0)
                    score += 10; // Bonus for CJK text in column layout
            }
            else if (mode == PageSegMode.SparseText)
            {
                // SparseText should find multiple distinct text regions
                if (lines.Length >= 2)
                    score += 10;
            }
            
            // Penalty for too much whitespace (indicates poor segmentation)
            double whitespaceRatio = (double)text.Count(char.IsWhiteSpace) / text.Length;
            if (whitespaceRatio > 0.3)
                score -= 10;
            
            return Math.Max(score, 0);
        }

        internal static List<string> SeparatePlayers(Bitmap image, TesseractEngine engine)
        {

            // Values to determine whether there's an even or odd number of players
            int wid = image.Width / 4;
            int subwid = wid / 2;
            int subsubwid = subwid / 4;

            // 3 player values
            //  left  mid  right
            int mid = image.Width / 2;
            int left = mid - wid;
            int right = mid + wid;

            // list of centers for each potential set of text
            //   alternates between even locations and odd locations
            int[] allLocs = new int[] { left - subwid, left, left + subwid, mid, right - subwid, right, right + subwid };

            // Point system to determine if the player count is even or odd
            //    At the end of the calc, whichever has more wins
            int oddCount = 0;
            int evenCount = 0;

            // 2d array - words with bounds (1 dimensional)
            /*   [
             *     [start, end, word_ind, word_ind, ...] -- horizontal start and end position of this part and the list of words with it
             *     ...
             *   ]
            */
            List<List<int>> arr2D = new List<List<int>>();
            List<string> words = new List<string>();
            using (Page page = engine.Process(image))
            {
                using (var iter = page.GetIterator())
                {
                    iter.Begin();
                    do
                    {
                        iter.TryGetBoundingBox(PageIteratorLevel.Word, out Rect outRect);
                        string word = iter.GetText(PageIteratorLevel.Word);
                        if (word != null)
                        {
                            // Tesseract now handles character filtering via CharacterWhitelist
                            word = word.Trim();
                            if (word.Length > 0)
                            {
                                int topOrBot = outRect.Y1 > (outRect.Height * 3 / 4) ? 0 : 1;
                                for (int i = 0; i < allLocs.Length; i++)
                                {
                                    int bot = allLocs[i] - subsubwid;
                                    int top = allLocs[i] + subsubwid;
                                    if (bot <= outRect.X2 && top >= outRect.X1)
                                    {
                                        if ((i & 1) == 0)
                                            evenCount++;
                                        else
                                            oddCount++;
                                        break;
                                    }
                                }
                                List<int> temp = new List<int> {
                                    outRect.X1,
                                    outRect.X2,
                                    words.Count,
                                    topOrBot
                                };
                                arr2D.Add(temp);
                                words.Add(word);
                            }
                        }

                        // Giant blob of shit
                        // Translates to:
                        //   keep going while there's words left in the line
                        //           or while there's lines left in the para
                        //           or while there's paras left in the block
                        //           or while there's blocks left 
                    } while (iter.Next(PageIteratorLevel.TextLine, PageIteratorLevel.Word) || iter.Next(PageIteratorLevel.Para, PageIteratorLevel.TextLine) || iter.Next(PageIteratorLevel.Block, PageIteratorLevel.Para) || iter.Next(PageIteratorLevel.Block));
                }
            }
            arr2D.Sort(new OCR.Arr2D_Compare());

            List<string> ret = new List<string>();

            // time to group text together
            // get left side of part text area
            //    and width of text area
            //    group all text within
            //    go to the next one

            // position the left correctly based on part boxes
            if (oddCount > evenCount)
                left -= subwid;
            else
                left -= wid;

            string currPartTop = "";
            string currPartBot = "";

            int ind = 0;
            for (; ind < arr2D.Count && arr2D[ind][0] < left; ind++) ;


            for (; ind < arr2D.Count; ind++)
            {
                if (arr2D[ind][0] >= left + wid)
                {
                    left += wid;
                    ret.Add((currPartTop.Trim() + " " + currPartBot.Trim()).Trim());
                    currPartTop = "";
                    currPartBot = "";
                }
                if (arr2D[ind][3] == 1)
                    currPartTop += words[arr2D[ind][2]] + " ";
                else
                    currPartBot += words[arr2D[ind][2]] + " ";
            }
            ret.Add((currPartTop.Trim() + " " + currPartBot.Trim()).Trim());


            Main.AddLog((ret[0].Length == 0 ? ret.Count - 1 : ret.Count) + " Players Found -- Odds (" + oddCount + ") vs Evens (" + evenCount + ")");

            if ((oddCount == 0 && evenCount == 0) || oddCount == evenCount)
            { //Detected 0 rewards
                return null;
            }

            // Remove any empty items from the array
            return ret.Where(s => !string.IsNullOrEmpty(s)).ToList();
        }

        private class Arr2D_Compare : IComparer<List<int>>
        {
            public int Compare(List<int> x, List<int> y)
            {
                return x[0].CompareTo(y[0]);
            }
        }

        /// <summary>
        /// Captures the top strip of the game window used for theme signature scoring.
        /// The strip is 200 px tall at 1080p (400 px at 4K), matching the reference
        /// screenshots the signatures were measured from. Returns the crop bitmap and
        /// its window-space origin.
        /// </summary>
        private static (Bitmap bitmap, int originX, int originY) CaptureThemeRegion()
        {
            _window.UpdateWindow();

            double sc = _window.ScreenScaling;
            var window = _window.Window;

            int cropX = 0;
            int cropY = 0;
            int sideW = Math.Max(1, window.Width);
            int sideH = Math.Min(Math.Max(1, (int)Math.Round(200 * sc)), Math.Max(1, window.Height));

            int screenX = window.Left + cropX;
            int screenY = window.Top  + cropY;

            // Select screenshot service (same logic as CaptureScreenshot)
            IScreenshotService screenshot;
            if (_windowsScreenshot == null)
            {
                screenshot = _gdiScreenshot;
            }
            else
            {
                switch (_settings.HdrSupport)
                {
                    case HdrSupportEnum.On:
                        screenshot = _windowsScreenshot;
                        break;
                    case HdrSupportEnum.Off:
                        screenshot = _gdiScreenshot;
                        break;
                    case HdrSupportEnum.Auto:
                        bool isHdr = _hdrDetector.IsHDR;
                        screenshot = isHdr ? _windowsScreenshot : _gdiScreenshot;
                        break;
                    default:
                        throw new NotImplementedException($"HDR support option '{_settings.HdrSupport}' does not have a corresponding screenshot service.");
                }
            }

            if (ReferenceEquals(screenshot, _windowsScreenshot) && !screenshot.IsAvailable)
            {
                screenshot = _gdiScreenshot;
            }

            Bitmap region;
            if (screenshot is GdiScreenshotService)
            {
                // Direct region capture via GDI — no full-screen copy
                region = new Bitmap(sideW, sideH, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(region))
                {
                    g.CopyFromScreen(screenX, screenY, 0, 0, new Size(sideW, sideH), CopyPixelOperation.SourceCopy);
                }
            }
            else
            {
                // WindowsCapture: must capture full frame, crop after
                var images = screenshot.CaptureScreenshot().Result;
                if (images.Count == 0) return (null, 0, 0);
                using (var full = images.First())
                {
                    var cropRect = new Rectangle(cropX, cropY, sideW, sideH);
                    cropRect.Intersect(new Rectangle(0, 0, full.Width, full.Height));
                    if (cropRect.IsEmpty) region = (Bitmap)full.Clone();
                    else region = full.Clone(cropRect, full.PixelFormat);
                }
            }
            return (region, cropX, cropY);
        }

        internal static Bitmap CaptureScreenshot(bool saveDebug = true)
        {
            _window.UpdateWindow();

            // HACK: Should be already injected instead of switching here
            IScreenshotService screenshot;
            if (_windowsScreenshot == null)
            {
                // W8.1 and lower
                screenshot = _gdiScreenshot;
            }
            else
            {
                switch (_settings.HdrSupport)
                {
                    case HdrSupportEnum.On:
                        Main.AddLog("Using new windows capture API for an HDR screenshot");
                        screenshot = _windowsScreenshot;
                        break;
                    case HdrSupportEnum.Off:
                        Main.AddLog("Using old GDI service for a SDR screenshot");
                        screenshot = _gdiScreenshot;
                        break;
                    case HdrSupportEnum.Auto:
                        var isHdr = _hdrDetector.IsHDR;
                        Main.AddLog($"Automatically determining HDR status: {isHdr} | Using corresponding service");
                        screenshot = isHdr ? _windowsScreenshot : _gdiScreenshot;
                        break;
                    default:
                        throw new NotImplementedException($"HDR support option '{_settings.HdrSupport}' does not have a corresponding screenshot service.");
                }
            }

            if (ReferenceEquals(screenshot, _windowsScreenshot) && !screenshot.IsAvailable)
            {
                Main.AddLog("HDR-compliant screenshot service chosen, but unavailable. Falling back to GDI");
                screenshot = _gdiScreenshot;
            }


            var images = screenshot.CaptureScreenshot().Result;
            if (images.Count == 0)
            {
                Main.AddLog("CaptureScreenshot returned no image. Screenshot type: " + screenshot.GetType().Name);
                return null;
            }
            var image = images.First();
            if (saveDebug)
                image.Save(Main.AppPath + @"\Debug\FullScreenShot_" + DateTime.UtcNow.ToString("yyyy-MM-dd HH-mm-ssffffff", Main.culture) + ".png");
            return image;
        }

        internal static void SnapScreenshot()
        {
            var image = CaptureScreenshot(saveDebug: false);
            if (image == null)
            {
                Main.AddLog("SnapIt activation failed: Screenshot failed");
                return;
            }
            Main.snapItOverlayWindow.Populate(image);
            Main.snapItOverlayWindow.Left = _window.Window.Left / _window.DpiScaling;
            Main.snapItOverlayWindow.Top = _window.Window.Top / _window.DpiScaling;
            Main.snapItOverlayWindow.Width = _window.Window.Width / _window.DpiScaling;
            Main.snapItOverlayWindow.Height = _window.Window.Height / _window.DpiScaling;
            Main.snapItOverlayWindow.Topmost = true;
            Main.snapItOverlayWindow.Focusable = true;
            Main.snapItOverlayWindow.Show();
            Main.snapItOverlayWindow.Focus();
        }

        public static async Task UpdateEngineAsync()
        {
            await ReloadSemaphore.WaitAsync().ConfigureAwait(false);
            try {
                if (_tesseractService != null)
                    await Task.Run(() => _tesseractService.ReloadEngines()).ConfigureAwait(false);
                else
                    Main.AddLog("ERROR: Cannot reload engines - TesseractService is null");
            }
            finally {
                ReloadSemaphore.Release();
            }
        }

        #region Test Support Methods

        /// <summary>
        /// Test-only entry point: runs the reward screen OCR pipeline on a screenshot
        /// and returns the list of matched part names (English) without any UI side-effects.
        /// Requires OCR.Init and Main.dataBase to be initialized.
        /// </summary>
        internal static List<string> ProcessRewardScreenForTest(Bitmap screenshot, IWindowInfoService windowService)
        {
            var results = new List<string>();
            if (_tesseractInitFailed || _tesseractService == null)
            {
                Main.AddLog("Test ProcessReward: TesseractService is null or failed to initialize");
                return results;
            }
            windowService.UseImage(screenshot);

            List<Bitmap> parts;
            try
            {
                parts = ExtractPartBoxAutomatically(out uiScaling, out _, screenshot);
            }
            catch (Exception e)
            {
                Main.AddLog("Test ProcessReward: ExtractPartBoxAutomatically failed: " + e.Message);
                return results;
            }

            int engineCount = Math.Min(parts.Count, _tesseractService.Engines.Length);
            string[] checks = new string[parts.Count];
            Task[] tasks = new Task[engineCount];
            for (int i = 0; i < engineCount; i++)
            {
                int tempI = i;
                tasks[i] = Task.Run(() => { checks[tempI] = GetTextFromImage(parts[tempI], _tesseractService.Engines[tempI]); });
            }
            Task.WaitAll(tasks);

            // Process remaining parts sequentially if more parts than engines
            for (int i = engineCount; i < parts.Count; i++)
            {
                checks[i] = GetTextFromImage(parts[i], _tesseractService.FirstEngine);
            }

            foreach (var p in parts) p.Dispose();

            var validChecks = checks.Where(s => PartNameValid(s)).ToArray();

            foreach (var part in validChecks)
            {
                string correctName = Main.dataBase.GetPartName(part, out int dist, false, out _);
                if (dist != 9999 && dist <= GetMaxAllowedLevenshteinDistance(part.Length) && !string.IsNullOrEmpty(correctName))
                {
                    results.Add(correctName);
                }
            }

            return results;
        }

        /// <summary>
        /// Test-only entry point: runs the SnapIt OCR pipeline on a screenshot
        /// and returns the list of matched part names (English) without any UI side-effects.
        /// Requires OCR.Init and Main.dataBase to be initialized.
        /// </summary>
        internal static List<string> ProcessSnapItForTest(Bitmap screenshot, IWindowInfoService windowService)
        {
            var results = new List<string>();
            if (_tesseractInitFailed || _tesseractService == null)
            {
                Main.AddLog("Test ProcessSnapIt: TesseractService is null or failed to initialize");
                return results;
            }
            windowService.UseImage(screenshot);

            WFtheme theme = GetThemeWeighted(out _, screenshot);
            if ((int)theme < 0)
            {
                Main.AddLog("Test SnapIt: Theme detection failed");
                return results;
            }

            Bitmap filtered = ScaleUpAndFilter(screenshot, theme, out int[] rowHits, out int[] colHits);
            List<InventoryItem> foundParts = FindAllParts(filtered, screenshot, rowHits, colHits);
            filtered.Dispose();

            foreach (var part in foundParts)
            {
                if (!PartNameValid(part.Name))
                    continue;

                string name = Main.dataBase.GetPartName(part.Name, out int levenDist, false, out bool _);
                if (levenDist == 9999 || levenDist > GetMaxAllowedLevenshteinDistance(part.Name.Length) || string.IsNullOrEmpty(name))
                    continue;

                results.Add(name);
            }

            return results;
        }

        /// <summary>
        /// Test-only: initializes OCR for headless test mode with only the required services.
        /// </summary>
        internal static void InitForTest(ITesseractService tesseractService, IReadOnlyApplicationSettings settings,
            IWindowInfoService window, IHDRDetectorService hdrDetector)
        {
            _tesseractInitFailed = false;
            Directory.CreateDirectory(Main.AppPath + @"\Debug");
            _tesseractService = tesseractService;
            _soundPlayer = null;
            _settings = settings;
            _window = window;
            _gdiScreenshot = null;
            _windowsScreenshot = null;
            _hdrDetector = hdrDetector;
            uiScaling = 1.0;

            LanguageProcessorFactory.Initialize(settings);
            try
            {
                _tesseractService.Init();
            }
            catch (Exception ex)
            {
                Main.AddLog($"ERROR: Failed to initialize TesseractService in test mode: {ex.Message}");
                _tesseractInitFailed = true;
            }
            }

        /// <summary>
        /// Minimal init for theme detection testing only. Skips Tesseract/language engine.
        /// </summary>
        internal static void InitThemeTest(IReadOnlyApplicationSettings settings, IWindowInfoService window)
        {
            _tesseractInitFailed = false;
            Directory.CreateDirectory(Main.AppPath + @"\Debug");
            _settings = settings;
            _window = window;
            _gdiScreenshot = null;
            _windowsScreenshot = null;
            _soundPlayer = null;
            _hdrDetector = null;
            _process = null;
            _tesseractService = null;
            uiScaling = 1.0;
        }

        /// <summary>
        /// Fallback UI scale detection from row-hits analysis. Only used when EE.cfg
        /// can't be read (GFN streaming, missing config). Uses actual screenshot
        /// resolution for normalization — no Windows DPI dependency.
        /// Returns 0.5-1.0 on success, -1 if insufficient text rows.
        /// </summary>
        private static double DetectUiScale(int[] rowHits, int imageWidth, int imageHeight, int fullShotHeight)
        {
            List<int> rowHeights = new List<int>();
            int i = 0;
            while (i < imageHeight)
            {
                if ((double)rowHits[i] / imageWidth > _settings.SnapRowTextDensity)
                {
                    int j = 0;
                    while (i + j < imageHeight && (double)rowHits[i + j] / imageWidth > _settings.SnapRowEmptyDensity)
                        j++;
                    if (j > 3)
                        rowHeights.Add(j);
                    i += j;
                }
                else
                {
                    i++;
                }
            }

            if (rowHeights.Count < 3)
                return -1;

            double avgRowHeight = 0;
            foreach (int h in rowHeights)
                avgRowHeight += h;
            avgRowHeight /= rowHeights.Count;

            // Expected row height at 100% UI scale, normalized by actual screenshot resolution
            double referenceRowHeight = GetAdjustedLineHeight() * 0.4;
            double resolutionRatio = (double)fullShotHeight / 1080.0;
            double expectedRowHeight = referenceRowHeight * resolutionRatio;

            double scale = avgRowHeight / expectedRowHeight;
            return Math.Max(0.5, Math.Min(1.0, scale));
        }

        /// <summary>
        /// Reads UI scaling from Warframe's EE.cfg (same folder as EE.log).
        /// Line: Flash.FlashDrawScale=VALUE  (missing = 100%).
        /// Warframe uses 5% increment steps — float rounding handled.
        /// Only reads for native Warframe process (not GeForce NOW).
        /// Returns 0.5-1.25, or -1 if unavailable.
        /// </summary>
        internal static double ReadUiScaleFromConfig()
        {
            if (_process == null || !_process.IsRunning || _process.GameIsStreamed)
                return -1;

            try
            {
                string cfgPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
                    + @"\Warframe\EE.cfg";
                if (!File.Exists(cfgPath))
                    return -1;

                foreach (string line in File.ReadLines(cfgPath))
                {
                    if (line.StartsWith("Flash.FlashDrawScale=", StringComparison.OrdinalIgnoreCase))
                    {
                        string valStr = line.Substring("Flash.FlashDrawScale=".Length).Trim();
                        if (double.TryParse(valStr, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out double raw))
                        {
                            // Round to nearest 5% increment
                            int percent = (int)Math.Round(raw * 100.0 / 5.0) * 5;
                            return Math.Max(0.5, Math.Min(1.25, percent / 100.0));
                        }
                        return -1; // parse failed
                    }
                }
                // Line not found → default 100%
                return 1.0;
            }
            catch (Exception ex)
            {
                Main.AddLog($"ReadUiScaleFromConfig failed: {ex.Message}");
                return -1;
            }
        }

        #endregion
    }

    public struct InventoryItem
    {
        public InventoryItem(string itemName, Rectangle boundingbox, bool showWarning = false)
        {
            Name = itemName;
            Bounding = boundingbox;
            Count = 1; //if no label found, assume 1
            Warning = showWarning;
        }

        static public T DeepCopy<T>(T obje)
        {
            BinaryFormatter s = new BinaryFormatter();
            using (MemoryStream ms = new MemoryStream())
            {
                s.Serialize(ms, obje);
                ms.Position = 0;
                T t = (T)s.Deserialize(ms);

                return t;
            }
        }

        public string Name { get; set; }
        public Rectangle Bounding { get; set; }
        public int Count { get; set; }
        public bool Warning { get; set; }
    }
}
