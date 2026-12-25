using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Gallean.Entities.Generators;

[Generator]
public class DatabaseGenerator : IIncrementalGenerator
{
    private sealed record DiagnosticInfo(DiagnosticDescriptor Descriptor, Location? Location, string[] Arguments);

    private sealed record EntityMetadata(
        string ClassName,
        string FullyQualifiedName,
        string FileName,
        bool IsPerScenario,
        bool IsIndex,
        bool IsOptional,
        string? KeyProperty,
        string? KeyType,
        string? ScenarioKeyProperty,
        string? LookupKeyProperty,
        string? LookupKeyType,
        IReadOnlyList<DiagnosticInfo> Diagnostics);

    private static readonly DiagnosticDescriptor MultipleKeyPropertiesDescriptor = new(
        "GALENT001",
        "Entity has multiple properties with the same data key attribute",
        "Entity '{0}' has multiple properties marked with [{1}]: '{2}' and '{3}'",
        "Gallean.Entities.Generators",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ConflictingKeyAttributesDescriptor = new(
        "GALENT002",
        "Property has conflicting data key attributes",
        "Property '{0}' of entity '{1}' cannot be marked with both [DataKey] and [DataLookupKey]",
        "Gallean.Entities.Generators",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor MissingScenarioKeyDescriptor = new(
        "GALENT003",
        "Scenario entity has no scenario key",
        "Entity '{0}' is marked with [ScenarioDataFile] but has no property marked with [ScenarioKey]",
        "Gallean.Entities.Generators",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<EntityMetadata?> globalEntities = context.SyntaxProvider.ForAttributeWithMetadataName(
                "Gallean.Entities.GlobalDataFileAttribute",
                predicate: (node, _) => node is RecordDeclarationSyntax or ClassDeclarationSyntax or StructDeclarationSyntax,
                transform: GetEntityMetadata)
            .Where(entity => entity is not null);

        IncrementalValuesProvider<EntityMetadata?> scenarioEntities = context.SyntaxProvider.ForAttributeWithMetadataName(
                "Gallean.Entities.ScenarioDataFileAttribute",
                predicate: (node, _) => node is RecordDeclarationSyntax or ClassDeclarationSyntax or StructDeclarationSyntax,
                transform: GetEntityMetadata)
            .Where(entity => entity is not null);

        IncrementalValuesProvider<EntityMetadata?> campaignEntities = context.SyntaxProvider.ForAttributeWithMetadataName(
                "Gallean.Entities.CampaignDataFileAttribute",
                predicate: (node, _) => node is RecordDeclarationSyntax or ClassDeclarationSyntax or StructDeclarationSyntax,
                transform: GetEntityMetadata)
            .Where(entity => entity is not null);

        IncrementalValueProvider<ImmutableArray<EntityMetadata?>> allGlobals = globalEntities.Collect();
        IncrementalValueProvider<ImmutableArray<EntityMetadata?>> allScenarios = scenarioEntities.Collect();
        IncrementalValueProvider<ImmutableArray<EntityMetadata?>> allCampaigns = campaignEntities.Collect();

        context.RegisterSourceOutput(allGlobals, (spc, entities) => GenerateDatabase(spc, entities!, "Global", "Globals"));
        context.RegisterSourceOutput(allScenarios, (spc, entities) => GenerateDatabase(spc, entities!, "Scenario", "Scens"));
        context.RegisterSourceOutput(allCampaigns, (spc, entities) => GenerateDatabase(spc, entities!, "Campaign", "Campaign"));
    }

    private static EntityMetadata? GetEntityMetadata(GeneratorAttributeSyntaxContext context, CancellationToken ct)
    {
        INamedTypeSymbol symbol = (INamedTypeSymbol)context.TargetSymbol;
        AttributeData attribute = context.Attributes.First(a => a.AttributeClass?.Name is "GlobalDataFileAttribute" or "ScenarioDataFileAttribute" or "CampaignDataFileAttribute");

        if (attribute.ConstructorArguments.FirstOrDefault().Value is string fileName)
        {
            string? keyProperty = null;
            string? keyType = null;
            string? scenarioKeyProperty = null;
            string? lookupKeyProperty = null;
            string? lookupKeyType = null;
            List<DiagnosticInfo> diagnostics = [];

            bool isPerScenario = attribute.NamedArguments.Any(arg => arg is { Key: "PerScenario", Value.Value: true });
            bool isIndex = attribute.NamedArguments.Any(arg => arg is { Key: "Index", Value.Value: true });
            bool isOptional = attribute.NamedArguments.Any(arg => arg is { Key: "Optional", Value.Value: true });

            foreach (IPropertySymbol? member in symbol.GetMembers().OfType<IPropertySymbol>())
            {
                bool hasScenarioKey = member.GetAttributes().Any(attr => attr.AttributeClass?.Name == "ScenarioKeyAttribute");
                bool hasDataKey = member.GetAttributes().Any(attr => attr.AttributeClass?.Name == "DataKeyAttribute");
                bool hasLookupKey = member.GetAttributes().Any(attr => attr.AttributeClass?.Name == "DataLookupKeyAttribute");

                if (hasDataKey && hasLookupKey)
                {
                    diagnostics.Add(new DiagnosticInfo(
                        ConflictingKeyAttributesDescriptor,
                        member.Locations.FirstOrDefault(),
                        [member.Name, symbol.Name]));
                }

                if (hasScenarioKey)
                {
                    if (scenarioKeyProperty is not null)
                    {
                        diagnostics.Add(new DiagnosticInfo(
                            MultipleKeyPropertiesDescriptor,
                            member.Locations.FirstOrDefault(),
                            [symbol.Name, "ScenarioKey", scenarioKeyProperty, member.Name]));
                    }
                    else
                    {
                        scenarioKeyProperty = member.Name;
                    }
                }

                if (hasDataKey)
                {
                    if (keyProperty is not null)
                    {
                        diagnostics.Add(new DiagnosticInfo(
                            MultipleKeyPropertiesDescriptor,
                            member.Locations.FirstOrDefault(),
                            [symbol.Name, "DataKey", keyProperty, member.Name]));
                    }
                    else
                    {
                        keyProperty = member.Name;
                        keyType = member.Type.ToDisplayString();
                    }
                }

                if (hasLookupKey)
                {
                    if (lookupKeyProperty is not null)
                    {
                        diagnostics.Add(new DiagnosticInfo(
                            MultipleKeyPropertiesDescriptor,
                            member.Locations.FirstOrDefault(),
                            [symbol.Name, "DataLookupKey", lookupKeyProperty, member.Name]));
                    }
                    else
                    {
                        lookupKeyProperty = member.Name;
                        lookupKeyType = member.Type.ToDisplayString();
                    }
                }
            }

            if (attribute.AttributeClass?.Name == "ScenarioDataFileAttribute" && scenarioKeyProperty is null)
            {
                diagnostics.Add(new DiagnosticInfo(
                    MissingScenarioKeyDescriptor,
                    symbol.Locations.FirstOrDefault(),
                    [symbol.Name]));
            }

            return new EntityMetadata(symbol.Name, symbol.ToDisplayString(), fileName, isPerScenario, isIndex, isOptional, keyProperty, keyType, scenarioKeyProperty, lookupKeyProperty, lookupKeyType, diagnostics);
        }
        else
        {
            return null;
        }
    }

    private static void GenerateDatabase(
        SourceProductionContext context,
        ImmutableArray<EntityMetadata> entities,
        string databaseType,
        string directoryName)
    {
        if (entities.IsDefaultOrEmpty)
        {
            return;
        }

        foreach (EntityMetadata entity in entities)
        {
            foreach (DiagnosticInfo diagnostic in entity.Diagnostics)
            {
                context.ReportDiagnostic(Diagnostic.Create(diagnostic.Descriptor, diagnostic.Location, diagnostic.Arguments));
            }
        }

        string interfaceName = $"I{databaseType}Database";
        string className = $"{databaseType}Database";
        string loaderName = $"{databaseType}DatabaseLoader";
        string indexInterfaceName = $"I{databaseType}DatabaseIndex";
        string indexClassName = $"{databaseType}DatabaseIndex";
        string contextName = "DbJsonSerializerContext";

        List<EntityMetadata> indexEntities = [.. entities.Where(entity => entity.IsIndex)];
        List<EntityMetadata> ownEntities = [.. entities.Where(entity => !entity.IsIndex)];
        bool hasIndex = indexEntities.Count > 0;
        bool hasPerScenarioFiles = entities.Any(entity => entity.IsPerScenario);
        bool hasKeys = entities.Any(entity => entity.KeyProperty is not null);
        bool hasScenarioAndKey = entities.Any(entity => entity.ScenarioKeyProperty is not null && entity.KeyProperty is not null);

        CodeWriter cw = new();
        EmitHeader(cw);

        if (hasIndex)
        {
            using (cw.Block($"public interface {indexInterfaceName}"))
            {
                EmitInterfaceMembers(cw, indexEntities, databaseType, isIndex: true);
            }
            cw.AppendLine();

            using (cw.Block($"public interface {interfaceName} : {indexInterfaceName}"))
            {
                EmitInterfaceMembers(cw, ownEntities, databaseType, isIndex: false);
            }
            cw.AppendLine();

            using (cw.Block($"public sealed record {indexClassName} : {indexInterfaceName}"))
            {
                EmitRecordMembers(cw, indexEntities, databaseType, isIndex: true);
            }
            cw.AppendLine();
        }
        else
        {
            using (cw.Block($"public interface {interfaceName}"))
            {
                EmitInterfaceMembers(cw, entities, databaseType, isIndex: false);
            }
            cw.AppendLine();
        }

        using (cw.Block($"public sealed record {className} : {interfaceName}"))
        {
            EmitRecordMembers(cw, entities, databaseType, isIndex: false);
        }
        cw.AppendLine();

        using (cw.Block($"public static class {loaderName}"))
        {
            cw.AppendLine($"internal const string DirectoryName = \"{directoryName}\";");
            cw.AppendLine();
            cw.AppendLine($"private static readonly {contextName} Context = CreateContext();");
            cw.AppendLine();
            using (cw.Block($"private static {contextName} CreateContext()"))
            {
                cw.AppendLine($"JsonSerializerOptions options = new({contextName}.Default.Options);");
                cw.AppendLine("options.Converters.Add(new Db.IdJsonConverterFactory());");
                cw.AppendLine($"return new {contextName}(options);");
            }
            cw.AppendLine();

            using (cw.Block("private static List<T> DeserializeList<T>(DbArchive.File file, JsonTypeInfo<List<T>> typeInfo)"))
            {
                cw.AppendLine("using Stream stream = file.OpenRead();");
                cw.AppendLine();
                cw.AppendLine("return DbFileReader.Read(stream, typeInfo);");
            }

            if (entities.Any(entity => entity.IsOptional))
            {
                cw.AppendLine();

                using (cw.Block("private static List<T> DeserializeOptionalList<T>(DbArchive.File file, JsonTypeInfo<List<T>> typeInfo)"))
                {
                    using (cw.Block("if (file.Exists)"))
                    {
                        cw.AppendLine("return DeserializeList(file, typeInfo);");
                    }
                    using (cw.Block("else"))
                    {
                        cw.AppendLine("return [];");
                    }
                }
            }
            cw.AppendLine();

            using (cw.Block("private static DbArchive.File GetFile(IReadOnlyList<DbArchive.Directory> dataDirectories, string directoryName, string fileName)"))
            {
                using (cw.Block("foreach (DbArchive.Directory dataDirectory in dataDirectories)"))
                {
                    cw.AppendLine("DbArchive.Directory directory = dataDirectory.GetDirectory(directoryName);");
                    cw.AppendLine("DbArchive.File file = directory.GetFile(fileName);");
                    cw.AppendLine();

                    using (cw.Block("if (file.Exists)"))
                    {
                        cw.AppendLine("return file;");
                    }
                }
                cw.AppendLine();
                cw.AppendLine("DbArchive.Directory originalDataDirectory = dataDirectories[^1];");
                cw.AppendLine("DbArchive.Directory originalDirectory = originalDataDirectory.GetDirectory(directoryName);");
                cw.AppendLine();
                cw.AppendLine("return originalDirectory.GetFile(fileName);");
            }
            cw.AppendLine();

            if (hasKeys)
            {
                using (cw.Block("private static Dictionary<TKey, TValue> ByKey<TKey, TValue>(IReadOnlyCollection<TValue> items, Func<TValue, TKey> keySelector) where TKey : notnull"))
                {
                    cw.AppendLine("Dictionary<TKey, TValue> result = new(items.Count);");
                    cw.AppendLine();

                    using (cw.Block("foreach (TValue item in items)"))
                    {
                        cw.AppendLine("result[keySelector(item)] = item;");
                    }
                    cw.AppendLine();
                    cw.AppendLine("return result;");
                }
                cw.AppendLine();
            }

            if (hasScenarioAndKey)
            {
                using (cw.Block("private static Dictionary<TOuter, IReadOnlyDictionary<TInner, TValue>> ByOuterAndInnerKey<TOuter, TInner, TValue>(IEnumerable<TValue> items, Func<TValue, TOuter> outerSelector, Func<TValue, TInner> innerSelector) where TOuter : notnull where TInner : notnull"))
                {
                    cw.AppendLine("Dictionary<TOuter, Dictionary<TInner, TValue>> groups = [];");
                    cw.AppendLine();

                    using (cw.Block("foreach (TValue item in items)"))
                    {
                        cw.AppendLine("TOuter outerKey = outerSelector(item);");
                        cw.AppendLine();

                        using (cw.Block("if (!groups.TryGetValue(outerKey, out Dictionary<TInner, TValue>? inner))"))
                        {
                            cw.AppendLine("inner = [];");
                            cw.AppendLine("groups[outerKey] = inner;");
                        }
                        cw.AppendLine();
                        cw.AppendLine("inner[innerSelector(item)] = item;");
                    }
                    cw.AppendLine();
                    cw.AppendLine("Dictionary<TOuter, IReadOnlyDictionary<TInner, TValue>> result = new(groups.Count);");
                    cw.AppendLine();

                    using (cw.Block("foreach (KeyValuePair<TOuter, Dictionary<TInner, TValue>> group in groups)"))
                    {
                        cw.AppendLine("result[group.Key] = group.Value;");
                    }
                    cw.AppendLine();
                    cw.AppendLine("return result;");
                }
                cw.AppendLine();
            }

            if (hasPerScenarioFiles)
            {
                using (cw.Block("private static List<T> DeserializeScenarioList<T>(IReadOnlyList<DbArchive.Directory> scenarioDirectories, string fileName, JsonTypeInfo<List<T>> typeInfo)"))
                {
                    cw.AppendLine("List<T> rows = [];");
                    cw.AppendLine();

                    using (cw.Block("foreach (DbArchive.Directory scenarioDirectory in scenarioDirectories)"))
                    {
                        cw.AppendLine("DbArchive.File file = scenarioDirectory.GetFile(fileName);");
                        cw.AppendLine();

                        using (cw.Block("if (file.Exists)"))
                        {
                            cw.AppendLine("rows.AddRange(DeserializeList(file, typeInfo));");
                        }
                    }
                    cw.AppendLine();
                    cw.AppendLine("return rows;");
                }
                cw.AppendLine();

                using (cw.Block("private static IReadOnlyList<DbArchive.Directory> GetScenarioDirectories(IReadOnlyList<DbArchive.Directory> dataDirectories)"))
                {
                    cw.AppendLine("SortedDictionary<string, DbArchive.Directory> scenarioDirectories = new(StringComparer.OrdinalIgnoreCase);");
                    cw.AppendLine();

                    using (cw.Block("foreach (DbArchive.Directory dataDirectory in dataDirectories)"))
                    {
                        cw.AppendLine("DbArchive.Directory directory = dataDirectory.GetDirectory(DirectoryName);");
                        cw.AppendLine();

                        using (cw.Block("if (directory.Exists)"))
                        {
                            using (cw.Block("foreach (DbArchive.Directory scenarioDirectory in directory.EnumerateDirectories())"))
                            {
                                cw.AppendLine("scenarioDirectories.TryAdd(scenarioDirectory.Name, scenarioDirectory);");
                            }
                        }
                    }
                    cw.AppendLine();
                    cw.AppendLine("return [.. scenarioDirectories.Values];");
                }
                cw.AppendLine();

                using (cw.Block("private static IReadOnlyList<DbArchive.Directory> GetScenarioDirectory(IReadOnlyList<DbArchive.Directory> dataDirectories, Db.ScenarioId scenarioId)"))
                {
                    using (cw.Block("foreach (DbArchive.Directory dataDirectory in dataDirectories)"))
                    {
                        cw.AppendLine("DbArchive.Directory directory = dataDirectory.GetDirectory(DirectoryName);");
                        cw.AppendLine("DbArchive.Directory scenarioDirectory = directory.GetDirectory(scenarioId.Value);");
                        cw.AppendLine();

                        using (cw.Block("if (scenarioDirectory.Exists)"))
                        {
                            cw.AppendLine("return [scenarioDirectory];");
                        }
                    }
                    cw.AppendLine();
                    cw.AppendLine("DbArchive.Directory originalDataDirectory = dataDirectories[^1];");
                    cw.AppendLine("DbArchive.Directory originalDirectory = originalDataDirectory.GetDirectory(DirectoryName);");
                    cw.AppendLine("DbArchive.Directory originalScenarioDirectory = originalDirectory.GetDirectory(scenarioId.Value);");
                    cw.AppendLine();
                    cw.AppendLine("throw new DirectoryNotFoundException($\"Scenario directory '{originalScenarioDirectory.FullName}' was not found.\");");
                }
                cw.AppendLine();

                using (cw.Block($"public static {className} Load(string archivePath)"))
                {
                    cw.AppendLine("return Load(archivePath, modArchivePaths: [], modId: null);");
                }
                cw.AppendLine();

                using (cw.Block($"public static {className} Load(string archivePath, IReadOnlyList<string> modArchivePaths, Db.ModId? modId)"))
                {
                    cw.AppendLine("using DbArchive archive = DbArchive.Open(archivePath, modArchivePaths);");
                    cw.AppendLine();
                    cw.AppendLine("IReadOnlyList<DbArchive.Directory> dataDirectories = archive.GetDataDirectories(modId);");
                    cw.AppendLine();
                    cw.AppendLine("return Load(dataDirectories, GetScenarioDirectories(dataDirectories));");
                }
                cw.AppendLine();

                using (cw.Block($"public static {className} Load(string archivePath, Db.ScenarioId scenarioId)"))
                {
                    cw.AppendLine("return Load(archivePath, modArchivePaths: [], modId: null, scenarioId);");
                }
                cw.AppendLine();

                using (cw.Block($"public static {className} Load(string archivePath, IReadOnlyList<string> modArchivePaths, Db.ModId? modId, Db.ScenarioId scenarioId)"))
                {
                    cw.AppendLine("using DbArchive archive = DbArchive.Open(archivePath, modArchivePaths);");
                    cw.AppendLine();
                    cw.AppendLine("IReadOnlyList<DbArchive.Directory> dataDirectories = archive.GetDataDirectories(modId);");
                    cw.AppendLine();
                    cw.AppendLine("return Load(dataDirectories, GetScenarioDirectory(dataDirectories, scenarioId));");
                }
                cw.AppendLine();

                using (cw.Block($"private static {className} Load(IReadOnlyList<DbArchive.Directory> dataDirectories, IReadOnlyList<DbArchive.Directory> scenarioDirectories)"))
                {
                    EmitLoadBody(cw, entities, databaseType);
                }
            }
            else
            {
                using (cw.Block($"public static {className} Load(string archivePath)"))
                {
                    cw.AppendLine("return Load(archivePath, modArchivePaths: [], modId: null);");
                }
                cw.AppendLine();

                using (cw.Block($"public static {className} Load(string archivePath, IReadOnlyList<string> modArchivePaths, Db.ModId? modId)"))
                {
                    cw.AppendLine("using DbArchive archive = DbArchive.Open(archivePath, modArchivePaths);");
                    cw.AppendLine();
                    cw.AppendLine("IReadOnlyList<DbArchive.Directory> dataDirectories = archive.GetDataDirectories(modId);");
                    cw.AppendLine();
                    EmitLoadBody(cw, entities, databaseType);
                }
            }

            cw.AppendLine();
            EmitCreateSignature(cw, entities, databaseType, className);

            using (cw.Block())
            {
                EmitCreateBody(cw, entities, databaseType, className, isIndex: false, GetRowsParameterName);
            }

            if (hasIndex)
            {
                cw.AppendLine();

                using (cw.Block($"public static {indexClassName} LoadIndex(string archivePath)"))
                {
                    cw.AppendLine("return LoadIndex(archivePath, modArchivePaths: [], modId: null);");
                }
                cw.AppendLine();

                using (cw.Block($"public static {indexClassName} LoadIndex(string archivePath, IReadOnlyList<string> modArchivePaths, Db.ModId? modId)"))
                {
                    cw.AppendLine("using DbArchive archive = DbArchive.Open(archivePath, modArchivePaths);");
                    cw.AppendLine();
                    cw.AppendLine("IReadOnlyList<DbArchive.Directory> dataDirectories = archive.GetDataDirectories(modId);");

                    if (indexEntities.Any(entity => entity.IsPerScenario))
                    {
                        cw.AppendLine("IReadOnlyList<DbArchive.Directory> scenarioDirectories = GetScenarioDirectories(dataDirectories);");
                    }

                    cw.AppendLine();
                    EmitCreateBody(cw, indexEntities, databaseType, indexClassName, isIndex: true, GetFileRowsExpression);
                }
            }
        }

        context.AddSource($"{databaseType}Database.g.cs", SourceText.From(cw.ToString(), Encoding.UTF8));
    }

    private static void EmitHeader(CodeWriter cw)
    {
        cw.AppendLine("// <auto-generated/>");
        cw.AppendLine("#nullable enable");
        cw.AppendLine();
        cw.AppendLine("using System;");
        cw.AppendLine("using System.Collections.Generic;");
        cw.AppendLine("using System.IO;");
        cw.AppendLine("using System.Linq;");
        cw.AppendLine("using System.Text.Json;");
        cw.AppendLine("using System.Text.Json.Serialization;");
        cw.AppendLine("using System.Text.Json.Serialization.Metadata;");
        cw.AppendLine("using Gallean.Entities;");
        cw.AppendLine();
        cw.AppendLine("namespace Gallean.Entities;");
        cw.AppendLine();
    }

    private static void EmitInterfaceMembers(CodeWriter cw, IReadOnlyList<EntityMetadata> entities, string databaseType, bool isIndex)
    {
        if (databaseType == "Global" && !isIndex)
        {
            cw.AppendLine("Db.GlobalVariables GlobalVariables { get; }");
        }

        foreach (EntityMetadata entity in entities)
        {
            if (IsGlobalVariables(entity, databaseType))
            {
                continue;
            }

            string propName = GetPlural(entity.ClassName);

            if (HasSingleKeyIndex(entity))
            {
                cw.AppendLine($"IReadOnlyDictionary<{entity.KeyType}, {entity.FullyQualifiedName}> {propName} {{ get; }}");
            }
            else
            {
                cw.AppendLine($"IReadOnlyList<{entity.FullyQualifiedName}> {propName} {{ get; }}");
            }

            if (entity.ScenarioKeyProperty is not null)
            {
                cw.AppendLine($"ILookup<Db.ScenarioId, {entity.FullyQualifiedName}> {propName}ByScenario {{ get; }}");
            }

            if (entity.ScenarioKeyProperty is not null && entity.KeyProperty is not null)
            {
                cw.AppendLine($"IReadOnlyDictionary<Db.ScenarioId, IReadOnlyDictionary<{entity.KeyType}, {entity.FullyQualifiedName}>> {propName}ByScenarioAnd{entity.KeyProperty} {{ get; }}");
            }

            if (entity.ScenarioKeyProperty is not null && entity.LookupKeyProperty is not null)
            {
                cw.AppendLine($"IReadOnlyDictionary<Db.ScenarioId, ILookup<{entity.LookupKeyType}, {entity.FullyQualifiedName}>> {propName}ByScenarioAnd{entity.LookupKeyProperty} {{ get; }}");
            }
            else if (entity.LookupKeyProperty is not null)
            {
                cw.AppendLine($"ILookup<{entity.LookupKeyType}, {entity.FullyQualifiedName}> {propName}By{entity.LookupKeyProperty} {{ get; }}");
            }
        }
    }

    private static void EmitRecordMembers(CodeWriter cw, IReadOnlyList<EntityMetadata> entities, string databaseType, bool isIndex)
    {
        if (databaseType == "Global" && !isIndex)
        {
            cw.AppendLine("public Db.GlobalVariables GlobalVariables { get; init; } = null!;");
        }

        foreach (EntityMetadata entity in entities)
        {
            if (IsGlobalVariables(entity, databaseType))
            {
                continue;
            }

            string propName = GetPlural(entity.ClassName);

            if (HasSingleKeyIndex(entity))
            {
                cw.AppendLine($"public IReadOnlyDictionary<{entity.KeyType}, {entity.FullyQualifiedName}> {propName} {{ get; init; }} = null!;");
            }
            else
            {
                cw.AppendLine($"public IReadOnlyList<{entity.FullyQualifiedName}> {propName} {{ get; init; }} = [];");
            }

            if (entity.ScenarioKeyProperty is not null)
            {
                cw.AppendLine($"public ILookup<Db.ScenarioId, {entity.FullyQualifiedName}> {propName}ByScenario {{ get; init; }} = null!;");
            }

            if (entity.ScenarioKeyProperty is not null && entity.KeyProperty is not null)
            {
                cw.AppendLine($"public IReadOnlyDictionary<Db.ScenarioId, IReadOnlyDictionary<{entity.KeyType}, {entity.FullyQualifiedName}>> {propName}ByScenarioAnd{entity.KeyProperty} {{ get; init; }} = null!;");
            }

            if (entity.ScenarioKeyProperty is not null && entity.LookupKeyProperty is not null)
            {
                cw.AppendLine($"public IReadOnlyDictionary<Db.ScenarioId, ILookup<{entity.LookupKeyType}, {entity.FullyQualifiedName}>> {propName}ByScenarioAnd{entity.LookupKeyProperty} {{ get; init; }} = null!;");
            }
            else if (entity.LookupKeyProperty is not null)
            {
                cw.AppendLine($"public ILookup<{entity.LookupKeyType}, {entity.FullyQualifiedName}> {propName}By{entity.LookupKeyProperty} {{ get; init; }} = null!;");
            }
        }
    }

    private static string GetRowsParameterName(EntityMetadata entity)
    {
        return char.ToLower(entity.ClassName[0]) + entity.ClassName.Substring(1) + "Rows";
    }

    private static string GetFileRowsExpression(EntityMetadata entity)
    {
        int separatorIndex = entity.FileName.LastIndexOf('/');
        string fileName = entity.FileName.Substring(separatorIndex + 1);
        string directoryExpression;

        if (separatorIndex >= 0)
        {
            directoryExpression = $"\"{entity.FileName.Substring(0, separatorIndex)}\"";
        }
        else
        {
            directoryExpression = "DirectoryName";
        }

        string deserializeExpression;

        if (entity.IsPerScenario)
        {
            deserializeExpression = $"DeserializeScenarioList<{entity.FullyQualifiedName}>(scenarioDirectories, \"{fileName}\", Context.{entity.ClassName}ListInfo)";
        }
        else if (entity.IsOptional)
        {
            deserializeExpression = $"DeserializeOptionalList<{entity.FullyQualifiedName}>(GetFile(dataDirectories, {directoryExpression}, \"{fileName}\"), Context.{entity.ClassName}ListInfo)";
        }
        else
        {
            deserializeExpression = $"DeserializeList<{entity.FullyQualifiedName}>(GetFile(dataDirectories, {directoryExpression}, \"{fileName}\"), Context.{entity.ClassName}ListInfo)";
        }

        if (entity.KeyProperty is not null)
        {
            return deserializeExpression;
        }
        else
        {
            return $"{deserializeExpression}.AsReadOnly()";
        }
    }

    private static void EmitLoadBody(CodeWriter cw, IReadOnlyList<EntityMetadata> entities, string databaseType)
    {
        List<string> arguments = [];

        if (databaseType == "Global")
        {
            arguments.Add("DeserializeList<Db.GlobalVariables>(GetFile(dataDirectories, DirectoryName, \"GVars.json\"), Context.GlobalVariablesListInfo).Single()");
        }

        foreach (EntityMetadata entity in entities)
        {
            if (!IsGlobalVariables(entity, databaseType))
            {
                arguments.Add(GetFileRowsExpression(entity));
            }
        }

        cw.AppendLine("return Create(");

        for (int i = 0; i < arguments.Count; i++)
        {
            string separator = i < arguments.Count - 1 ? "," : ");";

            cw.AppendLine($"    {arguments[i]}{separator}");
        }
    }

    private static void EmitCreateSignature(CodeWriter cw, IReadOnlyList<EntityMetadata> entities, string databaseType, string className)
    {
        List<string> parameters = [];

        if (databaseType == "Global")
        {
            parameters.Add("Db.GlobalVariables globalVariables");
        }

        foreach (EntityMetadata entity in entities)
        {
            if (!IsGlobalVariables(entity, databaseType))
            {
                parameters.Add($"IReadOnlyList<{entity.FullyQualifiedName}> {GetRowsParameterName(entity)}");
            }
        }

        cw.AppendLine($"public static {className} Create(");

        for (int i = 0; i < parameters.Count; i++)
        {
            string separator = i < parameters.Count - 1 ? "," : ")";

            cw.AppendLine($"    {parameters[i]}{separator}");
        }
    }

    private static void EmitCreateBody(
        CodeWriter cw,
        IReadOnlyList<EntityMetadata> entities,
        string databaseType,
        string className,
        bool isIndex,
        Func<EntityMetadata, string> getRowsExpression)
    {
        foreach (EntityMetadata entity in entities)
        {
            if (IsGlobalVariables(entity, databaseType))
            {
                continue;
            }

            string propName = GetPlural(entity.ClassName);
            string varName = char.ToLower(propName[0]) + propName.Substring(1);
            string sourceExpression = getRowsExpression(entity);
            string rowsExpression;

            if (HasSingleKeyIndex(entity))
            {
                cw.AppendLine($"IReadOnlyDictionary<{entity.KeyType}, {entity.FullyQualifiedName}> {varName} = ByKey({sourceExpression}, x => x.{entity.KeyProperty});");
                rowsExpression = $"{varName}.Values";
            }
            else if (entity.KeyProperty is not null)
            {
                cw.AppendLine($"IReadOnlyList<{entity.FullyQualifiedName}> {varName} = [.. ByKey({sourceExpression}, x => (x.{entity.ScenarioKeyProperty}, x.{entity.KeyProperty})).Values];");
                rowsExpression = varName;
            }
            else
            {
                cw.AppendLine($"IReadOnlyList<{entity.FullyQualifiedName}> {varName} = {sourceExpression};");
                rowsExpression = varName;
            }

            if (entity.ScenarioKeyProperty is not null)
            {
                cw.AppendLine($"ILookup<Db.ScenarioId, {entity.FullyQualifiedName}> {varName}ByScenario = {rowsExpression}.ToLookup(x => x.{entity.ScenarioKeyProperty});");
            }

            if (entity.ScenarioKeyProperty is not null && entity.KeyProperty is not null)
            {
                cw.AppendLine($"IReadOnlyDictionary<Db.ScenarioId, IReadOnlyDictionary<{entity.KeyType}, {entity.FullyQualifiedName}>> {varName}ByScenarioAnd{entity.KeyProperty} = ByOuterAndInnerKey({rowsExpression}, x => x.{entity.ScenarioKeyProperty}, x => x.{entity.KeyProperty});");
            }

            if (entity.ScenarioKeyProperty is not null && entity.LookupKeyProperty is not null)
            {
                cw.AppendLine($"IReadOnlyDictionary<Db.ScenarioId, ILookup<{entity.LookupKeyType}, {entity.FullyQualifiedName}>> {varName}ByScenarioAnd{entity.LookupKeyProperty} = {rowsExpression}.GroupBy(x => x.{entity.ScenarioKeyProperty}).ToDictionary(g => g.Key, g => g.ToLookup(x => x.{entity.LookupKeyProperty}));");
            }
            else if (entity.LookupKeyProperty is not null)
            {
                cw.AppendLine($"ILookup<{entity.LookupKeyType}, {entity.FullyQualifiedName}> {varName}By{entity.LookupKeyProperty} = {rowsExpression}.ToLookup(x => x.{entity.LookupKeyProperty});");
            }
        }

        cw.AppendLine();

        using (cw.Block($"return new {className}", "};"))
        {
            if (databaseType == "Global" && !isIndex)
            {
                cw.AppendLine("GlobalVariables = globalVariables,");
            }

            foreach (EntityMetadata entity in entities)
            {
                if (IsGlobalVariables(entity, databaseType))
                {
                    continue;
                }

                string propName = GetPlural(entity.ClassName);
                string varName = char.ToLower(propName[0]) + propName.Substring(1);

                cw.AppendLine($"{propName} = {varName},");

                if (entity.ScenarioKeyProperty is not null)
                {
                    cw.AppendLine($"{propName}ByScenario = {varName}ByScenario,");
                }

                if (entity.ScenarioKeyProperty is not null && entity.KeyProperty is not null)
                {
                    cw.AppendLine($"{propName}ByScenarioAnd{entity.KeyProperty} = {varName}ByScenarioAnd{entity.KeyProperty},");
                }

                if (entity.ScenarioKeyProperty is not null && entity.LookupKeyProperty is not null)
                {
                    cw.AppendLine($"{propName}ByScenarioAnd{entity.LookupKeyProperty} = {varName}ByScenarioAnd{entity.LookupKeyProperty},");
                }
                else if (entity.LookupKeyProperty is not null)
                {
                    cw.AppendLine($"{propName}By{entity.LookupKeyProperty} = {varName}By{entity.LookupKeyProperty},");
                }
            }
        }
    }

    private static bool HasSingleKeyIndex(EntityMetadata entity)
    {
        return entity.KeyProperty is not null && entity.ScenarioKeyProperty is null;
    }

    private static bool IsGlobalVariables(EntityMetadata entity, string databaseType)
    {
        return entity.ClassName == "GlobalVariables" && databaseType == "Global";
    }

    private static string GetPlural(string word)
    {
        if (word.EndsWith("s"))
        {
            return word;
        }
        else if (word.EndsWith("y"))
        {
            return word.Substring(0, word.Length - 1) + "ies";
        }
        else if (word.EndsWith("ch") || word.EndsWith("sh") || word.EndsWith("x"))
        {
            return word + "es";
        }
        else
        {
            return word + "s";
        }
    }
}
