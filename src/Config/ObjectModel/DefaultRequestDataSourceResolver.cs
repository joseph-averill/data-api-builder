// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using Microsoft.AspNetCore.Http;

namespace Azure.DataApiBuilder.Config.ObjectModel
{
    /// <summary>
    /// Default implementation of <see cref="IRequestDataSourceResolver"/> that falls back to static configuration.
    /// </summary>
    public class DefaultRequestDataSourceResolver : IRequestDataSourceResolver
    {
        public string ResolveDataSourceName(HttpContext httpContext, string entityName, string defaultDataSourceName)
        {
            return defaultDataSourceName;
        }

        public string ResolveConnectionString(HttpContext httpContext, string dataSourceName, string defaultConnectionString)
        {
            return defaultConnectionString;
        }
    }
}
