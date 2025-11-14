using FluentAssertions;
using TelemetryHub.Domain.Common;

namespace TelemetryHub.Domain.Tests.Common;

public sealed class PaginationTests
{
    [Fact]
    public void Create_WithValidValues_ShouldCreateSuccessfully()
    {
        // Act
        var pagination = Pagination.Create(1, 50);

        // Assert
        pagination.PageNumber.Should().Be(1);
        pagination.PageSize.Should().Be(50);
        pagination.Offset.Should().Be(0);
    }

    [Fact]
    public void Create_WithPage2_ShouldCalculateOffsetCorrectly()
    {
        // Act
        var pagination = Pagination.Create(2, 50);

        // Assert
        pagination.PageNumber.Should().Be(2);
        pagination.PageSize.Should().Be(50);
        pagination.Offset.Should().Be(50);
    }

    [Fact]
    public void Create_WithPageSizeExceedingMax_ShouldCapAtMax()
    {
        // Act
        var pagination = Pagination.Create(1, 1000);

        // Assert
        pagination.PageSize.Should().Be(500); // MaxPageSize
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithInvalidPageNumber_ShouldThrowArgumentOutOfRangeException(int pageNumber)
    {
        // Act & Assert
        var act = () => Pagination.Create(pageNumber, 50);
        act.Should().Throw<ArgumentOutOfRangeException>()
            .WithMessage("PageNumber deve ser >= 1.*")
            .And.ParamName.Should().Be("pageNumber");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithInvalidPageSize_ShouldThrowArgumentOutOfRangeException(int pageSize)
    {
        // Act & Assert
        var act = () => Pagination.Create(1, pageSize);
        act.Should().Throw<ArgumentOutOfRangeException>()
            .WithMessage("PageSize deve ser >= 1.*")
            .And.ParamName.Should().Be("pageSize");
    }

    [Fact]
    public void Default_ShouldReturnDefaultPagination()
    {
        // Act
        var pagination = Pagination.Default();

        // Assert
        pagination.PageNumber.Should().Be(1);
        pagination.PageSize.Should().Be(50);
    }

    [Fact]
    public void WithPage_ShouldCreateNewPaginationWithDifferentPage()
    {
        // Arrange
        var original = Pagination.Create(1, 50);

        // Act
        var newPagination = original.WithPage(2);

        // Assert
        newPagination.PageNumber.Should().Be(2);
        newPagination.PageSize.Should().Be(50);
        newPagination.Offset.Should().Be(50);
    }

    [Fact]
    public void WithPageSize_ShouldCreateNewPaginationWithDifferentPageSize()
    {
        // Arrange
        var original = Pagination.Create(1, 50);

        // Act
        var newPagination = original.WithPageSize(100);

        // Assert
        newPagination.PageNumber.Should().Be(1);
        newPagination.PageSize.Should().Be(100);
        newPagination.Offset.Should().Be(0);
    }
}

