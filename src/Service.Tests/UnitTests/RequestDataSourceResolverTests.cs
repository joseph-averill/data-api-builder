// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System.Collections.Generic;
using Azure.DataApiBuilder.Config;
using Azure.DataApiBuilder.Config.ObjectModel;
using Azure.DataApiBuilder.Core.Configurations;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace Azure.DataApiBuilder.Service.Tests.UnitTests
{
    [TestClass]
    public class RequestDataSourceResolverTests
    {
        private const string DefaultConnString = "Server=default;Database=db;";
        private const string ResolvedConnString = "Server=resolved;Database=db;";
        private const string DefaultDsName = "default_ds";
        private const string ResolvedDsName = "resolved_ds";
        private const string EntityName = "Book";

        [TestMethod]
        public void TestCloneWithResolvedDataSourceAndMapping()
        {
            // Arrange
            DataSource defaultDs = new(
                DatabaseType: DatabaseType.MSSQL,
                ConnectionString: DefaultConnString,
                Options: null
            );

            DataSource resolvedDs = new(
                DatabaseType: DatabaseType.MSSQL,
                ConnectionString: DefaultConnString,
                Options: null
            );

            Dictionary<string, DataSource> dataSourceMap = new()
            {
                { DefaultDsName, defaultDs },
                { ResolvedDsName, resolvedDs }
            };

            Dictionary<string, string> entityToDsMap = new()
            {
                { EntityName, DefaultDsName }
            };

            RuntimeConfig config = new(
                Schema: "test-schema",
                DataSource: defaultDs,
                Runtime: new RuntimeOptions(null, null, null, null),
                Entities: new RuntimeEntities(new Dictionary<string, Entity>()),
                DefaultDataSourceName: DefaultDsName,
                DataSourceNameToDataSource: dataSourceMap,
                EntityNameToDataSourceName: entityToDsMap
            );

            Mock<HttpContext> mockHttpContext = new();
            Mock<IRequestDataSourceResolver> mockResolver = new();

            // Set up resolver to return the ResolvedConnString when called for both DefaultDsName and ResolvedDsName
            mockResolver.Setup(r => r.ResolveConnectionString(mockHttpContext.Object, DefaultDsName, DefaultConnString))
                .Returns(DefaultConnString); // Let default keep original
            mockResolver.Setup(r => r.ResolveConnectionString(mockHttpContext.Object, ResolvedDsName, DefaultConnString))
                .Returns(ResolvedConnString); // resolved gets override

            Dictionary<string, string> newEntityToDsMap = new()
            {
                { EntityName, ResolvedDsName }
            };

            // Act
            RuntimeConfig cloned = config.CloneWithResolvedDataSourceAndMapping(
                mockHttpContext.Object,
                mockResolver.Object,
                newEntityToDsMap
            );

            // Assert
            Assert.AreNotSame(config, cloned);
            Assert.AreEqual(ResolvedDsName, cloned.GetDataSourceNameFromEntityName(EntityName));
            Assert.AreEqual(ResolvedConnString, cloned.GetDataSourceFromEntityName(EntityName).ConnectionString);
            Assert.AreEqual(DefaultConnString, cloned.GetDataSourceFromDataSourceName(DefaultDsName).ConnectionString);
            Assert.AreEqual(ResolvedConnString, cloned.GetDataSourceFromDataSourceName(ResolvedDsName).ConnectionString);
        }

        private class TestRuntimeConfigLoader : RuntimeConfigLoader
        {
            public TestRuntimeConfigLoader(RuntimeConfig config)
            {
                RuntimeConfig = config;
            }

            public override bool TryLoadKnownConfig(out RuntimeConfig config, bool replaceEnvVar = false)
            {
                config = RuntimeConfig;
                return config is not null;
            }

            public override string GetPublishedDraftSchemaLink() => "";
        }

        [TestMethod]
        public void TestRuntimeConfigProviderGetConfig_WithResolver()
        {
            // Arrange
            DataSource defaultDs = new(
                DatabaseType: DatabaseType.MSSQL,
                ConnectionString: DefaultConnString,
                Options: null
            );

            DataSource resolvedDs = new(
                DatabaseType: DatabaseType.MSSQL,
                ConnectionString: DefaultConnString,
                Options: null
            );

            Dictionary<string, DataSource> dataSourceMap = new()
            {
                { DefaultDsName, defaultDs },
                { ResolvedDsName, resolvedDs }
            };

            Dictionary<string, string> entityToDsMap = new()
            {
                { EntityName, DefaultDsName }
            };

            // Needs dummy entity to trigger mapping loop
            Entity bookEntity = new(
                Source: new EntitySource("books", EntitySourceType.Table, null, null),
                Fields: null,
                Relationships: null,
                Permissions: new[] { new EntityPermission("anonymous", new[] { new EntityAction(EntityActionOperation.Read, null, new()) }) },
                Mappings: null,
                GraphQL: null,
                Rest: null
            );

            RuntimeConfig config = new(
                Schema: "test-schema",
                DataSource: defaultDs,
                Runtime: new RuntimeOptions(null, null, null, null),
                Entities: new RuntimeEntities(new Dictionary<string, Entity> { { EntityName, bookEntity } }),
                DefaultDataSourceName: DefaultDsName,
                DataSourceNameToDataSource: dataSourceMap,
                EntityNameToDataSourceName: entityToDsMap
            );

            TestRuntimeConfigLoader loader = new(config);

            DefaultHttpContext httpContext = new();
            Mock<IHttpContextAccessor> mockAccessor = new();
            mockAccessor.Setup(a => a.HttpContext).Returns(httpContext);

            Mock<IRequestDataSourceResolver> mockResolver = new();
            mockResolver.Setup(r => r.ResolveDataSourceName(httpContext, EntityName, DefaultDsName))
                .Returns(ResolvedDsName);
            mockResolver.Setup(r => r.ResolveConnectionString(httpContext, ResolvedDsName, DefaultConnString))
                .Returns(ResolvedConnString);
            mockResolver.Setup(r => r.ResolveConnectionString(httpContext, DefaultDsName, DefaultConnString))
                .Returns(DefaultConnString);

            RuntimeConfigProvider provider = new(loader, mockAccessor.Object, mockResolver.Object);

            // Act
            RuntimeConfig resolvedConfig = provider.GetConfig();

            // Assert
            Assert.AreNotSame(config, resolvedConfig);
            Assert.AreEqual(ResolvedDsName, resolvedConfig.GetDataSourceNameFromEntityName(EntityName));
            Assert.AreEqual(ResolvedConnString, resolvedConfig.GetDataSourceFromEntityName(EntityName).ConnectionString);
            mockResolver.Verify(r => r.ResolveDataSourceName(httpContext, EntityName, DefaultDsName), Times.Once);
            mockResolver.Verify(r => r.ResolveConnectionString(httpContext, ResolvedDsName, DefaultConnString), Times.Once);
        }

        [TestMethod]
        public void TestRuntimeConfigProviderGetConfig_NoResolver()
        {
            // Arrange
            DataSource defaultDs = new(
                DatabaseType: DatabaseType.MSSQL,
                ConnectionString: DefaultConnString,
                Options: null
            );

            Dictionary<string, DataSource> dataSourceMap = new()
            {
                { DefaultDsName, defaultDs }
            };

            Dictionary<string, string> entityToDsMap = new()
            {
                { EntityName, DefaultDsName }
            };

            Entity bookEntity = new(
                Source: new EntitySource("books", EntitySourceType.Table, null, null),
                Fields: null,
                Relationships: null,
                Permissions: new[] { new EntityPermission("anonymous", new[] { new EntityAction(EntityActionOperation.Read, null, new()) }) },
                Mappings: null,
                GraphQL: null,
                Rest: null
            );

            RuntimeConfig config = new(
                Schema: "test-schema",
                DataSource: defaultDs,
                Runtime: new RuntimeOptions(null, null, null, null),
                Entities: new RuntimeEntities(new Dictionary<string, Entity> { { EntityName, bookEntity } }),
                DefaultDataSourceName: DefaultDsName,
                DataSourceNameToDataSource: dataSourceMap,
                EntityNameToDataSourceName: entityToDsMap
            );

            TestRuntimeConfigLoader loader = new(config);

            DefaultHttpContext httpContext = new();
            Mock<IHttpContextAccessor> mockAccessor = new();
            mockAccessor.Setup(a => a.HttpContext).Returns(httpContext);

            // Instantiate with null resolver
            RuntimeConfigProvider provider = new(loader, mockAccessor.Object, requestDataSourceResolver: null);

            // Act
            RuntimeConfig resolvedConfig = provider.GetConfig();

            // Assert
            Assert.AreSame(config, resolvedConfig);
            Assert.AreEqual(DefaultDsName, resolvedConfig.GetDataSourceNameFromEntityName(EntityName));
            Assert.AreEqual(DefaultConnString, resolvedConfig.GetDataSourceFromEntityName(EntityName).ConnectionString);
        }
    }
}
