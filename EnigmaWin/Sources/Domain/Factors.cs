// Factors.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;

namespace EnigmaWin.Sources.Domain;

/// <summary>Methods for the calculation of a factor.</summary>
/// <remarks>
/// CommonSE: Calculation of celestial points via the Swiss Ephemeris.
/// CommonElements: Calculation of celestial points based on ecliptical elements.
/// CommonFormula: Calculation of celestial points based on a formula.
/// Mundane: Calculation of mundane points, either via the Swiss Ephemeris of based on a formula.
/// Lots: Calculation of Hellenistic lots.
/// </remarks>
public enum CalculationTypes
{
    Unknown = 0,
    CommonSe = 1,
    CommonElements = 2,
    CommonFormulaLongitude = 3,
    CommonFormulaFull = 4,
    Mundane = 5,
    Lots = 6,
    ZodiacFixed = 7,
    Apsides = 8
}

/// <summary>Factors, lights, planets, mathematical points etc. Solar system points.</summary>
/// <remarks>
/// The members are declared in the standard order in which factors are shown. The values do not follow that order: they
/// are stored in configurations and research projects, so an existing value should never be changed.
/// Enum.GetValues sorts by value: use <see cref="FactorsExtensions.StandardOrder"/> for the standard order and
/// <see cref="FactorsExtensions.StandardIndex"/> to sort factors. Add a new factor both here and in StandardOrder.
/// </remarks>
public enum Factors
{
    Sun = 0,
    Moon = 1,
    Mercury = 2,
    Venus = 3,
    Earth = 4,
    Mars = 5,
    Jupiter = 6,
    Saturn = 7,
    Uranus = 8,
    Neptune = 9,
    Pluto = 10,
    NorthNode = 11,
    SouthNode = 54,
    Chiron = 13,
    Pholus = 26,
    Ceres = 27,
    Pallas = 28,
    Juno = 29,
    Vesta = 30,
    Hygieia = 41,
    Astraea = 42,
    Nessus = 32,
    Eris = 25,
    Huya = 33,
    Varuna = 34,
    Ixion = 35,
    Quaoar = 36,
    Haumea = 37,
    Orcus = 38,
    Makemake = 39,
    Sedna = 40,
    CupidoUra = 17,
    HadesUra = 18,
    ZeusUra = 19,
    KronosUra = 20,
    ApollonUra = 21,
    AdmetosUra = 22,
    VulcanusUra = 23,
    PoseidonUra = 24,
    PersephoneRam = 14,
    HermesRam = 15,
    DemeterRam = 16,
    Isis = 31,
    PersephoneCarteret = 47,
    VulcanusCarteret = 48,
    ApogeeMean = 43,
    ApogeeKoch = 44,
    ApogeeInterpolated = 45,
    ApogeeDuval = 58,
    Priapus = 50,
    PriapusKoch = 51,
    PriapusInterpolated = 60,
    PriapusDuval = 59,
    BlackSun = 56,
    Diamond = 57,
    Dragon = 52,
    Beast = 53,
    Ascendant = 1001,
    Mc = 1002,
    EastPoint = 1003,
    Vertex = 1004,
    ZeroAries = 3001,
    FortunaSect = 4001,
    FortunaNoSect = 4002,
    LogTimeScale = 5001,
    AgePoint = 5002
}

/// <summary>Extension methods for the Factors enum.</summary>
public static class FactorsExtensions
{
    /// <summary>Indicates if the calculation of this point can be performed by the Swiss Ephemeris.</summary>
    /// <param name="factor">The factor.</param>
    /// <returns>The calculation type for this factor.</returns>
    public static CalculationTypes CalculationType(this Factors factor)
    {
        return factor switch
        {
            Factors.Sun or Factors.Moon or Factors.Mercury or Factors.Venus or Factors.Earth or Factors.Mars or
            Factors.Jupiter or Factors.Saturn or Factors.Uranus or Factors.Neptune or Factors.Pluto or
            Factors.NorthNode or Factors.ApogeeMean or Factors.ApogeeKoch or
            Factors.Chiron or Factors.Pholus or Factors.Ceres or Factors.Pallas or Factors.Juno or Factors.Vesta or
            Factors.ApogeeInterpolated or Factors.CupidoUra or Factors.HadesUra or
            Factors.ZeusUra or Factors.KronosUra or Factors.ApollonUra or Factors.AdmetosUra or
            Factors.VulcanusUra or Factors.PoseidonUra or Factors.Isis or Factors.Eris or Factors.Nessus or
            Factors.Huya or Factors.Varuna or Factors.Ixion or Factors.Quaoar or Factors.Haumea or Factors.Orcus or
            Factors.Makemake or Factors.Sedna or Factors.Hygieia or Factors.Astraea => CalculationTypes.CommonSe,
            Factors.PersephoneRam or Factors.HermesRam or Factors.DemeterRam => CalculationTypes.CommonElements,
            Factors.PersephoneCarteret or Factors.VulcanusCarteret or Factors.ApogeeDuval => CalculationTypes.CommonFormulaLongitude,
            Factors.Priapus or Factors.PriapusKoch or Factors.PriapusDuval or Factors.PriapusInterpolated or
            Factors.Dragon or Factors.Beast or
            Factors.SouthNode => CalculationTypes.CommonFormulaFull,
            Factors.Mc or Factors.Ascendant or Factors.EastPoint or Factors.Vertex => CalculationTypes.Mundane,
            Factors.ZeroAries => CalculationTypes.ZodiacFixed,
            Factors.FortunaSect or Factors.FortunaNoSect => CalculationTypes.Lots,
            Factors.BlackSun or Factors.Diamond => CalculationTypes.Apsides,
            Factors.LogTimeScale => CalculationTypes.CommonFormulaLongitude,
            Factors.AgePoint     => CalculationTypes.CommonFormulaLongitude,
            _ => CalculationTypes.Unknown
        };
    }

    /// <summary>
    /// Swiss Ephemeris index for this point, honouring the configured lunar node type:
    /// for the North Node this returns 11 (true node) or 10 (mean node).
    /// </summary>
    /// <param name="factor">The factor.</param>
    /// <param name="lunarNodeType">The configured lunar node type.</param>
    /// <returns>The Swiss Ephemeris index.</returns>
    public static int SeId(this Factors factor, LunarNodeTypes lunarNodeType) =>
        factor == Factors.NorthNode && lunarNodeType == LunarNodeTypes.TrueNode
            ? 11
            : factor.SeId();

    /// <summary>Swiss Ephemeris index for this point.</summary>
    /// <param name="factor">The factor.</param>
    /// <returns>The Swiss Ephemeris index.</returns>
    public static int SeId(this Factors factor)
    {
        return factor switch
        {
            Factors.Sun => 0,
            Factors.Moon => 1,
            Factors.Mercury => 2,
            Factors.Venus => 3,
            Factors.Mars => 4,
            Factors.Jupiter => 5,
            Factors.Saturn => 6,
            Factors.Uranus => 7,
            Factors.Neptune => 8,
            Factors.Pluto => 9,
            Factors.NorthNode => 10,
            Factors.ApogeeMean => 12,
            Factors.ApogeeKoch => 13,
            Factors.Earth => 14,
            Factors.Chiron => 15,
            Factors.Pholus => 16,
            Factors.Ceres => 17,
            Factors.Pallas => 18,
            Factors.Juno => 19,
            Factors.Vesta => 20,
            Factors.ApogeeInterpolated => 21,
            Factors.CupidoUra => 40,
            Factors.HadesUra => 41,
            Factors.ZeusUra => 42,
            Factors.KronosUra => 43,
            Factors.ApollonUra => 44,
            Factors.AdmetosUra => 45,
            Factors.VulcanusUra => 46,
            Factors.PoseidonUra => 47,
            Factors.Isis => 48,
            Factors.Eris => 1009001,
            Factors.Nessus => 17066,
            Factors.Huya => 48628,
            Factors.Varuna => 30000,
            Factors.Ixion => 38978,
            Factors.Quaoar => 60000,
            Factors.Haumea => 146108,
            Factors.Orcus => 100482,
            Factors.Makemake => 146472,
            Factors.Sedna => 100377,
            Factors.Hygieia => 10010,
            Factors.Astraea => 10005,
            Factors.PersephoneRam => 300,
            Factors.HermesRam => 301,
            Factors.DemeterRam => 302,
            Factors.PersephoneCarteret => 400,
            Factors.VulcanusCarteret => 401,
            Factors.Priapus => 501,
            Factors.PriapusKoch => 604,
            Factors.PriapusDuval => 605,
            Factors.PriapusInterpolated => 502,
            Factors.Dragon => 503,
            Factors.Beast => 504,
            Factors.SouthNode => 505,
            Factors.BlackSun => 601,
            Factors.Diamond => 602,
            Factors.ApogeeDuval => 603,
            Factors.Mc => 700,
            Factors.Ascendant => 701,
            Factors.EastPoint => 702,
            Factors.Vertex => 703,
            Factors.ZeroAries => 800,
            Factors.FortunaSect => 900,
            Factors.FortunaNoSect => 901,
            _ => 0
        };
    }

    /// <summary>Period (Julian Day for UT) for which the position of this factor can be calculated, given the Swiss
    /// Ephemeris data files that are part of the application. Null if there is no limit, because the ephemeris is not
    /// used. The limits are rounded inwards, so all coordinates can be calculated within the period.</summary>
    public static (double Start, double End)? CalculablePeriod(this Factors factor) => factor switch
    {
        Factors.Chiron => (1967602.0, 3419437.0),               // 675 CE - 4649 CE
        Factors.Pholus => (640648.0, 4390616.0),                // 2960 BCE - 7308 CE
        Factors.Eris or Factors.Nessus or Factors.Huya or Factors.Varuna or Factors.Ixion or Factors.Quaoar or
        Factors.Haumea or Factors.Orcus or Factors.Makemake or Factors.Sedna or Factors.Hygieia or
        Factors.Astraea => (625385.0, 2816292.0),               // 3001 BCE - 2998 CE
        Factors.ApogeeInterpolated or
        Factors.PriapusInterpolated => (625000.0, 2818000.0),   // 3002 BCE - 3003 CE
        Factors.PersephoneRam or Factors.HermesRam or Factors.DemeterRam or
        Factors.PersephoneCarteret or Factors.VulcanusCarteret or
        Factors.Ascendant or Factors.Mc or Factors.EastPoint or Factors.Vertex or Factors.ZeroAries or
        Factors.LogTimeScale or Factors.AgePoint => null,
        _ => (-3026600.0, 7857120.0)                            // 13000 BCE - 16799 CE
    };

    /// <summary>True if the position of this factor can be calculated for the given Julian Day.</summary>
    public static bool IsCalculable(this Factors factor, double julianDay) =>
        factor.CalculablePeriod() is not { } period || (julianDay >= period.Start && julianDay <= period.End);

    /// <summary>False for zero Aries in a sidereal zodiac: that point only has a meaning in the tropical zodiac.</summary>
    public static bool IsMeaningful(this Factors factor, Ayanamshas ayanamsha) =>
        factor != Factors.ZeroAries || ayanamsha == Ayanamshas.Tropical;

    /// <summary>Localized name key for this factor.</summary>
    /// <param name="factor">The factor.</param>
    /// <returns>The localized name key.</returns>
    public static string LocalizedName(this Factors factor)
    {
        return factor switch
        {
            Factors.Sun => "enum.factor.sun",
            Factors.Moon => "enum.factor.moon",
            Factors.Mercury => "enum.factor.mercury",
            Factors.Venus => "enum.factor.venus",
            Factors.Earth => "enum.factor.earth",
            Factors.Mars => "enum.factor.mars",
            Factors.Jupiter => "enum.factor.jupiter",
            Factors.Saturn => "enum.factor.saturn",
            Factors.Uranus => "enum.factor.uranus",
            Factors.Neptune => "enum.factor.neptune",
            Factors.Pluto => "enum.factor.pluto",
            Factors.NorthNode => "enum.factor.northnode",
            Factors.Chiron => "enum.factor.chiron",
            Factors.PersephoneRam => "enum.factor.persephoneram",
            Factors.HermesRam => "enum.factor.hermesram",
            Factors.DemeterRam => "enum.factor.demeterram",
            Factors.CupidoUra => "enum.factor.cupidoura",
            Factors.HadesUra => "enum.factor.hadesura",
            Factors.ZeusUra => "enum.factor.zeusura",
            Factors.KronosUra => "enum.factor.kronosura",
            Factors.ApollonUra => "enum.factor.apollonura",
            Factors.AdmetosUra => "enum.factor.admetosura",
            Factors.VulcanusUra => "enum.factor.vulcanusura",
            Factors.PoseidonUra => "enum.factor.poseidonura",
            Factors.Eris => "enum.factor.eris",
            Factors.Pholus => "enum.factor.pholus",
            Factors.Ceres => "enum.factor.ceres",
            Factors.Pallas => "enum.factor.pallas",
            Factors.Juno => "enum.factor.juno",
            Factors.Vesta => "enum.factor.vesta",
            Factors.Isis => "enum.factor.isis",
            Factors.Nessus => "enum.factor.nessus",
            Factors.Huya => "enum.factor.huya",
            Factors.Varuna => "enum.factor.varuna",
            Factors.Ixion => "enum.factor.ixion",
            Factors.Quaoar => "enum.factor.quaoar",
            Factors.Haumea => "enum.factor.haumea",
            Factors.Orcus => "enum.factor.orcus",
            Factors.Makemake => "enum.factor.makemake",
            Factors.Sedna => "enum.factor.sedna",
            Factors.Hygieia => "enum.factor.hygieia",
            Factors.Astraea => "enum.factor.astraea",
            Factors.ApogeeMean => "enum.factor.apogeemean",
            Factors.ApogeeKoch => "enum.factor.apogeekoch",
            Factors.ApogeeInterpolated => "enum.factor.apogeeinterpolated",
            Factors.PersephoneCarteret => "enum.factor.persephonecarteret",
            Factors.VulcanusCarteret => "enum.factor.vulcanuscarteret",
            Factors.Priapus => "enum.factor.priapus",
            Factors.PriapusKoch => "enum.factor.priapuskoch",
            Factors.PriapusDuval => "enum.factor.priapusduval",
            Factors.PriapusInterpolated => "enum.factor.priapusinterpolated",
            Factors.Dragon => "enum.factor.dragon",
            Factors.Beast => "enum.factor.beast",
            Factors.SouthNode => "enum.factor.southnode",
            Factors.BlackSun => "enum.factor.blacksun",
            Factors.Diamond => "enum.factor.diamond",
            Factors.ApogeeDuval => "enum.factor.apogeeduval",
            Factors.Ascendant => "enum.factor.ascendant",
            Factors.Mc => "enum.factor.mc",
            Factors.EastPoint => "enum.factor.eastpoint",
            Factors.Vertex => "enum.factor.vertex",
            Factors.ZeroAries => "enum.factor.zeroaries",
            Factors.FortunaSect => "enum.factor.fortunasect",
            Factors.FortunaNoSect => "enum.factor.fortunanosect",
            Factors.LogTimeScale => "enum.factor.logtimescale",
            Factors.AgePoint     => "enum.factor.agepoint",
            _ => string.Empty
        };
    }

    /// <summary>All factors in the standard order: the order in which they are shown.</summary>
    public static readonly IReadOnlyList<Factors> StandardOrder =
    [
        Factors.Sun, Factors.Moon, Factors.Mercury, Factors.Venus, Factors.Earth, Factors.Mars, Factors.Jupiter,
        Factors.Saturn, Factors.Uranus, Factors.Neptune, Factors.Pluto, Factors.NorthNode, Factors.SouthNode,
        Factors.Chiron, Factors.Pholus, Factors.Ceres, Factors.Pallas, Factors.Juno, Factors.Vesta,
        Factors.Hygieia, Factors.Astraea, Factors.Nessus, Factors.Eris, Factors.Huya, Factors.Varuna,
        Factors.Ixion, Factors.Quaoar, Factors.Haumea, Factors.Orcus, Factors.Makemake, Factors.Sedna,
        Factors.CupidoUra, Factors.HadesUra, Factors.ZeusUra, Factors.KronosUra, Factors.ApollonUra,
        Factors.AdmetosUra, Factors.VulcanusUra, Factors.PoseidonUra, Factors.PersephoneRam, Factors.HermesRam,
        Factors.DemeterRam, Factors.Isis, Factors.PersephoneCarteret, Factors.VulcanusCarteret,
        Factors.ApogeeMean, Factors.ApogeeKoch, Factors.ApogeeInterpolated, Factors.ApogeeDuval,
        Factors.Priapus, Factors.PriapusKoch, Factors.PriapusInterpolated, Factors.PriapusDuval,
        Factors.BlackSun, Factors.Diamond, Factors.Dragon, Factors.Beast, Factors.Ascendant, Factors.Mc,
        Factors.EastPoint, Factors.Vertex, Factors.ZeroAries, Factors.FortunaSect, Factors.FortunaNoSect,
        Factors.LogTimeScale, Factors.AgePoint
    ];

    private static readonly Dictionary<Factors, int> StandardIndices =
        StandardOrder.Select((factor, index) => (factor, index)).ToDictionary(p => p.factor, p => p.index);

    /// <summary>Position of this factor in the standard order. Unknown values come last.</summary>
    public static int StandardIndex(this Factors factor) => StandardIndices.GetValueOrDefault(factor, int.MaxValue);

    /// <summary>Returns the given factors in the standard order.</summary>
    public static List<Factors> InStandardOrder(this IEnumerable<Factors> factors) =>
        factors.OrderBy(f => f.StandardIndex()).ToList();

    /// <summary>Factors that are internal to a specific Progressive feature (LogTimeScale,
    /// AgePoint) and must not appear in general factor-selection UI (config screens, pickers,
    /// etc.).</summary>
    public static readonly Factors[] SelectableFactors =
        StandardOrder.Where(f => f != Factors.LogTimeScale && f != Factors.AgePoint).ToArray();

    /// <summary>Factors that by definition have no astronomical (ecliptic) latitude: they lie on
    /// the ecliptic. For these factors an out-of-bounds analysis is meaningless.</summary>
    public static readonly IReadOnlySet<Factors> FactorsWithoutLatitude = new HashSet<Factors>
    {
        Factors.Sun, Factors.Mc, Factors.Ascendant, Factors.NorthNode, Factors.SouthNode,
        Factors.PersephoneRam, Factors.HermesRam, Factors.PersephoneCarteret, Factors.VulcanusCarteret,
        Factors.BlackSun, Factors.Diamond, Factors.ApogeeDuval, Factors.PriapusDuval
    };

    /// <summary>True when this factor can have an astronomical (ecliptic) latitude.</summary>
    public static bool CanHaveLatitude(this Factors factor) => !FactorsWithoutLatitude.Contains(factor);

    /// <summary>Get a Factors enum value from an index in the standard order.</summary>
    /// <param name="index">The index (0-based).</param>
    /// <returns>The Factors enum value, or null if the index is out of range.</returns>
    public static Factors? FromIndex(int index)
    {
        if (index < 0 || index >= StandardOrder.Count)
        {
            return null;
        }
        return StandardOrder[index];
    }
}

