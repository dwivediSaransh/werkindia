using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E05;

public class MinimalTest
{
    private readonly RoleTemplateDefaultRequirementService _service;

    public MinimalTest()
    {
        _service = new RoleTemplateDefaultRequirementService(
            NullLogger<RoleTemplateDefaultRequirementService>.Instance);
    }

    [Fact]
    public async Task TestErrorMessage()
    {
        // Act
        var result = await _service.ExecuteAsync(new RoleTemplateDefaultRequirementRequest(RoleId: 0));

        // Debug output
        System.Console.WriteLine($"IsSuccess: {result.IsSuccess}");
        System.Console.WriteLine($"ErrorCode: {result.ErrorCode}");
        System.Console.WriteLine($"ErrorMessage: '{result.ErrorMessage}'");
        System.Console.WriteLine($"ErrorMessage length: {result.ErrorMessage?.Length ?? 0}");
        
        if (result.ErrorMessage != null)
        {
            for (int i = 0; i < result.ErrorMessage.Length; i++)
            {
                System.Console.WriteLine($"[{i:2}] '{result.ErrorMessage[i]}' ({(int)result.ErrorMessage[i]})");
            }
        }

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(RoleTemplateDefaultRequirementErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Contains("RoleId must be a positive integer", result.ErrorMessage);
    }
}