using GranitSyncService.Clients;
using GranitSyncService.Constants;
using GranitSyncService.Helpers;
using GranitSyncService.Services;
using Serilog;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TechagroApiSync.Shared.Services;
using TechagroSyncServices.Shared.Helpers;
using TechagroSyncServices.Shared.Repositories;
using TechagroSyncServices.Shared.Services;

namespace GranitSyncService
{
    public partial class GranitSyncService : SyncServiceBase
    {
        // Services
        private readonly SyncService _syncService;
        private readonly ProductDetailsService _productDetailsService;
        private readonly IProductSyncService _productSyncService;

        public GranitSyncService()
        {
            // Repositories
            string connectionString = ConfigHelper.GetConnenctionString();
            var productRepository = new ProductRepository(connectionString);

            var apiSettings = AppSettingsLoader.LoadApiSettings();

            // Services
            _productSyncService = new ProductSyncService(productRepository);
            var granitApiClient = new GranitApiClient(apiSettings);
            _syncService = new SyncService(granitApiClient, apiSettings);
            _productDetailsService = new ProductDetailsService();

            InitializeComponent();
        }

        protected override async Task RunSyncAsync()
        {
            // 1. Get AppSettings
            var defaultMargin = CommonSettingsLoader.GetDefaultMargin();
            var marginRanges = CommonSettingsLoader.GetMarginRanges();

            // 2. Filter by import list
            var importFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ServiceConstants.ImportCodesFilePath);
            var allowedCodes = FileUtils.ReadImportList(importFilePath);

            if (!allowedCodes.Any())
            {
                Log.Warning("Import file is empty or missing. Aborting import");
                return;
            }

            // 2. Getting info about products
            var fetchResult = await _syncService.FetchProductStockAndPrices(allowedCodes);

            // 3. Descriptive data (name, description, category, weight) and images from local files
            var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var details = _productDetailsService.ReadProductDetails(Path.Combine(baseDirectory, ServiceConstants.ImportProductDetailsFilePath), allowedCodes);
            var imagesIndex = ImageHelper.BuildIndex(Path.Combine(baseDirectory, ServiceConstants.ImportImagesPath));
            var drawingsIndex = ImageHelper.BuildIndex(Path.Combine(baseDirectory, ServiceConstants.ImportDrawingsPath));

            var products = fetchResult.Items.Select(p =>
            {
                details.TryGetValue(p.ItemCode, out var productDetails);
                var images = ImageHelper.FindProductImages(p.ItemCode, productDetails?.Image, imagesIndex, drawingsIndex);
                return BuildHelper.BuildProductDto(p, productDetails, images, defaultMargin, marginRanges);
            }).ToList();

            // 4. Delete products not in the current import list or no longer returned by API
            await _productSyncService.DeleteNotSyncedProducts(ServiceConstants.Company, allowedCodes, products.Select(p => p.Code), fetchResult.IsComplete);

            // 5. Sync current products
            await _productSyncService.SyncToDatabaseAsync(products);
        }
    }
}
