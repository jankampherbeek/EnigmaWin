// SEWrapper.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using EnigmaWin.Sources.Domain;
using Serilog;

namespace EnigmaWin.Sources.Features.AstronCalc;

[SuppressMessage("Interoperability", "SYSLIB1054:Use \'LibraryImportAttribute\' instead of \'DllImportAttribute\' to generate P/Invoke marshalling code at compile time")]
[SuppressMessage("Interoperability", "SYSLIB1054:Use \'LibraryImportAttribute\' instead of \'DllImportAttribute\' to generate P/Invoke marshalling code at compile time")]
public class SEWrapper
{
    private static bool _isInitialized = false;

    /// <summary>
    /// The Swiss Ephemeris keeps its state (open ephemeris files, topocentric position, sidereal mode) in global
    /// variables and is not thread-safe: simultaneous calls corrupt the memory and crash the application.
    /// Every call to the library must hold this lock.
    /// </summary>
    private static readonly Lock SeLock = new();

    /// <summary>
    /// Holds the Swiss Ephemeris lock until the result is disposed: <c>using var seLock = SEWrapper.Hold();</c>.
    /// Use it around every combination of <see cref="SetTopocentric"/> or <see cref="SetAyanamsha"/> with the
    /// calculations that depend on it: otherwise a simultaneous calculation can change the position or ayanamsha in
    /// between. The lock can be entered again by the same thread. Do not hold it during long calculations, because
    /// all other calculations have to wait.
    /// </summary>
    public static Lock.Scope Hold() => SeLock.EnterScope();

    /// <summary>
    /// Initializer for the Swiss Ephemeris. Check the comments for the methods as they are partly required to run before using the CommonSE.
    /// </summary>
    [SuppressMessage("Interoperability",
        "SYSLIB1054:Use \'LibraryImportAttribute\' instead of \'DllImportAttribute\' to generate P/Invoke marshalling code at compile time")]
    [SuppressMessage("Globalization", "CA2101:Specify marshaling for P/Invoke string arguments")]
    public static void SeInitializer(string? path)
    {
        if (path == null) return;
        try
        {
            lock (SeLock) ext_swe_set_ephe_path(path);
            _isInitialized = true;
        }
        catch (DllNotFoundException ex)
        // {
        //     // TODO create logging
        //     // TODO create specific exceptions
        //     // Log.Error("SeInitializer could not find swedll64.dll. Throwing SwissEphException which should terminate the program");
        //     // throw new SwissEphException("The swedll64.dll, which is an essential part of the Swiss Ephemeris, could not be found");
        //     throw new Exception(
        //         "The swedll64.dll, which is an essential part of the Swiss Ephemeris, could not be found");
        // }
        {
            throw new Exception(
                $"Swiss Ephemeris DLL could not be loaded. " +
                $"Application directory: '{AppContext.BaseDirectory}'. " +
                $"Ephemeris path: '{path}'.",
                ex);
        }
        catch (BadImageFormatException ex)
        {
            throw new InvalidOperationException(
                $"Swiss Ephemeris DLL has an incompatible format or architecture. " +
                $"Application directory: '{AppContext.BaseDirectory}'.",
                ex);
        }
        catch (EntryPointNotFoundException ex)
        {
            throw new InvalidOperationException(
                "Swiss Ephemeris DLL was loaded, but the required function was not found.",
                ex);
        }
        
    }


    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_set_ephe_path")]
    private static extern void ext_swe_set_ephe_path(string? path);

    public static void SetTopocentric(double geoLong, double geoLat, double altitudeMeters)
    {
        lock (SeLock) ext_swe_set_topo(geoLong, geoLat, altitudeMeters);
    }

    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_set_topo")]
    private static extern void ext_swe_set_topo(double geoLong, double geoLatr, double altitudeMeters);

    /// <summary>Close Swiss Ephemeris and release all allocated memory and resources.</summary>
    /// <remarks>Use ony at end of application or test. To reuse, call SetEphePath().</remarks>
    public static void CloseEphemeris()
    {
        lock (SeLock) ext_swe_close();
        _isInitialized = false;
    }

    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_close")]
    private static extern void ext_swe_close();

    /// <summary>Define Ayanamsha for calculation of sidereal positions.</summary>
    /// <param name="idAyanamsha">The id for the Ayanamsha as used by the CommonSE.</param>
    /// <remarks>Run this method if sidereal calculations will be used. If this method has not run during the current session, Fagan/Bradley is used as default ayanamsha.
    /// The method from the CommonSE dll is called using parameters t0 and t1 with the value 0, these will be ignored for all prdefined ayanamsha's.</remarks>
    public static void SetAyanamsha(int idAyanamsha)
    {
        if (idAyanamsha is >= -1 and <= 39)
        {
            lock (SeLock) ext_swe_set_sid_mode(idAyanamsha, 0, 0);
        }
    }

    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_set_sid_mode")]
    private static extern void ext_swe_set_sid_mode(int idAyanamsha, double t0, double t1);
    
    public static double GetAyanamshaOffset(double jdUt)
    {
        const int epheFlag = 2;    // Value not parameterized as Enigma always uses this approach for calculations.
        var ayanamshaValue = 0.0;
        StringBuilder serr = new(256);
        long result;
        lock (SeLock) result = ext_swe_get_ayanamsa_ex_ut(jdUt, epheFlag, ref ayanamshaValue, serr);
        if (result >= 0) return ayanamshaValue;
        Log.Error("SEWrapper.GetAyanamsha(). Error {Result} when calculating ayanamsha for jdUt {JdUt}. Errormessage from SE: {Serr}",
            result, jdUt, serr);
        throw new Exception("Error in SEWrapper.GetAyanamsha()");
    }

    [SuppressMessage("Globalization", "CA2101:Specify marshaling for P/Invoke string arguments")]
    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_get_ayanamsa_ex_ut")]
    private static extern int ext_swe_get_ayanamsa_ex_ut(double jdUt, int epheFlag, ref double ayanamshaValue,
        StringBuilder serr);

    /// <summary>Calculate Delta T (difference between Terrestrial Time and Universal Time) in seconds.</summary>
    /// <param name="jdUt">Julian day number for UT.</param>
    /// <returns>Delta T in seconds.</returns>
    public static double CalculateDeltaT(double jdUt)
    {
        const int flag = 2;
        StringBuilder serr = new(256);
        double deltaTDays;
        lock (SeLock) deltaTDays = ext_swe_deltat_ex(jdUt, flag, serr);
        if (serr.Length > 0)
            Log.Error("SEWrapper.CalculateDeltaT(). Error when calculating DeltaT for jdUt {JdUt}. Errormessage from SE: {Serr}",
                jdUt, serr);
        return deltaTDays * 86400.0;   // SE returns days; convert to seconds
    }

    [SuppressMessage("Globalization", "CA2101:Specify marshaling for P/Invoke string arguments")]
    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_deltat_ex")]
    private static extern double ext_swe_deltat_ex(double tjd, int iflag, StringBuilder serr);
        
    
    
    
    
    /// <summary>Retrieve Julian Day number from Swiss Ephemeris.</summary>
    public static double JulianDay(AstronomicalDate date, AstronomicalTime time)
    {
        var gregFlag = date.Gregorian ? 1 : 0;
        lock (SeLock) return ext_swe_julday(date.Year, date.Month, date.Day, time.HourDecimal, gregFlag);
    }

    /// <summary>Retrieve date and time from Julian Day number.</summary>
    public static AstronomicalDateTime DateFromJulianDay(double julianDay, bool gregorian)
    {
        var gregFlag = gregorian ? 1 : 0;
        var year = 0;
        var month = 0;
        var day = 0;
        var hour = 0.0;
        lock (SeLock) ext_swe_revjul(julianDay, gregFlag, ref year, ref month, ref day, ref hour);
        var date = new AstronomicalDate(year, month, day, gregorian);
        var time = new AstronomicalTime(hour);
        return new AstronomicalDateTime(date, time);
    }


    /// <summary>Access dll to retrieve Julian Day number.</summary>
    /// <param name="year">The astronomical year.</param>
    /// <param name="month">The month, counting from 1..12.</param>
    /// <param name="day">The number of the day.</param>
    /// <param name="hour">The hour: integer part and fraction.</param>
    /// <param name="gregflag">Type of calendar: Gregorian = 1, Julian = 0.</param>
    /// <returns>The calculated Julian Day Number.</returns>
    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_julday")]
    private static extern double ext_swe_julday(int year, int month, int day, double hour, int gregflag);

    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_revjul")]
    private static extern void ext_swe_revjul(double julianDayUt, int gregFlag, ref int year, ref int month,
        ref int day, ref double hour);

    /// <summary>Calculate rise, set, culmination or anti-culmination time for a planet or fixed star.</summary>
    public static double? CalculateRiseTrans(double jdUt, int ipl, string starName, int rsmi,
        double geoLon, double geoLat, double height)
    {
        if (!_isInitialized) return null;
        double tret = 0.0;
        var geoPos = new double[] { geoLon, geoLat, height };
        var errorText = new StringBuilder(256);
        int returnCode;
        if (string.IsNullOrEmpty(starName))
            lock (SeLock) returnCode = ext_swe_rise_trans(jdUt, ipl, null, 2, rsmi, geoPos, 0.0, 0.0, ref tret, errorText);
        else
        {
            // swe_rise_trans writes the full star name back into starname: it needs a writable buffer
            // (like the Apple version), not an immutable string, or the native code overruns it.
            var starBuffer = new StringBuilder(starName, 256);
            lock (SeLock) returnCode = ext_swe_rise_trans(jdUt, 0, starBuffer, 2, rsmi, geoPos, 0.0, 0.0, ref tret, errorText);
        }
        return returnCode >= 0 ? tret : null;
    }

    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_rise_trans")]
    private static extern int ext_swe_rise_trans(double tjd_ut, int ipl, StringBuilder? starname, int epheflag,
        int rsmi, double[] geopos, double atpress, double attemp, ref double tret, StringBuilder serr);

    /// <summary>Retrieve positions for a celestial point.</summary>
    public static MainAstronomicalPosition? CalculateFactorPosition(double julianDay, int planet, int flags)
    {
        // TODO create correct exception
        if (!_isInitialized) throw new Exception("Swiss Ephemeris is not initialized. Call SeInitializer() first.");
        StringBuilder errorText = new(256);
        var positions = new double[6];
        int returnCode;
        lock (SeLock) returnCode = ext_swe_calc_ut(julianDay, planet, flags, positions, errorText);
        // TODO create correct exception
        if (returnCode >= 0)
            return new MainAstronomicalPosition(
                MainPos: positions[0],
                Deviation: positions[1],
                Distance: positions[2],
                MainPosSpeed: positions[3],
                DeviationSpeed: positions[4],
                DistanceSpeed: positions[5]
            );
        Serilog.Log.Error("Error calculating factor position: {ErrorText}", errorText);
        throw new Exception($"Error calculating planet position: {errorText}");
    }

    /// <summary>Retrieve an ecliptical position in the given zodiac. For a sidereal zodiac the ayanamsha is set and the
    /// position is calculated while holding the lock, so that a simultaneous calculation with another ayanamsha
    /// cannot interfere.</summary>
    /// <param name="julianDay">Julian day for UT.</param>
    /// <param name="planet">Swiss Ephemeris id of the celestial point.</param>
    /// <param name="flags">Combined values for flags, without the flag for sidereal positions.</param>
    /// <param name="ayanamsha">The zodiac, Tropical for tropical positions.</param>
    public static MainAstronomicalPosition? CalculateFactorPosition(double julianDay, int planet, int flags, Ayanamshas ayanamsha)
    {
        if (ayanamsha == Ayanamshas.Tropical) return CalculateFactorPosition(julianDay, planet, flags);
        lock (SeLock)
        {
            SetAyanamsha(ayanamsha.SeId());
            return CalculateFactorPosition(julianDay, planet, flags | SeFlagSidereal);
        }
    }

    /// <summary>Difference between tropical and sidereal longitudes, as applied by the SE to calculated positions.</summary>
    /// <param name="julianDay">Julian day for UT.</param>
    /// <param name="ayanamsha">The zodiac.</param>
    /// <returns>Degrees to subtract from a tropical longitude; 0.0 for Tropical.</returns>
    public static double SiderealOffset(double julianDay, Ayanamshas ayanamsha)
    {
        if (ayanamsha == Ayanamshas.Tropical) return 0.0;
        var tropical = CalculateFactorPosition(julianDay, 0, 2);
        var sidereal = CalculateFactorPosition(julianDay, 0, 2, ayanamsha);
        if (tropical is null || sidereal is null) return 0.0;
        return (tropical.MainPos - sidereal.MainPos + 360.0) % 360.0;
    }

    /// <summary>Access dll to retrieve position for celestial point.</summary>
    /// <param name="tjd">Julian day for UT.</param>
    /// <param name="ipl">Identifier for the celestial point.</param>
    /// <param name="iflag">Combined values for flags.</param>
    /// <param name="xx">The resulting positions.</param>
    /// <param name="serr">Error text, if any.</param>
    /// <returns>An indication if the calculation was successful.</returns>
    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_calc_ut")]
    private static extern int ext_swe_calc_ut(double tjd, int ipl, long iflag, double[] xx, StringBuilder serr);
    
    
    
    /// <summary>SEFLG_SIDEREAL.</summary>
    public const int SeFlagSidereal = 64 * 1024;

    /// <summary>Swiss Ephemeris id of Porphyry, used when the requested house system cannot be calculated.</summary>
    public const char PorphyryId = 'O';

    /// <summary>
    /// Retrieve positions for house cusps and other mundane points.
    /// Some house systems (Placidus, Koch, Gauquelin, Sunshine) cannot be calculated within the polar circles;
    /// Porphyry is then used instead. Use <see cref="CalculateHouseResult"/> to find out whether that happened.
    /// </summary>
    /// <param name="jdUt">Julian Day for UT.</param>
    /// <param name="flags">0 for tropical, SEFLG_SIDEREAL for sidereal; for sidereal the ayanamsha must have been set with SetAyanamsha.</param>
    /// <param name="geoLat">Geographic latitude.</param>
    /// <param name="geoLon">Geographic longitude.</param>
    /// <param name="houseSystem">Indication for the house system within the Swiss Ephemeris.</param>
    /// <returns>A two dimensional array. The first array contains the cusps, starting from position 1 (position 0 is empty) and ordered by number. 
    /// The length is 13 (for systems with 12 cusps) or 37 (for Gauquelin houses (houseSystem 'G'), which have 36 cusps).
    /// The second array contains 10 positions with the following content:
    /// 0: = Ascendant, 1: MC, 2: ARMC, 3: Vertex, 4: equatorial ascendant( East point), 5: co-ascendant (Koch), 6: co-ascendant (Munkasey), 7: polar ascendant (Munkasey). 
    /// Positions 8 and 9 are empty.
    /// </returns>
    public double[][] CalculateHouses(double jdUt, int flags, double geoLat, double geoLon, char houseSystem)
    {
        var result = CalculateHouseResult(jdUt, flags, geoLat, geoLon, houseSystem);
        return [result.Cusps, result.Ascmc];
    }

    /// <summary>
    /// Same as <see cref="CalculateHouses"/>, but also tells which house system was actually used.
    /// When the requested system cannot be calculated for this latitude, Porphyry is used and
    /// <see cref="HouseCalculationResult.PorphyryFallback"/> is true. Ascendant and MC are always calculated.
    /// </summary>
    /// <exception cref="Exception">When even Porphyry cannot be calculated.</exception>
    public HouseCalculationResult CalculateHouseResult(double jdUt, int flags, double geoLat, double geoLon, char houseSystem)
    {
        var (code, cusps, ascmc) = HousesEx(jdUt, flags, geoLat, geoLon, houseSystem);
        if (code >= 0)
            return new HouseCalculationResult(cusps, ascmc, houseSystem, false);

        if (houseSystem != PorphyryId)
        {
            Log.Information("House system {HouseSystem} cannot be calculated for latitude {Latitude}, using Porphyry", houseSystem, geoLat);
            var (fallbackCode, fallbackCusps, fallbackAscmc) = HousesEx(jdUt, flags, geoLat, geoLon, PorphyryId);
            if (fallbackCode >= 0)
                return new HouseCalculationResult(fallbackCusps, fallbackAscmc, PorphyryId, true);
            code = fallbackCode;
        }
        var paramsSummary = $"jdUt: {jdUt}, flags: {flags}, geoLat: {geoLat}, geoLon: {geoLon}, houseSystem: {houseSystem}.";
        Log.Error("CalculateHouses in SEWrapper returned a negative result {Result} with parameters {Params}", code, paramsSummary);
        throw new Exception($"{code}/SEWrapper.CalculateHouses/{paramsSummary}");
    }

    private static (int Code, double[] Cusps, double[] Ascmc) HousesEx(double jdUt, int flags, double geoLat, double geoLon, char houseSystem)
    {
        var cusps = new double[houseSystem == 'G' ? 37 : 13];
        var mundanePoints = new double[10];
        int code;
        lock (SeLock) code = ext_swe_houses_ex(jdUt, flags, geoLat, geoLon, houseSystem, cusps, mundanePoints);
        return (code, cusps, mundanePoints);
    }
    
    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_houses_ex")]
    private static extern int ext_swe_houses_ex(double tjdut, int flags, double geolat, double geolon, int hsys, double[] hcusp0, double[] ascmc0);

    /// <summary>
    /// Retrieve positions for house cusps and other mundane points directly from a given ARMC,
    /// geographic latitude and obliquity, without needing a Julian Day. Used for derived charts
    /// (e.g. Synastry Composite) where houses must be computed from a blended ARMC rather than
    /// from a real date/time.
    /// </summary>
    /// <param name="armc">Sidereal time expressed as the ARMC (degrees).</param>
    /// <param name="geoLat">Geographic latitude.</param>
    /// <param name="obliquity">Obliquity of the ecliptic (degrees).</param>
    /// <param name="houseSystem">Indication for the house system within the Swiss Ephemeris.</param>
    /// <returns>Same layout as <see cref="CalculateHouses"/>.</returns>
    public double[][] CalculateHousesArmc(double armc, double geoLat, double obliquity, char houseSystem)
    {
        var result = CalculateHouseResultArmc(armc, geoLat, obliquity, houseSystem);
        return [result.Cusps, result.Ascmc];
    }

    /// <summary>Same as <see cref="CalculateHousesArmc"/>, but also tells whether Porphyry was used because the
    /// requested house system cannot be calculated for this latitude (polar regions). Longitudes are tropical.</summary>
    public HouseCalculationResult CalculateHouseResultArmc(double armc, double geoLat, double obliquity, char houseSystem)
    {
        var (code, cusps, ascmc) = HousesArmc(armc, geoLat, obliquity, houseSystem);
        if (code >= 0)
            return new HouseCalculationResult(cusps, ascmc, houseSystem, false);

        if (houseSystem != PorphyryId)
        {
            Log.Information("House system {HouseSystem} cannot be calculated from ARMC for latitude {Latitude}, using Porphyry", houseSystem, geoLat);
            var (fallbackCode, fallbackCusps, fallbackAscmc) = HousesArmc(armc, geoLat, obliquity, PorphyryId);
            if (fallbackCode >= 0)
                return new HouseCalculationResult(fallbackCusps, fallbackAscmc, PorphyryId, true);
            code = fallbackCode;
        }
        var paramsSummary = $"armc: {armc}, geoLat: {geoLat}, obliquity: {obliquity}, houseSystem: {houseSystem}.";
        Log.Error("CalculateHousesArmc in SEWrapper returned a negative result {Result} with parameters {Params}", code, paramsSummary);
        throw new Exception($"{code}/SEWrapper.CalculateHousesArmc/{paramsSummary}");
    }

    private static (int Code, double[] Cusps, double[] Ascmc) HousesArmc(double armc, double geoLat, double obliquity, char houseSystem)
    {
        var cusps = new double[houseSystem == 'G' ? 37 : 13];
        var mundanePoints = new double[10];
        int code;
        lock (SeLock) code = ext_swe_houses_armc(armc, geoLat, obliquity, houseSystem, cusps, mundanePoints);
        return (code, cusps, mundanePoints);
    }

    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_houses_armc")]
    private static extern int ext_swe_houses_armc(double armc, double geolat, double eps, int hsys, double[] hcusp0, double[] ascmc0);


    
    
    /// <summary>
    /// Calculate azimuth and altitude.
    /// </summary>
    /// <remarks>
    /// Assumes zero for atmospheric pressure and temperature. 
    /// </remarks>
    /// <returns>Array with azimuth and altitude in that sequence.</returns>
    public double[] AzimuthAndAltitude(double julianDayUt, double rightAscension, double declination, double observerLatitude, double observerLongitude, double height )
    {
        const int flag = 1;   // Corresponds to SE_EQU2HOR in SE, handles equatorial coordinates
        double[] geoPos = [observerLongitude, observerLatitude, height];
        double[] equCoordinates = [rightAscension, declination, 0.0];
        var horizontalCoordinates = new double[3];  // at index 2 the apparent altitude is given, which is ignored.
        int result;
        lock (SeLock) result = ext_swe_azalt(julianDayUt, flag, geoPos, 0, 0, equCoordinates, horizontalCoordinates);
        if (result < 0)
        {
            Log.Error("AzimuthAndAltitude in SEWrappeer returns a negative result {Result}", result);
            throw new Exception($"{result}/SEWrapper.AzimuthAndAltitude");   // TODO use explicit exception
        } 
        var azimuth = horizontalCoordinates[0];
        var altitude = horizontalCoordinates[1];
        return [azimuth, altitude];
    }

    /// <summary>
    /// Access dll to retrieve horizontal positions.
    /// </summary>
    /// <param name="tjd">Julian day for UT.</param>
    /// <param name="iflag">Flag: always SE_EQU2HOR = 1.</param>
    /// <param name="geoCoordinates">Geographic longitude, altitude and height above sea (ignored for real altitude).</param>
    /// <param name="atPress">Atmospheric pressure in mbar, ignored for true altitude.</param>
    /// <param name="atTemp">Atmospheric temperature in degrees Celsius, ignored for true altitude.</param>
    /// <param name="equatorialCoordinates">Right ascension, declinationa and distance.</param>
    /// <param name="horizontalCoordinates">Resulting values for azimuth, true altitude and apparent altitude.</param>
    /// <returns>An indication if the calculation was successful. Negative values indicate an error.</returns>
    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_azalt")]
    private static extern int ext_swe_azalt(double tjd, long iflag, double[] geoCoordinates, double atPress, double atTemp, double[] equatorialCoordinates, double[] horizontalCoordinates);
    
    
    
    /// <summary>Convert ecliptic to equatorial coordinates.</summary>
    /// <param name="eclipticCoordinates">Array with subsequently longitude and latitude.</param>
    /// <param name="obliquity"/>
    /// <returns>Array with subsequently right ascension and declination.</returns>
    public (double, double) EclipticToEquatorial(double[] eclipticCoordinates, double obliquity)
    {
        var negativeObliquity = -Math.Abs(obliquity);
        const double distance = 1.0;   // ignore distance as it won't change
        double[] allEclipticCoordinates = [eclipticCoordinates[0], eclipticCoordinates[1], distance];
        var equCoordinates = new double[3];
        lock (SeLock) ext_swe_cotrans(allEclipticCoordinates, equCoordinates, negativeObliquity);
        var ra = equCoordinates[0];
        var dec = equCoordinates[1];
        return (ra, dec);
    }

    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_cotrans")]
    private static extern void ext_swe_cotrans(double[] allEclipticCoordinates, double[] equatorialResults, double negativeObliquity);
    
    /// <summary>
    /// Calculate sidereal time.
    /// </summary>
    /// <param name="julianDay">Julian day for the calculation.</param>
    /// <returns>Sidereal time in degrees.</returns>
    public static double SiderealTime(double julianDay)
    {
        lock (SeLock) return ext_swe_sidtime(julianDay);
    }
    
    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_sidtime")]
    private static extern double ext_swe_sidtime(double julianDay);
    
    
    public OrbitalElements CalcOrbitalElements(double jd, int seId, int flags)
    {
        var result = new double[17]; 
        StringBuilder resultValue = new(256);
        lock (SeLock) _ = ext_swe_get_orbital_elements(jd, seId, flags, result, resultValue);
        return new OrbitalElements(result[0], result[1], result[2], result[3], result[4], 
            result[5], result[6], result[7], result[8], result[9], 
            result[10], result[11]);
        
    }
    
    /// <summary>Access dll to retrieve orbital elements.</summary>
    /// <param name="tjd">Julian day number</param>
    /// <param name="ipl">seId for chartpoint in SE</param>
    /// <param name="iflag">Flags for calculation</param>
    /// <param name="dret">Returned values for orbital elements</param>
    /// <param name="serr">Text if any error occurs</param>
    /// <returns>An indication if the calculation was successful</returns>
    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_get_orbital_elements")]
    private static extern int ext_swe_get_orbital_elements(double tjd, int ipl, int iflag,  double[] dret, StringBuilder serr);
    
    public ApsidesResult CalculateApsides(double julianDay, int planet, int flags, int method=1)
    {
        if (!_isInitialized) throw new Exception("Swiss Ephemeris is not initialized. Call SeInitializer() first.");
        
        StringBuilder resultValue = new(256);
        var ascNodePositions = new double[6];
        var descNodePositions = new double[6];
        var perihPositions = new double[6];
        var aphPositions = new double[6];
        
        int returnCode;
        lock (SeLock) returnCode = ext_swe_nod_aps_ut(julianDay, planet, flags, method, ascNodePositions, descNodePositions,
            perihPositions, aphPositions, resultValue);
        
        if (returnCode < 0)
        {
            Log.Error("Error calculating apsides: {ErrorMessage}. Return code: {ReturnCode}", resultValue.ToString(), returnCode);
            throw new Exception($"Error calculating apsides: {resultValue}");
        }
        
        var result = new ApsidesResult(ascNodePositions, descNodePositions, perihPositions, aphPositions);
        return result;
    }


    /// <summary>Access dll to retrieve position for apside.</summary>
    /// <param name="tjd">Julian day for UT.</param>
    /// <param name="ipl">Identifier for the celestial point.</param>
    /// <param name="iflag">Combined values for flags.</param>
    /// <param name="method">Indicates if mean or oscillating position is expected</param>
    /// <param name="xxAscNod">Positions for ascending node, currently ignored.</param>
    /// <param name="xxDescNod">Positions for descending node, currently ignored.</param>
    /// <param name="xxPer">Positions for perihelium.</param>
    /// <param name="xxAph">Positions for aphelium.</param>
    /// <param name="serr">Error text, if any.</param>
    /// <returns>An indication if the calculation was successful.</returns>
    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_nod_aps_ut")]
    private static extern int ext_swe_nod_aps_ut(double tjd, int ipl, long iflag, int method, double[] xxAscNod,
        double[] xxDescNod,  double[] xxPer, double[] xxAph, StringBuilder serr);

    public static double? NextSolarEclipse(double afterJD)
    {
        double[] tret = new double[10];
        StringBuilder serr = new(256);
        int rc;
        lock (SeLock) rc = ext_swe_sol_eclipse_when_glob(afterJD, 2, 0, tret, 0, serr);
        if (rc < 0) return null;
        return tret[0];
    }

    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_sol_eclipse_when_glob")]
    private static extern int ext_swe_sol_eclipse_when_glob(double jdStart, int ifl, int ifltype,
        [MarshalAs(UnmanagedType.LPArray, SizeConst = 10)] double[] tret, int backward, StringBuilder serr);

    public static double? NextLunarEclipse(double afterJD)
    {
        double[] tret = new double[10];
        StringBuilder serr = new(256);
        int rc;
        lock (SeLock) rc = ext_swe_lun_eclipse_when(afterJD, 2, 0, tret, 0, serr);
        if (rc < 0) return null;
        return tret[0];
    }

    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_lun_eclipse_when")]
    private static extern int ext_swe_lun_eclipse_when(double jdStart, int ifl, int ifltype,
        [MarshalAs(UnmanagedType.LPArray, SizeConst = 10)] double[] tret, int backward, StringBuilder serr);

    private const int SeEclTotal = 4;
    private const int SeEclAnnular = 8;
    private const int SeEclPartial = 16;
    private const int SeEclHybrid = 32;
    private const int SeEclPenumbral = 64;
    private const int SeEclVisible = 128;

    /// <summary>Find the next local solar eclipse visible at a geographic location after the given Julian Day.</summary>
    /// <param name="afterJd">Start search after this JD (UT).</param>
    /// <param name="geoLon">Geographic longitude of observer (east positive).</param>
    /// <param name="geoLat">Geographic latitude of observer (north positive).</param>
    /// <param name="height">Height above sea level in metres.</param>
    /// <param name="backward">Pass true to search backward in time.</param>
    /// <returns>SolarEclipseLocalResult, or null on error.</returns>
    public static SolarEclipseLocalResult? SolEclipseLocal(double afterJd, double geoLon, double geoLat,
        double height, bool backward = false)
    {
        if (!_isInitialized)
        {
            Log.Error("SEWrapper.SolEclipseLocal(). Swiss Ephemeris is not initialized.");
            return null;
        }
        var geoPos = new[] { geoLon, geoLat, height };
        var tret = new double[10];
        var attr = new double[20];
        StringBuilder serr = new(256);
        int returnCode;
        lock (SeLock) returnCode = ext_swe_sol_eclipse_when_loc(afterJd, 2, geoPos, tret, attr, backward ? 1 : 0, serr);
        if (returnCode < 0)
        {
            Log.Error("SEWrapper.SolEclipseLocal(). Error calculating local solar eclipse: {Serr}", serr);
            return null;
        }
        return new SolarEclipseLocalResult(
            IsTotal: (returnCode & SeEclTotal) != 0,
            IsAnnular: (returnCode & SeEclAnnular) != 0,
            IsHybrid: (returnCode & SeEclHybrid) != 0,
            IsPartial: (returnCode & SeEclPartial) != 0,
            IsVisible: (returnCode & SeEclVisible) != 0,
            MaxEclipseJD: tret[0],
            Obscuration: attr[2],
            SarosNumber: attr[9],
            SarosMemberNumber: attr[10]
        );
    }

    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_sol_eclipse_when_loc")]
    private static extern int ext_swe_sol_eclipse_when_loc(double jdStart, int ifl,
        [MarshalAs(UnmanagedType.LPArray, SizeConst = 3)] double[] geoPos,
        [MarshalAs(UnmanagedType.LPArray, SizeConst = 10)] double[] tret,
        [MarshalAs(UnmanagedType.LPArray, SizeConst = 20)] double[] attr, int backward, StringBuilder serr);

    /// <summary>Find the next local lunar eclipse visible at a geographic location after the given Julian Day.</summary>
    /// <param name="afterJd">Start search after this JD (UT).</param>
    /// <param name="geoLon">Geographic longitude of observer (east positive).</param>
    /// <param name="geoLat">Geographic latitude of observer (north positive).</param>
    /// <param name="height">Height above sea level in metres.</param>
    /// <param name="backward">Pass true to search backward in time.</param>
    /// <returns>LunarEclipseLocalResult, or null on error.</returns>
    public static LunarEclipseLocalResult? LunEclipseLocal(double afterJd, double geoLon, double geoLat,
        double height, bool backward = false)
    {
        if (!_isInitialized)
        {
            Log.Error("SEWrapper.LunEclipseLocal(). Swiss Ephemeris is not initialized.");
            return null;
        }
        var geoPos = new[] { geoLon, geoLat, height };
        var tret = new double[10];
        var attr = new double[20];
        StringBuilder serr = new(256);
        int returnCode;
        lock (SeLock) returnCode = ext_swe_lun_eclipse_when_loc(afterJd, 2, geoPos, tret, attr, backward ? 1 : 0, serr);
        if (returnCode < 0)
        {
            Log.Error("SEWrapper.LunEclipseLocal(). Error calculating local lunar eclipse: {Serr}", serr);
            return null;
        }
        return new LunarEclipseLocalResult(
            IsTotal: (returnCode & SeEclTotal) != 0,
            IsPenumbral: (returnCode & SeEclPenumbral) != 0,
            IsPartial: (returnCode & SeEclPartial) != 0,
            MaxEclipseJD: tret[0],
            TrueAltitude: attr[5],
            SarosNumber: attr[9],
            SarosMemberNumber: attr[10]
        );
    }

    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_lun_eclipse_when_loc")]
    private static extern int ext_swe_lun_eclipse_when_loc(double jdStart, int ifl,
        [MarshalAs(UnmanagedType.LPArray, SizeConst = 3)] double[] geoPos,
        [MarshalAs(UnmanagedType.LPArray, SizeConst = 10)] double[] tret,
        [MarshalAs(UnmanagedType.LPArray, SizeConst = 20)] double[] attr, int backward, StringBuilder serr);

    /// <summary>Find the next global solar eclipse after the given Julian Day, returning type info.</summary>
    /// <param name="afterJd">Start search after this JD (UT).</param>
    /// <param name="backward">Pass true to search backward in time.</param>
    /// <returns>SolarEclipseGlobalResult, or null on error.</returns>
    public static SolarEclipseGlobalResult? SolEclipseGlobal(double afterJd, bool backward = false)
    {
        if (!_isInitialized) return null;
        var tret = new double[10];
        StringBuilder serr = new(256);
        int returnCode;
        lock (SeLock) returnCode = ext_swe_sol_eclipse_when_glob(afterJd, 2, 0, tret, backward ? 1 : 0, serr);
        if (returnCode < 0) return null;
        return new SolarEclipseGlobalResult(
            IsTotal: (returnCode & SeEclTotal) != 0,
            IsAnnular: (returnCode & SeEclAnnular) != 0,
            IsHybrid: (returnCode & SeEclHybrid) != 0,
            IsPartial: (returnCode & SeEclPartial) != 0,
            MaxJD: tret[0]
        );
    }

    /// <summary>Find the next global lunar eclipse after the given Julian Day, returning type info.</summary>
    /// <param name="afterJd">Start search after this JD (UT).</param>
    /// <param name="backward">Pass true to search backward in time.</param>
    /// <returns>LunarEclipseGlobalResult, or null on error.</returns>
    public static LunarEclipseGlobalResult? LunEclipseGlobal(double afterJd, bool backward = false)
    {
        if (!_isInitialized) return null;
        var tret = new double[10];
        StringBuilder serr = new(256);
        int returnCode;
        lock (SeLock) returnCode = ext_swe_lun_eclipse_when(afterJd, 2, 0, tret, backward ? 1 : 0, serr);
        if (returnCode < 0) return null;
        return new LunarEclipseGlobalResult(
            IsTotal: (returnCode & SeEclTotal) != 0,
            IsPenumbral: (returnCode & SeEclPenumbral) != 0,
            IsPartial: (returnCode & SeEclPartial) != 0,
            MaxJD: tret[0]
        );
    }

    /// <summary>Returns Saros series and member numbers for a solar eclipse at the given JD by locating
    /// the eclipse path's central point (swe_sol_eclipse_where). Works regardless of observer location.</summary>
    public static (double SarosNumber, double SarosMemberNumber)? SolEclipseSaros(double jd)
    {
        if (!_isInitialized) return null;
        var geoPos = new double[10];    // the library clears 10 values, although only 2 are used
        var attr = new double[20];
        StringBuilder serr = new(256);
        int returnCode;
        lock (SeLock) returnCode = ext_swe_sol_eclipse_where(jd, 2, geoPos, attr, serr);
        if (returnCode <= 0) return null;
        return (attr[9], attr[10]);
    }

    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_sol_eclipse_where")]
    private static extern int ext_swe_sol_eclipse_where(double tjd, int ifl,
        [MarshalAs(UnmanagedType.LPArray, SizeConst = 10)] double[] geoPos,
        [MarshalAs(UnmanagedType.LPArray, SizeConst = 20)] double[] attr, StringBuilder serr);

    /// <summary>Returns Saros series and member numbers for a lunar eclipse at the given JD.
    /// swe_lun_eclipse_how returns 0 when the Moon is below the horizon at the given location,
    /// so four equatorial longitudes 90° apart are tried in turn. Since the Moon is above the
    /// horizon for roughly half of Earth at any time, at least one candidate always succeeds.</summary>
    public static (double SarosNumber, double SarosMemberNumber)? LunEclipseSaros(double jd)
    {
        if (!_isInitialized) return null;
        foreach (var tryLon in new[] { 0.0, 90.0, 180.0, 270.0 })
        {
            var geoPos = new[] { tryLon, 0.0, 0.0 };
            var attr = new double[20];
            StringBuilder serr = new(256);
            int returnCode;
            lock (SeLock) returnCode = ext_swe_lun_eclipse_how(jd, 2, geoPos, attr, serr);
            if (returnCode > 0) return (attr[9], attr[10]);
        }
        return null;
    }

    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_lun_eclipse_how")]
    private static extern int ext_swe_lun_eclipse_how(double tjd, int ifl,
        [MarshalAs(UnmanagedType.LPArray, SizeConst = 3)] double[] geoPos,
        [MarshalAs(UnmanagedType.LPArray, SizeConst = 20)] double[] attr, StringBuilder serr);

    public static MainAstronomicalPosition? CalculateFixStar(double jdUt, string starName, int flags)
    {
        if (!_isInitialized) throw new Exception("Swiss Ephemeris is not initialized. Call SeInitializer() first.");
        var starBuffer = new StringBuilder(starName, 256);
        var positions = new double[6];
        StringBuilder serr = new(256);
        int returnCode;
        lock (SeLock) returnCode = ext_swe_fixstar2_ut(starBuffer, jdUt, flags, positions, serr);
        if (returnCode >= 0)
            return new MainAstronomicalPosition(MainPos: positions[0], Deviation: positions[1], Distance: positions[2],
                MainPosSpeed: positions[3], DeviationSpeed: positions[4], DistanceSpeed: positions[5]);
        Log.Error("CalculateFixStar failed for '{Star}': {Error}", starName, serr);
        return null;
    }

    [SuppressMessage("Globalization", "CA2101:Specify marshaling for P/Invoke string arguments")]
    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_fixstar2_ut")]
    private static extern int ext_swe_fixstar2_ut(StringBuilder star, double tjdUt, int iflag, double[] xx, StringBuilder serr);

    public static double? CalculateFixStarMagnitude(string starName)
    {
        if (!_isInitialized) throw new Exception("Swiss Ephemeris is not initialized. Call SeInitializer() first.");
        var starBuffer = new StringBuilder(starName, 256);
        var magnitude = 0.0;
        StringBuilder serr = new(256);
        int returnCode;
        lock (SeLock) returnCode = ext_swe_fixstar2_mag(starBuffer, ref magnitude, serr);
        if (returnCode >= 0) return magnitude;
        Log.Error("CalculateFixStarMagnitude failed for '{Star}': {Error}", starName, serr);
        return null;
    }

    [SuppressMessage("Globalization", "CA2101:Specify marshaling for P/Invoke string arguments")]
    [DllImport("swedll64.dll", CharSet = CharSet.Ansi, EntryPoint = "swe_fixstar2_mag")]
    private static extern int ext_swe_fixstar2_mag(StringBuilder star, ref double mag, StringBuilder serr);
}


