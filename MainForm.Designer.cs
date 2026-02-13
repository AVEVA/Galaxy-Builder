namespace OPCUABrowser
{
    partial class MainForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            buttonConnect = new System.Windows.Forms.Button();
            treeViewNodes = new System.Windows.Forms.TreeView();
            labelValue = new System.Windows.Forms.Label();
            GenarateJson = new System.Windows.Forms.Button();
            listBox1 = new System.Windows.Forms.ListBox();
            labelStatus = new System.Windows.Forms.Label();
            tabControl1 = new System.Windows.Forms.TabControl();
            tabPage1 = new System.Windows.Forms.TabPage();
            label13 = new System.Windows.Forms.Label();
            label12 = new System.Windows.Forms.Label();
            OPCGalaxyPassword = new System.Windows.Forms.TextBox();
            OPCGalaxyLogin = new System.Windows.Forms.TextBox();
            comboBox1 = new System.Windows.Forms.ComboBox();
            label1 = new System.Windows.Forms.Label();
            ApplyChanges = new System.Windows.Forms.Button();
            ViewTab = new System.Windows.Forms.TabControl();
            tabPageValue = new System.Windows.Forms.TabPage();
            listViewMonitoredItems = new System.Windows.Forms.ListView();
            tabPageChanges = new System.Windows.Forms.TabPage();
            treeViewDiff = new System.Windows.Forms.TreeView();
            btnCreate = new System.Windows.Forms.Button();
            btnUpdate = new System.Windows.Forms.Button();
            btnCompare = new System.Windows.Forms.Button();
            cmbSecurityPolicy = new System.Windows.Forms.ComboBox();
            label6 = new System.Windows.Forms.Label();
            cmbSecurityMode = new System.Windows.Forms.ComboBox();
            label5 = new System.Windows.Forms.Label();
            cmbAuthType = new System.Windows.Forms.ComboBox();
            label4 = new System.Windows.Forms.Label();
            label11 = new System.Windows.Forms.Label();
            groupTB = new System.Windows.Forms.TextBox();
            label10 = new System.Windows.Forms.Label();
            providerTB = new System.Windows.Forms.TextBox();
            label9 = new System.Windows.Forms.Label();
            engineTB = new System.Windows.Forms.TextBox();
            label8 = new System.Windows.Forms.Label();
            platformTB = new System.Windows.Forms.TextBox();
            label7 = new System.Windows.Forms.Label();
            galaxyNameTB = new System.Windows.Forms.TextBox();
            opc_password = new System.Windows.Forms.TextBox();
            label3 = new System.Windows.Forms.Label();
            opc_username = new System.Windows.Forms.TextBox();
            label2 = new System.Windows.Forms.Label();
            OPCUA_URL_TXT = new System.Windows.Forms.Label();
            opcurl = new System.Windows.Forms.TextBox();
            tabPage3 = new System.Windows.Forms.TabPage();
            mqttUserControl1 = new MQTTUserControl();
            tabControl1.SuspendLayout();
            tabPage1.SuspendLayout();
            ViewTab.SuspendLayout();
            tabPageValue.SuspendLayout();
            tabPageChanges.SuspendLayout();
            tabPage3.SuspendLayout();
            SuspendLayout();
            // 
            // buttonConnect
            // 
            buttonConnect.Location = new System.Drawing.Point(302, 120);
            buttonConnect.Name = "buttonConnect";
            buttonConnect.Size = new System.Drawing.Size(121, 24);
            buttonConnect.TabIndex = 0;
            buttonConnect.Text = "Connect";
            buttonConnect.UseVisualStyleBackColor = true;
            // 
            // treeViewNodes
            // 
            treeViewNodes.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
            treeViewNodes.Location = new System.Drawing.Point(35, 164);
            treeViewNodes.Name = "treeViewNodes";
            treeViewNodes.Size = new System.Drawing.Size(358, 329);
            treeViewNodes.TabIndex = 1;
            // 
            // labelValue
            // 
            labelValue.AutoSize = true;
            labelValue.Location = new System.Drawing.Point(1181, 28);
            labelValue.Name = "labelValue";
            labelValue.Size = new System.Drawing.Size(0, 15);
            labelValue.TabIndex = 3;
            // 
            // GenarateJson
            // 
            GenarateJson.Location = new System.Drawing.Point(1159, 97);
            GenarateJson.Name = "GenarateJson";
            GenarateJson.Size = new System.Drawing.Size(144, 37);
            GenarateJson.TabIndex = 4;
            GenarateJson.Text = "Generate Galaxy";
            GenarateJson.UseVisualStyleBackColor = true;
            GenarateJson.Click += GenarateJson_Click;
            // 
            // listBox1
            // 
            listBox1.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            listBox1.FormattingEnabled = true;
            listBox1.ItemHeight = 15;
            listBox1.Location = new System.Drawing.Point(396, 339);
            listBox1.Name = "listBox1";
            listBox1.SelectionMode = System.Windows.Forms.SelectionMode.MultiExtended;
            listBox1.Size = new System.Drawing.Size(925, 154);
            listBox1.TabIndex = 5;
            // 
            // labelStatus
            // 
            labelStatus.AutoSize = true;
            labelStatus.Location = new System.Drawing.Point(546, 631);
            labelStatus.Name = "labelStatus";
            labelStatus.Size = new System.Drawing.Size(38, 15);
            labelStatus.TabIndex = 6;
            labelStatus.Text = "label2";
            // 
            // tabControl1
            // 
            tabControl1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            tabControl1.Controls.Add(tabPage1);
            tabControl1.Controls.Add(tabPage3);
            tabControl1.Location = new System.Drawing.Point(12, 12);
            tabControl1.Name = "tabControl1";
            tabControl1.SelectedIndex = 0;
            tabControl1.Size = new System.Drawing.Size(1329, 566);
            tabControl1.TabIndex = 7;
            // 
            // tabPage1
            // 
            tabPage1.Controls.Add(label13);
            tabPage1.Controls.Add(label12);
            tabPage1.Controls.Add(OPCGalaxyPassword);
            tabPage1.Controls.Add(OPCGalaxyLogin);
            tabPage1.Controls.Add(comboBox1);
            tabPage1.Controls.Add(label1);
            tabPage1.Controls.Add(ApplyChanges);
            tabPage1.Controls.Add(ViewTab);
            tabPage1.Controls.Add(btnCreate);
            tabPage1.Controls.Add(btnUpdate);
            tabPage1.Controls.Add(btnCompare);
            tabPage1.Controls.Add(cmbSecurityPolicy);
            tabPage1.Controls.Add(label6);
            tabPage1.Controls.Add(cmbSecurityMode);
            tabPage1.Controls.Add(label5);
            tabPage1.Controls.Add(cmbAuthType);
            tabPage1.Controls.Add(label4);
            tabPage1.Controls.Add(label11);
            tabPage1.Controls.Add(groupTB);
            tabPage1.Controls.Add(label10);
            tabPage1.Controls.Add(providerTB);
            tabPage1.Controls.Add(label9);
            tabPage1.Controls.Add(engineTB);
            tabPage1.Controls.Add(label8);
            tabPage1.Controls.Add(platformTB);
            tabPage1.Controls.Add(label7);
            tabPage1.Controls.Add(galaxyNameTB);
            tabPage1.Controls.Add(opc_password);
            tabPage1.Controls.Add(label3);
            tabPage1.Controls.Add(opc_username);
            tabPage1.Controls.Add(label2);
            tabPage1.Controls.Add(OPCUA_URL_TXT);
            tabPage1.Controls.Add(opcurl);
            tabPage1.Controls.Add(treeViewNodes);
            tabPage1.Controls.Add(listBox1);
            tabPage1.Controls.Add(labelValue);
            tabPage1.Controls.Add(GenarateJson);
            tabPage1.Controls.Add(buttonConnect);
            tabPage1.Location = new System.Drawing.Point(4, 24);
            tabPage1.Name = "tabPage1";
            tabPage1.Padding = new System.Windows.Forms.Padding(3);
            tabPage1.Size = new System.Drawing.Size(1321, 538);
            tabPage1.TabIndex = 0;
            tabPage1.Text = "OPC UA";
            tabPage1.UseVisualStyleBackColor = true;
            // 
            // label13
            // 
            label13.AutoSize = true;
            label13.Location = new System.Drawing.Point(1097, 26);
            label13.Name = "label13";
            label13.Size = new System.Drawing.Size(57, 15);
            label13.TabIndex = 39;
            label13.Text = "Password";
            label13.Click += label13_Click;
            // 
            // label12
            // 
            label12.AutoSize = true;
            label12.Location = new System.Drawing.Point(884, 26);
            label12.Name = "label12";
            label12.Size = new System.Drawing.Size(37, 15);
            label12.TabIndex = 38;
            label12.Text = "Login";
            // 
            // OPCGalaxyPassword
            // 
            OPCGalaxyPassword.Location = new System.Drawing.Point(1159, 23);
            OPCGalaxyPassword.Name = "OPCGalaxyPassword";
            OPCGalaxyPassword.Size = new System.Drawing.Size(144, 23);
            OPCGalaxyPassword.TabIndex = 37;
            OPCGalaxyPassword.UseSystemPasswordChar = true;
            // 
            // OPCGalaxyLogin
            // 
            OPCGalaxyLogin.Location = new System.Drawing.Point(936, 23);
            OPCGalaxyLogin.Name = "OPCGalaxyLogin";
            OPCGalaxyLogin.Size = new System.Drawing.Size(144, 23);
            OPCGalaxyLogin.TabIndex = 36;
            // 
            // comboBox1
            // 
            comboBox1.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            comboBox1.FormattingEnabled = true;
            comboBox1.Items.AddRange(new object[] { "1", "2", "3", "4" });
            comboBox1.Location = new System.Drawing.Point(1233, 61);
            comboBox1.Name = "comboBox1";
            comboBox1.Size = new System.Drawing.Size(70, 23);
            comboBox1.TabIndex = 35;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new System.Drawing.Point(1108, 61);
            label1.Name = "label1";
            label1.Size = new System.Drawing.Size(127, 15);
            label1.TabIndex = 34;
            label1.Text = "Upto Level Create Area";
            // 
            // ApplyChanges
            // 
            ApplyChanges.Location = new System.Drawing.Point(467, 122);
            ApplyChanges.Name = "ApplyChanges";
            ApplyChanges.Size = new System.Drawing.Size(126, 24);
            ApplyChanges.TabIndex = 33;
            ApplyChanges.Text = "Apply Snapshot";
            ApplyChanges.UseVisualStyleBackColor = true;
            ApplyChanges.Click += ApplyChanges_Click;
            // 
            // ViewTab
            // 
            ViewTab.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            ViewTab.Controls.Add(tabPageValue);
            ViewTab.Controls.Add(tabPageChanges);
            ViewTab.Location = new System.Drawing.Point(399, 164);
            ViewTab.Name = "ViewTab";
            ViewTab.SelectedIndex = 0;
            ViewTab.Size = new System.Drawing.Size(916, 169);
            ViewTab.TabIndex = 32;
            // 
            // tabPageValue
            // 
            tabPageValue.Controls.Add(listViewMonitoredItems);
            tabPageValue.Location = new System.Drawing.Point(4, 24);
            tabPageValue.Name = "tabPageValue";
            tabPageValue.Padding = new System.Windows.Forms.Padding(3);
            tabPageValue.Size = new System.Drawing.Size(908, 141);
            tabPageValue.TabIndex = 0;
            tabPageValue.Text = "Subscription";
            tabPageValue.UseVisualStyleBackColor = true;
            // 
            // listViewMonitoredItems
            // 
            listViewMonitoredItems.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            listViewMonitoredItems.Location = new System.Drawing.Point(3, 6);
            listViewMonitoredItems.Name = "listViewMonitoredItems";
            listViewMonitoredItems.Size = new System.Drawing.Size(897, 129);
            listViewMonitoredItems.TabIndex = 12;
            listViewMonitoredItems.UseCompatibleStateImageBehavior = false;
            // 
            // tabPageChanges
            // 
            tabPageChanges.Controls.Add(treeViewDiff);
            tabPageChanges.Location = new System.Drawing.Point(4, 24);
            tabPageChanges.Name = "tabPageChanges";
            tabPageChanges.Padding = new System.Windows.Forms.Padding(3);
            tabPageChanges.Size = new System.Drawing.Size(908, 141);
            tabPageChanges.TabIndex = 1;
            tabPageChanges.Text = "Changes";
            tabPageChanges.UseVisualStyleBackColor = true;
            // 
            // treeViewDiff
            // 
            treeViewDiff.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            treeViewDiff.Location = new System.Drawing.Point(3, 3);
            treeViewDiff.Name = "treeViewDiff";
            treeViewDiff.Size = new System.Drawing.Size(899, 135);
            treeViewDiff.TabIndex = 2;
            // 
            // btnCreate
            // 
            btnCreate.Location = new System.Drawing.Point(467, 22);
            btnCreate.Name = "btnCreate";
            btnCreate.Size = new System.Drawing.Size(126, 24);
            btnCreate.TabIndex = 31;
            btnCreate.Text = "Create Snapshot";
            btnCreate.UseVisualStyleBackColor = true;
            btnCreate.Click += btnCreate_Click;
            // 
            // btnUpdate
            // 
            btnUpdate.Location = new System.Drawing.Point(467, 92);
            btnUpdate.Name = "btnUpdate";
            btnUpdate.Size = new System.Drawing.Size(126, 24);
            btnUpdate.TabIndex = 30;
            btnUpdate.Text = "Update Snapshot";
            btnUpdate.UseVisualStyleBackColor = true;
            btnUpdate.Click += btnUpdate_Click;
            // 
            // btnCompare
            // 
            btnCompare.Location = new System.Drawing.Point(467, 58);
            btnCompare.Name = "btnCompare";
            btnCompare.Size = new System.Drawing.Size(126, 24);
            btnCompare.TabIndex = 29;
            btnCompare.Text = "Compare Snapshot";
            btnCompare.UseVisualStyleBackColor = true;
            btnCompare.Click += btnCompare_Click;
            // 
            // cmbSecurityPolicy
            // 
            cmbSecurityPolicy.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            cmbSecurityPolicy.FormattingEnabled = true;
            cmbSecurityPolicy.Location = new System.Drawing.Point(302, 71);
            cmbSecurityPolicy.Name = "cmbSecurityPolicy";
            cmbSecurityPolicy.Size = new System.Drawing.Size(121, 23);
            cmbSecurityPolicy.TabIndex = 28;
            // 
            // label6
            // 
            label6.AutoSize = true;
            label6.Location = new System.Drawing.Point(299, 53);
            label6.Name = "label6";
            label6.Size = new System.Drawing.Size(84, 15);
            label6.TabIndex = 27;
            label6.Text = "Security Policy";
            // 
            // cmbSecurityMode
            // 
            cmbSecurityMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            cmbSecurityMode.FormattingEnabled = true;
            cmbSecurityMode.Location = new System.Drawing.Point(170, 71);
            cmbSecurityMode.Name = "cmbSecurityMode";
            cmbSecurityMode.Size = new System.Drawing.Size(121, 23);
            cmbSecurityMode.TabIndex = 26;
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Location = new System.Drawing.Point(167, 53);
            label5.Name = "label5";
            label5.Size = new System.Drawing.Size(83, 15);
            label5.TabIndex = 25;
            label5.Text = "Security Mode";
            // 
            // cmbAuthType
            // 
            cmbAuthType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            cmbAuthType.FormattingEnabled = true;
            cmbAuthType.Location = new System.Drawing.Point(36, 71);
            cmbAuthType.Name = "cmbAuthType";
            cmbAuthType.Size = new System.Drawing.Size(121, 23);
            cmbAuthType.TabIndex = 24;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new System.Drawing.Point(33, 53);
            label4.Name = "label4";
            label4.Size = new System.Drawing.Size(86, 15);
            label4.TabIndex = 23;
            label4.Text = "Authentication";
            // 
            // label11
            // 
            label11.AutoSize = true;
            label11.Location = new System.Drawing.Point(881, 96);
            label11.Name = "label11";
            label11.Size = new System.Drawing.Size(40, 15);
            label11.TabIndex = 22;
            label11.Text = "Group";
            // 
            // groupTB
            // 
            groupTB.Location = new System.Drawing.Point(936, 93);
            groupTB.Name = "groupTB";
            groupTB.Size = new System.Drawing.Size(144, 23);
            groupTB.TabIndex = 21;
            groupTB.Text = "OPCUA_DeviceGroup";
            // 
            // label10
            // 
            label10.AutoSize = true;
            label10.Location = new System.Drawing.Point(870, 57);
            label10.Name = "label10";
            label10.Size = new System.Drawing.Size(51, 15);
            label10.TabIndex = 20;
            label10.Text = "Provider";
            // 
            // providerTB
            // 
            providerTB.Location = new System.Drawing.Point(936, 58);
            providerTB.Name = "providerTB";
            providerTB.Size = new System.Drawing.Size(144, 23);
            providerTB.TabIndex = 19;
            providerTB.Text = "OPCUAProvider";
            // 
            // label9
            // 
            label9.AutoSize = true;
            label9.Location = new System.Drawing.Point(651, 96);
            label9.Name = "label9";
            label9.Size = new System.Drawing.Size(43, 15);
            label9.TabIndex = 18;
            label9.Text = "Engine";
            // 
            // engineTB
            // 
            engineTB.Location = new System.Drawing.Point(699, 93);
            engineTB.Name = "engineTB";
            engineTB.Size = new System.Drawing.Size(144, 23);
            engineTB.TabIndex = 17;
            engineTB.Text = "OPCUA_Engine";
            // 
            // label8
            // 
            label8.AutoSize = true;
            label8.Location = new System.Drawing.Point(641, 61);
            label8.Name = "label8";
            label8.Size = new System.Drawing.Size(53, 15);
            label8.TabIndex = 16;
            label8.Text = "Platform";
            // 
            // platformTB
            // 
            platformTB.Location = new System.Drawing.Point(699, 58);
            platformTB.Name = "platformTB";
            platformTB.Size = new System.Drawing.Size(144, 23);
            platformTB.TabIndex = 15;
            platformTB.Text = "OPCUA_Platform";
            // 
            // label7
            // 
            label7.AutoSize = true;
            label7.Location = new System.Drawing.Point(617, 26);
            label7.Name = "label7";
            label7.Size = new System.Drawing.Size(76, 15);
            label7.TabIndex = 14;
            label7.Text = "Galaxy Name";
            // 
            // galaxyNameTB
            // 
            galaxyNameTB.Location = new System.Drawing.Point(699, 23);
            galaxyNameTB.Name = "galaxyNameTB";
            galaxyNameTB.Size = new System.Drawing.Size(144, 23);
            galaxyNameTB.TabIndex = 13;
            galaxyNameTB.Text = "GalaxyName";
            // 
            // opc_password
            // 
            opc_password.Location = new System.Drawing.Point(170, 122);
            opc_password.Name = "opc_password";
            opc_password.PasswordChar = '*';
            opc_password.Size = new System.Drawing.Size(121, 23);
            opc_password.TabIndex = 11;
            opc_password.UseSystemPasswordChar = true;
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new System.Drawing.Point(162, 105);
            label3.Name = "label3";
            label3.Size = new System.Drawing.Size(57, 15);
            label3.TabIndex = 10;
            label3.Text = "Password";
            // 
            // opc_username
            // 
            opc_username.Location = new System.Drawing.Point(36, 121);
            opc_username.Name = "opc_username";
            opc_username.Size = new System.Drawing.Size(121, 23);
            opc_username.TabIndex = 9;
            opc_username.Text = "aveva";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new System.Drawing.Point(33, 104);
            label2.Name = "label2";
            label2.Size = new System.Drawing.Size(65, 15);
            label2.TabIndex = 8;
            label2.Text = "User Name";
            // 
            // OPCUA_URL_TXT
            // 
            OPCUA_URL_TXT.AutoSize = true;
            OPCUA_URL_TXT.Location = new System.Drawing.Point(33, 7);
            OPCUA_URL_TXT.Name = "OPCUA_URL_TXT";
            OPCUA_URL_TXT.Size = new System.Drawing.Size(71, 15);
            OPCUA_URL_TXT.TabIndex = 7;
            OPCUA_URL_TXT.Text = "OPCUA URL";
            // 
            // opcurl
            // 
            opcurl.Location = new System.Drawing.Point(36, 23);
            opcurl.Name = "opcurl";
            opcurl.Size = new System.Drawing.Size(387, 23);
            opcurl.TabIndex = 6;
            opcurl.Text = "opc.tcp://Localhost:4840";
            // 
            // tabPage3
            // 
            tabPage3.Controls.Add(mqttUserControl1);
            tabPage3.Location = new System.Drawing.Point(4, 24);
            tabPage3.Name = "tabPage3";
            tabPage3.Padding = new System.Windows.Forms.Padding(3);
            tabPage3.Size = new System.Drawing.Size(1321, 538);
            tabPage3.TabIndex = 2;
            tabPage3.Text = "MQTT Subcriber";
            tabPage3.UseVisualStyleBackColor = true;
            // 
            // mqttUserControl1
            // 
            mqttUserControl1.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            mqttUserControl1.Location = new System.Drawing.Point(27, 26);
            mqttUserControl1.Name = "mqttUserControl1";
            mqttUserControl1.Size = new System.Drawing.Size(1294, 512);
            mqttUserControl1.TabIndex = 0;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(1362, 590);
            Controls.Add(tabControl1);
            Controls.Add(labelStatus);
            Name = "MainForm";
            Text = "Productivity Tool";
            tabControl1.ResumeLayout(false);
            tabPage1.ResumeLayout(false);
            tabPage1.PerformLayout();
            ViewTab.ResumeLayout(false);
            tabPageValue.ResumeLayout(false);
            tabPageChanges.ResumeLayout(false);
            tabPage3.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button buttonConnect;
        private System.Windows.Forms.TreeView treeViewNodes;
        private System.Windows.Forms.Label labelValue;
        private System.Windows.Forms.Button GenarateJson;
        private System.Windows.Forms.Label labelStatus;
        private System.Windows.Forms.TabControl tabControl1;
        private System.Windows.Forms.TabPage tabPage1;
        private System.Windows.Forms.TextBox opcurl;
        private System.Windows.Forms.Label OPCUA_URL_TXT;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TextBox opc_password;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.TextBox opc_username;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.TextBox platformTB;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.TextBox galaxyNameTB;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.TextBox engineTB;
        private System.Windows.Forms.Label label10;
        private System.Windows.Forms.TextBox providerTB;
        private System.Windows.Forms.Label label11;
        private System.Windows.Forms.TextBox groupTB;
        private System.Windows.Forms.TabPage tabPage3;
        private MQTTUserControl mqttUserControl1;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.ComboBox cmbAuthType;
        private System.Windows.Forms.ComboBox cmbSecurityMode;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.ComboBox cmbSecurityPolicy;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.Button btnUpdate;
        private System.Windows.Forms.Button btnCompare;
        private System.Windows.Forms.Button btnCreate;
        private System.Windows.Forms.TabControl ViewTab;
        private System.Windows.Forms.TabPage tabPageValue;
        private System.Windows.Forms.ListView listViewMonitoredItems;
        private System.Windows.Forms.TabPage tabPageChanges;
        private System.Windows.Forms.TreeView treeViewDiff;
        private System.Windows.Forms.Button ApplyChanges;
        private System.Windows.Forms.ComboBox comboBox1;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.ListBox listBox1;
        private System.Windows.Forms.Label label13;
        private System.Windows.Forms.Label label12;
        private System.Windows.Forms.TextBox OPCGalaxyPassword;
        private System.Windows.Forms.TextBox OPCGalaxyLogin;
    }
}
