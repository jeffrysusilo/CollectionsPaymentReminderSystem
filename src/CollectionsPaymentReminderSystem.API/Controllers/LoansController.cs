using CollectionsPaymentReminderSystem.Application.Interfaces;
using CollectionsPaymentReminderSystem.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace CollectionsPaymentReminderSystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LoansController : ControllerBase
{
    private readonly ILoanService _loanService;
    private readonly ILogger<LoansController> _logger;

    public LoansController(ILoanService loanService, ILogger<LoansController> logger)
    {
        _loanService = loanService;
        _logger = logger;
    }

    /// <summary>
    /// Create a new loan
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Loan), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Loan>> CreateLoan([FromBody] CreateLoanRequest request)
    {
        try
        {
            var loan = new Loan
            {
                CustomerId = request.CustomerId,
                LoanNumber = request.LoanNumber,
                ProductCode = request.ProductCode,
                PrincipalAmount = request.PrincipalAmount,
                OutstandingAmount = request.PrincipalAmount,
                StartDate = request.StartDate,
                TenorMonths = request.TenorMonths,
                InterestRate = request.InterestRate,
                Status = "active",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var createdLoan = await _loanService.CreateLoanAsync(loan);
            return CreatedAtAction(nameof(GetLoan), new { id = createdLoan.LoanId }, createdLoan);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating loan");
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get loan by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Loan), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Loan>> GetLoan(long id)
    {
        var loan = await _loanService.GetLoanByIdAsync(id);
        if (loan == null)
        {
            return NotFound();
        }
        return Ok(loan);
    }

    /// <summary>
    /// Get all active loans
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<Loan>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<Loan>>> GetLoans()
    {
        var loans = await _loanService.GetActiveLoansAsync();
        return Ok(loans);
    }

    /// <summary>
    /// Generate payment schedule for a loan
    /// </summary>
    [HttpPost("{id}/generate-schedule")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GenerateSchedule(long id)
    {
        var result = await _loanService.GenerateScheduleAsync(id);
        if (!result)
        {
            return BadRequest(new { error = "Failed to generate schedule. Loan may not exist or schedule already generated." });
        }
        return Ok(new { message = "Schedule generated successfully" });
    }
}

public record CreateLoanRequest(
    long CustomerId,
    string LoanNumber,
    string? ProductCode,
    decimal PrincipalAmount,
    DateTime StartDate,
    int TenorMonths,
    decimal InterestRate
);
