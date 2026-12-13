using Microsoft.Extensions.Configuration;
using Shuttle.Contract;
using Shuttle.Hopper;
using Shuttle.Hopper.AzureStorageQueues;

namespace Orders.Hosting;

public static class HopperBuilderExtensions
{
    extension(HopperBuilder hopperBuilder)
    {
        /// <summary>
        ///     Registers the `azure` Azure Storage Queues transport, using the `azure` connection string (Azurite by
        ///     default) unless a `StorageAccount` has been configured.
        /// </summary>
        public HopperBuilder UseOrdersTransport(IConfiguration configuration)
        {
            Guard.AgainstNull(hopperBuilder);
            Guard.AgainstNull(configuration);

            return hopperBuilder.UseAzureStorageQueues(builder =>
            {
                builder.Configure("azure", options =>
                {
                    configuration.GetSection(AzureStorageQueueOptions.SectionName).Bind(options);

                    if (string.IsNullOrWhiteSpace(options.StorageAccount))
                    {
                        options.ConnectionString = configuration.GetConnectionString("azure") ?? throw new ApplicationException("Missing connection string 'azure'.");
                    }
                });
            });
        }
    }
}
