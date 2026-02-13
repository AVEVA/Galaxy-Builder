// <company="AVEVA Software, LLC">
// Copyright AVEVA Group Limited and its subsidiaries. All rights reserved.
// </copyright>
// ***********************************************************************
// THIS CODE AND INFORMATION ARE PROVIDED "AS IS" WITHOUT WARRANTY OF ANY
// KIND, EITHER EXPRESSED OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE
// IMPLIED WARRANTIES OF MERCHANTABILITY AND/OR FITNESS FOR A
// PARTICULAR PURPOSE.
// ***********************************************************************
using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;
using Org.BouncyCastle.Asn1.Cmp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static Org.BouncyCastle.Math.EC.ECCurve;
using static System.Net.Mime.MediaTypeNames;

namespace OPCUABrowser
{
    public partial class MainForm
    {
        private bool _connected = false;
        private ApplicationConfiguration _config;
        private readonly bool _autoAccept = false;
        private bool _serverCertAcceptedThisSession = false;
        private async void btnConnect_Click(object sender, EventArgs e)
        {
            if (_connected)
            {
                await DisconnectFromServer();
                return;
            }

            try
            {
                // Update UI
                UpdateStatus("Initializing application configuration...");
                // btnConnect.Enabled = false;

                // Create application configuration
                _config = await CreateClientConfiguration();

                // Get endpoint URL
                string endpointUrl = this.opcurl.Text.Trim();
                if (string.IsNullOrEmpty(endpointUrl))
                {
                    MessageBox.Show("Please enter a valid endpoint URL.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    buttonConnect.Enabled = true;
                    return;
                }

                // Connect based on the selected authentication type
                int authType = cmbAuthType.SelectedIndex;
                MessageSecurityMode securityMode = (MessageSecurityMode)cmbSecurityMode.SelectedItem;
                string securityPolicyDisplay = (string)cmbSecurityPolicy.SelectedItem;
                string securityPolicy = securityPolicies[securityPolicyDisplay]; ;

                switch (authType)
                {
                    case 0: // Anonymous
                        await ConnectAnonymous(endpointUrl, securityMode, securityPolicy);
                        break;
                    case 1: // Username/Password
                        string username = opc_username.Text;
                        string password = opc_password.Text;
                        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                        {
                            MessageBox.Show("Please enter both username and password.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            buttonConnect.Enabled = true;
                            return;
                        }
                        await ConnectWithUserPassword(endpointUrl, username, password, securityMode, securityPolicy);
                        break;
                    case 2: // Certificate
                        await ConnectWithCertificate(endpointUrl, securityMode, securityPolicy);
                        break;
                }

                // Update UI for connected state
                if (session != null && session.Connected)
                {
                    _connected = true;
                    buttonConnect.Text = "Disconnect";
                    //grpConnection.Enabled = false;
                    // grpBrowse.Enabled = true;
                    UpdateStatus("Connected to server successfully!");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Connection error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateStatus($"Error: {ex.Message}");
            }
            finally
            {
                buttonConnect.Enabled = true;
            }
        }

        private async Task DisconnectFromServer()
        {
            try
            {
                UpdateStatus("Disconnecting from server...");
                buttonConnect.Enabled = false;

                // Close the session
                if (session != null)
                {
                    await session.CloseAsync();
                    session.Dispose();
                    session = null;
                }

                CleanUp();
                // Update UI for disconnected state
                _connected = false;
                buttonConnect.Text = "Connect";
                UpdateStatus("Disconnected from server.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Disconnection error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateStatus($"Error: {ex.Message}");
            }
            finally
            {
                buttonConnect.Enabled = true;
            }
        }

        private void CleanUp()
        {
            templateManager = null;
            templateManager = new MQTTBrowser.TemplateManager();
            monitoredItems.Clear();
            IsSelectedMap.Clear();
            idToReferenceMaping.Clear();

            treeViewNodes.Nodes.Clear();


        }

        private async Task<ApplicationConfiguration> CreateClientConfiguration()
        {
            string certBase = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Certificates");
            string ownPath = Path.Combine(certBase, "Own");
            string trustedPath = Path.Combine(certBase, "Trusted");
            string rejectedPath = Path.Combine(certBase, "Rejected");

            Directory.CreateDirectory(ownPath);
            Directory.CreateDirectory(trustedPath);
            Directory.CreateDirectory(rejectedPath);

            // Create a default configuration for the client
            ApplicationConfiguration config = new ApplicationConfiguration()
            {
                ApplicationName = "OPC UA Client",
                ApplicationUri = $"urn:{Dns.GetHostName()}:OPCUABrowser",
                ApplicationType = ApplicationType.Client,
                SecurityConfiguration = new SecurityConfiguration
                {
                    ApplicationCertificate = new CertificateIdentifier
                    {
                        StoreType = CertificateStoreType.Directory,
                        StorePath = ownPath,
                        SubjectName = "CN=OPC UA Client, O=MyOrganization, DC=localhost"
                    },

                    TrustedPeerCertificates = new CertificateTrustList
                    {
                        StoreType = CertificateStoreType.Directory,
                        StorePath = trustedPath
                    },

                    TrustedIssuerCertificates = new CertificateTrustList
                    {
                        StoreType = CertificateStoreType.Directory,
                        StorePath = trustedPath
                    },

                    RejectedCertificateStore = new CertificateTrustList
                    {
                        StoreType = CertificateStoreType.Directory,
                        StorePath = rejectedPath
                    },

                    AutoAcceptUntrustedCertificates = false,   // IMPORTANT
                    RejectSHA1SignedCertificates = false,
                    MinimumCertificateKeySize = 1024
                },
                TransportQuotas = new TransportQuotas
                {
                    OperationTimeout = 600000,
                    MaxStringLength = 1048576,
                    MaxByteStringLength = 1048576,
                    MaxArrayLength = 65535,
                    MaxMessageSize = 4194304,
                    MaxBufferSize = 65535,
                    ChannelLifetime = 300000,
                    SecurityTokenLifetime = 3600000
                },
                ClientConfiguration = new ClientConfiguration
                {
                    DefaultSessionTimeout = 60000,
                    WellKnownDiscoveryUrls = new StringCollection { "opc.tcp://{0}:4840/UADiscovery", "http://{0}:52601/UADiscovery", "http://{0}:52602/UADiscovery" },
                    DiscoveryServers = new EndpointDescriptionCollection()
                },
                TraceConfiguration = new Opc.Ua.TraceConfiguration
                {
                    OutputFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "OpcUaClient.log"),
                    DeleteOnLoad = true,
                    TraceMasks = 1
                },
                DisableHiResClock = true
            };

            // Configure certificate validation callback
            config.CertificateValidator = new CertificateValidator();
            config.CertificateValidator.CertificateValidation += CertificateValidation;

            // Apply configuration
            await config.Validate(ApplicationType.Client);

            // Handle certificates
            var app = new ApplicationInstance
            {
                ApplicationName = config.ApplicationName,
                ApplicationType = ApplicationType.Client,
                ApplicationConfiguration = config
            };

            await app.CheckApplicationInstanceCertificatesAsync(false, 0).ConfigureAwait(false);


            return config;
        }

        private void CertificateValidation(CertificateValidator validator, CertificateValidationEventArgs e)
        {
            if (_serverCertAcceptedThisSession)
            {
                e.Accept = true;
                return;
            }

            if (_autoAccept)
            {
                e.Accept = true;
                _serverCertAcceptedThisSession = true;
                return;
            }

            if (e.Error.StatusCode == StatusCodes.BadCertificateUntrusted)
            {
                string message =
                    "Server Certificate is not trusted.\n\n" +
                    $"Subject: {e.Certificate.Subject}\n" +
                    $"Issuer: {e.Certificate.Issuer}\n" +
                    $"Valid From: {e.Certificate.NotBefore}\n" +
                    $"Valid To: {e.Certificate.NotAfter}\n" +
                    $"Thumbprint: {e.Certificate.Thumbprint}\n\n" +
                    "Do you want to trust this certificate?";

                DialogResult result = MessageBox.Show(
                    message,
                    "OPC UA - Certificate Validation",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                e.Accept = (result == DialogResult.Yes);

                if (e.Accept)
                {
                    _serverCertAcceptedThisSession = true;
                }
            }
        }

        private async Task<EndpointDescription> SelectEndpoint(string endpointUrl, MessageSecurityMode securityMode, string securityPolicy)
        {
            UpdateStatus($"Finding endpoints for {endpointUrl}...");

            // Create a discovery client to find endpoints on the server
            var client = DiscoveryClient.Create(new Uri(endpointUrl));

            // Get available endpoints
            EndpointDescriptionCollection endpoints = await client.GetEndpointsAsync(null);
            client.Close();

            // Filter endpoints based on security requirements
            EndpointDescription selectedEndpoint = null;

            if (securityMode == MessageSecurityMode.None && securityPolicy == SecurityPolicies.None)
            {
                // Find an unsecured endpoint
                selectedEndpoint = endpoints.FirstOrDefault(e => e.SecurityMode == MessageSecurityMode.None);
            }
            else
            {
                // Find an endpoint that matches our security requirements
                selectedEndpoint = endpoints.FirstOrDefault(e =>
                    e.SecurityMode == securityMode &&
                    e.SecurityPolicyUri == securityPolicy);
            }

            if (selectedEndpoint == null)
            {
                throw new Exception($"No endpoint with SecurityMode {securityMode} and SecurityPolicy {securityPolicy} found.");
            }

            UpdateStatus($"Selected endpoint: {selectedEndpoint.EndpointUrl}, SecurityMode: {selectedEndpoint.SecurityMode}, SecurityPolicy: {securityPolicy}");
            return selectedEndpoint;
        }

        private async Task ConnectAnonymous(string endpointUrl, MessageSecurityMode securityMode, string securityPolicy)
        {
            try
            {
                UpdateStatus($"Connecting to {endpointUrl} with Anonymous authentication...");

                if (endpointUrl.Contains("localhost"))
                {
                    string ipEndpoint = endpointUrl.Replace("localhost", "127.0.0.1");
                    UpdateStatus($"Trying IP address instead: {ipEndpoint}");
                    endpointUrl = ipEndpoint;
                }

                // Validate URI format first
                if (!Uri.TryCreate(endpointUrl, UriKind.Absolute, out Uri uri))
                {
                    throw new Exception($"Invalid endpoint URL format: {endpointUrl}. The format should be: opc.tcp://hostname:port/path");
                }

                // Log more details about the URI
                UpdateStatus($"Parsed URI - Scheme: {uri.Scheme}, Host: {uri.Host}, Port: {uri.Port}");

                if (uri.Scheme != "opc.tcp")
                {
                    throw new Exception("Only opc.tcp:// URLs are supported for OPC UA connections.");
                }

                // Try simplified endpoint discovery with better error handling
                try
                {
                    // Select the endpoint
                    var selectedEndpoint = await SelectEndpoint(endpointUrl, securityMode, securityPolicy);

                    // Create the session
                    session = await Session.Create(
                        _config,
                        new ConfiguredEndpoint(null, selectedEndpoint, EndpointConfiguration.Create(_config)),
                        false,
                        false,
                        _config.ApplicationName,
                        30000,
                        new UserIdentity(new AnonymousIdentityToken()),
                        null);

                    // Initialize browsing
                    PopulateRootNode();
                }
                catch (Exception ex)
                {
                    // Handle internal exceptions more specifically
                    if (ex.Message.Contains("hostname"))
                    {
                        throw new Exception($"Hostname '{uri.Host}' could not be resolved. Please check if the server is running and the hostname is correct.");
                    }
                    else if (ex.Message.Contains("connection"))
                    {
                        throw new Exception($"Could not connect to {uri.Host}:{uri.Port}. Please check if the server is running and accessible.");
                    }
                    else
                    {
                        throw; // Re-throw other exceptions
                    }
                }
            }
            catch (Exception ex)
            {
                // Update UI with detailed error
                UpdateStatus($"Connection failed: {ex.Message}");
                throw;
            }
        }

        private async Task ConnectWithUserPassword(string endpointUrl, string username, string password, MessageSecurityMode securityMode, string securityPolicy)
        {
            UpdateStatus($"Connecting to {endpointUrl} with Username/Password authentication...");

            if (endpointUrl.Contains("localhost"))
            {
                string ipEndpoint = endpointUrl.Replace("localhost", "127.0.0.1");
                UpdateStatus($"Trying IP address instead: {ipEndpoint}");
                endpointUrl = ipEndpoint;
            }

            // Validate URI format first
            if (!Uri.TryCreate(endpointUrl, UriKind.Absolute, out Uri uri))
            {
                throw new Exception($"Invalid endpoint URL format: {endpointUrl}. The format should be: opc.tcp://hostname:port/path");
            }

            // Log more details about the URI
            UpdateStatus($"Parsed URI - Scheme: {uri.Scheme}, Host: {uri.Host}, Port: {uri.Port}");

            if (uri.Scheme != "opc.tcp")
            {
                throw new Exception("Only opc.tcp:// URLs are supported for OPC UA connections.");
            }

            // Select the endpoint
            var selectedEndpoint = await SelectEndpoint(endpointUrl, securityMode, securityPolicy);

            // Create the session with user credentials
            session = await Session.Create(
                _config,
                new ConfiguredEndpoint(null, selectedEndpoint, EndpointConfiguration.Create(_config)),
                false,
                false,
                _config.ApplicationName,
                30000,
                new UserIdentity(username, password),
                null);

            // Initialize browsing
            PopulateRootNode();
        }

        private async Task ConnectWithCertificate(string endpointUrl, MessageSecurityMode securityMode, string securityPolicy)
        {
            UpdateStatus($"Connecting to {endpointUrl} with Certificate authentication...");

            if (endpointUrl.Contains("localhost"))
            {
                string ipEndpoint = endpointUrl.Replace("localhost", "127.0.0.1");
                UpdateStatus($"Trying IP address instead: {ipEndpoint}");
                endpointUrl = ipEndpoint;
            }

            // Validate URI format first
            if (!Uri.TryCreate(endpointUrl, UriKind.Absolute, out Uri uri))
            {
                throw new Exception($"Invalid endpoint URL format: {endpointUrl}. The format should be: opc.tcp://hostname:port/path");
            }

            // Log more details about the URI
            UpdateStatus($"Parsed URI - Scheme: {uri.Scheme}, Host: {uri.Host}, Port: {uri.Port}");

            if (uri.Scheme != "opc.tcp")
            {
                throw new Exception("Only opc.tcp:// URLs are supported for OPC UA connections.");
            }

            // Get the client certificate from store
            X509Certificate2 clientCertificate = null;
            try
            {
                X509Store store = new X509Store("My", StoreLocation.CurrentUser);
                store.Open(OpenFlags.ReadOnly);
                X509Certificate2Collection certs = store.Certificates.Find(
                    X509FindType.FindBySubjectName,
                    _config.SecurityConfiguration.ApplicationCertificate.SubjectName,
                    false);
                store.Close();

                if (certs.Count > 0)
                {
                    clientCertificate = certs[0];
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error retrieving certificate: {ex.Message}");
            }

            if (clientCertificate == null)
            {
                throw new Exception("Client certificate not found. Please configure a valid certificate.");
            }

            // Select the endpoint
            var selectedEndpoint = await SelectEndpoint(endpointUrl, securityMode, securityPolicy);

            // Create the session with certificate
            session = await Session.Create(
                _config,
                new ConfiguredEndpoint(null, selectedEndpoint, EndpointConfiguration.Create(_config)),
                false,
                false,
                _config.ApplicationName,
                30000,
                new UserIdentity(clientCertificate),
                null);

            // Initialize browsing
            PopulateRootNode();
        }

        private void UpdateStatus(string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(UpdateStatus), message);
                return;
            }

            labelStatus.Text = message;
            System.Windows.Forms.Application.DoEvents();
        }
    }
}
