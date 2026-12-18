using CsvHelper;
using CsvHelper.Configuration;
using GranitSyncService.DTOs;
using Serilog;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace GranitSyncService.Services
{
    public class ProductDetailsService
    {
        // Reads descriptive data from the Granit CSV, only for products from the import list
        public Dictionary<string, GranitCsvProduct> ReadProductDetails(string csvPath, IEnumerable<string> codes)
        {
            var details = new Dictionary<string, GranitCsvProduct>(StringComparer.OrdinalIgnoreCase);

            if (!File.Exists(csvPath))
            {
                Log.Warning("Product details CSV {Path} not found. Skipping descriptive data.", csvPath);
                return details;
            }

            var allowedCodes = new HashSet<string>(codes, StringComparer.OrdinalIgnoreCase);

            try
            {
                var config = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    Delimiter = ";",
                    HasHeaderRecord = true,
                    MissingFieldFound = null,
                    BadDataFound = null,
                    HeaderValidated = null
                };

                using (var reader = new StreamReader(csvPath, Encoding.UTF8, true))
                using (var csv = new CsvReader(reader, config))
                {
                    foreach (var record in csv.GetRecords<GranitCsvProduct>())
                    {
                        var code = record.Code?.Trim();
                        if (string.IsNullOrEmpty(code) || !allowedCodes.Contains(code))
                            continue;

                        details[code] = record;
                    }
                }

                Log.Information("Loaded descriptive data for {Found}/{All} products from {Path}.", details.Count, allowedCodes.Count, csvPath);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to read product details CSV {Path}.", csvPath);
            }

            return details;
        }
    }
}
