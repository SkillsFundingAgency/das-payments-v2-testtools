using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NServiceBus;
using SFA.DAS.Funding.ApprenticeshipEarnings.Types;
using SFA.DAS.Payments.EarningEvents.Messages.External.Commands;
using System.Threading.Tasks;

namespace Spike.FM36Tool.Application.DASEarningsBridgeQueue
{
    public class DASEarningsBridgeQueueService : IDASEarningsBridgeQueueService
    {
        private readonly ILogger<DASEarningsBridgeQueueService> _logger;
        private readonly IConfiguration _configuration;
        private readonly DASServiceBusSettings _settings;

        public DASEarningsBridgeQueueService(IConfiguration configuration, 
            ILogger<DASEarningsBridgeQueueService> logger, 
            IOptions<DASServiceBusSettings> options)
        {
            _configuration = configuration;
            _logger = logger;
            _settings = options.Value;
        }

        public Task SendMessageToServiceBus(CalculateGrowthAndSkillsPayments growthAndSkillsCommand)
        {
            return SendMessage(growthAndSkillsCommand);
        }

        public Task SendMessageToServiceBus(WithholdPaymentsForLearningEvent withholdingEvent)
        {
            return SendMessage(withholdingEvent);
        }

        private async Task SendMessage(object message)
        {
            var endpointConfiguration = new EndpointConfiguration("ClientEndpoint");
            endpointConfiguration.UseSerialization<NewtonsoftJsonSerializer>();
            endpointConfiguration.SendOnly();
            var transport = endpointConfiguration.UseTransport<AzureServiceBusTransport>();
            transport.ConnectionString(_settings.ConnectionString);
            var endpointName = _settings.QueueName;
            endpointConfiguration.Conventions()
                                 .DefiningCommandsAs(type => type == typeof(CalculateGrowthAndSkillsPayments));
            endpointConfiguration.Conventions()
                                 .DefiningMessagesAs(type => type == typeof(WithholdPaymentsForLearningEvent));
            transport.Routing()
                .RouteToEndpoint(typeof(CalculateGrowthAndSkillsPayments), endpointName);
            transport.Routing()
                .RouteToEndpoint(typeof(WithholdPaymentsForLearningEvent), endpointName);

            var endpointInstance = await Endpoint.Start(endpointConfiguration);
            try
            {
                await endpointInstance.Send(message);
            }
            finally
            {
                await endpointInstance.Stop();
            }
        }
    }
}
