// <company="AVEVA Software, LLC">
// Copyright AVEVA Group Limited and its subsidiaries. All rights reserved.
// </copyright>
// ***********************************************************************
// THIS CODE AND INFORMATION ARE PROVIDED "AS IS" WITHOUT WARRANTY OF ANY
// KIND, EITHER EXPRESSED OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE
// IMPLIED WARRANTIES OF MERCHANTABILITY AND/OR FITNESS FOR A
// PARTICULAR PURPOSE.
// ***********************************************************************
using MQTTBrowser;
using Opc.Ua;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OPCUABrowser
{
    public class ModifiedProperty
    {
        public string Key { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
    }

    public class PropertyBagDiff
    {
        public List<string> AddedAttribute { get; set; } = new();
        public List<string> RemovedAttribute { get; set; } = new();
        public List<ModifiedProperty> ModifiedAttribute { get; set; } = new();

        public bool HasChanges =>
            AddedAttribute.Count > 0 || RemovedAttribute.Count > 0 || ModifiedAttribute.Count > 0;
    }

    public class InstanceChange
    {
        public string InstanceName { get; set; }
        public PropertyBagDiff PropertyBagDiff { get; set; }
    }

    public class TemplateChange
    {
        public string TemplateKey { get; set; }

        public List<string> AddedVariables { get; set; } = new();
        public List<string> RemovedVariables { get; set; } = new();

        public List<Instance> AddedInstances { get; set; } = new();
        public List<Instance> RemovedInstance { get; set; } = new();
        public List<InstanceChange> ModifiedInstances { get; set; } = new();
    }

    public class TemplateDiffResult
    {
        public List<Template> AddedTemplateKeys { get; set; } = new();
        public List<Template> RemovedTemplateKeys { get; set; } = new();
        public List<TemplateChange> ModifiedTemplates { get; set; } = new();

        public bool HasChanges =>
            AddedTemplateKeys.Any() || RemovedTemplateKeys.Any() || ModifiedTemplates.Any();
    }

    public static class TemplateManagerComparer
    {
        public static TemplateDiffResult Compare(TemplateManager oldManager, TemplateManager newManager)
        {
            var result = new TemplateDiffResult();

            var oldKeys = oldManager.templates.Keys.ToHashSet();
            var newKeys = newManager.templates.Keys.ToHashSet();

            result.AddedTemplateKeys = newKeys.Except(oldKeys)
             .Select(key => newManager.templates[key]) // Get the value for each new key
             .ToList();
            result.RemovedTemplateKeys = oldKeys.Except(newKeys)
                .Select(key => oldManager.templates[key]) // Get the value for each new key
             .ToList();

            foreach (var commonKey in oldKeys.Intersect(newKeys))
            {
                var oldTemplate = oldManager.templates[commonKey];
                var newTemplate = newManager.templates[commonKey];

                var change = new TemplateChange { TemplateKey = commonKey };

                // Compare Variables
                var oldVarKeys = oldTemplate.Variables.Keys.ToHashSet();
                var newVarKeys = newTemplate.Variables.Keys.ToHashSet();

                change.AddedVariables = newVarKeys.Except(oldVarKeys)
                     .Select(key => newTemplate.Variables[key].AppServerName) 
                      .ToList(); 
                change.RemovedVariables = oldVarKeys.Except(newVarKeys)
                      .Select(key => oldTemplate.Variables[key].AppServerName)
                      .ToList();

                // Compare Instances
                var oldInstances = oldTemplate.instances.ToDictionary(i => i.AppServerName);
                var newInstances = newTemplate.instances.ToDictionary(i => i.AppServerName);

                change.AddedInstances = newInstances.Values.Where(i => !oldInstances.ContainsKey(i.AppServerName)).ToList();
                change.RemovedInstance = oldInstances.Values.Where(i => !newInstances.ContainsKey(i.AppServerName)).ToList();
                

                foreach (var instanceKey in oldInstances.Keys.Intersect(newInstances.Keys))
                {
                    var oldInst = oldInstances[instanceKey];
                    var newInst = newInstances[instanceKey];

                    var pbDiff = ComparePropertyBags(oldInst.PropertyBag, newInst.PropertyBag);
                    if (pbDiff.HasChanges)
                    {
                        change.ModifiedInstances.Add(new InstanceChange
                        {
                            InstanceName = instanceKey,
                            PropertyBagDiff = pbDiff
                        });
                    }
                }

                if (change.AddedVariables.Any() || change.RemovedVariables.Any() ||
                    change.AddedInstances.Any() || change.RemovedInstance.Any() ||
                    change.ModifiedInstances.Any())
                {
                    result.ModifiedTemplates.Add(change);
                }
            }

            return result;
        }

        private static PropertyBagDiff ComparePropertyBags(
    ConcurrentDictionary<string, string> oldBag,
    ConcurrentDictionary<string, string> newBag)
        {
            var diff = new PropertyBagDiff();

            var oldKeys = oldBag.Keys.ToHashSet();
            var newKeys = newBag.Keys.ToHashSet();

            diff.AddedAttribute = newKeys.Except(oldKeys)
           .Select(key => key.Replace("_", "__").Replace(" ", "_").Replace("-", "_"))
           .ToList();

            diff.RemovedAttribute = oldKeys.Except(newKeys)
                .Select(key => key.Replace("_", "__").Replace(" ", "_").Replace("-", "_"))
                .ToList();

            foreach (var key in oldKeys.Intersect(newKeys))
            {
                string oldVal = oldBag[key];
                string newVal = newBag[key];
                if (oldVal != newVal)
                {
                    diff.ModifiedAttribute.Add(new ModifiedProperty
                    {
                        Key = key.Replace("_", "__").Replace(" ", "_").Replace("-", "_"),
                        OldValue = oldVal,
                        NewValue = newVal
                    });
                }
            }

            return diff;
        }
    }

}
