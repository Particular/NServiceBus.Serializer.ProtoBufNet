namespace NServiceBus.Serializer.ProtoBufNet.AcceptanceTests;

using AcceptanceTesting.Customization;
using AcceptanceTesting.Support;

public class DefaultServer : IEndpointSetupTemplate
{
    public async Task<EndpointConfiguration> GetConfiguration(RunDescriptor runDescriptor, EndpointCustomizationConfiguration endpointCustomizationConfiguration, Func<EndpointConfiguration, Task> configurationBuilderCustomization)
    {
        var configuration = new EndpointConfiguration(endpointCustomizationConfiguration.EndpointName);

        configuration.EnableInstallers();
        configuration.Recoverability()
            .Delayed(delayed => delayed.NumberOfRetries(0))
            .Immediate(immediate => immediate.NumberOfRetries(0));
        configuration.SendFailedMessagesTo("error");

        var storageLocation = Path.Combine(Path.GetTempPath(), "nsb-protobuf-acceptancetests", runDescriptor.ScenarioContext.TestRunId.ToString("N"));
        configuration.UseTransport(new AcceptanceTestingTransport { StorageLocation = storageLocation });
        configuration.UsePersistence<AcceptanceTestingPersistence>();
        configuration.UseSerialization<ProtoBufSerializer>();

        await configurationBuilderCustomization(configuration).ConfigureAwait(false);

        configuration.ScanTypesForTest(endpointCustomizationConfiguration);

        return configuration;
    }
}