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
using System.Linq;
namespace GalaxyUpdate
{
    using System;
    using ArchestrA.GRAccess;
    using OPCUABrowser;

    internal static class TemplateAttributeManager
    {
        /// <summary>
        /// Adds a User Defined Attribute (UDA) to a template
        /// </summary>
        /// <param name="template">The template to add the UDA to</param>
        /// <param name="udaName">Name of the UDA</param>
        /// <param name="dataType">Data type of the UDA</param>
        /// <param name="category">Category of the UDA</param>
        /// <param name="security">Security classification</param>
        /// <param name="isArray">Whether the UDA is an array</param>
        /// <param name="arraySize">Size of the array (if isArray is true)</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool AddUDAToTemplate(
            IAddToListBox iAddToListBox,
            ITemplate template,
            string udaName,
            MxDataType dataType = MxDataType.MxString,
            MxAttributeCategory category = MxAttributeCategory.MxCategoryWriteable_USC_Lockable,
            MxSecurityClassification security = MxSecurityClassification.MxSecurityOperate,
            bool isArray = false,
            int arraySize = 0)
        {
            try
            {
                iAddToListBox.AddToListBox($"Adding UDA '{udaName}' to template '{template.Tagname}'");

                // Check if template is checked out
                if (template.CheckoutStatus != ECheckoutStatus.checkedOutToMe)
                {
                    iAddToListBox.AddToListBox("Template is not checked out. Checking out...");
                    template.CheckOut();
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to check out template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                // Add the UDA
                object arrayElementCount = isArray ? (object)arraySize : null;
                template.AddUDA(udaName, dataType, category, security, isArray, arrayElementCount);

                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to add UDA: {template.CommandResult.Text}");
                    iAddToListBox.AddToListBox($"Custom message: {template.CommandResult.CustomMessage}");
                    return false;
                }

                iAddToListBox.AddToListBox($"Successfully added UDA '{udaName}' to template");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception adding UDA: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Adds an extension primitive to a template
        /// </summary>
        /// <param name="template">The template to add the extension to</param>
        /// <param name="extensionType">Type of extension (e.g., "ScriptExtension", "AttributeExtension")</param>
        /// <param name="extensionName">Name of the extension</param>
        /// <param name="isObjectExtension">Whether this is an object extension</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool AddExtensionToTemplate(
            IAddToListBox iAddToListBox,
            ITemplate template,
            string extensionType,
            string extensionName,
            bool isObjectExtension = false)
        {
            try
            {
                iAddToListBox.AddToListBox($"Adding extension '{extensionName}' of type '{extensionType}' to template '{template.Tagname}'");

                // Check if template is checked out
                if (template.CheckoutStatus != ECheckoutStatus.checkedOutToMe)
                {
                    iAddToListBox.AddToListBox("Template is not checked out. Checking out...");
                    template.CheckOut();
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to check out template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                // Add the extension
                template.AddExtensionPrimitive(extensionType, extensionName, isObjectExtension);

                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to add extension: {template.CommandResult.Text}");
                    iAddToListBox.AddToListBox($"Custom message: {template.CommandResult.CustomMessage}");
                    return false;
                }

                iAddToListBox.AddToListBox($"Successfully added extension '{extensionName}' to template");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception adding extension: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Complete method to add multiple UDAs to a template with save and check-in
        /// </summary>
        /// <param name="galaxy">Galaxy connection</param>
        /// <param name="templateName">Name of the template</param>
        /// <param name="udas">Array of UDA definitions</param>
        /// <param name="checkInComment">Comment for check-in</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool AddMultipleUDAsToTemplate(
            IAddToListBox iAddToListBox,
            IGalaxy galaxy,
            string templateName,
            UDADefinition[] udas,
            string checkInComment = "Added UDAs via API")
        {
            ITemplate template = null;
            bool wasCheckedOut = false;

            try
            {
                // Get the template
                template = GetTemplate(galaxy, templateName);
                if (template == null)
                {
                    iAddToListBox.AddToListBox($"Template '{templateName}' not found");
                    return false;
                }

                // Check current checkout status
                wasCheckedOut = (template.CheckoutStatus == ECheckoutStatus.checkedOutToMe);

                // Check out if not already checked out
                if (!wasCheckedOut)
                {
                    template.CheckOut();
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to check out template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                // Add all UDAs
                foreach (var uda in udas)
                {
                    iAddToListBox.AddToListBox($"Adding UDA: {uda.Name}");

                    object arrayElementCount = uda.IsArray ? (object)uda.ArraySize : null;
                    template.AddUDA(
                        uda.Name,
                        uda.DataType,
                        uda.Category,
                        uda.Security,
                        uda.IsArray,
                        arrayElementCount);

                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to add UDA '{uda.Name}': {template.CommandResult.Text}");
                        // Undo checkout and return false
                        if (!wasCheckedOut)
                        {
                            template.UndoCheckOut();
                        }
                        return false;
                    }
                }

                // Save the template
                template.Save();
                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to save template: {template.CommandResult.Text}");
                    if (!wasCheckedOut)
                    {
                        template.UndoCheckOut();
                    }
                    return false;
                }

                // Check in the template (only if we checked it out)
                if (!wasCheckedOut)
                {
                    template.CheckIn(checkInComment);
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to check in template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                iAddToListBox.AddToListBox($"Successfully added {udas.Length} UDAs to template '{templateName}'");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception in AddMultipleUDAsToTemplate: {ex.Message}");

                // Cleanup on error
                if (template != null && !wasCheckedOut &&
                    template.CheckoutStatus == ECheckoutStatus.checkedOutToMe)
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
        /// Helper method to get a template safely
        /// </summary>
        private static ITemplate GetTemplate(IGalaxy galaxy, string templateName)
        {
            try
            {
                string[] tagnames = { templateName };
                IgObjects queryResult = galaxy.QueryObjectsByName(
                    EgObjectIsTemplateOrInstance.gObjectIsTemplate,
                    ref tagnames);

                if (!galaxy.CommandResult.Successful )
                {
                    return null;
                }

                IgObject templateObj = queryResult[1];
                return templateObj as ITemplate;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Deletes a UDA from a template
        /// </summary>
        /// <param name="template">The template to delete the UDA from</param>
        /// <param name="udaName">Name of the UDA to delete</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool DeleteUDAFromTemplate(IAddToListBox iAddToListBox,ITemplate template, string udaName)
        {
            try
            {
                iAddToListBox.AddToListBox($"Deleting UDA '{udaName}' from template '{template.Tagname}'");

                // Check if template is checked out
                if (template.CheckoutStatus != ECheckoutStatus.checkedOutToMe)
                {
                    iAddToListBox.AddToListBox("Template is not checked out. Checking out...");
                    template.CheckOut();
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to check out template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                // Delete the UDA
                template.DeleteUDA(udaName);

                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to delete UDA: {template.CommandResult.Text}");
                    iAddToListBox.AddToListBox($"Custom message: {template.CommandResult.CustomMessage}");
                    return false;
                }

                iAddToListBox.AddToListBox($"Successfully deleted UDA '{udaName}' from template");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception deleting UDA: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Updates an existing UDA in a template
        /// </summary>
        /// <param name="template">The template containing the UDA</param>
        /// <param name="udaName">Name of the UDA to update</param>
        /// <param name="newDataType">New data type</param>
        /// <param name="newCategory">New category</param>
        /// <param name="newSecurity">New security classification</param>
        /// <param name="newIsArray">Whether the UDA should be an array</param>
        /// <param name="newArraySize">New array size (if array)</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool UpdateUDAInTemplate(
            IAddToListBox iAddToListBox,
            ITemplate template,
            string udaName,
            MxDataType newDataType,
            MxAttributeCategory newCategory,
            MxSecurityClassification newSecurity,
            bool newIsArray = false,
            int newArraySize = 0)
        {
            try
            {
                iAddToListBox.AddToListBox($"Updating UDA '{udaName}' in template '{template.Tagname}'");

                // Check if template is checked out
                if (template.CheckoutStatus != ECheckoutStatus.checkedOutToMe)
                {
                    iAddToListBox.AddToListBox("Template is not checked out. Checking out...");
                    template.CheckOut();
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to check out template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                // Update the UDA - using XML format for UDA info parameter
                string udaXmlInfo = $"<UDA Name=\"{udaName}\" />";
                object arrayElementCount = newIsArray ? (object)newArraySize : null;

                template.UpdateUDA(udaXmlInfo, newDataType, newCategory, newSecurity, newIsArray, arrayElementCount);

                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to update UDA: {template.CommandResult.Text}");
                    iAddToListBox.AddToListBox($"Custom message: {template.CommandResult.CustomMessage}");
                    return false;
                }

                iAddToListBox.AddToListBox($"Successfully updated UDA '{udaName}' in template");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception updating UDA: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Renames a UDA in a template
        /// </summary>
        /// <param name="template">The template containing the UDA</param>
        /// <param name="oldUdaName">Current name of the UDA</param>
        /// <param name="newUdaName">New name for the UDA</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool RenameUDAInTemplate(IAddToListBox iAddToListBox, ITemplate template, string oldUdaName, string newUdaName)
        {
            try
            {
                iAddToListBox.AddToListBox($"Renaming UDA from '{oldUdaName}' to '{newUdaName}' in template '{template.Tagname}'");

                // Check if template is checked out
                if (template.CheckoutStatus != ECheckoutStatus.checkedOutToMe)
                {
                    iAddToListBox.AddToListBox("Template is not checked out. Checking out...");
                    template.CheckOut();
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to check out template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                // Rename the UDA
                template.RenameUDA(oldUdaName, newUdaName);

                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to rename UDA: {template.CommandResult.Text}");
                    iAddToListBox.AddToListBox($"Custom message: {template.CommandResult.CustomMessage}");
                    return false;
                }

                iAddToListBox.AddToListBox($"Successfully renamed UDA from '{oldUdaName}' to '{newUdaName}'");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception renaming UDA: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Deletes an extension primitive from a template
        /// </summary>
        /// <param name="template">The template to delete the extension from</param>
        /// <param name="extensionType">Type of extension to delete</param>
        /// <param name="extensionName">Name of the extension to delete</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool DeleteExtensionFromTemplate(IAddToListBox iAddToListBox, ITemplate template, string extensionType, string extensionName)
        {
            try
            {
                iAddToListBox.AddToListBox($"Deleting extension '{extensionName}' of type '{extensionType}' from template '{template.Tagname}'");

                // Check if template is checked out
                if (template.CheckoutStatus != ECheckoutStatus.checkedOutToMe)
                {
                    iAddToListBox.AddToListBox("Template is not checked out. Checking out...");
                    template.CheckOut();
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to check out template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                // Delete the extension
                template.DeleteExtensionPrimitive(extensionType, extensionName);

                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to delete extension: {template.CommandResult.Text}");
                    iAddToListBox.AddToListBox($"Custom message: {template.CommandResult.CustomMessage}");
                    return false;
                }

                iAddToListBox.AddToListBox($"Successfully deleted extension '{extensionName}' from template");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception deleting extension: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Renames an extension primitive in a template
        /// </summary>
        /// <param name="template">The template containing the extension</param>
        /// <param name="oldExtensionName">Current name of the extension</param>
        /// <param name="newExtensionName">New name for the extension</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool RenameExtensionInTemplate(IAddToListBox iAddToListBox, ITemplate template, string oldExtensionName, string newExtensionName)
        {
            try
            {
                iAddToListBox.AddToListBox($"Renaming extension from '{oldExtensionName}' to '{newExtensionName}' in template '{template.Tagname}'");

                // Check if template is checked out
                if (template.CheckoutStatus != ECheckoutStatus.checkedOutToMe)
                {
                    iAddToListBox.AddToListBox("Template is not checked out. Checking out...");
                    template.CheckOut();
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to check out template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                // Rename the extension
                template.RenameExtensionPrimitive(oldExtensionName, newExtensionName);

                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to rename extension: {template.CommandResult.Text}");
                    iAddToListBox.AddToListBox($"Custom message: {template.CommandResult.CustomMessage}");
                    return false;
                }

                iAddToListBox.AddToListBox($"Successfully renamed extension from '{oldExtensionName}' to '{newExtensionName}'");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception renaming extension: {ex.Message}");
                return false;
            }
        }

        

        /// <summary>
        /// Helper method to determine if an attribute is a UDA
        /// </summary>
        private static bool IsUDA(IAttribute attr)
        {
            try
            {
                // UDAs typically have categories that indicate they are user-defined
                var category = attr.AttributeCategory;
                return category == MxAttributeCategory.MxCategoryWriteable_USC_Lockable ||
                       category == MxAttributeCategory.MxCategoryWriteable_UC_Lockable ||
                       category == MxAttributeCategory.MxCategoryWriteable_USC ||
                       category == MxAttributeCategory.MxCategoryWriteable_UC;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Complete method to manage UDAs with add, update, delete operations
        /// </summary>
        /// <param name="galaxy">Galaxy connection</param>
        /// <param name="templateName">Name of the template</param>
        /// <param name="operations">Array of UDA operations to perform</param>
        /// <param name="checkInComment">Comment for check-in</param>
        /// <returns>True if all operations successful</returns>
        public static bool ManageUDAsInTemplate(IAddToListBox iAddToListBox,
            IGalaxy galaxy,
            string templateName,
            UDAOperation[] operations,
            string checkInComment = "UDA management operations")
        {
            ITemplate template = null;
            bool wasCheckedOut = false;

            try
            {
                // Get the template
                template = GetTemplate(galaxy, templateName);
                if (template == null)
                {
                    iAddToListBox.AddToListBox($"Template '{templateName}' not found");
                    return false;
                }

                // Check current checkout status
                wasCheckedOut = (template.CheckoutStatus == ECheckoutStatus.checkedOutToMe);

                // Check out if not already checked out
                if (!wasCheckedOut)
                {
                    template.CheckOut();
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to check out template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                // Process all operations
                foreach (var operation in operations)
                {
                    bool success = false;

                    switch (operation.Operation)
                    {
                        case UDAOperationType.Add:
                            success = AddUDAToTemplate(iAddToListBox,template, operation.UdaName,
                                operation.DataType, operation.Category, operation.Security,
                                operation.IsArray, operation.ArraySize);
                            break;

                        case UDAOperationType.Update:
                            success = UpdateUDAInTemplate(iAddToListBox,template, operation.UdaName,
                                operation.DataType, operation.Category, operation.Security,
                                operation.IsArray, operation.ArraySize);
                            break;

                        case UDAOperationType.Delete:
                            success = DeleteUDAFromTemplate(iAddToListBox, template, operation.UdaName);
                            break;

                        case UDAOperationType.Rename:
                            success = RenameUDAInTemplate(iAddToListBox, template, operation.UdaName, operation.NewUdaName);
                            break;
                    }

                    if (!success)
                    {
                        iAddToListBox.AddToListBox($"Failed to {operation.Operation} UDA '{operation.UdaName}'");
                        if (!wasCheckedOut)
                        {
                            template.UndoCheckOut();
                        }
                        return false;
                    }
                }

                // Save the template
                template.Save();
                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to save template: {template.CommandResult.Text}");
                    if (!wasCheckedOut)
                    {
                        template.UndoCheckOut();
                    }
                    return false;
                }

                // Check in the template (only if we checked it out)
                if (!wasCheckedOut)
                {
                    template.CheckIn(checkInComment);
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to check in template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                iAddToListBox.AddToListBox($"Successfully completed {operations.Length} UDA operations on template '{templateName}'");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception in ManageUDAsInTemplate: {ex.Message}");

                // Cleanup on error
                if (template != null && !wasCheckedOut &&
                    template.CheckoutStatus == ECheckoutStatus.checkedOutToMe)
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
        /// Creates a set of common UDAs for industrial applications
        /// </summary>
        /// <param name="template">Template to add UDAs to</param>
        /// <returns>True if successful</returns>
        public static bool AddCommonIndustrialUDAs(IAddToListBox iAddToListBox, ITemplate template)
        {
            var udas = new[]
            {
            new UDADefinition
            {
                Name = "Description",
                DataType = MxDataType.MxString,
                Category = MxAttributeCategory.MxCategoryWriteable_USC_Lockable,
                Security = MxSecurityClassification.MxSecurityOperate
            },
            new UDADefinition
            {
                Name = "Units",
                DataType = MxDataType.MxString,
                Category = MxAttributeCategory.MxCategoryWriteable_USC_Lockable,
                Security = MxSecurityClassification.MxSecurityOperate
            },
            new UDADefinition
            {
                Name = "MinValue",
                DataType = MxDataType.MxFloat,
                Category = MxAttributeCategory.MxCategoryWriteable_USC_Lockable,
                Security = MxSecurityClassification.MxSecurityOperate
            },
            new UDADefinition
            {
                Name = "MaxValue",
                DataType = MxDataType.MxFloat,
                Category = MxAttributeCategory.MxCategoryWriteable_USC_Lockable,
                Security = MxSecurityClassification.MxSecurityOperate
            },
            new UDADefinition
            {
                Name = "AlarmLimits",
                DataType = MxDataType.MxFloat,
                Category = MxAttributeCategory.MxCategoryWriteable_USC_Lockable,
                Security = MxSecurityClassification.MxSecurityOperate,
                IsArray = true,
                ArraySize = 4 // Low-Low, Low, High, High-High
            }
        };

            bool wasCheckedOut = (template.CheckoutStatus == ECheckoutStatus.checkedOutToMe);

            try
            {
                if (!wasCheckedOut)
                {
                    template.CheckOut();
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to check out template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                foreach (var uda in udas)
                {
                    if (!AddUDAToTemplate(iAddToListBox,template, uda.Name, uda.DataType, uda.Category,
                                        uda.Security, uda.IsArray, uda.ArraySize))
                    {
                        if (!wasCheckedOut)
                        {
                            template.UndoCheckOut();
                        }
                        return false;
                    }
                }

                template.Save();
                if (!template.CommandResult.Successful)
                {
                    iAddToListBox.AddToListBox($"Failed to save template: {template.CommandResult.Text}");
                    if (!wasCheckedOut)
                    {
                        template.UndoCheckOut();
                    }
                    return false;
                }

                if (!wasCheckedOut)
                {
                    template.CheckIn("Added common industrial UDAs");
                    if (!template.CommandResult.Successful)
                    {
                        iAddToListBox.AddToListBox($"Failed to check in template: {template.CommandResult.Text}");
                        return false;
                    }
                }

                iAddToListBox.AddToListBox("Successfully added common industrial UDAs");
                return true;
            }
            catch (Exception ex)
            {
                iAddToListBox.AddToListBox($"Exception adding common UDAs: {ex.Message}");
                if (!wasCheckedOut && template.CheckoutStatus == ECheckoutStatus.checkedOutToMe)
                {
                    try { template.UndoCheckOut(); } catch { }
                }
                return false;
            }
        }
    }

    /// <summary>
    /// Information about a UDA in a template
    /// </summary>
    public class UDAInfo
    {
        public string Name { get; set; }
        public MxDataType DataType { get; set; }
        public MxAttributeCategory Category { get; set; }
        public MxSecurityClassification SecurityClassification { get; set; }
        public bool IsArray { get; set; }
        public int ArraySize { get; set; }
        public bool IsLocked { get; set; }
        public bool HasBuffer { get; set; }

        public override string ToString()
        {
            string arrayInfo = IsArray ? $"[{ArraySize}]" : "";
            string lockInfo = IsLocked ? " (Locked)" : "";
            return $"{Name}{arrayInfo}: {DataType} - {Category}{lockInfo}";
        }
    }

    /// <summary>
    /// Defines a UDA operation (Add, Update, Delete, Rename)
    /// </summary>
    public class UDAOperation
    {
        public UDAOperationType Operation { get; set; }
        public string UdaName { get; set; }
        public string NewUdaName { get; set; } // Used for rename operations
        public MxDataType DataType { get; set; } = MxDataType.MxString;
        public MxAttributeCategory Category { get; set; } = MxAttributeCategory.MxCategoryWriteable_USC_Lockable;
        public MxSecurityClassification Security { get; set; } = MxSecurityClassification.MxSecurityOperate;
        public bool IsArray { get; set; } = false;
        public int ArraySize { get; set; } = 0;
    }

    /// <summary>
    /// Types of UDA operations
    /// </summary>
    public enum UDAOperationType
    {
        Add,
        Update,
        Delete,
        Rename
    }

    /// <summary>
    /// Helper class to define UDA properties
    /// </summary>
    public class UDADefinition
    {
        public string Name { get; set; }
        public MxDataType DataType { get; set; } = MxDataType.MxString;
        public MxAttributeCategory Category { get; set; } = MxAttributeCategory.MxCategoryWriteable_USC_Lockable;
        public MxSecurityClassification Security { get; set; } = MxSecurityClassification.MxSecurityOperate;
        public bool IsArray { get; set; } = false;
        public int ArraySize { get; set; } = 0;
    }

    /// <summary>
    /// Extension types commonly used in ArchestrA
    /// </summary>
    public static class ExtensionTypes
    {
        public const string ScriptExtension = "ScriptExtension";
        public const string AttributeExtension = "AttributeExtension";
        public const string DisplayExtension = "DisplayExtension";
        public const string SymbolExtension = "SymbolExtension";
        public const string AlarmExtension = "AlarmExtension";
        public const string HistoryExtension = "HistoryExtension";
        public const string InputExtension = "InputExtension";
        public const string OutputExtension = "OutputExtension";
        public const string InputOutputExtension = "InputOutputExtension";
        public const string AnalogExtension = "AnalogExtension";
        public const string BooleanExtension = "BooleanExtension";
        public const string ObjectExtension = "ObjectExtension";
    }
}
