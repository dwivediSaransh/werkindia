using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using System;

namespace IndiaWorks.Application.Tests.E05;

public class DebugTests
{
    private readonly RoleTemplateDefaultRequirementService _service;

    public DebugTests()
    {
        _service = new RoleTemplateDefaultRequirementService(
            NullLogger<RoleTemplateDefaultRequirementService>.Instance);
    }

    [Fact]
    public void DebugErrorMessage()
    {
        // This is just to see what the actual error message is
        var result = RoleTemplateDefaultRequirementResult.Fail(
            0, null, null, 
            RoleTemplateDefaultRequirementErrorCodes.ValidationFailed,
            "RoleId must be a positive integer");
        
        Console.WriteLine($"ErrorMessage: '{result.ErrorMessage}'");
        Console.WriteLine($"Length: {result.ErrorMessage?.Length ?? 0}");
        if (result.ErrorMessage != null)
        {
            for (int i = 0; i < result.ErrorMessage.Length; i++)
            {
                Console.WriteLine($"[{i:2}] '{result.ErrorMessage[i]}' ({(int)result.ErrorMessage[i]})");
            }
        }
        
        // Assert it's what we expect
        Assert.Equal("RoleId must be a positive integer", result.ErrorMessage);
    }
}