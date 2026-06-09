// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using Microsoft.AspNetCore.Http;

namespace Azure.DataApiBuilder.Config.ObjectModel
{
    /// <summary>
    /// Customizes data source selection and connection strings dynamically per request.
    /// </summary>
    public interface IRequestDataSourceResolver
    {
        /// <summary>
        /// Dynamically resolves the data source name to use for the current request.
        /// </summary>
        /// <param name="httpContext">The HttpContext of the current request.</param>
        /// <param name="entityName">The name of the entity being requested.</param>
        /// <param name="defaultDataSourceName">The default data source name configured in the configuration file.</param>
        /// <returns>The resolved data source name.</returns>
        string ResolveDataSourceName(HttpContext httpContext, string entityName, string defaultDataSourceName);

        /// <summary>
        /// Dynamically resolves or modifies the connection string for the current request and data source.
        /// </summary>
        /// <param name="httpContext">The HttpContext of the current request.</param>
        /// <param name="dataSourceName">The resolved data source name.</param>
        /// <param name="defaultConnectionString">The default connection string configured for the data source.</param>
        /// <returns>The connection string to use for executing the request.</returns>
        string ResolveConnectionString(HttpContext httpContext, string dataSourceName, string defaultConnectionString);
    }
}
