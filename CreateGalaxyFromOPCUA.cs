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
using System.Threading.Tasks;

namespace OPCUABrowser
{

    // ------------------------------------------------------------------------------------------------------------
// <copyright company="AVEVA Software, LLC" file="Main.cs">
//   © 2020 AVEVA Software, LLC. All rights reserved.
//
// THIS CODE AND INFORMATION ARE PROVIDED "AS IS" WITHOUT WARRANTY OF ANY
// KIND, EITHER EXPRESSED OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE
// IMPLIED WARRANTIES OF MERCHANTABILITY AND/OR FITNESS FOR A
// PARTICULAR PURPOSE.
// </copyright>
// <summary>
//
// </summary>
// ------------------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using ArchestrA.GRAccess;
using MQTTBrowser;

// Class representing an OPC UA object

class CreateGalaxyFromOPCUA
    {
        public static Dictionary<IInstance, Instance> maps = new Dictionary<IInstance, Instance>();
        public static Dictionary<string, string> AppserverItemNameToMQTTTopic = new Dictionary<string, string>();
        public static Dictionary<int, ITemplate> LevelToParent = new Dictionary<int, ITemplate>();
        public static Dictionary<string, ITemplate> derivedTemplates = new Dictionary<string, ITemplate>();
        static string galaxyName = "GalaxyOPC29";
        static string providerName = "OPCUAProvider";
        static string groupName = "OPCUA_DeviceGroup";
        static string platromName = "OPCUA_Platform";
        static string engineName = "OPCUA_Engine";
        static IInstance engine;
        static IAddToListBox iAddToListBox;


        [STAThread]
        public static void CreateGalaxy(IAddToListBox mainOPCFrom, string galaxyn, string galaxylogin, string galaxypassword, string platformname, string enginename,string providername, string groupname, int areaLevel)
        {
            galaxyName = galaxyn;
            providerName = providername;
            groupName = groupname;
            platromName = platformname;
            engineName = enginename;
            iAddToListBox = mainOPCFrom;
            string nodeName = Environment.MachineName;

            string appPath = AppDomain.CurrentDomain.BaseDirectory;
            string json = File.ReadAllText(Path.Combine(appPath, "OPCUA.json"));

        

            // Deserialize the JSON string into a Person object
            TemplateManager templateManager = JsonSerializer.Deserialize<TemplateManager>(json);
            // create GRAccessAppClass object
            GRAccessApp grAccess = new GRAccessAppClass();

            // try to get galaxy
            IGalaxies gals = grAccess.QueryGalaxies(nodeName);
            if (gals == null || grAccess.CommandResult.Successful == false)
            {
                iAddToListBox.AddToListBox(grAccess.CommandResult.CustomMessage + grAccess.CommandResult.Text);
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
                    iAddToListBox.AddToListBox($"Create Galaxy Named Example1 Failed: " +
                                    cmd.Text + " : " +
                                    cmd.CustomMessage);
                    return;
                }


                galaxy = grAccess.QueryGalaxies(nodeName)[galaxyName];
            }

            // log in
            if (string.IsNullOrEmpty(galaxylogin))
            {
                galaxylogin = "";
            }
            if (string.IsNullOrEmpty(galaxypassword))
            {
                galaxypassword = "";
            }
            galaxy.Login(galaxylogin, galaxypassword);
            cmd = galaxy.CommandResult;
            if (!cmd.Successful)
            {
                iAddToListBox.AddToListBox("Login to galaxy Example1 Failed :" +
                                cmd.Text + " : " +
                                cmd.CustomMessage);
                return;
            }

            // get the $UserDefined template
            string[] tagnames = { "$Area", "$WinPlatform", "$AppEngine","$UserDefined" };

            IgObjects queryResult = galaxy.QueryObjectsByName(
                EgObjectIsTemplateOrInstance.gObjectIsTemplate,
                ref tagnames);

            cmd = galaxy.CommandResult;
            if (!cmd.Successful)
            {
                iAddToListBox.AddToListBox("QueryObjectsByName Failed for $UserDefined Template :" +
                                cmd.Text + " : " +
                                cmd.CustomMessage);
                return;
            }

            ITemplate areaTemplate = (ITemplate)queryResult[3];
            ITemplate pltformTemplate = (ITemplate)queryResult[1];
            ITemplate engineTemplate = (ITemplate)queryResult[2];
            ITemplate udoTemplate = (ITemplate)queryResult[4];

            var platfrom = CreatePltformInstance(pltformTemplate);
            engine = CreateEngineInstance(engineTemplate);
            engine.Host = platfrom.Tagname;

            CreateISA(areaTemplate, udoTemplate, areaLevel);
            CreateUDO(templateManager, areaLevel);
            AddContainment();

            galaxy.Logout();

            iAddToListBox.AddToListBox("Creating galaxy {galaxyName} is completed");

        }

        public static IInstance CreatePltformInstance(ITemplate platformTemplate)
        {
            return platformTemplate.CreateInstance(platromName, true);
        }

        public static IInstance CreateEngineInstance(ITemplate engineTemplate)
        {
            return engineTemplate.CreateInstance(engineName, true);
        }

        public static void CreateISA(ITemplate areaTemplate, ITemplate udoTemplate, int level)
        {
            LevelToParent.Clear();

            string[] isaLevels = {
            "$ISA_Enterprise",
            "$ISA_Site",
            "$ISA_Area",
            "$ISA_Line",
            "$ISA_Cell",
            "$ISA_Equipment",
            "$ISA_Function"
            };

            for (int i = 0; i < isaLevels.Length; i++)
            {
                int currentLevel = i + 1;
                ITemplate templateToUse = currentLevel > level ? udoTemplate : areaTemplate;
                var template = templateToUse.CreateTemplate(isaLevels[i], true);
                LevelToParent.TryAdd(currentLevel, template);
            }
        }

        public static void CreateUDO(TemplateManager templateManager, int level2)
        {
            foreach (Template template in templateManager.templates.Values)
            {
                int level = template.Level;
                if (template.Level > 7)
                    level = 7;
                if (template.AppServerName.Length > 30)
                {
                    var tempName = template.AppServerName.Substring(template.AppServerName.Length - 30);
                    var index = tempName.IndexOf("##");
                    template.AppServerName = tempName.Substring(index + 2);
                }

                ITemplate pTemplate = LevelToParent[level];
                //creating derived template
                if (!string.IsNullOrEmpty(template.DerivedTemplate))
                {
                    if (derivedTemplates.ContainsKey(template.DerivedTemplate))
                    {
                        pTemplate = derivedTemplates[template.DerivedTemplate];
                    }
                    else
                    {
                        pTemplate = pTemplate.CreateTemplate($"${WonderwareNameHelper.SanitizeObjectName(template.DerivedTemplate)}", true);
                        derivedTemplates.Add(template.DerivedTemplate, pTemplate);
                    }

                }

                var newTemplate = pTemplate.CreateTemplate($"${template.AppServerName}", true);
                if (newTemplate != null)
                {
                    iAddToListBox.AddToListBox($"Creating template: {template.AppServerName}");
                    newTemplate.CheckOut();
                    AddAttributeToTemplate(newTemplate, template);
                    newTemplate.Save();
                    newTemplate.CheckIn();
                    CreateInstanceOfTemplate(newTemplate, template, level2);
                }
            }
        }

        public static void AddAttributeToTemplate(ITemplate areaTemplate, Template template)
        {
            //var dataType = MxDataType.MxString;
            foreach (TemplateAttribute attribute in template.Variables.Values)
            {
                MxDataType dataType = GetDataType(attribute);

                // iAddToListBox.AddToListBox($"Creating attribute: {attribute.Name}");
                iAddToListBox.AddToListBox($"Creating attribute: {attribute.Name}");
                areaTemplate.AddUDA(attribute.AppServerName,
                   dataType,
                   MxAttributeCategory.MxCategoryWriteable_USC_Lockable,
                   MxSecurityClassification.MxSecurityOperate);
            }
        }

        private static MxDataType GetDataType(TemplateAttribute attribute)
        {
            var dataType = MxDataType.MxString;
            if (attribute.DataType == "Integer")
            {
                dataType = MxDataType.MxInteger;
            }
            if (attribute.DataType == "Float")
            {
                dataType = MxDataType.MxFloat;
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

            return dataType;
        }

        public static void CreateInstanceOfTemplate(ITemplate areaTemplate, Template template, int level2)
        {
            foreach (Instance instance in template.instances)
            {
                Attributes attributes = new Attributes();

                iAddToListBox.AddToListBox($"Creating instnace: {instance.Name}");
                IInstance sampleinst = areaTemplate.CreateInstance(instance.AppServerName, true);
                if (sampleinst != null)
                {
                    sampleinst.Host = engine.Tagname;
                    if (!string.IsNullOrEmpty(instance.ParentInstanceName))
                        maps.Add(sampleinst, instance);
                    sampleinst.ContainedName = instance.Name.Replace(" ", "_");
                    if (template.Level == level2+1)
                    {
                        sampleinst.Area = instance.ParentInstanceName;
                    }
                    
                    var igObject = sampleinst as IgObject;
                    igObject.Alias = instance.Name;
                    igObject.ContainedName = WonderwareNameHelper.SanitizeObjectName(instance.Name);

                    sampleinst.CheckOut();

                    foreach (var attribute in template.Variables.Values)
                    {

                        var nodeid = instance.PropertyBag[attribute.Name];
                        string appServerNode = $"/{nodeid.ToString().Replace(";", "/")}";

                        IAttribute attribute1 = sampleinst.ConfigurableAttributes[attribute.AppServerName];
                        iAddToListBox.AddToListBox($"Attribute Topic: {instance.MQTTTopic}/{attribute1.Name}");
                        var topicName = $"{instance.MQTTTopic}/{attribute.Name}";
                        var itemName = $"{instance.AppServerName}.{attribute1.Name}";
                        CreateAndAttribute(attributes, attribute, instance.AppServerName, attribute1.Name);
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
                                mxValue2.PutString($"{providerName}:{groupName}.{appServerNode}");
                                spRefStringAttrib2.SetValue(mxValue2);

                                sampleinst.AddExtensionPrimitive("historyextension", attribute1.Name, IsObjectExtension: false);

                            }
                        }
                        finally
                        {

                        }
                        ///attributes.Save(instance.MQTTTopic.Replace("/", "%2F"), galaxyName);
                    }
                    sampleinst.Save();
                    sampleinst.CheckIn();
                }
                else
                {
                    iAddToListBox.AddToListBox($"Error :  Not able to create instnace: {instance.Name} app server{instance.AppServerName}");
                }
            }
        }

        public static void CreateAndAttribute(Attributes attributes, TemplateAttribute t_attribute, string objectName, string attributeName)
        {
            MQTTBrowser.Attribute attribute = new MQTTBrowser.Attribute
            {
                name = t_attribute.Name,
                metrics = new AttributeMetric
                {
                    attributepath = $"{galaxyName}:{objectName}.{attributeName}",
                }
            };

            attributes.attributes.Add(attribute);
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

        public static void SaveToCSV(Dictionary<string, string> AppserverItemNameToMQTTTopic)
        {
            string filePath = "AppserverItemNameToMQTTTopic.csv";

            // Create and write to the CSV file
            using (StreamWriter writer = new StreamWriter(filePath))
            {
                // Write header
                writer.WriteLine("AppserverItemName,MQTTTopic");

                // Write dictionary contents
                foreach (var entry in AppserverItemNameToMQTTTopic)
                {
                    writer.WriteLine($"{entry.Key},{entry.Value}");
                }
            }

            iAddToListBox.AddToListBox($"CSV file created at {filePath}");
        }
    }

}
