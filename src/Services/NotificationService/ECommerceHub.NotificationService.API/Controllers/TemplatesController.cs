using ECommerceHub.NotificationService.Application.DTOs;
using ECommerceHub.NotificationService.Application.Interfaces;
using ECommerceHub.NotificationService.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceHub.NotificationService.API.Controllers;

/// <summary>
/// Controller for managing notification templates
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class TemplatesController : ControllerBase
{
    private readonly ITemplateService _templateService;
    private readonly ILogger<TemplatesController> _logger;

    public TemplatesController(
        ITemplateService templateService,
        ILogger<TemplatesController> logger)
    {
        _templateService = templateService ?? throw new ArgumentNullException(nameof(templateService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Creates a new notification template
    /// </summary>
    /// <param name="request">Create template request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Template response</returns>
    [HttpPost]
    [ProducesResponseType(typeof(TemplateResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TemplateResponseDto>> CreateTemplateAsync(
        [FromBody] CreateTemplateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Creating template {TemplateName} of type {TemplateType}", 
                request.Name, request.TemplateType);

            var result = await _templateService.CreateTemplateAsync(request, cancellationToken);
            
            _logger.LogInformation("Template {TemplateId} created successfully", result.Id);

            return CreatedAtAction(
                nameof(GetTemplateAsync),
                new { id = result.Id },
                result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid create template request");
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid Request",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating template");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while creating the template",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Updates an existing template
    /// </summary>
    /// <param name="id">Template ID</param>
    /// <param name="request">Update template request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated template response</returns>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TemplateResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TemplateResponseDto>> UpdateTemplateAsync(
        Guid id,
        [FromBody] UpdateTemplateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Updating template {TemplateId}", id);

            var result = await _templateService.UpdateTemplateAsync(id, request, cancellationToken);
            
            _logger.LogInformation("Template {TemplateId} updated successfully", result.Id);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid update template request");
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid Request",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Template Not Found",
                Detail = $"Template with ID {id} was not found",
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating template {TemplateId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while updating the template",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Gets a template by ID
    /// </summary>
    /// <param name="id">Template ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Template response</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TemplateResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TemplateResponseDto>> GetTemplateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _templateService.GetTemplateAsync(id, cancellationToken);
            
            if (result == null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Template Not Found",
                    Detail = $"Template with ID {id} was not found",
                    Status = StatusCodes.Status404NotFound
                });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting template {TemplateId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while retrieving the template",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Gets all templates with optional filtering
    /// </summary>
    /// <param name="templateType">Filter by template type</param>
    /// <param name="category">Filter by category</param>
    /// <param name="isActive">Filter by active status</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of templates</returns>
    [HttpGet]
    [ProducesResponseType(typeof(List<TemplateResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<TemplateResponseDto>>> GetTemplatesAsync(
        [FromQuery] NotificationTemplateType? templateType = null,
        [FromQuery] string? category = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _templateService.GetTemplatesAsync(templateType, category, isActive, cancellationToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting templates");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while retrieving templates",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Deletes a template
    /// </summary>
    /// <param name="id">Template ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Success status</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<bool>> DeleteTemplateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _templateService.DeleteTemplateAsync(id, cancellationToken);
            
            if (!result)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Template Not Found",
                    Detail = $"Template with ID {id} was not found",
                    Status = StatusCodes.Status404NotFound
                });
            }

            _logger.LogInformation("Template {TemplateId} deleted successfully", id);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting template {TemplateId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while deleting the template",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Activates a template
    /// </summary>
    /// <param name="id">Template ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Success status</returns>
    [HttpPost("{id:guid}/activate")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<bool>> ActivateTemplateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _templateService.ActivateTemplateAsync(id, cancellationToken);
            
            if (!result)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Template Not Found",
                    Detail = $"Template with ID {id} was not found",
                    Status = StatusCodes.Status404NotFound
                });
            }

            _logger.LogInformation("Template {TemplateId} activated successfully", id);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error activating template {TemplateId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while activating the template",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Deactivates a template
    /// </summary>
    /// <param name="id">Template ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Success status</returns>
    [HttpPost("{id:guid}/deactivate")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<bool>> DeactivateTemplateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _templateService.DeactivateTemplateAsync(id, cancellationToken);
            
            if (!result)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Template Not Found",
                    Detail = $"Template with ID {id} was not found",
                    Status = StatusCodes.Status404NotFound
                });
            }

            _logger.LogInformation("Template {TemplateId} deactivated successfully", id);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deactivating template {TemplateId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while deactivating the template",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Previews a template with sample data
    /// </summary>
    /// <param name="id">Template ID</param>
    /// <param name="parameters">Template parameters</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Template preview</returns>
    [HttpPost("{id:guid}/preview")]
    [ProducesResponseType(typeof(TemplatePreviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TemplatePreviewDto>> PreviewTemplateAsync(
        Guid id,
        [FromBody] Dictionary<string, string> parameters,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _templateService.PreviewTemplateAsync(id, parameters, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid template preview request");
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid Request",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Template Not Found",
                Detail = $"Template with ID {id} was not found",
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error previewing template {TemplateId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while previewing the template",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Validates template syntax
    /// </summary>
    /// <param name="request">Template validation request</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Template validation result</returns>
    [HttpPost("validate")]
    [ProducesResponseType(typeof(TemplateValidationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TemplateValidationDto>> ValidateTemplateAsync(
        [FromBody] ValidateTemplateRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _templateService.ValidateTemplateAsync(
                request.Subject, 
                request.Body, 
                request.HtmlBody, 
                cancellationToken);
                
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid template validation request");
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid Request",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating template");
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while validating the template",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }

    /// <summary>
    /// Gets template usage statistics
    /// </summary>
    /// <param name="id">Template ID</param>
    /// <param name="fromDate">Start date for statistics</param>
    /// <param name="toDate">End date for statistics</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Template usage statistics</returns>
    [HttpGet("{id:guid}/statistics")]
    [ProducesResponseType(typeof(TemplateUsageStatisticsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TemplateUsageStatisticsDto>> GetTemplateUsageStatisticsAsync(
        Guid id,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _templateService.GetTemplateUsageStatisticsAsync(id, fromDate, toDate, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Template Not Found",
                Detail = $"Template with ID {id} was not found",
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting template usage statistics for {TemplateId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "An error occurred while retrieving template usage statistics",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }
}

/// <summary>
/// Request model for template validation
/// </summary>
public class ValidateTemplateRequest
{
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? HtmlBody { get; set; }
}