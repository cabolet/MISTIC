using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MCA_HOROSCOPE_CS.Models;
using MCA_HOROSCOPE_CS.Services;
using MCA_Shared.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

namespace MCA_HOROSCOPE_CS.Pages.BIORHYTHM
{
    public class BiorhythmModel : PageModel
    {
        private readonly UserRadixDataService _userRadixDataService;
        private readonly LcmService _lcmService;
        private readonly ILogger<BiorhythmModel> _logger;

        public BiorhythmModel(
            UserRadixDataService userRadixDataService,
            LcmService lcmService,
            ILogger<BiorhythmModel> logger)
        {
            _userRadixDataService = userRadixDataService;
            _lcmService = lcmService;
            _logger = logger;
        }

        public Dictionary<(int CardId, int LabelNumber), string> LcmLabels { get; set; } = new();
        public string GetLabel(int cardId, int labelNumber) => LcmService.GetLabel(LcmLabels, cardId, labelNumber);

        public List<UserRadixData> SavedRadixList { get; set; } = new();
        public UserRadixData? RadixData { get; set; }
        public DateTime TargetDate { get; set; } = DateTime.Today;
        public DateTime TargetDateTime { get; set; } = DateTime.Today.AddHours(12);
        public int WindowDays { get; set; } = 31;
        public int HalfWindow { get; set; } = 15;
        public int DaysLived { get; set; }
        public bool HasExactBirthTime { get; set; }
        public string? ErrorMessage { get; set; }

        public List<BiorhythmDayRow> Days { get; set; } = new();
        public BiorhythmDayRow? SelectedDay { get; set; }
        public string ChartSeriesJson { get; set; } = "{}";

        private int ResolveLanguageId() => LcmService.ResolveLanguageId(HttpContext);

        public async Task OnGetAsync(int? urdId = null, DateTime? targetDate = null, int? windowDays = null)
        {
            var languageId = ResolveLanguageId();
            LcmLabels = await _lcmService.GetLabelsForFormAsync(1, 9, languageId);
            var rawTarget = targetDate ?? DateTime.Today;
            TargetDate = rawTarget.Date;
            TargetDateTime = rawTarget.TimeOfDay != TimeSpan.Zero ? rawTarget : rawTarget.Date.AddHours(12);
            var w = Math.Clamp(windowDays ?? 31, 7, 91);
            if (w % 2 == 0) w++; // keep symmetric around TargetDate
            WindowDays = w;
            HalfWindow = (WindowDays - 1) / 2;

            var userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName))
            {
                ErrorMessage = GetLabel(24, 12);
                return;
            }

            try
            {
                SavedRadixList = await _userRadixDataService.GetAllUserRadixDataAsync(userName);

                var resolvedId = UserRadixDataService.ResolveActiveUrdId(HttpContext, urdId)
                    ?? HttpContext.Session.GetInt32("CurrentUrdId")
                    ?? HttpContext.Session.GetInt32("CurrentURD_ID");

                if (resolvedId.HasValue && resolvedId.Value > 0)
                {
                    RadixData = await _userRadixDataService.GetRadixDataByIdAsync(resolvedId.Value);
                }

                if (RadixData == null)
                {
                    RadixData = await _userRadixDataService.GetLatestUserRadixDataAsync(userName);
                }

                if (RadixData == null)
                {
                    return;
                }

                UserRadixDataService.SetActiveUrdId(HttpContext, RadixData.URD_ID, RadixData.URD_HTY_Number);
                HttpContext.Session.SetInt32("CurrentUrdId", RadixData.URD_ID);
                HttpContext.Session.SetInt32("CurrentURD_ID", RadixData.URD_ID);

                HasExactBirthTime = RadixData.URD_BirthTime.HasValue;
                var birthDt = RadixData.URD_BirthDay.Date + (RadixData.URD_BirthTime ?? new TimeSpan(12, 0, 0));
                DaysLived = (int)Math.Floor((TargetDate - RadixData.URD_BirthDay.Date).TotalDays);

                static double CalcPct(double d, double period) => Math.Sin(2.0 * Math.PI * d / period) * 100.0;
                static bool CalcRising(double d, double period) => Math.Cos(2.0 * Math.PI * d / period) >= 0.0;

                var cycles = new (string Key, int LabelNum, double Period)[]
                {
                    ("p", 2, 23.0),
                    ("e", 3, 28.0),
                    ("i", 4, 33.0),
                    ("n", 5, 38.0)
                };

                // Helper: find exact zero-crossing timestamps in [dayStart, dayEnd)
                List<DateTime> FindZeroCrossings(double dStart, double dEnd, double period)
                {
                    var list = new List<DateTime>();
                    double half = period / 2.0;
                    int kMin = (int)Math.Ceiling(dStart / half);
                    int kMax = (int)Math.Floor(dEnd / half);
                    for (int k = kMin; k <= kMax; k++)
                    {
                        double d = k * half;
                        if (d >= dStart && d < dEnd)
                        {
                            list.Add(birthDt.AddDays(d));
                        }
                    }
                    return list;
                }

                // Helper: find exact intersections between two sine waves in [dayStart, dayEnd)
                List<BiorhythmCrossing> FindCrossings(DateTime dayStart, DateTime dayEnd)
                {
                    double dStart = (dayStart - birthDt).TotalDays;
                    double dEnd = (dayEnd - birthDt).TotalDays;
                    var results = new List<BiorhythmCrossing>();

                    for (int a = 0; a < cycles.Length; a++)
                    {
                        for (int b = a + 1; b < cycles.Length; b++)
                        {
                            double p1 = cycles[a].Period;
                            double p2 = cycles[b].Period;

                            // Family 1: d * (1/p1 - 1/p2) = k  -> same direction
                            double step1 = (p1 * p2) / (p2 - p1);
                            int k1Min = (int)Math.Ceiling(dStart / step1);
                            int k1Max = (int)Math.Floor(dEnd / step1);
                            for (int k = k1Min; k <= k1Max; k++)
                            {
                                double d = k * step1;
                                if (d >= dStart && d < dEnd)
                                {
                                    results.Add(new BiorhythmCrossing
                                    {
                                        Key1 = cycles[a].Key,
                                        Key2 = cycles[b].Key,
                                        LabelNum1 = cycles[a].LabelNum,
                                        LabelNum2 = cycles[b].LabelNum,
                                        Time = birthDt.AddDays(d),
                                        Pct = CalcPct(d, p1)
                                    });
                                }
                            }

                            // Family 2: d * (1/p1 + 1/p2) = k + 0.5 -> opposite direction
                            double step2 = (p1 * p2) / (p1 + p2);
                            int k2Min = (int)Math.Ceiling((dStart / step2) - 0.5);
                            int k2Max = (int)Math.Floor((dEnd / step2) - 0.5);
                            for (int k = k2Min; k <= k2Max; k++)
                            {
                                double d = (k + 0.5) * step2;
                                if (d >= dStart && d < dEnd)
                                {
                                    results.Add(new BiorhythmCrossing
                                    {
                                        Key1 = cycles[a].Key,
                                        Key2 = cycles[b].Key,
                                        LabelNum1 = cycles[a].LabelNum,
                                        LabelNum2 = cycles[b].LabelNum,
                                        Time = birthDt.AddDays(d),
                                        Pct = CalcPct(d, p1)
                                    });
                                }
                            }
                        }
                    }

                    return results
                        .GroupBy(c => $"{c.Key1}_{c.Key2}_{c.Time:yyyyMMddHHmm}")
                        .Select(g => g.First())
                        .OrderBy(c => c.Time)
                        .ToList();
                }

                for (int offset = -HalfWindow; offset <= HalfWindow; offset++)
                {
                    var dt = TargetDate.AddDays(offset);
                    var dtNext = dt.AddDays(1);
                    var sampleTime = (offset == 0) ? TargetDateTime : dt.AddHours(12);
                    var dMid = (sampleTime - birthDt).TotalDays;
                    var dStart = (dt - birthDt).TotalDays;
                    var dEnd = (dtNext - birthDt).TotalDays;

                    var pZero = FindZeroCrossings(dStart, dEnd, 23.0);
                    var eZero = FindZeroCrossings(dStart, dEnd, 28.0);
                    var iZero = FindZeroCrossings(dStart, dEnd, 33.0);
                    var nZero = FindZeroCrossings(dStart, dEnd, 38.0);

                    var row = new BiorhythmDayRow
                    {
                        Date = dt,
                        IsTargetDate = (offset == 0),
                        Physical = CalcPct(dMid, 23.0),
                        Emotional = CalcPct(dMid, 28.0),
                        Intellectual = CalcPct(dMid, 33.0),
                        Intuitive = CalcPct(dMid, 38.0),
                        PhysicalRising = CalcRising(dMid, 23.0),
                        EmotionalRising = CalcRising(dMid, 28.0),
                        IntellectualRising = CalcRising(dMid, 33.0),
                        IntuitiveRising = CalcRising(dMid, 38.0),
                        PhysicalCritical = pZero.Count > 0,
                        EmotionalCritical = eZero.Count > 0,
                        IntellectualCritical = iZero.Count > 0,
                        IntuitiveCritical = nZero.Count > 0,
                        PhysicalCriticalTime = pZero.FirstOrDefault(),
                        EmotionalCriticalTime = eZero.FirstOrDefault(),
                        IntellectualCriticalTime = iZero.FirstOrDefault(),
                        IntuitiveCriticalTime = nZero.FirstOrDefault(),
                        Crossings = FindCrossings(dt, dtNext)
                    };
                    Days.Add(row);
                    if (offset == 0) SelectedDay = row;
                }

                // High-resolution curve points for smooth SVG sine waves
                double stepSize = WindowDays <= 15 ? 0.1 : (WindowDays <= 35 ? 0.25 : 0.5);
                var curvePoints = new List<object>();
                for (double step = -HalfWindow; step <= HalfWindow + 0.001; step += stepSize)
                {
                    var dVal = (TargetDate.AddHours(12).AddDays(step) - birthDt).TotalDays;
                    curvePoints.Add(new
                    {
                        x = Math.Round(step, 2),
                        p = Math.Round(CalcPct(dVal, 23.0), 2),
                        e = Math.Round(CalcPct(dVal, 28.0), 2),
                        i = Math.Round(CalcPct(dVal, 33.0), 2),
                        n = Math.Round(CalcPct(dVal, 38.0), 2)
                    });
                }

                var dayPoints = Days.Select(d => new
                {
                    date = d.Date.ToString("yyyy-MM-dd"),
                    label = d.Date.ToString("dd-MM"),
                    offset = (d.Date - TargetDate).Days,
                    isTarget = d.IsTargetDate,
                    p = Math.Round(d.Physical, 1),
                    e = Math.Round(d.Emotional, 1),
                    i = Math.Round(d.Intellectual, 1),
                    n = Math.Round(d.Intuitive, 1),
                    pc = d.PhysicalCritical,
                    ec = d.EmotionalCritical,
                    ic = d.IntellectualCritical,
                    nc = d.IntuitiveCritical
                });

                var crossingPoints = Days.SelectMany(d => d.Crossings.Select(c => new
                {
                    k1 = c.Key1,
                    k2 = c.Key2,
                    n1 = GetLabel(25, c.LabelNum1),
                    n2 = GetLabel(25, c.LabelNum2),
                    x = Math.Round((c.Time - TargetDate.AddHours(12)).TotalDays, 3),
                    y = Math.Round(c.Pct, 1),
                    time = c.Time.ToString("dd-MM HH:mm")
                }));

                ChartSeriesJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    half = HalfWindow,
                    totalDays = WindowDays,
                    targetMidIso = TargetDate.AddHours(12).ToString("yyyy-MM-ddTHH:mm:ss"),
                    birthIso = birthDt.ToString("yyyy-MM-ddTHH:mm:ss"),
                    curve = curvePoints,
                    days = dayPoints,
                    crossings = crossingPoints
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating biorhythm");
                ErrorMessage = ex.Message;
            }
        }
    }

    public class BiorhythmDayRow
    {
        public DateTime Date { get; set; }
        public bool IsTargetDate { get; set; }
        public double Physical { get; set; }
        public double Emotional { get; set; }
        public double Intellectual { get; set; }
        public double Intuitive { get; set; }
        public bool PhysicalRising { get; set; }
        public bool EmotionalRising { get; set; }
        public bool IntellectualRising { get; set; }
        public bool IntuitiveRising { get; set; }
        public bool PhysicalCritical { get; set; }
        public bool EmotionalCritical { get; set; }
        public bool IntellectualCritical { get; set; }
        public bool IntuitiveCritical { get; set; }
        public DateTime? PhysicalCriticalTime { get; set; }
        public DateTime? EmotionalCriticalTime { get; set; }
        public DateTime? IntellectualCriticalTime { get; set; }
        public DateTime? IntuitiveCriticalTime { get; set; }
        public List<BiorhythmCrossing> Crossings { get; set; } = new();
    }

    public class BiorhythmCrossing
    {
        public string Key1 { get; set; } = string.Empty;
        public string Key2 { get; set; } = string.Empty;
        public int LabelNum1 { get; set; }
        public int LabelNum2 { get; set; }
        public DateTime Time { get; set; }
        public double Pct { get; set; }
    }
}
