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
using OPCUABrowser;
using System;
using System.Collections.Generic;

public static class HierarchicalTemplateDeleter
{
    /// <summary>
    /// Completely deletes a template including all hierarchical dependencies
    /// </summary>
    /// <param name="galaxy">Galaxy connection</param>
    /// <param name="templateName">Name of the template to delete</param>
    /// <returns>True if successful, false otherwise</returns>
    public static bool DeleteTemplate(IAddToListBox iAddToListBox, IGalaxy galaxy, string templateName)
    {
        try
        {
            iAddToListBox.AddToListBox($"\nHIERARCHICAL DELETE TEMPLATE: {templateName}");
            iAddToListBox.AddToListBox("=" + new string('=', 50));

            // Get the template
            ITemplate template = GetTemplate(galaxy, templateName);
            if (template == null)
            {
                iAddToListBox.AddToListBox($"✗ Template '{templateName}' not found");
                return false;
            }

            // Step 1: Delete all contained objects in the template itself
            if (!DeleteContainedObjects(iAddToListBox, galaxy, templateName))
            {
                iAddToListBox.AddToListBox($"✗ Failed to delete contained objects of template '{templateName}'");
                return false;
            }

            // Step 2: Delete all instances (with their contained instances) derived from this template
            if (!DeleteAllInstancesHierarchically(iAddToListBox, galaxy, templateName))
            {
                iAddToListBox.AddToListBox($"✗ Failed to delete instance hierarchy of template '{templateName}'");
                return false;
            }

            // Step 3: Delete all derived templates (recursively)
            if (!DeleteDerivedTemplates(iAddToListBox, galaxy, templateName))
            {
                iAddToListBox.AddToListBox($"✗ Failed to delete derived templates of '{templateName}'");
                return false;
            }

            // Step 4: Finally delete the template itself
            bool success = TryDeleteTemplate(iAddToListBox, template, templateName);

            if (success)
            {
                iAddToListBox.AddToListBox($"✓ SUCCESSFULLY DELETED TEMPLATE: {templateName}");
            }
            else
            {
                iAddToListBox.AddToListBox($"✗ FAILED TO DELETE TEMPLATE: {templateName}");
            }

            return success;
        }
        catch (Exception ex)
        {
            iAddToListBox.AddToListBox($"✗ Exception in hierarchical delete: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Deletes all instances derived from template, including their contained instances
    /// </summary>
    private static bool DeleteAllInstancesHierarchically(IAddToListBox iAddToListBox, IGalaxy galaxy, string templateName)
    {
        try
        {
            iAddToListBox.AddToListBox($"\n2. Deleting instance hierarchy of '{templateName}'...");
            iAddToListBox.AddToListBox("-" + new string('-', 40));

            IgObjects instances = galaxy.QueryObjects(
                EgObjectIsTemplateOrInstance.gObjectIsInstance,
                EConditionType.derivedOrInstantiatedFrom,
                templateName,
                EMatch.MatchCondition);

            if (!galaxy.CommandResult.Successful)
            {
                iAddToListBox.AddToListBox($"Failed to query instances: {galaxy.CommandResult.Text}");
                return true; // Continue even if query fails
            }

            iAddToListBox.AddToListBox($"Found {instances.count} instances to delete hierarchically");

            // Collect all instance names first to avoid collection modification issues
            var instanceNames = new List<string>();
            for (int i = 1; i <= instances.count; i++)
            {
                try
                {
                    IInstance instance = instances[i] as IInstance;
                    if (instance != null)
                    {
                        instanceNames.Add(instance.Tagname);
                    }
                }
                catch (Exception ex)
                {
                    iAddToListBox.AddToListBox($"  ✗ Exception accessing instance: {ex.Message}");
                }
            }

            // Delete each instance hierarchically
            foreach (string instanceName in instanceNames)
            {
                iAddToListBox.AddToListBox($"  Processing instance: {instanceName}");
                if (!DeleteSingleInstanceHierarchically(iAddToListBox, galaxy, instanceName))
                {
                    iAddToListBox.AddToListBox($"  ✗ Failed to delete instance hierarchy: {instanceName}");
                }
                else
                {
                    iAddToListBox.AddToListBox($"  ✓ Deleted instance hierarchy: {instanceName}");
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            iAddToListBox.AddToListBox($"Exception deleting instance hierarchy: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Deletes a single instance and all instances contained within it
    /// </summary>
    private static bool DeleteSingleInstanceHierarchically(IAddToListBox iAddToListBox, IGalaxy galaxy, string instanceName)
    {
        try
        {
            iAddToListBox.AddToListBox($"    Deleting contained instances of '{instanceName}'...");

            // First, find and delete all instances contained within this instance
            IgObjects containedInstances = galaxy.QueryObjects(
                EgObjectIsTemplateOrInstance.gObjectIsInstance,
                EConditionType.containedBy,
                instanceName,
                EMatch.MatchCondition);

            if (galaxy.CommandResult.Successful && containedInstances.count > 0)
            {
                iAddToListBox.AddToListBox($"    Found {containedInstances.count} contained instances");

                // Collect contained instance names
                var containedInstanceNames = new List<string>();
                for (int i = 1; i <= containedInstances.count; i++)
                {
                    try
                    {
                        IInstance containedInstance = containedInstances[i] as IInstance;
                        if (containedInstance != null)
                        {
                            containedInstanceNames.Add(containedInstance.Tagname);
                        }
                    }
                    catch (Exception ex)
                    {
                        iAddToListBox.AddToListBox($"      ✗ Exception accessing contained instance: {ex.Message}");
                    }
                }

                // Recursively delete each contained instance
                foreach (string containedInstanceName in containedInstanceNames)
                {
                    iAddToListBox.AddToListBox($"      Deleting contained instance: {containedInstanceName}");
                    if (!DeleteSingleInstanceHierarchically(iAddToListBox, galaxy, containedInstanceName))
                    {
                        iAddToListBox.AddToListBox($"      ✗ Failed to delete contained instance: {containedInstanceName}");
                    }
                    else
                    {
                        iAddToListBox.AddToListBox($"      ✓ Deleted contained instance: {containedInstanceName}");
                    }
                }
            }

            // Now delete the main instance itself
            iAddToListBox.AddToListBox($"    Deleting main instance: {instanceName}");
            return TryDeleteInstance(iAddToListBox, galaxy, instanceName);
        }
        catch (Exception ex)
        {
            iAddToListBox.AddToListBox($"    ✗ Exception in hierarchical instance delete: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Tries to delete a single instance with different force options
    /// </summary>
    private static bool TryDeleteInstance(IAddToListBox iAddToListBox, IGalaxy galaxy, string instanceName)
    {
        try
        {
            // Get the instance
            string[] tagnames = { instanceName };
            IgObjects queryResult = galaxy.QueryObjectsByName(
                EgObjectIsTemplateOrInstance.gObjectIsInstance, ref tagnames);

            if (!galaxy.CommandResult.Successful || queryResult.count == 0)
            {
                iAddToListBox.AddToListBox($"      Instance '{instanceName}' not found (may already be deleted)");
                return true; // Consider this success if already gone
            }

            IInstance instance = queryResult[1] as IInstance;
            if (instance == null)
            {
                iAddToListBox.AddToListBox($"      Could not cast '{instanceName}' to IInstance");
                return false;
            }

            // Try different delete options
            var deleteOptions = new[]
            {
                EForceDeleteInstanceOption.undeployIfDeployed,
                EForceDeleteInstanceOption.undeployIfNotRunningOnScan
            };

            foreach (var option in deleteOptions)
            {
                try
                {
                    instance.DeleteInstance(option);

                    if (instance.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"      ✓ Deleted instance '{instanceName}' with option: {option}");
                        return true;
                    }
                    else
                    {
                        iAddToListBox.AddToListBox($"      Failed with option {option}: {instance.CommandResult.Text}");
                    }
                }
                catch (Exception ex)
                {
                    iAddToListBox.AddToListBox($"      Exception with option {option}: {ex.Message}");
                }
            }

            iAddToListBox.AddToListBox($"      ✗ All delete options failed for instance '{instanceName}'");
            return false;
        }
        catch (Exception ex)
        {
            iAddToListBox.AddToListBox($"      ✗ Exception deleting instance '{instanceName}': {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Deletes all objects contained within the template
    /// </summary>
    private static bool DeleteContainedObjects(IAddToListBox iAddToListBox, IGalaxy galaxy, string templateName)
    {
        try
        {
            iAddToListBox.AddToListBox($"\n1. Deleting contained objects of template '{templateName}'...");
            iAddToListBox.AddToListBox("-" + new string('-', 40));

            // Query for all templates contained by this template
            IgObjects containedTemplates = galaxy.QueryObjects(
                EgObjectIsTemplateOrInstance.gObjectIsTemplate,
                EConditionType.containedBy,
                templateName,
                EMatch.MatchCondition);

            if (galaxy.CommandResult.Successful && containedTemplates.count > 0)
            {
                iAddToListBox.AddToListBox($"Found {containedTemplates.count} contained template objects");

                var containedTemplateNames = new List<string>();
                for (int i = 1; i <= containedTemplates.count; i++)
                {
                    try
                    {
                        ITemplate containedTemplate = containedTemplates[i] as ITemplate;
                        if (containedTemplate != null)
                        {
                            containedTemplateNames.Add(containedTemplate.Tagname);
                        }
                    }
                    catch (Exception ex)
                    {
                        iAddToListBox.AddToListBox($"  ✗ Exception accessing contained template: {ex.Message}");
                    }
                }

                // Recursively delete contained templates
                foreach (string containedName in containedTemplateNames)
                {
                    iAddToListBox.AddToListBox($"  Deleting contained template: {containedName}");
                    if (DeleteTemplate(iAddToListBox, galaxy, containedName))
                    {
                        iAddToListBox.AddToListBox($"  ✓ Deleted contained template: {containedName}");
                    }
                    else
                    {
                        iAddToListBox.AddToListBox($"  ✗ Failed to delete contained template: {containedName}");
                    }
                }
            }

            // Also check for contained instances at template level
            IgObjects containedInstances = galaxy.QueryObjects(
                EgObjectIsTemplateOrInstance.gObjectIsInstance,
                EConditionType.containedBy,
                templateName,
                EMatch.MatchCondition);

            if (galaxy.CommandResult.Successful && containedInstances.count > 0)
            {
                iAddToListBox.AddToListBox($"Found {containedInstances.count} contained instance objects in template");

                var containedInstanceNames = new List<string>();
                for (int i = 1; i <= containedInstances.count; i++)
                {
                    try
                    {
                        IInstance containedInstance = containedInstances[i] as IInstance;
                        if (containedInstance != null)
                        {
                            containedInstanceNames.Add(containedInstance.Tagname);
                        }
                    }
                    catch (Exception ex)
                    {
                        iAddToListBox.AddToListBox($"  ✗ Exception accessing contained instance: {ex.Message}");
                    }
                }

                // Delete contained instances hierarchically
                foreach (string containedName in containedInstanceNames)
                {
                    iAddToListBox.AddToListBox($"  Deleting contained instance: {containedName}");
                    if (DeleteSingleInstanceHierarchically(iAddToListBox, galaxy, containedName))
                    {
                        iAddToListBox.AddToListBox($"  ✓ Deleted contained instance hierarchy: {containedName}");
                    }
                    else
                    {
                        iAddToListBox.AddToListBox($"  ✗ Failed to delete contained instance: {containedName}");
                    }
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            iAddToListBox.AddToListBox($"Exception deleting contained objects: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Deletes all templates derived from the template
    /// </summary>
    private static bool DeleteDerivedTemplates(IAddToListBox iAddToListBox, IGalaxy galaxy, string templateName)
    {
        try
        {
            iAddToListBox.AddToListBox($"\n3. Deleting derived templates of '{templateName}'...");
            iAddToListBox.AddToListBox("-" + new string('-', 35));

            IgObjects derivedTemplates = galaxy.QueryObjects(
                EgObjectIsTemplateOrInstance.gObjectIsTemplate,
                EConditionType.derivedOrInstantiatedFrom,
                templateName,
                EMatch.MatchCondition);

            if (!galaxy.CommandResult.Successful)
            {
                iAddToListBox.AddToListBox($"Failed to query derived templates: {galaxy.CommandResult.Text}");
                return true;
            }

            iAddToListBox.AddToListBox($"Found {derivedTemplates.count} derived templates to delete");

            var derivedTemplateNames = new List<string>();
            for (int i = 1; i <= derivedTemplates.count; i++)
            {
                try
                {
                    ITemplate derivedTemplate = derivedTemplates[i] as ITemplate;
                    if (derivedTemplate != null)
                    {
                        derivedTemplateNames.Add(derivedTemplate.Tagname);
                    }
                }
                catch (Exception ex)
                {
                    iAddToListBox.AddToListBox($"  ✗ Exception accessing derived template: {ex.Message}");
                }
            }

            // Recursively delete derived templates
            foreach (string derivedTemplateName in derivedTemplateNames)
            {
                iAddToListBox.AddToListBox($"  Deleting derived template: {derivedTemplateName}");
                if (DeleteTemplate(iAddToListBox, galaxy, derivedTemplateName))
                {
                    iAddToListBox.AddToListBox($"  ✓ Deleted derived template: {derivedTemplateName}");
                }
                else
                {
                    iAddToListBox.AddToListBox($"  ✗ Failed to delete derived template: {derivedTemplateName}");
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            iAddToListBox.AddToListBox($"Exception deleting derived templates: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Tries to delete the template with different force options
    /// </summary>
    private static bool TryDeleteTemplate(IAddToListBox iAddToListBox, ITemplate template, string templateName)
    {
        iAddToListBox.AddToListBox($"\n4. Deleting main template '{templateName}'...");
        iAddToListBox.AddToListBox("-" + new string('-', 30));

        var deleteOptions = new[]
        {
            EForceDeleteTemplateOption.cascadeDeleteUndeployDescendentsIfRunning,
            EForceDeleteTemplateOption.cascadeDeleteUndeployDescendentsIfRunningOffScan,
            EForceDeleteTemplateOption.cascadeDeleteDontUndeploy,
            EForceDeleteTemplateOption.dontForceTemplateDelete
        };

        foreach (var option in deleteOptions)
        {
            try
            {
                iAddToListBox.AddToListBox($"  Trying delete with option: {option}");
                template.DeleteTemplate(option);

                if (template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"  ✓ Successfully deleted template with option: {option}");
                    return true;
                }
                else
                {
                    iAddToListBox.AddToListBox($"  Failed with option {option}: {template.CommandResult.Text}");
                }
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"  Exception with option {option}: {ex.Message}");
            }
        }

        return false;
    }

    /// <summary>
    /// Helper method to get template
    /// </summary>
    private static ITemplate GetTemplate(IGalaxy galaxy, string templateName)
    {
        try
        {
            string[] tagnames = { templateName };
            IgObjects queryResult = galaxy.QueryObjectsByName(
                EgObjectIsTemplateOrInstance.gObjectIsTemplate, ref tagnames);

            if (!galaxy.CommandResult.Successful || queryResult.count == 0)
            {
                return null;
            }

            return queryResult[1] as ITemplate;
        }
        catch
        {
            return null;
        }
    }
}

// Usage example
