using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace OpenTelemetry.Instrumentation.DataverseServiceClient.Tests;

public class EntityExtensionsTests
{
    [Fact]
    public void ReturnsCorrectInsertStatement_WhenEntityWithAttributes()
    {
        // Arrange
        var entity = new Entity("TestEntity")
        {
            Attributes =
            {
                ["Attribute1"] = "Value1",
                ["Attribute2"] = 42,
                ["Attribute3"] = 0.5,
                ["Attribute4"] = true,
                ["Attribute5"] = "Value5"
            }
        };

        // Act
        var result = entity.ToInsertStatement();

        // Assert
        result.Should().Be($"INSERT INTO testentity (attribute1, attribute2, attribute3, attribute4, attribute5) VALUES ('Value1', 42, 0.5, 1, 'Value5')");
    }

    [Fact]
    public void ReturnsInsertStatementWithoutValues_WhenEntityWithoutAttributes()
    {
        // Arrange
        var entity = new Entity("TestEntity");

        // Act
        var result = entity.ToInsertStatement();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void ReturnsInsertStatementWithNullValues_WhenEntityWithNullAttributes()
    {
        // Arrange
        var entity = new Entity("TestEntity")
        {
            Attributes =
            {
                ["Attribute1"] = null,
                ["Attribute2"] = "Value2",
                ["Attribute3"] = null
            }
        };

        // Act
        var result = entity.ToInsertStatement();

        // Assert
        result.Should().Be($"INSERT INTO testentity (attribute1, attribute2, attribute3) VALUES (NULL, 'Value2', NULL)");
    }

    [Fact]
    public void ReturnEmptyInsertStatement_WhenNullEntity()
    {
        // Arrange
        Entity entity = null!;

        // Act
        var result = entity.ToInsertStatement();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void ReturnsCorrectUpdateStatement_WhenEntityWithAttributes()
    {
        // Arrange
        var entity = new Entity("TestEntity", Guid.NewGuid())
        {
            Attributes =
            {
                ["Attribute1"] = "Value1",
                ["Attribute2"] = 42,
                ["Attribute3"] = 0.5,
                ["Attribute4"] = true,
                ["Attribute5"] = "Value5"
            }
        };

        // Act
        var result = entity.ToUpdateStatement();

        // Assert
        result.Should().Be($"UPDATE testentity SET attribute1 = 'Value1', attribute2 = 42, attribute3 = 0.5, attribute4 = 1, attribute5 = 'Value5' WHERE testentityid = '{entity.Id.ToString()}'");
    }

    [Fact]
    public void ReturnsRealValues_WhenEntityWithDataverseTypes()
    {
        // Arrange
        var lookupId = Guid.NewGuid();
        var entity = new Entity("TestEntity", Guid.NewGuid())
        {
            Attributes =
            {
                ["Choice"] = new OptionSetValue(100000001),
                ["Choices"] = new OptionSetValueCollection { new(1), new(2) },
                ["Amount"] = new Money(1234.56m),
                ["Lookup"] = new EntityReference("account", lookupId),
                ["Text"] = "O'Brien's",
                ["No"] = false,
                ["Date"] = new DateTime(2026, 12, 31, 14, 5, 9, DateTimeKind.Utc)
            }
        };

        // Act
        var insert = entity.ToInsertStatement();
        var update = entity.ToUpdateStatement();

        // Assert
        insert.Should().Be($"INSERT INTO testentity (choice, choices, amount, lookup, text, no, date) VALUES (100000001, '1,2', 1234.56, '{lookupId}' /* account */, 'O''Brien''s', 0, '2026-12-31T14:05:09')");
        update.Should().Be($"UPDATE testentity SET choice = 100000001, choices = '1,2', amount = 1234.56, lookup = '{lookupId}' /* account */, text = 'O''Brien''s', no = 0, date = '2026-12-31T14:05:09' WHERE testentityid = '{entity.Id}'");
    }

    [Fact]
    public void ReturnsUpdateStatementWithoutValues_WhenEntityWithoutAttributes()
    {
        // Arrange
        var entity = new Entity("TestEntity", Guid.NewGuid());

        // Act
        var result = entity.ToUpdateStatement();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void ReturnsUpdateStatementWithNullValues_WhenEntityWithNullAttributes()
    {
        // Arrange
        var entity = new Entity("TestEntity", Guid.NewGuid())
        {
            Attributes =
            {
                ["Attribute1"] = null,
                ["Attribute2"] = "Value2",
                ["Attribute3"] = null
            }
        };

        // Act
        var result = entity.ToUpdateStatement();

        // Assert
        result.Should().Be($"UPDATE testentity SET attribute1 = NULL, attribute2 = 'Value2', attribute3 = NULL WHERE testentityid = '{entity.Id.ToString()}'");
    }

    [Fact]
    public void ReturnEmptyUpdateStatement_WhenNullEntity()
    {
        // Arrange
        Entity entity = null!;

        // Act
        var result = entity.ToUpdateStatement();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void ReturnsCorrectSqlColumns_WhenColumnSetWithColumns()
    {
        // Arrange
        var columnSet = new ColumnSet("Attribute1", "Attribute2", "Attribute3");

        // Act
        var result = columnSet.ToSqlColumns();

        // Assert
        result.Should().BeEquivalentTo(["attribute1", "attribute2", "attribute3"]);
    }

    [Fact]
    public void ReturnsCorrectSqlColumns_WhenColumnSetWithColumnsAndEntityId()
    {
        // Arrange
        var columnSet = new ColumnSet("Attribute1", "Attribute2", "Attribute3");

        // Act
        var result = columnSet.ToSqlColumns("EntityId");

        // Assert
        result.Should().BeEquivalentTo(["entityid", "attribute1", "attribute2", "attribute3"]);
    }

    [Fact]
    public void ReturnsAllColumns_WhenEmptyColumnSet()
    {
        // Arrange
        var columnSet = new ColumnSet();

        // Act
        var result = columnSet.ToSqlColumns();

        // Assert
        result.Should().BeEquivalentTo(["*"]);
    }

    [Fact]
    public void ReturnsAllColumns_WhenEmptyColumnSetAndEntityId()
    {
        // Arrange
        var columnSet = new ColumnSet();

        // Act
        var result = columnSet.ToSqlColumns("EntityId");

        // Assert
        result.Should().BeEquivalentTo(["*"]);
    }

    [Fact]
    public void ReturnsNoSqlColumns_WhenAllColumnSet()
    {
        // Arrange
        var columnSet = new ColumnSet(true);

        // Act
        var result = columnSet.ToSqlColumns();

        // Assert
        result.Should().BeEquivalentTo(["*"]);
    }

    [Fact]
    public void ReturnsNoSqlColumns_WhenAllColumnSetAndEntityId()
    {
        // Arrange
        var columnSet = new ColumnSet(true);

        // Act
        var result = columnSet.ToSqlColumns("EntityId");

        // Assert
        result.Should().BeEquivalentTo(["*"]);
    }
}
