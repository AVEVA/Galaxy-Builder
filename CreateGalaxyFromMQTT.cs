// <company="AVEVA Software, LLC">
// Copyright AVEVA Group Limited and its subsidiaries. All rights reserved.
// </copyright>
// ***********************************************************************
// THIS CODE AND INFORMATION ARE PROVIDED "AS IS" WITHOUT WARRANTY OF ANY
// KIND, EITHER EXPRESSED OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE
// IMPLIED WARRANTIES OF MERCHANTABILITY AND/OR FITNESS FOR A
// PARTICULAR PURPOSE.
// ***********************************************************************

using ArchestrA.GRAccess;
using MQTTBrowser;
using OPCUABrowser;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

class CreateGalaxyFromMQTT
{
    public static Dictionary<IInstance, Instance> maps = new Dictionary<IInstance, Instance>();
    public static Dictionary<string, string> AppserverItemNameToMQTTTopic = new Dictionary<string, string>();
    public static Dictionary<int, ITemplate> LevelToParent = new Dictionary<int, ITemplate>();


    static string providerName = "MQTTProvider";
    static string groupName = "MQTT_DeviceGroup";
    static string platformName = "MQTT_Platform";
    static string engineName = "MQTT_Engine";
    static IInstance engine;
    static IAddToListBox mQTTUserControl;

    [STAThread]
    public static void CreateGalaxy(IAddToListBox mqttUserControl, string galaxyName, string galaxyLogin, string password, string platformname, string enginename, string providername, string groupname, int areaLevel)
    {
        string nodeName = Environment.MachineName;
        mQTTUserControl = mqttUserControl;
        
        providerName = providername;
        groupName = groupname;
        platformName = platformname;
        engineName = enginename;

        // create GRAccessAppClass object
        GRAccessApp grAccess = new GRAccessAppClass();

        // try to get galaxy
        IGalaxies gals = grAccess.QueryGalaxies(nodeName);
        if (gals == null || grAccess.CommandResult.Successful == false)
        {
            mqttUserControl.AddToListBox(grAccess.CommandResult.CustomMessage + grAccess.CommandResult.Text);
            return;
        }

        IGalaxy galaxy = gals[galaxyName];
        ICommandResult cmd;

        // create galaxy if it doesn't already exist
        if (galaxy == null)
        {
            var list = grAccess.QueryGalaxies();
            grAccess.CreateGalaxyFromTemplate(
                "Default_Empty.cab",
                galaxyName,
                nodeName
                );

            cmd = grAccess.CommandResult;
            if (!cmd.Successful)
            {
                mQTTUserControl.AddToListBox("Create Galaxy Named Example1 Failed: " +
                                cmd.Text + " : " +
                                cmd.CustomMessage);
                return;
            }
            else
            {
                mQTTUserControl.AddToListBox("Galaxy is created");
            }


            galaxy = grAccess.QueryGalaxies(nodeName)[galaxyName];
        }

        // log in
        galaxy.Login(galaxyLogin, password);
        cmd = galaxy.CommandResult;
        if (!cmd.Successful)
        {
            mQTTUserControl.AddToListBox("Login to galaxy Example1 Failed :" +
                            cmd.Text + " : " +
                            cmd.CustomMessage);
            return;
        }

        // get the templates
        string[] tagnames = { "$Area", "$WinPlatform", "$AppEngine", "$UserDefined" };

        IgObjects queryResult = galaxy.QueryObjectsByName(
            EgObjectIsTemplateOrInstance.gObjectIsTemplate,
            ref tagnames);

        cmd = galaxy.CommandResult;
        if (!cmd.Successful)
        {
            mQTTUserControl.AddToListBox("QueryObjectsByName Failed for $UserDefined Template :" +
                            cmd.Text + " : " +
                            cmd.CustomMessage);
            return;
        }

        ITemplate areaTemplate = (ITemplate)queryResult[3];
        ITemplate platformTemplate = (ITemplate)queryResult[1];
        ITemplate engineTemplate = (ITemplate)queryResult[2];
        ITemplate udoTemplate = (ITemplate)queryResult[4];

        var platform = CreatePlatformInstance(platformTemplate);
        engine = CreateEngineInstance(engineTemplate);
        engine.Host = platform.Tagname;


        string appPath = AppDomain.CurrentDomain.BaseDirectory;
        string json = File.ReadAllText(Path.Combine(appPath, "MQTT.json"));

        // Deserialize the JSON string into a TemplateManager object
        TemplateManager templateManager = JsonSerializer.Deserialize<TemplateManager>(json);
        CreateISA(areaTemplate, udoTemplate, areaLevel);
        CreateUDO(areaTemplate, templateManager, areaLevel);
        AddContainment();

        galaxy.Logout();

        mQTTUserControl.AddToListBox($"Galaxy is created: {galaxyName}");
    }

    public static IInstance CreatePlatformInstance(ITemplate platformTemplate)
    {
        return platformTemplate.CreateInstance(platformName, true);
    }

    public static IInstance CreateEngineInstance(ITemplate engineTemplate)
    {
        return engineTemplate.CreateInstance(engineName, true);
    }

    public static void CreateISA(ITemplate areaTemplate, ITemplate udoTemplate, int areaLevel)
    {
        LevelToParent.Clear();

        string[] templateNames = {
            "$ISA_Enterprise",
            "$ISA_Site",
            "$ISA_Area",
            "$ISA_Line",
            "$ISA_Cell",
            "$ISA_Equipment",
            "$ISA_Function"
        };

        for (int i = 0; i < templateNames.Length; i++)
        {
            int currentLevel = i + 1;
            ITemplate templateToUse = currentLevel > areaLevel ? udoTemplate : areaTemplate;
            var template = templateToUse.CreateTemplate(templateNames[i], true);
            LevelToParent.TryAdd(currentLevel, template);
        }
    }

    public static void CreateUDO(ITemplate areaTemplate, TemplateManager templateManager, int areaLevel)
    {
        // Example a function (tag) at Level 8: Enterprise B/Site1/liquidprocessing/mixroom01/vat04/processdata/process/weight

        // Default ISA levels for reference:
        //  Name                                 Level              Actual example
        //  Enterprise                           1                  Enterprise B
        //      Site                             2                  Site1
        //          Area                         3                  liquidprocessing
        //              Line                     4                  mixroom01
        //                  Cell                 5                  vat04, processdata
        //                      Equipment        6                  process
        //                          Function     7                  weight

        // Order templates by Level (ascending) to ensure base levels are created first
        var orderedTemplates = templateManager.templates.Values.OrderBy(t => t.Level);

        foreach (Template template in orderedTemplates)
        {
            ITemplate parentTemplate;

            if (template.IsEquipment)
            {
                // Equipment level templates should be created from equipment templates
                parentTemplate = LevelToParent[6];
            }
            else if (template.Level <= areaLevel)
            {
                // Enterprise, Site, Area level templates should be created from associated ISA templates
                parentTemplate = LevelToParent[template.Level];
            }
            else if (template.Level == 4)
            {
                // Use default ISA templates for Line in case it has not been selected due to areaLevel setting
                parentTemplate = LevelToParent[template.Level];
            }
            else
            {
                // For levels from Cell and beyond and not marked as Equipment, use the Cell template
                parentTemplate = LevelToParent[5];   // Cell
            }

            var newTemplate = parentTemplate.CreateTemplate($"${template.AppServerName}", true);
            if (newTemplate != null)
            {
                mQTTUserControl.AddToListBox($"Created template: {template.AppServerName}");

                if (template.Variables.Values.Count > 0)
                {
                    newTemplate.CheckOut();
                    AddAttributeToTemplate(newTemplate, template);
                    newTemplate.Save();
                    newTemplate.CheckIn();
                }

                CreateInstanceOfTemplate(newTemplate, template);
            }
            else
            {
                mQTTUserControl.AddToListBox($"Failed to create template: {template.AppServerName}");
            }
        }
    }

    public static void AddAttributeToTemplate(ITemplate areaTemplate, Template template)
    {
        foreach (TemplateAttribute attribute in template.Variables.Values)
        {
            var dataType = MxDataType.MxString;
            if (attribute.DataType == "Integer")
            {
                dataType = MxDataType.MxInteger;
            }
            if (attribute.DataType == "Double")
            {
                dataType = MxDataType.MxDouble;
            }
            if (attribute.DataType == "String")
            {
                dataType = MxDataType.MxString;
            }
            if (attribute.DataType == "Boolean")
            {
                dataType = MxDataType.MxBoolean;
            }

            if (attribute.DataType == "DateTime")
            {
                dataType = MxDataType.MxTime;
            }

            mQTTUserControl.AddToListBox($"Creating attribute: {attribute.Name}");
            areaTemplate.AddUDA(attribute.AppServerName,
               dataType,
               MxAttributeCategory.MxCategoryWriteable_USC_Lockable,
               MxSecurityClassification.MxSecurityOperate);
        }
    }

    public static void CreateInstanceOfTemplate(ITemplate areaTemplate, Template template)
    {
        foreach (Instance instance in template.instances)
        {
            mQTTUserControl.AddToListBox($"Creating instance: {instance.Name}");
            IInstance sampleinst = areaTemplate.CreateInstance(instance.AppServerName, true);
            if (sampleinst != null)
            {
                sampleinst.Host = engine.Tagname;
                if (!string.IsNullOrEmpty(instance.ParentInstanceName))
                    maps.Add(sampleinst, instance);
                sampleinst.ContainedName = instance.Name.Replace(" ", "_");
                sampleinst.Area = instance.ParentInstanceName;

                var igObject = sampleinst as IgObject;
                igObject.Alias = instance.Name;
                igObject.ContainedName = WonderwareNameHelper.SanitizeObjectName(instance.Name);

                if (template.Variables.Values.Count > 0)
                {
                    sampleinst.CheckOut();
                    foreach (var attribute in template.Variables.Values)
                    {
                        IAttribute attribute1 = sampleinst.ConfigurableAttributes[attribute.AppServerName];
                        mQTTUserControl.AddToListBox($"Attribute Topic: {instance.MQTTTopic}/{attribute1.Name}");
                        var topicName = $"{instance.MQTTTopic}/{attribute.Name}";
                        var itemName = $"{instance.AppServerName}.{attribute1.Name}";
                        try
                        {
                            if (!AppserverItemNameToMQTTTopic.ContainsKey(itemName))
                            {
                                AppserverItemNameToMQTTTopic.Add(itemName, topicName);
                                //sampleinst.AddExtensionPrimitive("inputextension", attribute.Name, IsObjectExtension: false);
                                sampleinst.AddExtensionPrimitive("inputoutputextension", attribute1.Name, IsObjectExtension: false);
                                IAttributes spAttributes2 = sampleinst.ConfigurableAttributes;
                                IAttribute spRefStringAttrib2 = spAttributes2[attribute1.Name + ".inputsource"];
                                MxValue mxValue2 = new MxValueClass();
                                mxValue2.PutString($"{providerName}:{groupName}.{topicName}");
                                spRefStringAttrib2.SetValue(mxValue2);

                                sampleinst.AddExtensionPrimitive("historyextension", attribute1.Name, IsObjectExtension: false);
                            }
                        }
                        finally
                        {

                        }
                    }
                    sampleinst.Save();
                    sampleinst.CheckIn();
                }
            }
        }
    }

    public static void AddContainment()
    {
        foreach (var key in maps.Keys)
        {
            key.Container = maps[key].ParentInstanceName;
        }

        foreach (var key in maps.Keys)
        {
            key.ContainedName = WonderwareNameHelper.SanitizeObjectName(maps[key].Name);
        }
    }
}