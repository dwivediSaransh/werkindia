using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E05;

public class ErrorMessageTest
{
    private readonly RoleTemplateDefaultRequirementService _service;

    public ErrorMessageTest()
    {
        _service = new RoleTemplateDefaultRequirementService(
            NullLogger<RoleTemplateDefaultRequirementService>.Instance);
    }

    [Fact]
    public async Task ShowActualErrorMessage()
    {
        // Act
        var result = await _service.ExecuteAsync(new RoleTemplateDefaultRequirementRequest(RoleId: 0));

        // Print exactly what we got
        System.Console.WriteLine("=== ACTUAL ERROR MESSAGE ===");
        System.Console.WriteLine($"IsSuccess: {result.IsSuccess}");
        System.Console.WriteLine($"ErrorCode: '{result.ErrorCode}'");
        System.Console.WriteLine($"ErrorMessage: '{result.ErrorMessage}'");
        System.Console.WriteLine($"ErrorMessage length: {result.ErrorMessage?.Length ?? 0}");
        
        if (result.ErrorMessage != null)
        {
            System.Console.WriteLine("Character by character:");
            for (int i = 0; i < result.ErrorMessage.Length; i++)
            {
                System.Console.WriteLine($"  [{i:2}] '{result.ErrorMessage[i]}' ({(int)result.ErrorMessage[i]}){(result.ErrorMessage[i] == '.' ? " <-- PERIOD" : "")}");
            }
            
            System.Console.WriteLine($"Contains '@': {result.ErrorMessage.Contains('@')}");
            System.Console.WriteLine($"Contains 'token': {result.ErrorMessage.Contains("token", StringComparison.OrdinalIgnoreCase)}");
            System.Console.WriteLine($"Contains 'ssn': {result.ErrorMessage.Contains("ssn", StringComparison.OrdinalIgnoreCase)}");
            System.Console.WriteLine($"Contains 'password': {result.ErrorMessage.Contains("password", StringComparison.OrdinalIgnoreCase)}");
            System.Console.WriteLine($"Contains 'aadhaar': {result.ErrorMessage.Contains("aadhaar", StringComparison.OrdinalIgnoreCase)}");
            System.Console.WriteLine($"Contains 'pan': {result.ErrorMessage.Contains("pan", StringComparison.OrdinalIgnoreCase)}");
            System.Console.WriteLine($"Contains 'email': {result.ErrorMessage.Contains("email", StringComparison.OrdinalIgnoreCase)}");
            System.Console.WriteLine($"Contains 'phone': {result.ErrorMessage.Contains("phone", StringComparison.OrdinalIgnoreCase)}");
            System.Console.WriteLine($"Contains '.': {result.ErrorMessage.Contains('.')}");
            if (result.ErrorMessage.Contains('.'))
            {
                System.Console.WriteLine($"Period at index: {result.ErrorMessage.IndexOf('.')}");
            }
            
            System.Console.WriteLine($"Contains 'RoleId must be a positive integer': {result.ErrorMessage.Contains("RoleId must be a positive integer")}");
        }
        
        System.Console.WriteLine("=== END ACTUAL ERROR MESSAGE ===");
        
        // For debugging, let's also assert what we think it should be
        Assert.False(result.IsSuccess);
        Assert.Equal(RoleTemplateDefaultRequirementErrorCodes.ValidationFailed, result.ErrorCode);
        // This is the assertion that's failing in the original test
        Assert.DoesNotContain(".", result.ErrorMessage ?? string.Empty); // This should PASS if there's no period
    }
}