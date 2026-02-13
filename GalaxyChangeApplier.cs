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
using System.Linq;

namespace GalaxyUpdate
{
    public static class GalaxyChangeApplier
    {
        /// <summary>
        /// Applies all changes from TemplateDiffResult to the Galaxy
        /// </summary>
        /// <param name="galaxyName">Name of the galaxy to update</param>
        /// <param name="diffResult">The differences to apply</param>
        /// <returns>True if all changes applied successfully</returns>
        public static bool ApplyChanges(IAddToListBox iAddToListBox,string galaxyName, string login, string password, TemplateDiffResult diffResult, string providerName, string groupName)
        {
            try
            {
                // Get galaxy connection
                IGalaxy galaxy = EditGalaxyHelper.GetGalaxy(iAddToListBox, galaxyName);
                if (galaxy == null)
                {
                    iAddToListBox.AddToListBox("Failed to connect to galaxy");
                    return false;
                }

                // Login to galaxy
                if (!EditGalaxyHelper.LoginGalaxy(iAddToListBox,galaxy, login, password))
                {
                    iAddToListBox.AddToListBox("Failed to login to galaxy");
                    return false;
                }

                iAddToListBox.AddToListBox($"Applying changes to galaxy: {galaxyName}");
                iAddToListBox.AddToListBox("=" + new string('=', 50));

                bool allSuccess = true;

                // Apply template changes
                allSuccess &= ApplyTemplateChanges(iAddToListBox, galaxy, diffResult, providerName, groupName);

                // Logout
                galaxy.Logout();

                iAddToListBox.AddToListBox("=" + new string('=', 50));
                iAddToListBox.AddToListBox($"Changes application completed. Success: {allSuccess}");

                return allSuccess;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception applying changes: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Applies template-level changes
        /// </summary>
        private static bool ApplyTemplateChanges(IAddToListBox iAddToListBox,IGalaxy galaxy, TemplateDiffResult diffResult, string providerName, string groupName)
        {
            bool success = true;

            // Remove templates
            foreach (var templateKey in diffResult.RemovedTemplateKeys)
            {
                iAddToListBox.AddToListBox($"\nRemoving template: {templateKey.AppServerName}");
                success &= HierarchicalTemplateDeleter.DeleteTemplate(iAddToListBox,galaxy, "$"+templateKey.AppServerName);
            }

            // Add templates (assuming they derive from $UserDefined)
            foreach (var templateKey in diffResult.AddedTemplateKeys)
            {
                iAddToListBox.AddToListBox($"\nAdding template: {templateKey.AppServerName}");
                success &= EditGalaxyHelper.AddTemplate(iAddToListBox, galaxy, "$UserDefined", "$"+templateKey.AppServerName, templateKey.Level, templateKey);
            }

            // Modify existing templates
            foreach (var templateChange in diffResult.ModifiedTemplates)
            {
                iAddToListBox.AddToListBox($"\nModifying template: {templateChange.TemplateKey}");
                success &= ApplyTemplateModifications(iAddToListBox, galaxy, templateChange, providerName, groupName);
            }

            return success;
        }

        /// <summary>
        /// Applies modifications to a specific template
        /// </summary>
        private static bool ApplyTemplateModifications(IAddToListBox iAddToListBox, IGalaxy galaxy, TemplateChange templateChange, string providerName, string groupName)
        {
            bool success = true;

            // Get the template
            ITemplate template = EditGalaxyHelper.GetTemplate(iAddToListBox,galaxy, templateChange.TemplateKey);
            if (template == null)
            {
                iAddToListBox.AddToListBox($"Failed to get template: {templateChange.TemplateKey}");
                return false;
            }

            // Apply variable changes (UDAs)
            success &= ApplyVariableChanges(iAddToListBox,template, templateChange);

            // Apply instance changes
            success &= ApplyInstanceChanges(iAddToListBox,galaxy, templateChange, providerName, groupName);

            return success;
        }

        /// <summary>
        /// Applies variable (UDA) changes to a template
        /// </summary>
        private static bool ApplyVariableChanges(IAddToListBox iAddToListBox,ITemplate template, TemplateChange templateChange)
        {
            bool success = true;

            // Remove variables
            foreach (var variableName in templateChange.RemovedVariables)
            {
                iAddToListBox.AddToListBox($"  Removing variable: {variableName}");
                success &= EditGalaxyHelper.DeleteAttributeFromTemplate(iAddToListBox,
                    template, templateChange.TemplateKey, variableName);
            }

            // Add variables (assuming string type for simplicity)
            foreach (var variableName in templateChange.AddedVariables)
            {
                iAddToListBox.AddToListBox($"  Adding variable: {variableName}");
                success &= EditGalaxyHelper.AddAttributeToTemplate(iAddToListBox,
                    template, variableName, MxDataType.MxString);
            }

            return success;
        }

        /// <summary>
        /// Applies instance changes
        /// </summary>
        private static bool ApplyInstanceChanges(IAddToListBox iAddToListBox,IGalaxy galaxy, TemplateChange templateChange, string providerName, string groupName)
        {
            bool success = true;

            // Remove instances
            foreach (var instanceName in templateChange.RemovedInstance)
            {
                iAddToListBox.AddToListBox($"  Removing instance: {instanceName}");
                success &= EditGalaxyHelper.RemoveInstance(iAddToListBox, galaxy, instanceName.AppServerName);
            }

            // Add instances
            foreach (var instance in templateChange.AddedInstances)
            {
                iAddToListBox.AddToListBox($"  Adding instance: {instance.Name}");
                success &= EditGalaxyHelper.AddInstance(iAddToListBox, galaxy, templateChange.TemplateKey, instance.AppServerName);

                // Apply property bag values
                if (instance.PropertyBag.Any())
                {
                    success &= ApplyInstanceProperties(iAddToListBox, galaxy, instance, providerName, groupName);
                }
            }

            // Modify existing instances
            foreach (var instanceChange in templateChange.ModifiedInstances)
            {
                iAddToListBox.AddToListBox($"  Modifying instance: {instanceChange.InstanceName}");
                success &= ApplyInstancePropertyChanges(iAddToListBox,galaxy, instanceChange, providerName, groupName);
            }

            return success;
        }

        /// <summary>
        /// Applies property values to a newly created instance
        /// </summary>
        private static bool ApplyInstanceProperties(IAddToListBox iAddToListBox,IGalaxy galaxy, Instance instance, string providerName, string groupName)
        {
            try
            {
                IInstance galaxyInstance = EditGalaxyHelper.GetInstance(iAddToListBox, galaxy, false, instance.Name);
                if (galaxyInstance == null)
                {
                    iAddToListBox.AddToListBox($"Failed to get instance: {instance.Name}");
                    return false;
                }

                var propertyDict = new Dictionary<string, string>();
                foreach (var property in instance.PropertyBag)
                {
                    propertyDict[property.Key] = property.Value;
                }

                return EditGalaxyHelper.ChangeAttrIOValues(iAddToListBox,galaxyInstance, propertyDict, providerName, groupName);
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception applying instance properties: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Applies property changes to an existing instance
        /// </summary>
        private static bool ApplyInstancePropertyChanges(IAddToListBox iAddToListBox,IGalaxy galaxy, InstanceChange instanceChange, string providerName, string groupName)
        {
            try
            {
                IInstance instance = EditGalaxyHelper.GetInstance(iAddToListBox, galaxy, false, instanceChange.InstanceName);
                if (instance == null)
                {
                    iAddToListBox.AddToListBox($"Failed to get instance: {instanceChange.InstanceName}");
                    return false;
                }

                var propertyDict = new Dictionary<string, string>();

                // Apply modified properties
                foreach (var modifiedProp in instanceChange.PropertyBagDiff.ModifiedAttribute)
                {
                    iAddToListBox.AddToListBox($"    Changing {modifiedProp.Key}: {modifiedProp.OldValue} → {modifiedProp.NewValue}");
                    propertyDict[modifiedProp.Key] = modifiedProp.NewValue;
                }

                // Apply added properties
                //foreach (var addedProp in instanceChange.PropertyBagDiff.AddedAttribute)
                //{
                //    iAddToListBox.AddToListBox($"    Adding property: {addedProp}");
                //    // Note: You'll need to provide the value for added properties
                //    // propertyDict[addedProp] = "default_value";
                //}

                if (propertyDict.Any())
                {
                    return EditGalaxyHelper.ChangeAttrIOValues(iAddToListBox, instance, propertyDict, providerName, groupName);
                }

                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception applying instance property changes: {ex.Message}");
                return false;
            }
        }

        ///// <summary>
        ///// Simple method to apply only template and instance changes (no attributes)
        ///// </summary>
        //public static bool ApplySimpleChanges(string galaxyName, TemplateDiffResult diffResult)
        //{
        //    IGalaxy galaxy = EditGalaxyHelper.GetGalaxy(galaxyName);
        //    if (galaxy == null || !EditGalaxyHelper.LoginGalaxy(galaxy))
        //    {
        //        return false;
        //    }

        //    bool success = true;

        //    // Remove templates
        //    foreach (var templateKey in diffResult.RemovedTemplateKeys)
        //    {
        //        success &= HierarchicalTemplateDeleter.DeleteTemplate(galaxy, templateKey.AppServerName);
        //    }

        //    // Add templates
        //    foreach (var templateKey in diffResult.AddedTemplateKeys)
        //    {
        //        success &= EditGalaxyHelper.AddTemplate(galaxy, "$Area", templateKey.AppServerName);
        //    }

        //    // Handle instances for modified templates
        //    foreach (var templateChange in diffResult.ModifiedTemplates)
        //    {
        //        // Remove instances
        //        foreach (var instanceName in templateChange.RemovedInstance)
        //        {
        //            success &= EditGalaxyHelper.RemoveInstance(galaxy, instanceName.AppServerName);
        //        }

        //        // Add instances
        //        foreach (var instance in templateChange.AddedInstances)
        //        {
        //            success &= EditGalaxyHelper.AddInstance(galaxy, templateChange.TemplateKey, instance.Name);
        //        }
        //    }

        //    galaxy.Logout();
        //    return success;
        //}
    }
}
