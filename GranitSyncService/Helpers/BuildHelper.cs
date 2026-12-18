using GranitSyncService.Constants;
using GranitSyncService.DTOs;
using System.Collections.Generic;
using System.Globalization;
using TechagroApiSync.Shared.DTOs;
using TechagroSyncServices.Shared.DTOs;
using TechagroSyncServices.Shared.Helpers;

namespace GranitSyncService.Helpers
{
    public static class BuildHelper
    {
        public static ProductDto BuildProductDto(GranitItem p, GranitCsvProduct details, List<ImageDto> images, decimal defaultMargin, List<MarginRange> marginRanges)
        {
            decimal applicableMargin = MarginHelper.CalculateMargin(p.NetPrice ?? 0, defaultMargin, marginRanges);

            var dto = new ProductDto
            {
                Id = 0,
                Code = p.ItemCode,
                TradingCode = p.ItemCode,
                Name = p.ItemCode,
                Quantity = p.Stock,

                NetBuyPrice = p.NetPrice ?? 0,
                GrossBuyPrice = p.GrossPrice ?? 0,

                NetSellPriceB = MarginHelper.ApplyMargin(p.NetPrice ?? 0, applicableMargin),
                GrossSellPriceB = MarginHelper.ApplyMargin(p.GrossPrice ?? 0, applicableMargin),

                Vat = 23,

                IntegrationCompany = ServiceConstants.Company
            };

            if (details != null)
            {
                if (!string.IsNullOrWhiteSpace(details.Name))
                    dto.Name = details.Name.Trim();

                dto.Description = ShortenDescription(details.Description);
                dto.CategoriesString = details.Category;
                dto.Weight = ParseWeight(details.WeightRaw);
            }

            if (images != null)
                dto.Images = images;

            // Images from disk are saved only when the product has none in the database
            dto.SkipImagesWhenExists = true;

            return dto;
        }

        // Only descriptions over the WAPRO limit lose inline styles and <br/>, shorter ones stay unchanged
        private static string ShortenDescription(string description)
        {
            if (string.IsNullOrWhiteSpace(description))
                return description;

            int fullLength = DescriptionHelper.DescriptionHeader.Length + description.Replace("\r", "").Replace("\n", "").Length;
            return fullLength > DescriptionHelper.MaxDescriptionLength
                ? DescriptionHelper.RemoveInlineStyles(description)
                : description;
        }

        // CSV uses a decimal comma, e.g. "4,33"
        private static decimal ParseWeight(string weightRaw)
        {
            if (string.IsNullOrWhiteSpace(weightRaw))
                return 0;

            return decimal.TryParse(weightRaw.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var weight)
                ? weight
                : 0;
        }
    }
}
