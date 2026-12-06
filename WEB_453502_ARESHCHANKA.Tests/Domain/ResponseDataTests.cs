using WEB_453502_ARESHCHANKA.Domain.Models;

namespace WEB_453502_ARESHCHANKA.Tests.Domain;

public sealed class ResponseDataTests
{
    [Fact]
    public void Success_SetsDataAndSuccessfulFlag()
    {
        // Act
        var response = ResponseData<string>.Success("ok");

        // Assert
        Assert.True(response.Successfull);
        Assert.Equal("ok", response.Data);
        Assert.Null(response.ErrorMessage);
    }

    [Fact]
    public void Error_SetsMessageAndFailureFlag()
    {
        // Act
        var response = ResponseData<string>.Error("failure");

        // Assert
        Assert.False(response.Successfull);
        Assert.Equal("failure", response.ErrorMessage);
        Assert.Null(response.Data);
    }

    [Fact]
    public void Error_WithData_KeepsPartialData()
    {
        // Act
        var response = ResponseData<string>.Error("failure", "partial");

        // Assert
        Assert.False(response.Successfull);
        Assert.Equal("partial", response.Data);
    }

    [Fact]
    public void ListModel_HasEmptyCollectionAndFirstPageByDefault()
    {
        // Act
        var model = new ListModel<int>();

        // Assert
        Assert.Empty(model.Items);
        Assert.Equal(1, model.CurrentPage);
        Assert.Equal(1, model.TotalPages);
    }
}
