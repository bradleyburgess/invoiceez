using Api.DTOs;
using Api.DTOs.Customer;
using Api.Extensions.Mapping;
using Api.Services;
using Logic.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CustomersController(
    AppDbContext dbContext,
    IUserContextService userContextService,
    ILogger<CustomersController> logger
) : ControllerBase
{
    [HttpGet]
    [SwaggerOperation(OperationId = "GetCustomers", Summary = "Get all customers for the authenticated user")]
    public async Task<ActionResult<ApiResponse<IEnumerable<CustomerDto>>>> GetCustomers()
    {
        var userIdResult = userContextService.GetUserId();
        if (!userIdResult.IsSuccess)
        {
            return Unauthorized(ApiResponse<IEnumerable<CustomerDto>>.Fail(
                ApiResponseCode.Unauthorized,
                "User not authenticated"
            ));
        }

        var customers = await dbContext.Customers
            .Where(c => c.UserId == userIdResult.Value)
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Select(c => c.MapToDto())
            .ToListAsync();
        return Ok(ApiResponse<IEnumerable<CustomerDto>>.Ok(data: customers));
    }

    [HttpGet("{id:guid}")]
    [SwaggerOperation(OperationId = "GetCustomer", Summary = "Get a customer by ID for the authenticated user")]
    public async Task<ActionResult<ApiResponse<CustomerDto>>> GetCustomer(Guid id)
    {
        var userIdResult = userContextService.GetUserId();
        if (!userIdResult.IsSuccess)
        {
            return Unauthorized(ApiResponse<CustomerDto>.Fail(
                ApiResponseCode.Unauthorized,
                "User not authenticated"
            ));
        }

        var customer = await dbContext.Customers
            .Where(c => c.Id == id && c.UserId == userIdResult.Value)
            .Select(c => c.MapToDto())
            .FirstOrDefaultAsync();
        if (customer == null)
        {
            return NotFound(ApiResponse<CustomerDto>.Fail(
                ApiResponseCode.NotFound,
                "Customer not found"
            ));
        }
        return Ok(ApiResponse<CustomerDto>.Ok(customer));
    }

    [HttpPost]
    [SwaggerOperation(OperationId = "CreateCustomer", Summary = "Create a new customer for the authenticated user")]
    public async Task<ActionResult<ApiResponse<CustomerDto>>> CreateCustomer([FromBody] CustomerEditDto dto)
    {
        var userIdResult = userContextService.GetUserId();
        if (!userIdResult.IsSuccess)
        {
            return Unauthorized(ApiResponse<CustomerDto>.Fail(
                ApiResponseCode.Unauthorized,
                "User not authenticated"
            ));
        }

        var customer = dto.MapToEntity(userIdResult.Value);
        dbContext.Customers.Add(customer);
        await dbContext.SaveChangesAsync();
        var customerDto = customer.MapToDto();
        logger.LogInformation("Customer {CustomerId} created for user {UserId}", customer.Id, userIdResult.Value);
        return CreatedAtAction(
            nameof(GetCustomer),
            new { id = customer.Id },
            ApiResponse<CustomerDto>.Ok(customerDto)
        );
    }

    [HttpDelete("{id:guid}")]
    [SwaggerOperation(OperationId = "DeleteCustomer", Summary = "Delete a customer by ID for the authenticated user")]
    public async Task<ActionResult<ApiResponse<EmptyDto>>> DeleteCustomer(Guid id)
    {
        var userIdResult = userContextService.GetUserId();
        if (!userIdResult.IsSuccess)
        {
            return Unauthorized(ApiResponse<EmptyDto>.Fail(
                ApiResponseCode.Unauthorized,
                "User not authenticated"
            ));
        }

        var customer = await dbContext.Customers
            .Where(c => c.Id == id && c.UserId == userIdResult.Value)
            .FirstOrDefaultAsync();
        if (customer == null)
        {
            return NotFound(ApiResponse<EmptyDto>.Fail(
                ApiResponseCode.NotFound,
                "Customer not found"
            ));
        }
        dbContext.Customers.Remove(customer);
        await dbContext.SaveChangesAsync();
        logger.LogInformation("Customer {CustomerId} deleted", id);
        return Ok(ApiResponse<EmptyDto>.Ok(message: "Customer deleted successfully"));
    }

    [HttpPut("{id:guid}")]
    [SwaggerOperation(OperationId = "UpdateCustomer", Summary = "Update a customer by ID for the authenticated user")]
    public async Task<ActionResult<ApiResponse<CustomerDto>>> UpdateCustomer(Guid id, [FromBody] CustomerEditDto dto)
    {
        var userIdResult = userContextService.GetUserId();
        if (!userIdResult.IsSuccess)
        {
            return Unauthorized(ApiResponse<CustomerDto>.Fail(
                ApiResponseCode.Unauthorized,
                "User not authenticated"
            ));
        }

        var customer = await dbContext.Customers
            .Where(c => c.Id == id && c.UserId == userIdResult.Value)
            .FirstOrDefaultAsync();
        if (customer == null)
        {
            return NotFound(ApiResponse<CustomerDto>.Fail(
                ApiResponseCode.NotFound,
                "Customer not found"
            ));
        }
        customer.UpdateFromDto(dto);
        await dbContext.SaveChangesAsync();
        var customerDto = customer.MapToDto();
        logger.LogInformation("Customer {CustomerId} updated", id);
        return Ok(ApiResponse<CustomerDto>.Ok(customerDto, "Customer updated successfully"));
    }
}
