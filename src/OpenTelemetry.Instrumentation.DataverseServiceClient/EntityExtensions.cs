using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace OpenTelemetry.Instrumentation.DataverseServiceClient;

public static class EntityExtensions
{
    /// <summary>Formats the entity as an INSERT statement, with a <c>?</c> in place of every column value.</summary>
    public static string ToInsertStatement(this Entity entity) => entity.ToInsertStatement(includeValues: false);

    /// <summary>Formats the entity as an INSERT statement.</summary>
    /// <param name="entity">The entity to format.</param>
    /// <param name="includeValues">True to include the column values, which can be personal data. False to write a <c>?</c> instead.</param>
    public static string ToInsertStatement(this Entity entity, bool includeValues)
    {
        if (entity is null || entity.Attributes.Count == 0)
        {
            return string.Empty;
        }

        var sqlColumnValues = entity.Attributes.ToSqlColumnValues(includeValues);
        var columns = string.Join(", ", sqlColumnValues.Keys);
        var values = string.Join(", ", sqlColumnValues.Values);

        return $"INSERT INTO {entity.LogicalName.ToLower()} ({columns}) VALUES ({values})";
    }

    /// <summary>Formats the entity as an UPDATE statement, with a <c>?</c> in place of every column value.</summary>
    public static string ToUpdateStatement(this Entity entity) => entity.ToUpdateStatement(includeValues: false);

    /// <summary>Formats the entity as an UPDATE statement.</summary>
    /// <param name="entity">The entity to format.</param>
    /// <param name="includeValues">True to include the column values, which can be personal data. False to write a <c>?</c> instead.</param>
    public static string ToUpdateStatement(this Entity entity, bool includeValues)
    {
        if (entity is null || entity.Attributes.Count == 0)
        {
            return string.Empty;
        }

        var sqlColumnValues = entity.Attributes.ToSqlColumnValues(includeValues);
        var setClauses = string.Join(", ", sqlColumnValues.Select(a => $"{a.Key} = {a.Value}"));

        return $"UPDATE {entity.LogicalName.ToLower()} SET {setClauses} WHERE {entity.LogicalName.ToLower()}id = '{entity.Id}'";
    }

    public static string ToSelectStatement(this EntityReference entityReference, ColumnSet columnSet)
    {
        var entityId = $"{entityReference.LogicalName?.ToLower()}id";
        var columns = columnSet.ToSqlColumns(entityId);
        var selectColumns = string.Join(", ", columns);

        return $"SELECT {selectColumns} FROM {entityReference.LogicalName?.ToLower()} WHERE {entityId} = '{entityReference.Id}'";
    }

    public static string ToDeleteStatement(this EntityReference entityReference)
    {
        var entityId = $"{entityReference.LogicalName?.ToLower()}id";

        return $"DELETE FROM {entityReference.LogicalName?.ToLower()} WHERE {entityId} = '{entityReference.Id}'";
    }

    public static ICollection<string> ToSqlColumns(this ColumnSet columnSet, string? entityId = null)
    {
        if (columnSet.AllColumns || columnSet.Columns.Count == 0)
            return new[] { "*" };

        return entityId is null
            ? columnSet.Columns.Select(c => c.ToLower()).ToList()
            : new[] { entityId.ToLower() }.Concat(columnSet.Columns.Select(c => c.ToLower())).ToList();
    }

    /// <summary>Replaces the filter values in a FetchXML query with a <c>?</c>. Returns null when the query can't be parsed, so that nothing leaks.</summary>
    internal static string? RedactFetchXml(string? fetchXml)
    {
        if (fetchXml is null) return null;

        XElement fetch;
        try
        {
            fetch = XElement.Parse(fetchXml, LoadOptions.PreserveWhitespace);
        }
        catch (XmlException)
        {
            return null;
        }

        // uiname holds the name of a looked up record, paging-cookie holds column values of the last record on a page
        foreach (XAttribute attribute in fetch.DescendantsAndSelf().Attributes().Where(a => a.Name.LocalName is "value" or "uiname" or "paging-cookie"))
            attribute.Value = "?";

        foreach (XElement value in fetch.Descendants("value").ToList())
            value.Value = "?";

        fetch.DescendantNodes().OfType<XComment>().Remove();

        return fetch.ToString(SaveOptions.DisableFormatting);
    }

    static IDictionary<string, string> ToSqlColumnValues(this AttributeCollection attributes, bool includeValues) =>
        attributes.Select(attr => new KeyValuePair<string, string>(attr.Key.ToLower(),
                !includeValues ? "?" : attr.Value switch
                {
                    null => "NULL",
                    bool b => b ? "TRUE" : "FALSE",
                    int i => i.ToString(CultureInfo.InvariantCulture),
                    decimal d => d.ToString(CultureInfo.InvariantCulture),
                    double f => f.ToString(CultureInfo.InvariantCulture),
                    long l => l.ToString(CultureInfo.InvariantCulture),
                    _ => $"'{attr.Value}'"
                }))
            .ToDictionary(kv => kv.Key, kv => kv.Value);
}
