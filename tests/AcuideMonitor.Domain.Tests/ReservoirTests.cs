using AcuideMonitor.Domain.Entities;
using AcuideMonitor.Domain.Exceptions;
using AcuideMonitor.Domain.ValueObjects;

namespace AcuideMonitor.Domain.Tests;

public class ReservoirTests
{
    public static Reservoir CreateValidReservoir()
    {
        var outline = new List<Coordinate>
        {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
            new Coordinate(12, 20)
        };

        return new Reservoir("Exemplo de nome", outline, "Exemplo de Notas");
    }

    [Fact]
    public void EmptyName_ShouldThrowDomainException()
    {
        string name = "";

        var outline = new List<Coordinate>
        {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
            new Coordinate(12, 20)
        };

        Assert.Throws<DomainException>(() => new Reservoir(name, outline));
    }

    [Fact]
    public void WhitespaceName_ShouldThrowDomainException()
    {
        string name = "  ";

        var outline = new List<Coordinate>
        {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
            new Coordinate(12, 20)
        };

        Assert.Throws<DomainException>(() => new Reservoir(name, outline));
    }
    [Fact]
    public void OutlineWithLessThanThreePoints_ShouldThrowDomainException()
    {
        string name = "Exemplo de Nome";


        var outline = new List<Coordinate>
        {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
        };

        Assert.Throws<DomainException>(() => new Reservoir(name, outline));
    }
    [Fact]
    public void Constructor_NullOutline_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new Reservoir("Reservatório teste", null!, "Notas"));
    }
    [Fact]
    public void Constructor_NullPoint_ThrowsDomainException()
    {
        var outline = new List<Coordinate>
    {
        new Coordinate(10, 20),
        null!,
        new Coordinate(12, 20)
    };

        Assert.Throws<DomainException>(() =>
            new Reservoir("Reservatório teste", outline, "Notas"));
    }
    [Fact]
    public void Constructor_ValidData_CreatesReservoir()
    {
        var reservoir = CreateValidReservoir();

        Assert.NotNull(reservoir);
        Assert.NotEqual(Guid.Empty, reservoir.Id);
        Assert.Equal("Exemplo de nome", reservoir.Name);
        Assert.Equal(3, reservoir.Outline.Count);
    }
    [Fact]
    public void Constructor_NullName_ThrowsDomainException()
    {
        var outline = new List<Coordinate>
        {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
            new Coordinate(12, 20)
        };

        Assert.Throws<DomainException>(() => new Reservoir(null!, outline, "Exemplo de Notas"));
    }
    [Fact]
    public void Constructor_ShouldTrimName()
    {
        // Arrange
        var outline = new List<Coordinate>
    {
        new Coordinate(-4.82, -42.17),
        new Coordinate(-4.83, -42.16),
        new Coordinate(-4.84, -42.17)
    };

        // Act
        var reservoir = new Reservoir("  Açude  ", outline);

        // Assert
        Assert.Equal("Açude", reservoir.Name);
    }
    [Fact]
    public void Constructor_ShouldCopyOutlineDefensively()
    {
        // Arrange
        var outline = new List<Coordinate>
    {
        new Coordinate(-4.82, -42.17),
        new Coordinate(-4.83, -42.16),
        new Coordinate(-4.84, -42.17)
    };

        var reservoir = new Reservoir("Açude", outline);

        // Act
        outline.Add(new Coordinate(-4.85, -42.18));

        // Assert
        Assert.Equal(3, reservoir.Outline.Count);
    }
    [Fact]
    public void Outline_ShouldBeReadOnly()
    {
        // Arrange
        var reservoir = CreateValidReservoir();

        var outline = Assert.IsAssignableFrom<IList<Coordinate>>(
            reservoir.Outline);

        var initialCount = reservoir.Outline.Count;

        // Act
        Assert.Throws<NotSupportedException>(
            () => outline.Add(new Coordinate(-4.85, -42.18)));

        // Assert
        Assert.Equal(initialCount, reservoir.Outline.Count);
    }
    [Fact]
    public void Constructor_ShouldStoreNotes()
    {
        // Arrange
        var outline = new List<Coordinate>
    {
        new Coordinate(-4.82, -42.17),
        new Coordinate(-4.83, -42.16),
        new Coordinate(-4.84, -42.17)
    };

        // Act
        var reservoir = new Reservoir(
            "Açude",
            outline,
            "Observações do reservatório");

        // Assert
        Assert.Equal(
            "Observações do reservatório",
            reservoir.Notes);
    }
    [Fact]
    public void Constructor_NullNotes_ShouldCreateObjectCorrectly()
    {
        // Arrange
        var outline = new List<Coordinate>
    {
        new Coordinate(-4.82, -42.17),
        new Coordinate(-4.83, -42.16),
        new Coordinate(-4.84, -42.17)
    };

        // Act
        var reservoir = new Reservoir("Açude", outline, null);

        // Assert
        Assert.Null(reservoir.Notes);
    }
}
