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
using GalaxyUpdate;
using MQTTBrowser;
using Opc.Ua;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OPCUABrowser
{
    internal class EditGalaxyHelper
    {
        public static Dictionary<IInstance, Instance> maps = new Dictionary<IInstance, Instance>();

        public static IGalaxy GetGalaxy(IAddToListBox iAddToListBox,string galaxyName)
        {
            try
            {
                string nodeName = Environment.MachineName;
                // create GRAccessAppClass object
                GRAccessApp grAccess = new GRAccessAppClass();

                // try to get galaxy
                IGalaxies gals = grAccess.QueryGalaxies(nodeName);
                if (gals == null || grAccess.CommandResult.Successful == false)
                {
                    iAddToListBox.AddToListBox(grAccess.CommandResult.CustomMessage + grAccess.CommandResult.Text);
                    return null;
                }
                IGalaxy galaxy = gals[galaxyName];

                return galaxy;
            }
            catch (Exception ex)
            {
                {
                    iAddToListBox.AddToListBox(ex.ToString());
                    return null;
                }

            }
        }

        public static bool LoginGalaxy(IAddToListBox iAddToListBox, IGalaxy galaxy, string galaxylogin, string galaxypassword)
        {
            try
            {
                if (string.IsNullOrEmpty(galaxylogin))
                {
                    galaxylogin = "";
                }
                if (string.IsNullOrEmpty(galaxypassword))
                {
                    galaxypassword = "";
                }
                galaxy.Login(galaxylogin, galaxypassword);
                
                ICommandResult cmd = galaxy.CommandResult;
                if (!cmd.Successful)
                {
                    iAddToListBox.AddToListBox("Login to galaxy Example1 Failed :" +
                                    cmd.Text + " : " +
                                    cmd.CustomMessage);
                    return false;
                }
                return true;
            }
            catch (Exception e)
            {
                iAddToListBox.AddToListBox(e.ToString());
                return false;
            }
        }

        /// <summary>
        /// Creates a new template derived from a base template
        /// </summary>
        /// <param name="galaxy">Galaxy connection</param>
        /// <param name="baseTemplateName">Name of the base template to derive from</param>
        /// <param name="newTemplateName">Name of the new template to create</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool AddTemplate(IAddToListBox iAddToListBox, IGalaxy galaxy, string baseTemplateName, string newTemplateName, int level, Template template)
        {
            try
            {
                iAddToListBox.AddToListBox("\n1. ADDING TEMPLATE");
                iAddToListBox.AddToListBox("-" + new string('-', 20));

                string[] isaLevels = {
                "$ISA_Enterprise",
                "$ISA_Site",
                "$ISA_Area",
                "$ISA_Line",
                "$ISA_Cell",
                "$ISA_Equipment",
                "$ISA_Function"
                };
                string[] tagnames = { isaLevels[level-1] };
                IgObjects queryResult = galaxy.QueryObjectsByName(
                    EgObjectIsTemplateOrInstance.gObjectIsTemplate,
                    ref tagnames);

                var cmd = galaxy.CommandResult;
                if (!cmd.Successful)
                {
                    iAddToListBox.AddToListBox("QueryObjectsByName Failed for $UserDefined Template :" +
                                    cmd.Text + " : " +
                                    cmd.CustomMessage);
                    iAddToListBox.AddToListBox("Not able to find base template");
                    return false;
                }


                // Get the base template
              
               
                ITemplate baseTemplate = queryResult[1] as ITemplate;
                if (baseTemplate == null)
                {
                    iAddToListBox.AddToListBox($"✗ Could not cast '{baseTemplateName}' to ITemplate");
                    return false;
                }

                // Create new template
                ITemplate newTemplate = baseTemplate.CreateTemplate(newTemplateName, true);
                if (!baseTemplate.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to create template: {baseTemplate.CommandResult.Text}");
                    return false;
                }

                iAddToListBox.AddToListBox($"Successfully created template '{newTemplateName}' from '{baseTemplateName}'");
                CreateInstanceOfTemplate(iAddToListBox, newTemplate, template, level);
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception creating template: {ex.Message}");
                return false;
            }
        }


        public static void CreateInstanceOfTemplate(IAddToListBox iAddToListBox, ITemplate areaTemplate, Template template, int level2)
        {
            foreach (Instance instance in template.instances)
            {
                MQTTBrowser.Attributes attributes = new MQTTBrowser.Attributes();

                iAddToListBox.AddToListBox($"Creating instnace: {instance.Name}");
                IInstance sampleinst = areaTemplate.CreateInstance(instance.AppServerName, true);
                if (sampleinst != null)
                {
                    //sampleinst.Host = engine.Tagname;
                    if (!string.IsNullOrEmpty(instance.ParentInstanceName))
                        maps.Add(sampleinst, instance);
                    sampleinst.ContainedName = instance.Name.Replace(" ", "_");
                    if (template.Level == level2 + 1)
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
                        //CreateAndAttribute(attributes, attribute, instance.AppServerName, attribute1.Name);
                        //try
                        //{
                        //    if (!AppserverItemNameToMQTTTopic.ContainsKey(itemName))
                        //    {
                        //        AppserverItemNameToMQTTTopic.Add(itemName, topicName);
                        //        //sampleinst.AddExtensionPrimitive("inputextension", attribute.Name, IsObjectExtension: false);
                        //        sampleinst.AddExtensionPrimitive("inputoutputextension", attribute1.Name, IsObjectExtension: false);
                        //        IAttributes spAttributes2 = sampleinst.ConfigurableAttributes;
                        //        IAttribute spRefStringAttrib2 = spAttributes2[attribute1.Name + ".inputsource"];
                        //        MxValue mxValue2 = new MxValueClass();
                        //        mxValue2.PutString($"{providerName}:{groupName}.{appServerNode}");
                        //        spRefStringAttrib2.SetValue(mxValue2);

                        //        sampleinst.AddExtensionPrimitive("historyextension", attribute1.Name, IsObjectExtension: false);

                        //    }
                        //}
                        //finally
                        //{

                        //}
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

        /// <summary>
        /// Deletes a template from the galaxy
        /// </summary>
        /// <param name="galaxy">Galaxy connection</param>
        /// <param name="templateName">Name of the template to delete</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool RemoveTemplate(IAddToListBox iAddToListBox,IGalaxy galaxy, string templateName)
        {
            try
            {
                iAddToListBox.AddToListBox("\n2. REMOVING TEMPLATE");
                iAddToListBox.AddToListBox("-" + new string('-', 20));

                // Get the template
                string[] tagnames = { templateName };
                IgObjects queryResult = galaxy.QueryObjectsByName(
                    EgObjectIsTemplateOrInstance.gObjectIsTemplate, ref tagnames);

                if (!galaxy.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"✗ Template '{templateName}' not found");
                    return false;
                }

                ITemplate template = queryResult[1] as ITemplate;
                if (template == null)
                {
                    iAddToListBox.AddToListBox($"✗ Could not cast '{templateName}' to ITemplate");
                    return false;
                }

                // Delete the template
                template.DeleteTemplate(EForceDeleteTemplateOption.cascadeDeleteUndeployDescendentsIfRunning);
                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"✗ Failed to delete template: {template.CommandResult.Text}");
                    return false;
                }

                iAddToListBox.AddToListBox($"✓ Successfully deleted template '{templateName}'");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"✗ Exception deleting template: {ex.Message}");
                return false;
            }
        }

        //attrbute add and change 
        public static ITemplate GetTemplate(IAddToListBox iAddToListBox, IGalaxy galaxy, string templateName)
        {
            string[] tagnames = { "$"+templateName };
            IgObjects queryResult = galaxy.QueryObjectsByName(
                EgObjectIsTemplateOrInstance.gObjectIsTemplate,
                ref tagnames);

            if (!galaxy.CommandResult.Successful)
            {
                iAddToListBox.AddToListBox($"Template '{templateName}' not found: {galaxy.CommandResult.Text}");
                return null;
            }

            // Get the template
            ITemplate template = (ITemplate)queryResult[1];
            return template;
        }
        public static bool AddAttributeToTemplate(IAddToListBox iAddToListBox, ITemplate template, string attrbutName, MxDataType type)
        {
            iAddToListBox.AddToListBox("\n1. ADDING UDAs");
            iAddToListBox.AddToListBox("-" + new string('-', 30));

            template.CheckOut();
            bool success = false;
            success = TemplateAttributeManager.AddUDAToTemplate(iAddToListBox,
                   template, attrbutName, type);
            if (success)
            {
                template.Save();
                template.CheckIn("Added initial UDAs");
                iAddToListBox.AddToListBox("✓ Successfully added UDAs");
            }
            return true;
        }
        public static bool DeleteAttributeFromTemplate(IAddToListBox iAddToListBox, ITemplate template, string templateName, string udaNameToDelete)
        {
            try
            {
                template.CheckOut();
                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to check out template: {template.CommandResult.Text}");
                    return false;
                }

                // Delete the UDA
                template.DeleteUDA(udaNameToDelete);
                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to delete UDA '{udaNameToDelete}': {template.CommandResult.Text}");
                    template.UndoCheckOut(); // Undo checkout on failure
                    return false;
                }

                // Save the template
                template.Save();
                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to save template: {template.CommandResult.Text}");
                    template.UndoCheckOut();
                    return false;
                }

                // Check in the template
                template.CheckIn("Deleted UDA: " + udaNameToDelete);
                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to check in template: {template.CommandResult.Text}");
                    return false;
                }

                iAddToListBox.AddToListBox($"Successfully deleted UDA '{udaNameToDelete}' from template '{templateName}'");

            }
            catch (Exception e)
            {
                iAddToListBox.AddToListBox(e.ToString());
                return false;
            }
            return true;
        }

        public static bool UpdateAttributeDataType(IAddToListBox iAddToListBox,
        ITemplate template,
        string templateName,
        string attributeName,
        MxDataType newDataType,
        string checkInComment = "Updated attribute data type")
        {
            bool wasCheckedOut = false;

            try
            {
                iAddToListBox.AddToListBox("\n2. UPDATING UDA DATA TYPE");
                iAddToListBox.AddToListBox("-" + new string('-', 30));
                iAddToListBox.AddToListBox($"Updating '{attributeName}' to data type: {newDataType}");

                // Check if template is already checked out
                wasCheckedOut = (template.CheckoutStatus == ECheckoutStatus.checkedOutToMe);

                // Checkout template if not already checked out
                if (!wasCheckedOut)
                {
                    template.CheckOut();
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"✗ Failed to check out template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                // Get current attribute information to preserve other properties
                IAttributes attributes = template.Attributes;
                IAttribute targetAttribute = attributes[attributeName];

                if (targetAttribute == null)
                {
                    iAddToListBox.AddToListBox($"✗ Attribute '{attributeName}' not found in template");
                    if (!wasCheckedOut)
                    {
                        template.UndoCheckOut();
                    }
                    return false;
                }

                DeleteAttributeFromTemplate(iAddToListBox,template, templateName, attributeName);
                AddAttributeToTemplate(iAddToListBox, template, templateName, newDataType);

                iAddToListBox.AddToListBox($"✓ Successfully updated '{attributeName}' data type to {newDataType}");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"✗ Exception updating attribute data type: {ex.Message}");

                // Cleanup on error - undo checkout if we checked it out
                if (!wasCheckedOut && template.CheckoutStatus == ECheckoutStatus.checkedOutToMe)
                {
                    try
                    {
                        template.UndoCheckOut();
                    }
                    catch (Exception undoEx)
                    {
                        iAddToListBox.AddToListBox($"Failed to undo checkout: {undoEx.Message}");
                    }
                }
                return false;
            }
        }

        /// <summary>
        /// Creates a new instance from a template
        /// </summary>
        /// <param name="galaxy">Galaxy connection</param>
        /// <param name="templateName">Name of the template to instantiate from</param>
        /// <param name="newInstanceName">Name of the new instance to create</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool AddInstance(IAddToListBox iAddToListBox, IGalaxy galaxy, string templateName, string newInstanceName)
        {
            try
            {
                iAddToListBox.AddToListBox("\n1. ADDING INSTANCE");
                iAddToListBox.AddToListBox("-" + new string('-', 20));

                ITemplate template = GetTemplate(iAddToListBox, galaxy, templateName);
                if (template == null)
                {
                    iAddToListBox.AddToListBox($"✗ Could not cast '{templateName}' to ITemplate");
                    return false;
                }

                // Create new instance
                IInstance newInstance = template.CreateInstance(newInstanceName, true);
                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"✗ Failed to create instance: {template.CommandResult.Text}");
                    return false;
                }

                iAddToListBox.AddToListBox($"✓ Successfully created instance '{newInstanceName}' from template '{templateName}'");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"✗ Exception creating instance: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Deletes an instance from the galaxy
        /// </summary>
        /// <param name="galaxy">Galaxy connection</param>
        /// <param name="instanceName">Name of the instance to delete</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool RemoveInstance(IAddToListBox iAddToListBox, IGalaxy galaxy, string instanceName)
        {
            try
            {
                iAddToListBox.AddToListBox("\n2. REMOVING INSTANCE");
                iAddToListBox.AddToListBox("-" + new string('-', 20));

                // Get the instance
                string[] tagnames = { instanceName };
                IgObjects queryResult = galaxy.QueryObjectsByName(
                    EgObjectIsTemplateOrInstance.gObjectIsInstance, ref tagnames);

                if (!galaxy.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"✗ Instance '{instanceName}' not found");
                    return false;
                }

                IInstance instance = queryResult[1] as IInstance;
                if (instance == null)
                {
                    iAddToListBox.AddToListBox($"✗ Could not cast '{instanceName}' to IInstance");
                    return false;
                }

                // Delete the instance
                instance.DeleteInstance(EForceDeleteInstanceOption.undeployIfDeployed);
                if (!instance.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"✗ Failed to delete instance: {instance.CommandResult.Text}");
                    return false;
                }

                iAddToListBox.AddToListBox($"✓ Successfully deleted instance '{instanceName}'");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"✗ Exception deleting instance: {ex.Message}");
                return false;
            }
        }


        public static IInstance GetInstance(IAddToListBox iAddToListBox, IGalaxy galaxy, bool isTemplate, string instanceName)
        {
            try
            {
                string[] tagnames = { instanceName };

                EgObjectIsTemplateOrInstance isTemplateOrInstance;
                if (isTemplate)
                {
                    isTemplateOrInstance = EgObjectIsTemplateOrInstance.gObjectIsTemplate;

                }
                else
                {
                    isTemplateOrInstance = EgObjectIsTemplateOrInstance.gObjectIsInstance;
                }

                IgObjects queryResult = galaxy.QueryObjectsByName(
                    isTemplateOrInstance,
                    ref tagnames);

                var cmd = galaxy.CommandResult;
                if (!cmd.Successful)
                {
                    iAddToListBox.AddToListBox($"ChangeAttributeIOValue Failed for Template :{instanceName}" +
                                    cmd.Text + " : " +
                                    cmd.CustomMessage);
                    return null;
                }

                IInstance instance = (IInstance)queryResult[1];

                return instance;
            }
            catch (Exception e)
            {
                iAddToListBox.AddToListBox(e.ToString());
                return null;
            }
        }

        public static bool ChangeAttrIOValue(IAddToListBox iAddToListBox, IInstance instance, string attbuteName, string value)
        {
            try
            {
                instance.CheckOut();
                IAttributes spAttributes2 = instance.ConfigurableAttributes;
                IAttribute spRefStringAttrib2 = spAttributes2[attbuteName + ".inputsource"];
                MxValue mxValue2 = new MxValueClass();
                mxValue2.PutString(value);
                spRefStringAttrib2.SetValue(mxValue2);
                instance.Save();
                instance.CheckIn();
                return true;
            }
            catch (Exception e)
            {
                iAddToListBox.AddToListBox(e.ToString());
                return false;
            }
        }

        public static bool ChangeAttrIOValues(IAddToListBox iAddToListBox, IInstance instance, Dictionary<string, string> attributeNameIO, string providerName, string groupName)
        {
            try
            {
                instance.CheckOut();
                foreach (var key in attributeNameIO.Keys)
                {
                    IAttributes spAttributes2 = instance.ConfigurableAttributes;
                    IAttribute spRefStringAttrib2 = spAttributes2[key + ".inputsource"];
                    MxValue mxValue2 = new MxValueClass();
                    string appServerNode = $"{providerName}:{groupName}.{attributeNameIO[key].ToString().Replace(";", "/")}";
                    mxValue2.PutString(appServerNode);
                    spRefStringAttrib2.SetValue(mxValue2);
                }
                instance.Save();
                instance.CheckIn();
                return true;
            }
            catch (Exception e)
            {
                iAddToListBox.AddToListBox(e.ToString());
                return false;
            }
        }




    }
}
