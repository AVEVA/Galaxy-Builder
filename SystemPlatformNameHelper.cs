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
using System.Text;
using System.Threading.Tasks;

namespace OPCUABrowser
{
    public class WonderwareNameHelper
    {
        // Characters NOT allowed in Wonderware System Platform object names
        private static readonly char[] InvalidChars =
            { '\\', ':', ';', '*', '?', '"', '<', '>', '|', '.', ' ','-' };

        public static string SanitizeObjectName(string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            StringBuilder sb = new StringBuilder();

            foreach (char c in input)
            {
                if (c == '_')
                {
                    // Replace underscore with double underscore
                    sb.Append("__");
                }
                else if (Array.IndexOf(InvalidChars, c) >= 0)
                {
                    // Replace invalid character with underscore
                    sb.Append("_");
                }
                else
                {
                    sb.Append(c);
                }
            }

            // Prevent leading/trailing space
            string result = sb.ToString().Trim();

            return result;
        }
    }
}
