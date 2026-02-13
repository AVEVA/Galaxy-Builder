// <company="AVEVA Software, LLC">
// Copyright AVEVA Group Limited and its subsidiaries. All rights reserved.
// </copyright>
// ***********************************************************************
// THIS CODE AND INFORMATION ARE PROVIDED "AS IS" WITHOUT WARRANTY OF ANY
// KIND, EITHER EXPRESSED OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE
// IMPLIED WARRANTIES OF MERCHANTABILITY AND/OR FITNESS FOR A
// PARTICULAR PURPOSE.
// ***********************************************************************
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using MQTTBrowser;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Formatter;
using GalaxyUpdate;
using System.Globalization;

namespace OPCUABrowser
{
    public partial class MQTTUserControl : UserControl, IAddToListBox
    {
        private IMqttClient mqttClient;
        private TemplateManager templateManager = new TemplateManager();
        private TemplateDiffResult diffResult;

        public MQTTUserControl()
        {
            InitializeComponent();
            InitializeTreeView();
            InitializeListView();
            cbAreaLevel.SelectedIndex = 2;
        }

        private void InitializeListView()
        {
            MQTTListView.View = View.Details;
            MQTTListView.Columns.Add("Topic Name", 350);
            MQTTListView.Columns.Add("Value", 100);
            MQTTListView.Columns.Add("Timestamp", 150);
        }

        private async void ConnectToMQTT(object sender, EventArgs e)
        {
            var factory = new MqttFactory();
            mqttClient = factory.CreateMqttClient();

            // Get connection info from UI
            string fullAddress = tbMqttURL.Text?.Trim();       // e.g., "broker.example.com:1883" or "broker.example.com:8883"
            string username = tbUserName.Text?.Trim();
            string password = tbPassword.Text?.Trim();
            bool useTls = cbUseTls.Checked;                    // Checkbox for TLS

            string host = fullAddress;
            int port = useTls ? 8883 : 1883;

            // Parse host and port if included
            if (fullAddress.Contains(":"))
            {
                var parts = fullAddress.Split(':');
                host = parts[0];
                int.TryParse(parts[1], out port);
            }

            // Build the TCP channel options with TLS if enabled
            var channelOptions = new MqttClientTcpOptions
            {
                Server = host,
                Port = port,
                TlsOptions = useTls
                    ? new MqttClientTlsOptions
                    {
                        UseTls = true,
                        AllowUntrustedCertificates = true,           
                        IgnoreCertificateChainErrors = true,       
                        IgnoreCertificateRevocationErrors = true,    
                        CertificateValidationHandler = context =>
                        {
                            AddToListBox(">> TLS Certificate Subject : " + context.Certificate?.Subject);
                            AddToListBox(">> TLS Certificate Issuer  : " + context.Certificate?.Issuer);
                            AddToListBox(">> TLS Policy Errors       : " + context.SslPolicyErrors);

                            // Accept all certs (for dev only)
                            return true;
                        }
                    }
                    : null
            };

            // Build the full client options
            var options = new MqttClientOptions
            {
                ClientId = "WinFormsClient_" + Guid.NewGuid().ToString("N").Substring(0, 6),
                ProtocolVersion = MqttProtocolVersion.V311,
                CleanSession = true,
                ChannelOptions = channelOptions
            };

            // Add credentials if provided
            if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
            {
                options.Credentials = new MqttClientCredentials(username, Encoding.UTF8.GetBytes(password));
            }

            // Connect
            try
            {
                await mqttClient.ConnectAsync(options).ConfigureAwait(false);
                AddToListBox("✅ Connected to broker");
                await FetchAndInitializeTreeAsync().ConfigureAwait(false);
                MQTTListBox.Invoke((MethodInvoker)(() =>
                {
                    treeView1.Nodes[0].Text = fullAddress;
                }));
            }
            catch (Exception ex)
            {
                AddToListBox("❌ Connection failed: " + ex.Message);
            }

        }

        public async Task FetchAndInitializeTreeAsync()
        {
            // Parse tbTopic by lines into a distinct list. Fallback to "#" if empty.
            var rawTopics = tbTopic.Text?.Trim();
            var topics = string.IsNullOrWhiteSpace(rawTopics)
                ? new List<string> { "#" }
                : rawTopics
                    .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(line => line.Trim())
                    .Where(line => !string.IsNullOrWhiteSpace(line))
                    .Distinct(StringComparer.Ordinal)
                    .ToList();

            // Build filters for all topics
            var filters = topics
                .Select(t => new MqttTopicFilterBuilder().WithTopic(t).Build())
                .ToList();

            // Build subscribe options with all filters
            var subscribeOptionsBuilder = new MqttClientSubscribeOptionsBuilder();
            foreach (var filter in filters)
            {
                subscribeOptionsBuilder.WithTopicFilter(filter);
            }
            var subscribeOptions = subscribeOptionsBuilder.Build();
            await mqttClient.SubscribeAsync(subscribeOptions).ConfigureAwait(false);

            mqttClient.ApplicationMessageReceivedAsync += e =>
            {
                var topic = e.ApplicationMessage.Topic;

                if (e.ApplicationMessage.Payload != null)
                {
                    string payload = Encoding.UTF8.GetString(e.ApplicationMessage.Payload);
                    AddValueWithClientsSafe(topic, payload);
                }
                string dataType = "String";
                if (e.ApplicationMessage.Payload != null)
                    dataType = GetDataType(Encoding.UTF8.GetString(e.ApplicationMessage.Payload));
                AddTopicWithClientsSafe(topic, dataType);

                return Task.CompletedTask;
            };
        }

        private void AddValueWithClientsSafe(string topic, string value)
        {
            // Check if we are already on the UI thread
            if (InvokeRequired)
            {
                // Use Invoke to marshal the call to the UI thread
                Invoke(new Action(() => UpdateListView(topic, value)));
            }
            else
            {
                // Direct call if already on UI thread
                UpdateListView(topic, value);
            }
        }

        private void UpdateListView(String topic, string value)
        {
            foreach (ListViewItem listItem in MQTTListView.Items)
            {
                if ((string)listItem.Tag == topic)
                {
                    listItem.SubItems[1].Text = value?.ToString();
                }
            }
        }

        private void AddTopicWithClientsSafe(string topic, string dataType)
        {
            if (treeView1 == null)
            {
                throw new InvalidOperationException("TreeView control is not initialized.");
            }

            // Check if we're on the UI thread
            if (treeView1.InvokeRequired)
            {
                try
                {
                    // Use Invoke to marshal the call to the UI thread
                    treeView1.Invoke(new Action(() => AddTopicWithClients(topic, dataType)));
                }
                catch (ObjectDisposedException)
                {
                    // Handle cases where the control is disposed
                    AddToListBox("The TreeView control has been disposed.");
                }
            }
            else
            {
                // Direct call if already on the UI thread
                AddTopicWithClients(topic, dataType);
            }
        }

        private void AddTopicWithClients(string topic, string dataType)
        {
            TreeNode rootNode = GetRootNode();

            TreeNode currentNode = rootNode;
            string currentTopicPath = string.Empty;
            string[] topicParts = topic.Split('/');

            // Index i      Level      S95 Name         Part                        Part                
            // 0             1         Enterprise       Enterprise B                Enterprise A
            // 1             2         Site             Site1                       Dallas
            // 2             3         Area             fillerproduction            Line 1
            // 3             4         Line             fillingline01               BatchHouse
            // 4             5         Cell             filler                      Silo02
            // 5             6         Equipment        rate                        edge
            // 6             7         Function         instant                     level_transmitter_ma

            for (int i = 0; i < topicParts.Length; i++)
            {
                // Create a tree node for each part of the topic
                var part = topicParts[i];
                currentTopicPath = string.IsNullOrEmpty(currentTopicPath) ? part : $"{currentTopicPath}/{part}";
                currentNode = GetOrCreateChildNode(currentNode, part);

                // Create a template for each part before the last part, which is the attribute.
                if (i < topicParts.Length - 1)
                {
                    var level = i + 1;                      // Level starts at 1 for the first part
                    var templateName = topicParts[i];       // Template name is the same as the part name
                    var parentTopic = string.Empty;

                    if (i >= 1)                             // The first part (Enterprise) does not have a parent topic, so we start from level 2
                    {
                        // Take the topic parts up to the current level to form the parent topic
                        parentTopic = string.Join("/", topicParts.Take(i));
                    }

                    if (i < topicParts.Length - 2)
                    {
                        if (currentNode.Tag == null)
                        {
                            // This node has not been processed to create template, we create template for it.
                            // Otherwise, it means this node has been processed as part of a previous topic, we can skip creating template for it.
                            // Parts before the last two, create templates without attribute.
                            var template = CreateTemplateAndAttribute(templateName, null, dataType, level, parentTopic);
                            currentNode.Tag = template;     // Tag the TreeNode with the template object so we can select it to export later.
                            var subTopic = string.Join("/", topicParts.Take(level));
                            AddTemplateInstance2(template, templateName, subTopic);
                        }
                    }
                    else if (i == topicParts.Length - 2)
                    {
                        // Only if the topic has at least 2 parts.
                        // Handle the last two parts differently to create template with attribute.
                        var attributeName = topicParts[^1];
                        var template = CreateTemplateAndAttribute(templateName, attributeName, dataType, level, parentTopic);
                        currentNode.Tag = template;
                        AddTemplateInstance(template, templateName, topic);
                    }
                }
                else
                {
                    // This is the attribute, so we don't create template for it.
                    currentNode.Tag = topic;
                }
            }

            rootNode.Expand();
        }

        private Template CreateTemplateAndAttribute(string templateName, string templateAttributeName, string dataType, int level, string parentTopic)
        {
            return AddOrUpdateTemplate(templateName, templateAttributeName, dataType, level, parentTopic);
        }

        private TreeNode GetRootNode()
        {
            return treeView1.Nodes[0];
        }

        private Template AddOrUpdateTemplate(string templateName, string templateAttributeName, string dataType, int level, string parentTopic)
        {
            Template template = templateManager.FindTemplateByFqn(templateName, parentTopic);

            if (template == null)
            {
                template = CreateTemplate(templateName, templateAttributeName, dataType, level, parentTopic);

                if (templateManager.templates.ContainsKey(template.AppServerName))
                { 
                    if (!string.IsNullOrWhiteSpace(template.ParentPath))
                    {
                        var templateKey = templateName;
                  
                        // Walk backward through the parent path to create a unique key
                        var pathParts = template.ParentPath.Split('/');
                        
                        foreach (var part in pathParts.Reverse())
                        {
                            var sanitizedPart = WonderwareNameHelper.SanitizeObjectName(part);
                            templateKey = string.Concat(sanitizedPart, "_", templateKey);

                            // AppServer template names have a maximum length of 32 characters.
                            // The name will also have a $ prefix when used as a template, so we need to reserve one character for that.
                            if (templateKey.Length <= 31)
                            {
                                if (!templateManager.templates.ContainsKey(templateKey))
                                {
                                    break;
                                }
                            }
                            else
                            {
                                var found = false;

                                // Take the first 28 characters of the base name to leave room for a suffix
                                var baseName = templateKey[..28];

                                // Turn the last three characters into a number like 001, 002, 003
                                for (int suffix = 1; suffix <= 999; suffix++)
                                {
                                    // Format number in 001, 002, 003 format and append to the base name to create a new template key
                                    templateKey = baseName + suffix.ToString("D3", CultureInfo.InvariantCulture);
                                    if (!templateManager.templates.ContainsKey(templateKey))
                                    {
                                        found = true;
                                        break;
                                    }
                                }

                                if (found)
                                {
                                    break;
                                }
                            }
                        }

                        template.AppServerName = templateKey;
                    }
                }

                templateManager.AddTemplate(this, template.AppServerName, template);
            }
            else
            {
                UpdateTemplateAttributes(template, templateAttributeName, dataType);
            }

            //AddTemplateInstance(template, templateName, topic);
            return template;
        }

        private Template CreateTemplate(string templateName, string templateAttributeName, string dataType, int level, string parentTopic)
        {
            var template = new Template
            {
                Name = templateName,
                AppServerName = WonderwareNameHelper.SanitizeObjectName(templateName),
                Level = level,
                ParentPath = parentTopic
            };

            if (!string.IsNullOrEmpty(templateAttributeName))
            {
                template.IsEquipment = true;
                var templateAttribute = new TemplateAttribute
                {
                    Name = templateAttributeName,
                    AppServerName = WonderwareNameHelper.SanitizeObjectName(templateAttributeName),
                    DataType = dataType
                };

                AddToListBox($"Created attribute {templateAttribute.Name}");
                template.Variables.TryAdd(templateAttributeName, templateAttribute);
            }

            return template;
        }

        private void UpdateTemplateAttributes(Template template, string templateAttributeName, string dataType)
        {
            if (string.IsNullOrEmpty(templateAttributeName))
                return;
            if (!template.Variables.ContainsKey(templateAttributeName))
            {
                var templateAttribute = new TemplateAttribute
                {
                    Name = templateAttributeName,
                    AppServerName = WonderwareNameHelper.SanitizeObjectName(templateAttributeName),
                    DataType = dataType
                };
                AddToListBox($"Attrbute is created: Name {templateAttribute.Name}");
                template.Variables.TryAdd(templateAttributeName, templateAttribute);
            }
        }

        private void AddTemplateInstance(Template template, string templateName, string topic)
        {
            var instance = new Instance
            {
                Name = templateName
            };

            if (topic.LastIndexOf('/') != -1)
            {
                instance.AppServerName = WonderwareNameHelper.SanitizeObjectName(topic.Substring(0, topic.LastIndexOf('/')).Replace("/", "##"));
                instance.MQTTTopic = topic.Substring(0, topic.LastIndexOf('/'));
            }
            else
            {
                instance.AppServerName = WonderwareNameHelper.SanitizeObjectName(templateName);
                instance.MQTTTopic = topic;
            }


            var index = instance.AppServerName.LastIndexOf("##");
            if (index != -1)
            {
                instance.ParentInstanceName = instance.AppServerName.Substring(0, index);
            }
            template.AddInstance(instance);
        }

        private void AddTemplateInstance2(Template template, string templateName, string topic)
        {
            var instance = new Instance
            {
                Name = templateName,
                MQTTTopic = topic,
                AppServerName = WonderwareNameHelper.SanitizeObjectName(topic.Replace("/", "##"))
            };

            var index = instance.AppServerName.LastIndexOf("##");
            if (index != -1)
            {
                instance.ParentInstanceName = instance.AppServerName.Substring(0, index);
            }
            template.AddInstance(instance);
        }

        private TreeNode GetOrCreateChildNode(TreeNode parentNode, string part)
        {
            TreeNode foundNode = null;

            foreach (TreeNode child in parentNode.Nodes)
            {
                if (child.Text == part)
                {
                    foundNode = child;
                    break;
                }
            }

            if (foundNode == null)
            {
                foundNode = new TreeNode(part);
                parentNode.Nodes.Add(foundNode);
            }

            return foundNode;
        }

        public void AddToListBox(string value)
        {
            MQTTListBox.Invoke((MethodInvoker)(() =>
            {
                MQTTListBox.Items.Add(value);

                // Scroll to the last item
                if (MQTTListBox.Items.Count > 0)
                {
                    MQTTListBox.TopIndex = MQTTListBox.Items.Count - 1;
                }
            }));
        }

        private void InitializeTreeView()
        {
            // Set properties for TreeView (optional)
            treeView1.Nodes.Clear();
            treeView1.LabelEdit = true;
            //treeView1.AfterLabelEdit += TreeView1_AfterLabelEdit;

            // Enable checkboxes
            treeView1.CheckBoxes = true;

            treeView1.NodeMouseClick += TreeView_NodeMouseClick;
            treeView1.AfterCheck += TreeView_AfterCheck;

            // Add root node for topics
            TreeNode topicsNode = new TreeNode("MQTT Topics");
            treeView1.Nodes.Add(topicsNode);

            treeView1.ContextMenuStrip = new ContextMenuStrip();
            treeView1.ContextMenuStrip.Items.Add("Add to Monitor List", null, AddToMonitorList);
            treeView1.ContextMenuStrip.Items.Add("Select All", null, SelectALL);
            treeView1.ContextMenuStrip.Items.Add("Unselect All", null, UnSelectALL);
        }

        private void TreeView_AfterCheck(object sender, TreeViewEventArgs e)
        {
            treeView1.AfterCheck -= TreeView_AfterCheck;
            // Check if the node was unchecked
            if (!e.Node.Checked)
            {
                // Handle the uncheck event
                // MessageBox.Show($"Node '{e.Node.Text}' was unchecked.");
                UnSelectALL(sender, e);
            }

            treeView1.AfterCheck += TreeView_AfterCheck;
        }

        private void TreeView_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            // Check if the right mouse button was clicked
            if (e.Button == MouseButtons.Right)
            {
                // Set the clicked node as the selected node
                treeView1.SelectedNode = e.Node;
            }
        }

        private void SelectALL(object sender, EventArgs e)
        {
            if (treeView1.SelectedNode != null)
            {
                CheckAllChildNodes(treeView1.SelectedNode, true);
            }
        }

        private void UnSelectALL(object sender, EventArgs e)
        {
            if (treeView1.SelectedNode != null)
            {
                CheckAllChildNodes(treeView1.SelectedNode, false);
            }
        }

        private void CheckAllChildNodes(TreeNode parent, bool check)
        {
            parent.Checked = check;
            foreach (TreeNode child in parent.Nodes)
            {
                CheckAllChildNodes(child, check);
            }
        }

        private void AddToMonitorList(object sender, EventArgs e)
        {
            if (treeView1.SelectedNode != null)
            {
                var topic = treeView1.SelectedNode.Tag as string;
                if (!string.IsNullOrWhiteSpace(topic))
                {
                    var listItem = new ListViewItem(new[]
                    {
                        topic,
                        "Waiting...",
                        DateTime.Now.ToString()
                    });
                    listItem.Tag = topic;
                    MQTTListView.Items.Add(listItem);
                }
            }
        }
        static string GetDataType(string value)
        {
            // Check for integer
            if (int.TryParse(value, out _))
                return "Integer";

            // Check for double
            if (double.TryParse(value, out _))
                return "Double";

            // Check for DateTime
            if (DateTime.TryParse(value, out _))
                return "DateTime";

            // Check for boolean
            if (bool.TryParse(value, out _))
                return "Boolean";

            // If no match, it's considered a string
            return "String";
        }

        private async void GenerateGalaxy(object sender, EventArgs e)
        {
            ToggleGenerateJsonButton(false);
            try
            {
                // Get all values on the UI thread first
                string galaxyName = this.galaxyNameTB.Text;
                string galaxyLogin = this.MQTTGalaxyLogin.Text;
                if (string.IsNullOrEmpty(galaxyLogin))
                    galaxyLogin = "";
                string galaxyPassword = this.MQTTGalaxyPassword.Text;
                if (string.IsNullOrEmpty(galaxyPassword))
                    galaxyPassword = "";
                string platform = this.platformTB.Text;
                string engine = this.engineTB.Text;
                string provider = this.providerTB.Text;
                string group = this.groupTB.Text;
                int comboValue = int.Parse(cbAreaLevel.SelectedItem.ToString());

                // Then pass them to the background task
                await Task.Run(() => CreateGalaxyFromMQTT.CreateGalaxy(this,
                    galaxyName,
                    galaxyLogin,
                    galaxyPassword,
                    platform,
                    engine,
                    provider,
                    group,
                    comboValue
                ));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during galaxy generation: {ex.Message}");
            }
            finally
            {
                ToggleGenerateJsonButton(true);
            }
        }

        private void ToggleGenerateJsonButton(bool isEnabled)
        {
            btnGenerateGalaxy.Invoke((MethodInvoker)(() => btnGenerateGalaxy.Enabled = isEnabled));
        }

        public void DisplayTemplates(TemplateManager templateManager)
        {
            foreach (var entry in templateManager.templates)
            {
                //var value = $"Key: {entry.Key}, Template Name: {entry.Value.Name}, Level: {entry.Value.Level}";
                var value = $"{entry.Value.Level} {entry.Value.Name} {entry.Value.ParentPath}";
                MQTTListBox.Items.Add(value);
            }
        }

        private void ParentForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Perform cleanup
            if (mqttClient != null && mqttClient.IsConnected)
            {
                mqttClient.DisconnectAsync().Wait();
                mqttClient.Dispose();
            }
            AddToListBox("MQTT connection cleaned up.");
        }

        private void btnCreate_Click(object sender, EventArgs e)
        {
            try
            {
                btnCompare.Enabled = false;
                GenerateJson();
                AddToListBox("JSON Generated Successfully!");

                btnCompare.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during JSON generation: {ex.Message}");
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            GenerateJson();
        }

        private void GenerateJson()
        {
            try
            {
                TemplateManager exportedTemplateManager;
                var selectedTemplates = GetSelectedTemplates();
                if (selectedTemplates.Count == 0)
                {
                    // Export all templates if none are selected
                    exportedTemplateManager = templateManager;
                }
                else
                {
                    exportedTemplateManager = new TemplateManager();
                    foreach (var template in selectedTemplates)
                    {
                        exportedTemplateManager.templates[template.AppServerName] = template;
                    }
                }
                exportedTemplateManager.RemoveDuplicates();
                DisplayTemplates(exportedTemplateManager);
                string appPath = AppDomain.CurrentDomain.BaseDirectory;
                exportedTemplateManager.SaveToJson(Path.Combine(appPath, "MQTT.json"));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during JSON generation: {ex.Message}");
            }
        }

        private async void btnCompare_Click(object sender, EventArgs e)
        {
            try
            {
                TemplateManager old_templateManager = null;
                string appPath = AppDomain.CurrentDomain.BaseDirectory;
                var path = Path.Combine(appPath, "MQTT.json");
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);

                    // Deserialize the JSON string into a Person object
                    old_templateManager = JsonSerializer.Deserialize<TemplateManager>(json);
                }



                if (old_templateManager == null)
                {
                    MessageBox.Show("No previous snapshot found. Please create a snapshot first.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                //lblStatus.Text = "Comparing with previous snapshot...";
                //progressBar.Visible = true;
                //btnCreateSnapshot.Enabled = false;
                btnCompare.Enabled = false;
                btnUpdate.Enabled = false;
                Application.DoEvents();

                await Task.Run(() =>
                {
                    diffResult = TemplateManagerComparer.Compare(old_templateManager, templateManager);

                    if (treeViewDiff.InvokeRequired)
                    {
                        treeViewDiff.Invoke(new Action(() =>
                        {
                            DisplayDiffResult(treeViewDiff, diffResult);
                        }));
                    }
                    else
                    {
                        DisplayDiffResult(treeViewDiff, diffResult);
                    }
                });



                // Update the summary label
                // lblSummary.Text = $"Results: {newNodes.Count} new nodes, {deletedNodes.Count} deleted nodes, {changedNodes.Count} changed nodes.";

                // Enable update snapshot button
                btnUpdate.Enabled = true;

                //lblStatus.Text = "Comparison completed.";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error comparing snapshots: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                //lblStatus.Text = "Comparison failed.";
            }
            finally
            {
                // progressBar.Visible = false;
                // btnCreateSnapshot.Enabled = true;
                btnCompare.Enabled = true;
            }
        }

        public void DisplayDiffResult(System.Windows.Forms.TreeView treeView, TemplateDiffResult diffResult)
        {
            treeView.Nodes.Clear();

            var root = treeView.Nodes.Add("Template Comparison Result");

            // Added Templates
            var addedNode = root.Nodes.Add("Added Templates");
            foreach (var key in diffResult.AddedTemplateKeys)
                addedNode.Nodes.Add(key.Name);

            // Removed Templates
            var removedNode = root.Nodes.Add("Removed Templates");
            foreach (var key in diffResult.RemovedTemplateKeys)
                removedNode.Nodes.Add(key.Name);

            // Modified Templates
            var modifiedNode = root.Nodes.Add("Modified Templates");
            foreach (var modTemplate in diffResult.ModifiedTemplates)
            {
                var templateNode = modifiedNode.Nodes.Add($"Template: {modTemplate.TemplateKey}");

                // Variables
                var varNode = templateNode.Nodes.Add("Attribute");
                if (modTemplate.AddedVariables.Any())
                {
                    var addVarNode = varNode.Nodes.Add("Added Attribute");
                    foreach (var v in modTemplate.AddedVariables)
                        addVarNode.Nodes.Add(v);
                }

                if (modTemplate.RemovedVariables.Any())
                {
                    var remVarNode = varNode.Nodes.Add("Removed Attribute");
                    foreach (var v in modTemplate.RemovedVariables)
                        remVarNode.Nodes.Add(v);
                }

                // Instances
                var instNode = templateNode.Nodes.Add("Instances");

                if (modTemplate.AddedInstances.Any())
                {
                    var addInstNode = instNode.Nodes.Add("Added Instances");
                    foreach (var inst in modTemplate.AddedInstances)
                        addInstNode.Nodes.Add(inst.Name);
                }

                if (modTemplate.RemovedInstance.Any())
                {
                    var remInstNode = instNode.Nodes.Add("Removed Instances");
                    foreach (var name in modTemplate.RemovedInstance)
                        remInstNode.Nodes.Add(name.Name);
                }

                if (modTemplate.ModifiedInstances.Any())
                {
                    var modInstNode = instNode.Nodes.Add("Modified Instances");
                    foreach (var instChange in modTemplate.ModifiedInstances)
                    {
                        var instNode2 = modInstNode.Nodes.Add($"Instance: {instChange.InstanceName}");
                        var pbDiff = instChange.PropertyBagDiff;

                        if (pbDiff.AddedAttribute.Any())
                        {
                            var addedPB = instNode2.Nodes.Add("Added Attribute");
                            foreach (var key in pbDiff.AddedAttribute)
                                addedPB.Nodes.Add(key);
                        }

                        if (pbDiff.RemovedAttribute.Any())
                        {
                            var removedPB = instNode2.Nodes.Add("Removed Attribute");
                            foreach (var key in pbDiff.RemovedAttribute)
                                removedPB.Nodes.Add(key);
                        }

                        if (pbDiff.ModifiedAttribute.Any())
                        {
                            var modifiedPB = instNode2.Nodes.Add("Modified Attribute");
                            foreach (var item in pbDiff.ModifiedAttribute)
                                modifiedPB.Nodes.Add($"{item.Key}: '{item.OldValue}' → '{item.NewValue}'");
                        }
                    }
                }
            }

            treeView.ExpandAll();
        }

        private void ApplyChanges_Click(object sender, EventArgs e)
        {
            GalaxyChangeApplier.ApplyChanges(this, this.galaxyNameTB.Text, this.MQTTGalaxyLogin.Text, this.MQTTGalaxyPassword.Text, diffResult, this.providerTB.Text, this.groupTB.Text);
        }

        private IList<TreeNode> GetCheckedTreeNodes()
        {
            var rootNode = GetRootNode();   // "MQTT Topics" root node is not considered
            var result = new List<TreeNode>();
            foreach (TreeNode node in rootNode.Nodes)
            {
                CollectChecked(node, result);
            }
            return result;
        }

        private static void CollectChecked(TreeNode node, IList<TreeNode> result)
        {
            if (node.Checked)
                result.Add(node);

            foreach (TreeNode child in node.Nodes)
                CollectChecked(child, result);
        }

        private IList<Template> GetSelectedTemplates()
        {
            var selectedTemplates = new List<Template>();
            var checkedNodes = GetCheckedTreeNodes();
            foreach (var node in checkedNodes)
            {
                var template = node.Tag as Template;
                if (template != null)
                {
                    selectedTemplates.Add(template);
                }
            }
            return selectedTemplates;
        }
    }
}
