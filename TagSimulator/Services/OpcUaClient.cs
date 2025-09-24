using System;
using System.Threading.Tasks;

using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;

namespace TagSimulator.Services
{
    public class OpcUaClient : IDisposable
    {
        private Opc.Ua.ApplicationConfiguration? _config;
        private Session? _session;

        public bool IsConnected => _session != null && _session.Connected;

        public async Task ConnectAsync(string endpointUrl)
        {
            if (IsConnected) return;

            _config = new Opc.Ua.ApplicationConfiguration()
            {
                ApplicationName = "OpcUaSimulatorStarter",
                ApplicationType = ApplicationType.Client,
                SecurityConfiguration = new SecurityConfiguration
                {
                    ApplicationCertificate = new CertificateIdentifier(),
                    AutoAcceptUntrustedCertificates = true,
                    AddAppCertToTrustedStore = true
                },
                TransportConfigurations = new TransportConfigurationCollection(),
                TransportQuotas = new TransportQuotas { OperationTimeout = 15000 },
                ClientConfiguration = new ClientConfiguration()
            };

            await _config.Validate(ApplicationType.Client);

            var selectedEndpoint = CoreClientUtils.SelectEndpoint(endpointUrl, useSecurity: false);
            var endpointConfig = EndpointConfiguration.Create(_config);
            var endpoint = new ConfiguredEndpoint(null, selectedEndpoint, endpointConfig);

            _session = await Session.Create(
                _config,
                endpoint,
                false,
                "OpcUaSimulator",
                60000,
                null,
                null
            );
        }

        public void WriteNode(string nodeId, object value)
        {
            if (!IsConnected) return;

            try
            {
                var n = new NodeId(nodeId);
                var write = new WriteValue
                {
                    NodeId = n,
                    AttributeId = Attributes.Value,
                    Value = new DataValue(new Variant(value))
                };
                var coll = new WriteValueCollection { write };

                _session!.Write(null, coll, out var results, out var diagnostic);

                if (StatusCode.IsBad(results[0]))
                {
                    Console.WriteLine($"OPC UA write failed for {nodeId}: {results[0]}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("OPC UA write error: " + ex.Message);
            }
        }

        public void Dispose()
        {
            try
            {
                _session?.Close();
                _session?.Dispose();
                _session = null;
            }
            catch { }
        }
    }
}
