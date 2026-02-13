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
using System.Text.Json.Serialization;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.IO;
using System.ComponentModel.DataAnnotations;
using System.Collections.Concurrent;
using OPCUABrowser;

namespace MQTTBrowser
{
    public class Template
    {
        private readonly object _lock = new object();

        public string Name { get; set; }
        public string AppServerName { get; set; }

        public string ParentPath { get; set; }
        public List<Instance> instances { get; set; } = new List<Instance>();
        public ConcurrentDictionary<string, TemplateAttribute> Variables { get; set; } = new ConcurrentDictionary<string, TemplateAttribute>();

        public bool IsEquipment { get; set; }

        public int Level { get; set; }

        public string DerivedTemplate { get; set; }

        public ConcurrentDictionary<string, Object> PropertyBag { get; set; } = new ConcurrentDictionary<string, Object>();

        public bool IsSameVariableAs(List<string> veriables)
        {
            if (veriables == null)
                return false;

            // Check if the number of variables is the same
            if (Variables.Count != veriables.Count)
                return false;



            // Check if the names of variables match
            foreach (var key in Variables.Keys)
            {
                if (!veriables.Contains(key))
                    return false;
            }

            return true;
        }

        public bool IsSameAs(Template other)
        {
            if (other == null)
                return false;

            // Check if the number of variables is the same
            if (Variables.Count != other.Variables.Count)
                return false;


            if (this.Name != other.Name)
                return false;

            if (this.Level != other.Level)
                return false;

            // Check if the names of variables match
            foreach (var key in Variables.Keys)
            {
                if (!other.Variables.ContainsKey(key) || Variables[key].Name != other.Variables[key].Name)
                    return false;
            }

            return true;
        }

        public void AddInstance(Instance instance)
        {
            lock (_lock)
            {
                foreach (Instance instance2 in instances)
                {
                    if (instance2.MQTTTopic == instance.MQTTTopic)
                        return;
                }
                instances.Add(instance);
            }
        }

    }

    // Class representing an OPC UA variable
    public class TemplateAttribute
    {
        public string Name { get; set; }
        public string AppServerName { get; set; }

        public string DataType { get; set; }

        public ConcurrentDictionary<string, Object> PropertyBag { get; set; } = new ConcurrentDictionary<string, Object>();
    }

    public class Instance
    {
        public string Name { get; set; }

        public string MQTTTopic { get; set; }
        public string AppServerName { get; set; }
        public string ParentInstanceName { get; set; }

        public ConcurrentDictionary<string, string> PropertyBag { get; set; } = new ConcurrentDictionary<string, string>();
    }

    public class AttributeMetric
    {
        public string attributepath { get; set; }
        public string hierpath { get; set; }
        public int datatype { get; set; }
        public bool isarray { get; set; }
        public bool readOnly { get; set; }
    }

    public class Attributes
    {
        public List<Attribute> attributes { get; set; } = new List<Attribute>();

        public void Save(string fileName, string galaxyName)
        {
            var jsonString = JsonSerializer.Serialize(this);

            try
            {
                var path = @$"C:\\POC\\WW3\\OI.MQTT\{galaxyName}\{fileName}.json";
                var directory = Path.GetDirectoryName(path);
                if (!Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                // Write the JSON string to a file
                File.WriteAllText(path, jsonString);
            }
            finally { }
        }
    }
    public class Attribute
    {
        public string name { get; set; }
        public AttributeMetric metrics { get; set; }
    }

    public class TemplateManager
    {
        public ConcurrentDictionary<string, Template> templates { get; set; } = new ConcurrentDictionary<string, Template>(StringComparer.OrdinalIgnoreCase);

        // Method to remove duplicate templates from the map
        public void RemoveDuplicates()
        {
            var uniqueTemplates = new List<Template>();
            var keysToRemove = new List<string>();

            foreach (var entry in templates)
            {
                bool isDuplicate = false;
                foreach (var uniqueTemplate in uniqueTemplates)
                {
                    if (entry.Value.IsSameAs(uniqueTemplate))
                    {
                        isDuplicate = true;
                        foreach (var ins in entry.Value.instances)
                        {
                            uniqueTemplate.AddInstance(ins);
                        }
                        keysToRemove.Add(entry.Key);
                        break;
                    }
                }

                if (!isDuplicate)
                {
                    uniqueTemplates.Add(entry.Value);
                }
            }

            // Remove duplicate templates by key
            foreach (var key in keysToRemove)
            {
                Template value; 
                templates.TryRemove(key, out value);
            }
        }

        // Method to add a template to the map
        public void AddTemplate(IAddToListBox iAddToListBox, string key, Template template)
        {
            // If not a duplicate, add the template
            templates[key] = template;
            iAddToListBox.AddToListBox($"Template '{template.Name}' added successfully.");
        }

        public Template FindTemplateByFqn(string name, string parentPath)
        {
            foreach (var template in templates.Values)
            {
                if (template.Name.Equals(name, StringComparison.OrdinalIgnoreCase) 
                    && template.ParentPath.Equals(parentPath, StringComparison.OrdinalIgnoreCase))
                {
                    return template;
                }
            }
            return null; // Return null if no template is found
        }

        // Display the templates in the map
        //public void DisplayTemplates()
        //{
        //    foreach (var entry in templates)
        //    {
        //        iAddToListBox.AddToListBox($"Key: {entry.Key}, Template Name: {entry.Value.Name}, Level: {entry.Value.Level}");
        //    }
        //}

        public void SaveToJson(string filePath)
        {
            // Configure JsonSerializer options
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };

            // Serialize the root object to JSON
            var jsonString = JsonSerializer.Serialize(this);

            //@"C:\\MQTT.json"
            // Write the JSON string to a file
            File.WriteAllText(filePath, jsonString);
        }
    }
}
