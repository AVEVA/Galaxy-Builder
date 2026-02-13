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
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Serialization;
using GalaxyUpdate;
using MQTTBrowser;
using MQTTnet;
using MQTTnet.Client;

using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;
using Opc.Ua.Gds;
using Opc.Ua.Server;
using Org.BouncyCastle.Asn1.Cmp;
using static System.ComponentModel.Design.ObjectSelectorEditor;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Session = Opc.Ua.Client.Session;
using Subscription = Opc.Ua.Client.Subscription;

namespace OPCUABrowser
{
    public partial class MainForm : Form, IAddToListBox
    {
        private string SnapshotFilePath = "node_snapshot.xml";
        private Session session;
        private IMqttClient mqttClient;
        private TemplateManager templateManager = new TemplateManager();

        private string value = string.Empty;
        private string currentTopic = string.Empty;

        private Opc.Ua.Client.Subscription subscription;
        private List<Opc.Ua.Client.MonitoredItem> monitoredItems = new List<Opc.Ua.Client.MonitoredItem>();

        private Dictionary<string, bool> IsSelectedMap = new Dictionary<string, bool>();
        private Dictionary<string, string> securityPolicies;
        // this store id and its child referece , so that json creation time no need to call opc ua server
        private Dictionary<string, ReferenceDescriptionCollection> idToReferenceMaping = new Dictionary<string, ReferenceDescriptionCollection>();

        private TemplateDiffResult diffResult;

        public MainForm()
        {
            InitializeComponent();
            InitializeSecuritySettings();
            InitializeTreeView();
            buttonConnect.Click += ButtonConnect_Click;
            treeViewNodes.CheckBoxes = true;
            InitializeListView();
            comboBox1.SelectedIndex = 2;
        }

        private void InitializeListView()
        {
            listViewMonitoredItems.View = View.Details;
            listViewMonitoredItems.Columns.Add("Display Name", 150);
            listViewMonitoredItems.Columns.Add("Node ID", 200);
            listViewMonitoredItems.Columns.Add("Value", 100);
            listViewMonitoredItems.Columns.Add("Timestamp", 150);

            // Check if a previous snapshot exists
            if (File.Exists(SnapshotFilePath))
            {
                //previousNodes = LoadNodeSnapshot();
                //lblStatus.Text = $"Previous snapshot contains {previousNodes?.Count ?? 0} nodes.";
                btnCompare.Enabled = true;
            }
            else
            {
                //lblStatus.Text = "No previous snapshot found.";
                btnCompare.Enabled = false;
            }

            var contextMenu = new ContextMenuStrip();
            contextMenu.Items.Add("Remove from Monitor List", null, RemoveFromMonitorList);

            // Assign context menu to ListView
            listViewMonitoredItems.ContextMenuStrip = contextMenu;

            // Handle right-click selection
            listViewMonitoredItems.MouseDown += ListViewMonitoredItems_MouseDown;

            listBox1.KeyDown += listBox1_KeyDown;
            var contextMenuOfList = new ContextMenuStrip();
            contextMenuOfList.Items.Add("Copy", null, (s, e) => CopySelectedListBoxItems());
            listBox1.ContextMenuStrip = contextMenuOfList;
        }

        private void listBox1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.C)
            {
                CopySelectedListBoxItems();
            }
        }

        private void CopySelectedListBoxItems()
        {
            if (listBox1.SelectedItems.Count == 0) return;

            var builder = new StringBuilder();
            foreach (var item in listBox1.SelectedItems)
            {
                builder.AppendLine(item.ToString());
            }

            Clipboard.SetText(builder.ToString());
        }

        private void ListViewMonitoredItems_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                var info = listViewMonitoredItems.HitTest(e.X, e.Y);
                if (info.Item != null)
                {
                    listViewMonitoredItems.FocusedItem = info.Item;
                    info.Item.Selected = true;
                }
            }
        }

        private void RemoveFromMonitorList(object sender, EventArgs e)
        {
            if (listViewMonitoredItems.SelectedItems.Count > 0)
            {
                var selectedItem = listViewMonitoredItems.SelectedItems[0];
                if (selectedItem.Tag is Opc.Ua.Client.MonitoredItem monitoredItem)
                {
                    // Remove the item from the subscription
                    subscription?.RemoveItem(monitoredItem);
                    subscription?.ApplyChanges();

                    // Optionally detach the event handler
                    monitoredItem.Notification -= OnDataChanged;
                }

                // Remove from ListView
                listViewMonitoredItems.Items.Remove(selectedItem);
            }
        }



        private void InitializeSecuritySettings()
        {
            securityPolicies = new Dictionary<string, string>
            {
                { "None", SecurityPolicies.None },
                { "Basic128Rsa15", SecurityPolicies.Basic128Rsa15 },
                { "Basic256", SecurityPolicies.Basic256 },
                { "Basic256Sha256", SecurityPolicies.Basic256Sha256 },
                { "Aes128_Sha256_RsaOaep", SecurityPolicies.Aes128_Sha256_RsaOaep },
                { "Aes256_Sha256_RsaPss", SecurityPolicies.Aes256_Sha256_RsaPss }
            };

            // Security Mode combo
            cmbSecurityMode.Items.Add(MessageSecurityMode.None);
            cmbSecurityMode.Items.Add(MessageSecurityMode.Sign);
            cmbSecurityMode.Items.Add(MessageSecurityMode.SignAndEncrypt);
            cmbSecurityMode.SelectedIndex = 0;

            // Security Policy combo
            foreach (var policy in securityPolicies)
            {
                cmbSecurityPolicy.Items.Add(policy.Key);
            }
            cmbSecurityPolicy.SelectedIndex = 0;

            // Authentication Type combo
            cmbAuthType.Items.Add("Anonymous");
            cmbAuthType.Items.Add("Username/Password");

            cmbAuthType.SelectedIndex = 0;

            // Event handlers for authentication type selection
            cmbAuthType.SelectedIndexChanged += (sender, e) =>
            {
                // Enable/disable credential fields based on authentication type
                opc_username.Enabled = opc_password.Enabled = (cmbAuthType.SelectedIndex == 1);

            };
        }


        private async void ButtonConnect_Click(object sender, EventArgs e)
        {
            btnConnect_Click(sender, e);
        }

        private async void PopulateRootNode()
        {
            // Start browsing from the Root Folder
            var rootFolderNode = session.NodeCache.Find(Opc.Ua.ObjectIds.ObjectsFolder);

            if (rootFolderNode == null)
            {
                MessageBox.Show("Cannot find ObjectsFolder on the server.");
                return;
            }



            var rootTreeNode = new TreeNode($"{rootFolderNode.DisplayName.Text} (NodeId: {rootFolderNode.NodeId})");
            rootTreeNode.Tag = rootFolderNode.NodeId;

            // Add it to the TreeView (on the UI thread)
            treeViewNodes.Nodes.Add(rootTreeNode);

            // Now do the recursive browse in the background
            await Task.Run(() =>
            {
                // Recursively populate the tree
                PopulateTreeNodeRecursive(session, (NodeId)rootFolderNode.NodeId, rootTreeNode);
            });

            // Optionally expand all so the user sees the structure
            treeViewNodes.ExpandAll();
            AddToListBox($"Browsing is completed");
        }

        //new code

        /// <summary>
        /// Recursively browses all child nodes of the specified NodeId, creating
        /// TreeNodes as we go, and adding them to the UI in real-time via Invoke.
        /// </summary>
        private void PopulateTreeNodeRecursive(Session session, NodeId parentNodeId, TreeNode parentTreeNode)
        {
            // Browse this parent node


            try
            {
                if (!session.Connected) return;
                session.Browse(
               null,
               null,
               parentNodeId,
               0u,
               BrowseDirection.Forward,
               ReferenceTypeIds.HierarchicalReferences,
               true,
               (uint)NodeClass.Object | (uint)NodeClass.Variable,
               out byte[] continuationPoint,
               out ReferenceDescriptionCollection references);
                idToReferenceMaping.Add(parentNodeId.ToString(), references);
                foreach (var reference in references)
                {
                    // Convert ExpandedNodeId -> NodeId
                    NodeId childNodeId = ExpandedNodeId.ToNodeId(reference.NodeId, session.NamespaceUris);
                    if (childNodeId == null) continue;

                    // Create a new TreeNode (text + NodeId)
                    var childText = $"{reference.DisplayName.Text} (NodeId: {childNodeId})";
                    var childTreeNode = new TreeNode(childText)
                    {
                        Tag = childNodeId
                    };

                    if (parentTreeNode == null)
                    {
                        // Handle null parentTreeNode
                        AddToListBox("Parent tree node is null");
                        return;
                    }

                    if (parentTreeNode.TreeView == null)
                    {
                        // Handle null TreeView
                        AddToListBox("TreeView is null");
                        // If TreeView is null but you still need to add the node, you can try:
                        parentTreeNode.Nodes.Add(childTreeNode);
                        return;
                    }

                    // If all objects are non-null, proceed with the operation
                    //parentTreeNode.TreeView.Invoke(new Action(() => { parentTreeNode.Nodes.Add(childTreeNode); }));
                    // Add it to the UI TreeView in real time
                    // Must use Invoke (or BeginInvoke) because we're on a background thread
                    parentTreeNode.TreeView.Invoke(new Action(() =>
                    {
                        parentTreeNode.Nodes.Add(childTreeNode);
                    }));

                    AddToListBox($"Browsing {reference.DisplayName.Text} with node id {childNodeId}");
                    // Recursively populate the child's children
                    PopulateTreeNodeRecursive(session, childNodeId, childTreeNode);
                }
            }
            catch (Exception ex)
            {
                AddToListBox($"{ex.Message}");
            }

            // For each child reference:

        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Clean up the session on form close
            session?.Close();
            session?.Dispose();
        }

        private async void GenarateJson_Click(object sender, EventArgs e)
        {
            ToggleGenerateJsonButton(false);
            UpdateStatusLabel("Generating JSON...");
            string login = OPCGalaxyLogin.Text;
            string password = OPCGalaxyPassword.Text;

            try
            {
                int value = int.Parse(comboBox1.SelectedItem.ToString());
                // await Task.Run(() => GenerateJson());
                //UpdateStatusLabel("JSON Generated Successfully!");
                await Task.Run(() => CreateGalaxyFromOPCUA.CreateGalaxy(this,
                    this.galaxyNameTB.Text,
                    login,
                    password,
                    this.platformTB.Text,
                    this.engineTB.Text,
                    this.providerTB.Text,
                    this.groupTB.Text,
                    value)
                   );
                //UpdateStatusLabel("JSON Generated Successfully!");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during JSON generation: {ex.Message}");
            }
            finally
            {
                ToggleGenerateJsonButton(true);
            }
        }

        private void ToggleGenerateJsonButton(bool isEnabled)
        {
            GenarateJson.Invoke((MethodInvoker)(() => GenarateJson.Enabled = isEnabled));
        }

        private void UpdateStatusLabel(string text)
        {
            labelStatus.Invoke((MethodInvoker)(() => labelStatus.Text = text));
        }

        private void GenerateJson()
        {
            templateManager = null;
            templateManager = new MQTTBrowser.TemplateManager();
            if (session == null)
                throw new InvalidOperationException("Not connected to server");

            var rootNode = session.NodeCache.Find(Opc.Ua.ObjectIds.ObjectsFolder);
            var references = BrowseReferences(ExpandedNodeId.ToNodeId(rootNode.NodeId, session.NamespaceUris));

            foreach (var reference in references)
            {
                if (IsSelectedMap.ContainsKey(reference.NodeId.ToString()) && IsSelectedMap[reference.NodeId.ToString()] == true)
                {
                    // if (IsSelectedMap[reference.NodeId.ToString()] == true)
                    {
                        var template = CreateTemplate(reference.DisplayName.Text);
                        var instance = CreateInstance(reference.DisplayName.Text, "");

                        templateManager.AddTemplate(this, reference.DisplayName.Text, template);
                        template.AddInstance(instance);

                        var childNodeId = ExpandedNodeId.ToNodeId(reference.NodeId, session.NamespaceUris);
                        BrowseNode(childNodeId, template, instance, 1);
                    }
                }
            }

            templateManager.RemoveDuplicates();
            // templateManager.SaveToJson(@"C:\\OPCUA.json");
        }

        private ReferenceDescriptionCollection BrowseReferences(NodeId nodeId)
        {
            if (idToReferenceMaping.ContainsKey(nodeId.ToString()))
            {
                return idToReferenceMaping[nodeId.ToString()];
            }
            ReferenceDescriptionCollection references;
            Byte[] continuationPoint;

            session.Browse(
                null,
                null,
                nodeId,
                0u,
                BrowseDirection.Forward,
                ReferenceTypeIds.HierarchicalReferences,
                true,
                (uint)NodeClass.Object | (uint)NodeClass.Variable,
                out continuationPoint,
                out references);

            return references;
        }

        private Template CreateTemplate(string name)
        {
            return new Template
            {
                Name = name,
                AppServerName = WonderwareNameHelper.SanitizeObjectName(name),
                Level = 1,
                ParentPath = ""
            };
        }

        private Instance CreateInstance(string name, string parentInstanceName)
        {
            return new Instance
            {
                Name = name,
                AppServerName = WonderwareNameHelper.SanitizeObjectName(name),
                MQTTTopic = name,
                ParentInstanceName = parentInstanceName
            };
        }

        private void BrowseNode(NodeId nodeId, Template parentTemplate, Instance parentInstance, int level)
        {
            var references = BrowseReferences(nodeId);
            var tasks = new List<Task>();
            var processedNodes = new HashSet<NodeId>();
            AddToListBox($"Node Name: {parentInstance.Name} Parent Name: {parentInstance.ParentInstanceName}");



            foreach (var reference in references)
            {
                if (IsSelectedMap.ContainsKey(reference.NodeId.ToString()) && IsSelectedMap[reference.NodeId.ToString()] == true)
                {
                    var childNodeId = ExpandedNodeId.ToNodeId(reference.NodeId, session.NamespaceUris);



                    if (!processedNodes.Add(childNodeId))
                        continue;

                    tasks.Add(Task.Run(() =>
                   {
                       var childNodeId = ExpandedNodeId.ToNodeId(reference.NodeId, session.NamespaceUris);
                       var childNode = session.NodeCache.Find(reference.NodeId) as Node;

                       if (childNode != null)
                       {
                           if (childNode is ObjectNode)
                           {
                               var template = FindOrCreateTemplate(childNodeId, reference.DisplayName.Text, parentTemplate, level);
                               var instance = CreateAndAddInstance(template, parentInstance, reference.DisplayName.Text);

                               template.AddInstance(instance);

                               // Recursively browse child nodes in parallel
                               BrowseNode(childNode.NodeId, template, instance, level + 1);
                           }
                           else if (childNode is VariableNode variableNode)
                           {
                               AddVariableToTemplate(parentTemplate, parentInstance, variableNode);
                           }
                       }
                   }));
                }
            }

            // Wait for all tasks to complete
            Task.WaitAll(tasks.ToArray());

        }

        private Template FindOrCreateTemplate(NodeId nodeId, string name, Template parentTemplate, int level)
        {
            Template template = null;
            if (templateManager.templates.ContainsKey(name))
                template = templateManager.templates[name];

            if (template == null)
            {
                template = new Template
                {
                    Name = name,
                    AppServerName = WonderwareNameHelper.SanitizeObjectName(name),
                    Level = level + 1,
                    ParentPath = $"{parentTemplate.Name}"
                };
                if (parentTemplate.ParentPath != "")
                    template.ParentPath = $"{parentTemplate.ParentPath}/{parentTemplate.Name}";
                templateManager.AddTemplate(this, name, template);
            }
            else
            {
                // template is exits in same name
                var references = BrowseReferences(nodeId);
                var processedNodes = new HashSet<NodeId>();
                List<string> veriables = new List<string>();
                foreach (var reference in references)
                {
                    var childNodeId = ExpandedNodeId.ToNodeId(reference.NodeId, session.NamespaceUris);
                    if (!processedNodes.Add(childNodeId))
                        continue;

                    var childNode = session.NodeCache.Find(reference.NodeId) as Node;
                    if (childNode is VariableNode variableNode)
                    {
                        var variableName = variableNode.DisplayName.Text;
                        veriables.Add(variableName);
                    }
                }

                if (!template.IsSameVariableAs(veriables))
                {
                    if (string.IsNullOrEmpty(template.DerivedTemplate))
                    {

                        template.Name = WonderwareNameHelper.SanitizeObjectName(template.ParentPath).Replace("/", "##") + "##" + template.Name;
                        template.AppServerName = WonderwareNameHelper.SanitizeObjectName(template.ParentPath).Replace("/", "##") + "##" + template.AppServerName;
                        template.DerivedTemplate = name;
                    }

                    template = new Template
                    {
                        Name = WonderwareNameHelper.SanitizeObjectName(parentTemplate.ParentPath).Replace("/", "##") + "##" + name,
                        AppServerName = WonderwareNameHelper.SanitizeObjectName(parentTemplate.ParentPath).Replace("/", "##") + "##" + WonderwareNameHelper.SanitizeObjectName(name),
                        Level = level + 1,
                        ParentPath = $"{parentTemplate.ParentPath}/{parentTemplate.Name}",
                        DerivedTemplate = name
                    };
                    templateManager.AddTemplate(this, template.Name, template);
                }

            }
            return template;
        }

        private Instance CreateAndAddInstance(Template template, Instance parentInstance, string name)
        {
            var instance = new Instance
            {
                Name = name,
                MQTTTopic = $"{parentInstance.MQTTTopic}/{name}",
            };

            instance.AppServerName = WonderwareNameHelper.SanitizeObjectName(instance.MQTTTopic.Replace("/", "##"));
            instance.ParentInstanceName = instance.AppServerName.Contains("##")
                ? instance.AppServerName.Substring(0, instance.AppServerName.LastIndexOf("##"))
                : "";

            template.AddInstance(instance);
            return instance;
        }

        private void AddVariableToTemplate(Template parentTemplate, Instance parentInstance, VariableNode variableNode)
        {
            var variableName = variableNode.DisplayName.Text;

            parentInstance.PropertyBag.TryAdd(variableName, variableNode.NodeId.ToString());



            if (string.IsNullOrEmpty(variableName) || parentTemplate.Variables.ContainsKey(variableName))
                return;

            var variable = new TemplateAttribute
            {
                Name = variableName,
                AppServerName = WonderwareNameHelper.SanitizeObjectName(variableName),
                DataType = session.NodeCache.Find(variableNode.DataType)?.DisplayName.Text ?? "Unknown"
            };

            parentTemplate.Variables.TryAdd(variableName, variable);
        }

        public void AddToListBox(string value)
        {
            listBox1.Invoke((MethodInvoker)(() =>
            {
                listBox1.Items.Add(value);

                // Scroll to the last item
                if (listBox1.Items.Count > 0)
                {
                    listBox1.TopIndex = listBox1.Items.Count - 1;
                }
            }));
        }



        private void InitializeTreeView()
        {
            treeViewNodes.NodeMouseClick += TreeView_NodeMouseClick;
            treeViewNodes.AfterCheck += TreeView_AfterCheck;
            treeViewNodes.ContextMenuStrip = new ContextMenuStrip();
            treeViewNodes.ContextMenuStrip.Items.Add("Add to Monitor List", null, AddToMonitorList);
            treeViewNodes.ContextMenuStrip.Items.Add("Select All", null, SelectALL);
            treeViewNodes.ContextMenuStrip.Items.Add("Unselect All", null, UnSelectALL);
        }

        private void TreeView_AfterCheck(object sender, TreeViewEventArgs e)
        {
            treeViewNodes.AfterCheck -= TreeView_AfterCheck;
            // Check if the node was unchecked
            if (!e.Node.Checked)
            {
                // Handle the uncheck event
                // MessageBox.Show($"Node '{e.Node.Text}' was unchecked.");
                UnSelectALL(sender, e);
            }

            treeViewNodes.AfterCheck += TreeView_AfterCheck;
        }

        private void TreeView_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            // Check if the right mouse button was clicked
            if (e.Button == MouseButtons.Right)
            {
                // Set the clicked node as the selected node
                treeViewNodes.SelectedNode = e.Node;
            }
        }

        private void SelectALL(object sender, EventArgs e)
        {
            if (treeViewNodes.SelectedNode != null)
            {
                treeViewNodes.BeginUpdate();
                CheckAllChildNodesIterative(treeViewNodes.SelectedNode, true);
                treeViewNodes.EndUpdate();
            }
        }

        private void UnSelectALL(object sender, EventArgs e)
        {
            treeViewNodes.AfterCheck -= TreeView_AfterCheck;
            if (treeViewNodes.SelectedNode != null)
            {
                treeViewNodes.BeginUpdate(); // Freeze TreeView rendering
                CheckAllChildNodesIterative(treeViewNodes.SelectedNode, false);
                treeViewNodes.EndUpdate();   // Resume rendering
            }
            treeViewNodes.AfterCheck += TreeView_AfterCheck;
        }

        private void CheckAllChildNodesIterative(TreeNode root, bool check)
        {
            Stack<TreeNode> stack = new Stack<TreeNode>();
            stack.Push(root);

            while (stack.Count > 0)
            {
                TreeNode node = stack.Pop();

                if (node.Checked != check)
                    node.Checked = check;

                IsSelectedMap[node.Tag.ToString()] = check;

                foreach (TreeNode child in node.Nodes)
                {
                    stack.Push(child);
                }
            }
        }

        private void AddToMonitorList(object sender, EventArgs e)
        {
            if (treeViewNodes.SelectedNode?.Tag is NodeId nodeId)
            {
                if (session == null || !session.Connected)
                {
                    MessageBox.Show("Session is not connected. Please connect to the OPC UA server first.",
                        "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Check if subscription already exists

                if (subscription == null)
                {
                    subscription = new Subscription(session.DefaultSubscription)
                    {
                        PublishingInterval = 1000 // Adjust as needed
                    };
                    session.AddSubscription(subscription);
                }

                // Create and add monitored item
                var monitoredItem = new Opc.Ua.Client.MonitoredItem(subscription.DefaultItem)
                {
                    DisplayName = treeViewNodes.SelectedNode.Text,
                    StartNodeId = nodeId,
                    AttributeId = Opc.Ua.Attributes.Value,
                    SamplingInterval = 1000 // 1 second sampling interval
                };

                monitoredItem.Notification += OnDataChanged;

                // Add item to subscription
                subscription.AddItem(monitoredItem);



                if (!subscription.Created)
                {
                    subscription.Create();
                }

                if (subscription.ChangesPending)
                {
                    subscription.ApplyChanges();
                }


                // Add item to ListView
                var listItem = new ListViewItem(new[]
            {
                    monitoredItem.DisplayName,
                    monitoredItem.StartNodeId.ToString(),
                    "Waiting...",
                    DateTime.Now.ToString()
                });
                listItem.Tag = monitoredItem;
                listViewMonitoredItems.Items.Add(listItem);
            }
        }

        private void OnDataChanged(Opc.Ua.Client.MonitoredItem item, MonitoredItemNotificationEventArgs e)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdateListView(item, e)));
            }
            else
            {
                UpdateListView(item, e);
            }
        }

        private void UpdateListView(Opc.Ua.Client.MonitoredItem item, MonitoredItemNotificationEventArgs e)
        {
            foreach (ListViewItem listItem in listViewMonitoredItems.Items)
            {
                if (listItem.Tag == item)
                {

                    var value = e.NotificationValue as MonitoredItemNotification;
                    listItem.SubItems[2].Text = value?.Value.ToString();
                }
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            string appPath = AppDomain.CurrentDomain.BaseDirectory;
            templateManager.SaveToJson(Path.Combine(appPath, "OPCUA.json"));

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

        private async void btnCompare_Click(object sender, EventArgs e)
        {
            try
            {
                if (session == null)
                {
                    MessageBox.Show("Please connect to an OPC UA server first.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                TemplateManager old_templateManager = null;
                string appPath = AppDomain.CurrentDomain.BaseDirectory;
                if (File.Exists(Path.Combine(appPath, "OPCUA.json")))
                {
                    string json = File.ReadAllText(Path.Combine(appPath, "OPCUA.json"));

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
                ViewTab.SelectedTab = tabPageChanges;
            }


        }

        private async void btnCreate_Click(object sender, EventArgs e)
        {
            try
            {
                btnCompare.Enabled = false;
                await Task.Run(() => GenerateJson());
                AddToListBox("JSON Generated Successfully!");

                btnCompare.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during JSON generation: {ex.Message}");
            }

        }

        private void ApplyChanges_Click(object sender, EventArgs e)
        {
            GalaxyChangeApplier.ApplyChanges(this, this.galaxyNameTB.Text, this.OPCGalaxyLogin.Text, this.OPCGalaxyPassword.Text, diffResult, this.providerTB.Text, this.groupTB.Text);
        }

        private void label13_Click(object sender, EventArgs e)
        {

        }
    }

}

