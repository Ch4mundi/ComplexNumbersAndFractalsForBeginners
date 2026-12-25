namespace Fractals.Core;

/// <summary>
/// A deep picture of the Mandelbrot set in which the steps of some pixels are known for certain: they have been counted with whole
/// numbers of any length, which takes far too long for a whole picture. With it, every device can check its own deep zoom.
/// </summary>
/// <remarks>
/// No device gets all of them right. Next to the edge, orbits react to the last digit of every number. With the graphics card,
/// about 90 % are right at a zoom of 10⁹ and 80 % at 10¹³, and the others hardly differ in colour.
/// </remarks>
public sealed class KnownPicture
{
    private const int Columns = 20;
    private const int Rows = 12;
    private const int Distance = 50;

    // The place where speed and errors were measured before the app was written, on the edge of the set in a valley full of spirals.
    private static readonly TwoDoubles CentreX = new(-0.7436438870371587, 0);
    private static readonly TwoDoubles CentreY = new(0.13182590420531198, 0);

    private KnownPicture(double zoom, int[] steps) => (View, Steps) = (new View(CentreX, CentreY, View.WidthAtZoom1 / zoom), steps);

    /// <summary>One billion times larger than the whole set.</summary>
    public static KnownPicture Deep { get; } = new(1e9, [
        1051, 1108, 1057, 1076, 1038, 1104, 1156, 1024, 1022, 1022, 1023, 1023, 1538, 1048, 1044, 1202, 1070, 1113, 1119, 1215,
        1309, 1154, 1116, 1046, 1238, 1165, 1134, 1026, 1024, 1025, 1103, 1145, 1442, 1135, 1051, 1127, 1080, 1093, 1119, 1461,
        1145, 1163, 1098, 1053, 1127, 1091, 1076, 1295, 1026, 1027, 1250, 1379, 1145, 1069, 1109, 1146, 1069, 1209, 1098, 1121,
        1099, 1264, 1072, 1089, 1083, 1240, 1070, 1168, 1058, 1030, 1034, 1079, 1089, 1147, 1052, 1077, 1075, 1154, 1096, 1114,
        1112, 1492, 1073, 1118, 1163, 1048, 1047, 1049, 1054, 1117, 1035, 1038, 1041, 1043, 1046, 1053, 1120, 1187, 1072, 1292,
        1485, 1091, 1131, 1112, 1057, 1046, 1045, 1151, 1062, 1281, 1110, 1361, 1047, 1044, 1045, 1124, 1239, 1065, 1070, 1076,
        1104, 1143, 1076, 1073, 1053, 1046, 1043, 1042, 1296, 1088, 1170, 1061, 1203, 1046, 1047, 1049, 1055, 1086, 1080, 1124,
        1091, 1265, 1068, 1096, 1056, 1238, 1045, 1040, 1037, 1036, 1214, 1055, 1051, 1049, 1049, 1054, 1075, 1083, 1060, 1049,
        1493, 1194, 1092, 1059, 1087, 1258, 1134, 1172, 1218, 1033, 1032, 1139, 1061, 1059, 1056, 1121, 1076, 1076, 1125, 1046,
        1067, 1261, 1170, 1051, 1140, 1157, 1175, 1208, 1448, 1035, 1028, 1029, 1042, 1099, 1062, 1073, 1096, 1095, 1358, 1043,
        1061, 1109, 1044, 1044, 1117, 1071, 1120, 1633, 1261, 1355, 1027, 1026, 1027, 1107, 1053, 1077, 1151, 1184, 1181, 1041,
        1049, 1064, 1065, 1062, 1066, 1099, 1029, 1055, 1119, 1100, 1025, 1024, 1024, 1026, 1027, 1328, 1204, 1333, 1107, 1037,
    ]);

    /// <summary>10 trillion times larger, the end of the zoom.</summary>
    public static KnownPicture Deepest { get; } = new(1e13, [
        2577, 2117, 2138, 2391, 2182, 2207, 2710, 2354, 2291, 2307, 3255, 3854, 2480, 2229, 2271, 2671, 2294, 2114, 2119, 2127,
        2109, 2117, 2160, 2233, 2256, 2233, 3307, 3348, 3229, 3201, 3559, 4249, 3315, 3282, 2236, 2221, 2158, 2223, 2150, 2182,
        2456, 2160, 2206, 2296, 2233, 3349, 4051, 3092, 4510, 3827, 2884, 3037, 3156, 4478, 3241, 2232, 2242, 2240, 2136, 2108,
        2491, 2301, 2288, 3126, 2458, 3229, 3140, 3062, 3083, 3051, 2979, 2994, 3062, 3055, 3202, 2279, 2264, 2157, 2369, 2109,
        2117, 2264, 3481, 3093, 6800, 5982, 3192, 2994, 2999, 3046, 3070, 2998, 3132, 4011, 3277, 2281, 2190, 2254, 2130, 2114,
        2138, 2150, 2516, 2847, 3232, 3605, 2866, 3000, 3015, 3199, 3081, 3036, 3112, 4203, 2612, 2309, 2254, 2227, 2163, 2139,
        2140, 2161, 2196, 2329, 2302, 4492, 4050, 3145, 3019, 3406, 3069, 3163, 2961, 2856, 3550, 3206, 4522, 2333, 2150, 2143,
        2114, 2238, 2173, 2228, 2339, 3214, 6800, 3119, 2995, 3010, 3041, 2996, 2993, 3048, 6225, 5075, 3007, 3207, 2251, 2116,
        2109, 2228, 2156, 2174, 2331, 3226, 3148, 3217, 2992, 3111, 3117, 3130, 3211, 3089, 3352, 2501, 3002, 2266, 2270, 2138,
        2246, 2134, 2142, 2174, 2229, 3188, 4189, 3092, 3083, 3567, 4864, 6488, 3048, 4114, 3303, 2227, 2288, 2160, 2166, 2181,
        2128, 2147, 2149, 2162, 2226, 2240, 2668, 3240, 5010, 3578, 3541, 3225, 3481, 3308, 2237, 2265, 2203, 2162, 2115, 2109,
        2128, 2119, 2113, 2142, 2430, 2392, 2287, 2587, 3111, 3347, 2593, 2276, 2233, 2231, 2246, 2232, 2447, 2138, 2116, 2163,
    ]);

    /// <summary>The size of the picture for which this is true.</summary>
    public static PictureSize Size { get; } = new(Columns * Distance, Rows * Distance);

    /// <summary>The pixels whose steps are known, row by row, counted from the upper left corner.</summary>
    public static IReadOnlyList<(int Column, int Row)> Pixels { get; } =
    [
        .. from row in Enumerable.Range(0, Rows)
           from column in Enumerable.Range(0, Columns)
           select (column * Distance + Distance / 2, row * Distance + Distance / 2),
    ];

    /// <summary>What there is to see.</summary>
    public View View { get; }

    /// <summary>The right number of steps for each of <see cref="Pixels"/>, with <see cref="View.StepLimit"/> as the limit.</summary>
    public IReadOnlyList<int> Steps { get; }

    /// <summary>Which share of the pixels has been counted correctly, from 0 to 1.</summary>
    /// <param name="counted">One number of steps for each of <see cref="Pixels"/>.</param>
    public double ShareRight(IEnumerable<int> counted) => counted.Zip(Steps, (a, b) => a == b).Count(isRight => isRight) / (double)Steps.Count;
}
