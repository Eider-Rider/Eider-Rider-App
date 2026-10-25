using System.Text;
using Eider_Rider.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

var outputPath = args.Length == 0 ? "docs/database-erd.mmd" : args[0];
if (args.Length > 1)
{
    Console.Error.WriteLine("Usage: dotnet run --project tools/Eider-Rider.Erd [output-file]");
    return 2;
}

var options = new DbContextOptionsBuilder<EiderRiderDbContext>()
    .UseNpgsql(
        "Host=localhost;Database=erd;Username=erd;Password=erd",
        postgres => postgres.UseNetTopologySuite())
    .Options;

using var context = new EiderRiderDbContext(options);
var diagram = MermaidErdGenerator.Generate(context.Model);
var fullOutputPath = Path.GetFullPath(outputPath);
var outputDirectory = Path.GetDirectoryName(fullOutputPath);
if (outputDirectory is not null)
{
    Directory.CreateDirectory(outputDirectory);
}

await File.WriteAllTextAsync(fullOutputPath, diagram);
Console.WriteLine($"Wrote database ER diagram to {fullOutputPath}");
return 0;

internal static class MermaidErdGenerator
{
    public static string Generate(IModel model)
    {
        var tables = model.GetEntityTypes()
            .Select(entityType => new
            {
                EntityType = entityType,
                TableName = entityType.GetTableName(),
                Schema = entityType.GetSchema()
            })
            .Where(mapping => mapping.TableName is not null)
            .GroupBy(mapping => (mapping.Schema, TableName: mapping.TableName!))
            .OrderBy(group => group.Key.Schema)
            .ThenBy(group => group.Key.TableName)
            .Select(group => new TableInfo(
                group.Key.Schema,
                group.Key.TableName,
                ToIdentifier(group.Key.TableName),
                group.Select(mapping => mapping.EntityType).ToArray()))
            .ToArray();

        var tableByEntity = tables
            .SelectMany(table => table.EntityTypes.Select(entityType => (entityType, table)))
            .ToDictionary(pair => pair.entityType, pair => pair.table);

        var duplicateIdentifiers = tables
            .GroupBy(table => table.Identifier, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();
        if (duplicateIdentifiers.Length > 0)
        {
            throw new InvalidOperationException(
                $"Table names produce duplicate Mermaid identifiers: {string.Join(", ", duplicateIdentifiers)}");
        }

        var builder = new StringBuilder();
        builder.AppendLine("erDiagram");

        foreach (var table in tables)
        {
            builder.Append("    ").Append(table.Identifier).AppendLine(" {");
            var properties = table.EntityTypes
                .SelectMany(entityType => entityType.GetProperties())
                .Distinct()
                .OrderBy(property => property.Name, StringComparer.Ordinal);

            foreach (var property in properties)
            {
                var storeObject = StoreObjectIdentifier.Table(table.TableName, table.Schema);
                var columnName = property.GetColumnName(storeObject);
                if (columnName is null)
                {
                    continue;
                }

                var keyMarker = property.FindContainingPrimaryKey() is null ? string.Empty : " PK";
                var foreignKeyMarker = property.GetContainingForeignKeys().Any() ? " FK" : string.Empty;
                builder.Append("        ")
                    .Append(ToMermaidType(property.ClrType))
                    .Append(' ')
                    .Append(ToIdentifier(columnName))
                    .Append(keyMarker)
                    .Append(foreignKeyMarker)
                    .AppendLine();
            }

            builder.AppendLine("    }");
        }

        var relationships = tables
            .SelectMany(table => table.EntityTypes.SelectMany(entityType =>
                entityType.GetForeignKeys().Select(foreignKey => (Dependent: table, ForeignKey: foreignKey))))
            .Where(relationship => tableByEntity.ContainsKey(relationship.ForeignKey.PrincipalEntityType))
            .GroupBy(relationship => new
            {
                relationship.Dependent.Identifier,
                Principal = tableByEntity[relationship.ForeignKey.PrincipalEntityType].Identifier,
                ForeignKey = string.Join("_", relationship.ForeignKey.Properties.Select(property => property.Name))
            })
            .Select(group => group.First())
            .OrderBy(relationship => tableByEntity[relationship.ForeignKey.PrincipalEntityType].Identifier)
            .ThenBy(relationship => relationship.Dependent.Identifier)
            .ThenBy(relationship => string.Join("_", relationship.ForeignKey.Properties.Select(property => property.Name)));

        foreach (var relationship in relationships)
        {
            var principal = tableByEntity[relationship.ForeignKey.PrincipalEntityType];
            var dependentCardinality = relationship.ForeignKey.IsUnique
                ? relationship.ForeignKey.IsRequired ? "||" : "o|"
                : "o{";
            var label = "FK_" + string.Join("_", relationship.ForeignKey.Properties.Select(property => property.Name));

            builder.Append("    ")
                .Append(principal.Identifier)
                .Append(" ||--")
                .Append(dependentCardinality)
                .Append(' ')
                .Append(relationship.Dependent.Identifier)
                .Append(" : ")
                .AppendLine(ToIdentifier(label));
        }

        return builder.ToString();
    }

    private static string ToIdentifier(string value)
    {
        var identifier = new string(value.Select(character =>
            char.IsLetterOrDigit(character) || character == '_' ? character : '_').ToArray());

        if (identifier.Length == 0 || char.IsDigit(identifier[0]))
        {
            return "_" + identifier;
        }

        return identifier;
    }

    private static string ToMermaidType(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type.IsEnum)
        {
            return ToIdentifier(type.Name);
        }

        return Type.GetTypeCode(type) switch
        {
            TypeCode.Boolean => "boolean",
            TypeCode.Byte or TypeCode.SByte => "smallint",
            TypeCode.Int16 or TypeCode.UInt16 => "smallint",
            TypeCode.Int32 or TypeCode.UInt32 => "int",
            TypeCode.Int64 or TypeCode.UInt64 => "bigint",
            TypeCode.Decimal or TypeCode.Double or TypeCode.Single => "decimal",
            TypeCode.DateTime => "datetime",
            TypeCode.String => "string",
            _ when type == typeof(Guid) => "uuid",
            _ when type == typeof(DateTimeOffset) => "datetime",
            _ => ToIdentifier(type.Name)
        };
    }

    private sealed record TableInfo(
        string? Schema,
        string TableName,
        string Identifier,
        IReadOnlyCollection<IEntityType> EntityTypes);
}
