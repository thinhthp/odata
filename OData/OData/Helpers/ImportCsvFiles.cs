using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using OData.Data;
using OData.Models;
using System.Globalization;

namespace OData.Helpers
{
    public class ImportCsvFiles
    {
        private readonly string _dataDir;
        public ImportCsvFiles(string dataDir)
        {
            _dataDir = dataDir;
        }

        public async Task ImportAsync(CovidContext context, CancellationToken ct = default)
        {
            if (await context.CaseRecords.AsNoTracking().AnyAsync(ct))
                return; // already imported

            var confirmedPath = Path.Combine(_dataDir, "time_series_covid19_confirmed_global.csv");
            var deathsPath = Path.Combine(_dataDir, "time_series_covid19_deaths_global.csv");
            var recoveredPath = Path.Combine(_dataDir, "time_series_covid19_recovered_global.csv");

            var confirmed = LoadTimeSeries(confirmedPath);
            var deaths = LoadTimeSeries(deathsPath);
            var recovered = File.Exists(recoveredPath) ? LoadTimeSeries(recoveredPath) : new Dictionary<LocationKey, Dictionary<DateTime, int>>();

            // caches to minimize DB roundtrips
            var countryCache = await context.Countries.AsNoTracking()
                .ToDictionaryAsync(c => c.Name, c => c.CountryId, StringComparer.OrdinalIgnoreCase, ct);

            var provinceCache = await context.Provinces
                .AsNoTracking()
                .ToDictionaryAsync(p => (p.CountryId, p.Name), p => p.ProvinceId, ct);

            var batch = new List<CaseRecord>(capacity: 8192);

            foreach (var kvp in confirmed)
            {
                var key = kvp.Key;
                var confSeries = kvp.Value;
                deaths.TryGetValue(key, out var deathSeries);
                recovered.TryGetValue(key, out var recSeries);

                // country
                if (!countryCache.TryGetValue(key.Country, out var countryId))
                {
                    var newCountry = new Country { Name = key.Country };
                    context.Countries.Add(newCountry);
                    await context.SaveChangesAsync(ct);
                    countryCache[key.Country] = newCountry.CountryId;
                    countryId = newCountry.CountryId;
                }

                // optional province
                int? provinceId = null;
                if (!string.IsNullOrWhiteSpace(key.Province))
                {
                    var pkey = (countryId, key.Province);
                    if (!provinceCache.TryGetValue(pkey, out var pid))
                    {
                        var newProvince = new Province
                        {
                            Name = key.Province!,
                            CountryId = countryId,
                            Lat = key.Lat ?? 0,
                            Long = key.Long ?? 0
                        };
                        context.Provinces.Add(newProvince);
                        await context.SaveChangesAsync(ct);
                        provinceCache[pkey] = newProvince.ProvinceId;
                        provinceId = newProvince.ProvinceId;
                    }
                    else
                    {
                        provinceId = pid;
                    }
                }

                foreach (var dateVal in confSeries)
                {
                    // Force UTC to satisfy timestamptz
                    var dateUtc = DateTime.SpecifyKind(dateVal.Key, DateTimeKind.Utc);

                    var conf = dateVal.Value;
                    var d = (deathSeries != null && deathSeries.TryGetValue(dateUtc, out var dv)) ? dv : 0;
                    var r = (recSeries != null && recSeries.TryGetValue(dateUtc, out var rv)) ? rv : 0;

                    batch.Add(new CaseRecord
                    {
                        CountryId = countryId,
                        ProvinceId = provinceId,
                        Date = dateUtc,
                        Confirmed = conf,
                        Deaths = d,
                        Recovered = r,
                        Active = Math.Max(0, conf - d - r)
                    });

                    if (batch.Count >= 8000)
                    {
                        context.CaseRecords.AddRange(batch);
                        try
                        {
                            await context.SaveChangesAsync(ct);
                        }
                        catch
                        {
                            // ignore conflicts from unique index
                        }
                        batch.Clear();
                    }
                }
            }

            if (batch.Count > 0)
            {
                context.CaseRecords.AddRange(batch);
                try
                {
                    await context.SaveChangesAsync(ct);
                }
                catch
                {
                    // ignore conflicts from unique index
                }
            }
        }

        private static Dictionary<LocationKey, Dictionary<DateTime, int>> LoadTimeSeries(string path)
        {
            var result = new Dictionary<LocationKey, Dictionary<DateTime, int>>();

            using var reader = new StreamReader(path);
            var cfg = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                PrepareHeaderForMatch = args => args.Header.Trim(),
                MissingFieldFound = null,
                BadDataFound = null
            };
            using var csv = new CsvReader(reader, cfg);
            var records = csv.GetRecords<dynamic>();

            foreach (var row in records)
            {
                var dict = (IDictionary<string, object>)row;

                string country = Get(dict, "Country/Region") ?? Get(dict, "Country_Region") ?? string.Empty;
                string? province = Get(dict, "Province/State") ?? Get(dict, "Province_State");
                double? lat = TryDouble(Get(dict, "Lat"));
                double? lng = TryDouble(Get(dict, "Long")) ?? TryDouble(Get(dict, "Long_"));

                var key = new LocationKey(country.Trim(), string.IsNullOrWhiteSpace(province) ? null : province!.Trim(), lat, lng);
                if (!result.ContainsKey(key))
                    result[key] = new Dictionary<DateTime, int>();

                foreach (var kv in dict)
                {
                    if (TryParseDateUtc(kv.Key, out var dateUtc))
                    {
                        var val = SafeInt(kv.Value?.ToString());
                        result[key][dateUtc] = val;
                    }
                }
            }
            return result;

            static string? Get(IDictionary<string, object> d, string key) => d.TryGetValue(key, out var v) ? v?.ToString() : null;
            static double? TryDouble(string? s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : (double?)null;
            static int SafeInt(string? s) => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;

            static bool TryParseDateUtc(string header, out DateTime dateUtc)
            {
                // JHU headers are date-only; treat them as UTC midnight.
                var formats = new[] { "M/d/yy", "M/d/yyyy", "MM/dd/yy", "MM/dd/yyyy" };
                if (DateTime.TryParseExact(header, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                {
                    dateUtc = DateTime.SpecifyKind(d.Date, DateTimeKind.Utc);
                    return true;
                }
                dateUtc = default;
                return false;
            }
        }

        private sealed record LocationKey(string Country, string? Province, double? Lat, double? Long);
    }
}