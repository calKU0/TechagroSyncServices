using TechagroApiSync.Shared.Enums;

namespace GranitSyncService.Constants
{
    public static class ServiceConstants
    {
        public const IntegrationCompany Company = IntegrationCompany.GRANIT;

        // Paths
        public const string ImportCodesFilePath = "Import/numery_katalogowe.txt";
        public const string ImportCataloguePath = "Import/Catalogues";
        public const string ImportProductDetailsFilePath = "Import/opisy_granit.csv";
        public const string ImportImagesPath = "Import/Images";
        public const string ImportDrawingsPath = "Import/Drawings";
    }
}
