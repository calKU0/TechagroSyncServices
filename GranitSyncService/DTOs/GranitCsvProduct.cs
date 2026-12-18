using CsvHelper.Configuration.Attributes;

namespace GranitSyncService.DTOs
{
    public class GranitCsvProduct
    {
        [Name("Kod produktu")]
        public string Code { get; set; } = string.Empty;

        [Name("Nazwa produktu")]
        public string Name { get; set; } = string.Empty;

        [Name("Kategoria")]
        public string Category { get; set; } = string.Empty;

        [Name("Waga (kg)")]
        public string WeightRaw { get; set; } = string.Empty;

        [Name("Opis")]
        public string Description { get; set; } = string.Empty;

        [Name("Zdjęcia")]
        public string Image { get; set; } = string.Empty;
    }
}
